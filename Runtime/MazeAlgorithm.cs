using System.Collections.Generic;

public static class MazeAlgorithm
{
    public static int NormalizeSize(int gridSize)
    {
        if (gridSize < 5) gridSize = 5;
        if (gridSize % 2 == 0) gridSize++;
        return gridSize;
    }

    // Perfect-maze generation. gridSize must be odd and >= 5.
    // Returns a grid where 0 = passage and 1 = wall.
    // Spawn cell is [1,1]; exit cell is [gridSize-2, gridSize-2].
    //
    // Uses Prim's algorithm (frontier-based growth) so corridors are short and
    // branchy. Best-of-24 selection scores each candidate on a combined metric:
    //   score = junctions * 3 - longestStraightRun
    // This maximises decision points while penalising boring long tunnels.
    public static int[,] Generate(int gridSize, int seed)
    {
        const int tries = 24;

        int[,] best      = null;
        int    bestScore = int.MinValue;
        int    trySeed   = seed;

        for (int attempt = 0; attempt < tries; attempt++)
        {
            int[,] g = CarvePrims(gridSize, trySeed);
            int score = CountJunctions(g, gridSize) * 3 - LongestStraightRun(g, gridSize);
            if (score > bestScore) { best = g; bestScore = score; }
            trySeed = unchecked((int)((uint)trySeed * 1664525u + 1013904223u));
        }
        return best;
    }

    // Longest uninterrupted straight run of passage cells along any single row
    // or column. Scanning only odd-indexed rows/columns keeps measurement on
    // corridor centre-lines (even indices are wall/passage connectors and
    // would inflate the count artificially). Used to penalise long tunnels in
    // the Generate scoring: score = junctions*3 - longestStraightRun.
    public static int LongestStraightRun(int[,] grid, int gridSize)
    {
        int maxRun = 0;
        for (int r = 1; r < gridSize; r += 2)
        {
            int run = 0;
            for (int c = 1; c < gridSize; c++)
            {
                if (grid[r, c] == 0) { if (++run > maxRun) maxRun = run; }
                else run = 0;
            }
        }
        for (int c = 1; c < gridSize; c += 2)
        {
            int run = 0;
            for (int r = 1; r < gridSize; r++)
            {
                if (grid[r, c] == 0) { if (++run > maxRun) maxRun = run; }
                else run = 0;
            }
        }
        return maxRun;
    }

    // Number of passage cells with 3+ orthogonal passage neighbours — i.e.
    // the cells where the player faces a real choice of direction. Used as
    // the scoring metric for Generate's best-of-N selection.
    public static int CountJunctions(int[,] grid, int gridSize)
    {
        int count = 0;
        int[] dr = { -1, 1, 0, 0 };
        int[] dc = {  0, 0,-1, 1 };
        for (int r = 1; r < gridSize - 1; r++)
        for (int c = 1; c < gridSize - 1; c++)
        {
            if (grid[r, c] != 0) continue;
            int open = 0;
            for (int d = 0; d < 4; d++)
                if (grid[r + dr[d], c + dc[d]] == 0) open++;
            if (open >= 3) count++;
        }
        return count;
    }

    // BFS shortest path from [1,1] to [gridSize-2, gridSize-2] — returns the
    // full sequence of (r,c) cells, or null if no path exists. Used by the
    // playthrough vantage to follow actual corridors rather than a bee-line.
    public static List<(int r, int c)> ShortestPath(int[,] g, int gridSize)
    {
        int er = gridSize - 2, ec = gridSize - 2;
        var prev = new (int r, int c)[gridSize, gridSize];
        var visited = new bool[gridSize, gridSize];
        for (int r = 0; r < gridSize; r++)
        for (int c = 0; c < gridSize; c++) prev[r, c] = (-1, -1);

        var q = new Queue<(int r, int c)>();
        visited[1, 1] = true;
        q.Enqueue((1, 1));
        int[] dr = { -1, 1, 0, 0 };
        int[] dc = {  0, 0,-1, 1 };

        bool found = false;
        while (q.Count > 0 && !found)
        {
            var (r, c) = q.Dequeue();
            if (r == er && c == ec) { found = true; break; }
            for (int d = 0; d < 4; d++)
            {
                int nr = r + dr[d], nc = c + dc[d];
                if (nr < 0 || nr >= gridSize || nc < 0 || nc >= gridSize) continue;
                if (g[nr, nc] != 0) continue;
                if (visited[nr, nc]) continue;
                visited[nr, nc] = true;
                prev[nr, nc]    = (r, c);
                q.Enqueue((nr, nc));
            }
        }

        if (!found) return null;
        var path = new List<(int r, int c)>();
        var cur  = (r: er, c: ec);
        while (cur.r != -1)
        {
            path.Add(cur);
            cur = prev[cur.r, cur.c];
        }
        path.Reverse();
        return path;
    }

    // BFS shortest path length from [1,1] to [gridSize-2, gridSize-2] through
    // passage cells (g[r,c] == 0). Returns -1 if no path (shouldn't happen
    // for a perfect maze).
    public static int ShortestPathLength(int[,] g, int gridSize)
    {
        int er = gridSize - 2, ec = gridSize - 2;
        var dist = new int[gridSize, gridSize];
        for (int r = 0; r < gridSize; r++)
        for (int c = 0; c < gridSize; c++) dist[r, c] = -1;

        var q = new Queue<(int r, int c)>();
        dist[1, 1] = 0;
        q.Enqueue((1, 1));
        int[] dr = { -1, 1, 0, 0 };
        int[] dc = {  0, 0,-1, 1 };

        while (q.Count > 0)
        {
            var (r, c) = q.Dequeue();
            if (r == er && c == ec) return dist[r, c];
            for (int d = 0; d < 4; d++)
            {
                int nr = r + dr[d], nc = c + dc[d];
                if (nr < 0 || nr >= gridSize || nc < 0 || nc >= gridSize) continue;
                if (g[nr, nc] != 0) continue;
                if (dist[nr, nc] != -1) continue;
                dist[nr, nc] = dist[r, c] + 1;
                q.Enqueue((nr, nc));
            }
        }
        return dist[er, ec];
    }

    // Prim's algorithm. Maintains a "frontier" list of walls bordering the
    // visited region; each step picks one wall uniformly at random and, if
    // the cell across it is unvisited, carves through. The randomness across
    // the entire frontier (rather than from the current cell) causes new
    // branches to start mid-corridor, producing many short corridors with
    // frequent junctions.
    //
    // Wall encoding: (cellR, cellC, dir) — wall on `dir` side of cell
    // (cellR, cellC). cellR/cellC index the (cells × cells) coarse grid;
    // the carved passage and target cell are derived by multiplying out
    // and adding the direction offsets, same as the DFS variant.
    static int[,] CarvePrims(int gridSize, int seed)
    {
        var grid = new int[gridSize, gridSize];
        for (int r = 0; r < gridSize; r++)
        for (int c = 0; c < gridSize; c++) grid[r, c] = 1;

        int cells = (gridSize - 1) / 2;
        var visited = new bool[cells, cells];
        var walls   = new List<(int r, int c, int d)>(cells * cells);
        var rng     = new System.Random(seed);

        int[] dr = { 0, 0, 1, -1 };
        int[] dc = { 1, -1, 0, 0 };

        // Seed: cell (0, 0) is the spawn. Mark it visited and add its
        // outgoing walls to the frontier.
        visited[0, 0] = true;
        grid[1, 1]    = 0;
        for (int d = 0; d < 4; d++)
        {
            int nr = dr[d], nc = dc[d];
            if (nr >= 0 && nr < cells && nc >= 0 && nc < cells)
                walls.Add((0, 0, d));
        }

        while (walls.Count > 0)
        {
            // O(1) swap-remove a random wall.
            int idx = rng.Next(walls.Count);
            var (r, c, d) = walls[idx];
            walls[idx] = walls[walls.Count - 1];
            walls.RemoveAt(walls.Count - 1);

            int nr = r + dr[d], nc = c + dc[d];
            if (nr < 0 || nr >= cells || nc < 0 || nc >= cells) continue;
            if (visited[nr, nc]) continue;

            // Carve passage + the target cell.
            grid[r * 2 + 1 + dr[d], c * 2 + 1 + dc[d]] = 0;
            grid[nr * 2 + 1, nc * 2 + 1] = 0;
            visited[nr, nc] = true;

            // Add the new cell's outgoing walls (towards unvisited
            // neighbours only) to the frontier.
            for (int nd = 0; nd < 4; nd++)
            {
                int nnr = nr + dr[nd], nnc = nc + dc[nd];
                if (nnr < 0 || nnr >= cells || nnc < 0 || nnc >= cells) continue;
                if (visited[nnr, nnc]) continue;
                walls.Add((nr, nc, nd));
            }
        }

        return grid;
    }
}
