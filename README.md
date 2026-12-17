# maze-gen

Engine-agnostic **grid maze generation** library, extracted from the *maze* game.

- **Pure C#** — only `System.Collections.Generic`, no UnityEngine dependency
  (`noEngineReferences: true`). Usable from any Unity assembly, or any plain
  .NET project if you drop the `.asmdef`.
- **Algorithm** — Prim's frontier growth (short, branchy corridors with many
  junctions) rather than recursive-backtracker DFS. Carves a best-of-24 batch
  with a chained-LCG seed sequence and returns the layout with the highest
  score, `junctions * 3 - longestStraightRun`: many decision points, few long
  tunnels.

## API

```csharp
int size = MazeAlgorithm.NormalizeSize(gridSize);   // forces odd, >= 5
int[,] grid = MazeAlgorithm.Generate(size, seed);    // 0 = passage, 1 = wall
// spawn cell = [1,1]; exit cell = [size-2, size-2]
```

## Use as a submodule (Unity)

```
git submodule add https://github.com/jeffrey-nz/maze-gen.git Assets/MazeGen
```

Then reference the `MazeGen.Runtime` assembly from your own `.asmdef`.

## Licence

MIT: see [LICENSE](LICENSE).
