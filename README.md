# Wriggle.Example.Platformer

![Platformer example](screenshot.png)

A small one-level square-character platformer built with [Wriggle](https://github.com/Ibi-bit/Wriggle) to show how scenes, input, cameras and tile collisions fit together.

**What it teaches**
- The update loop and clamping `dt` so fast frames can't fall through the floor
- A smooth-following `Camera2D` with a fixed HUD drawn outside it
- Axis-separated rectangle collision against a string-array tilemap
- Resetting cached scenes in `OnEnter`, plus ImGui live tweaking of physics values

**Open first:** `Scenes/GameScene.cs` (the level lives in `Level.cs`, the player physics in `Player.cs`).

**Controls**

| Action | Keys |
| --- | --- |
| Move | A / D or Left / Right |
| Jump | Space |
| Restart | R |

F1 toggles the ImGui demo, F2 toggles the debug window, F10 takes a screenshot.

**Run**

```bash
git clone --recurse-submodules https://github.com/Ibi-bit/Wriggle.Example.Platformer.git
cd Wriggle.Example.Platformer
dotnet run
```

Learn more in the [Wriggle wiki](https://github.com/Ibi-bit/Wriggle/wiki).
