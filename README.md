# Enemy Pathfinding

Enemy Pathfinding is a tModLoader mod for Terraria 1.4.4 that detects hostile ground enemies getting stuck against terrain and routes them around the obstacle to reach the player. It covers fighter-AI enemies such as zombies and skeletons, using an A* tile planner and waypoint steering while leaving the rest of vanilla AI and combat alone.

[![CI](https://github.com/cjber/enemy-pathfinding/actions/workflows/ci.yml/badge.svg)](https://github.com/cjber/enemy-pathfinding/actions/workflows/ci.yml)

![A zombie routed around a wall by floating steps and a bridge to reach the player](docs/screenshots/in-game.png)

## Install

Requires tModLoader for Terraria 1.4.4 (tested with tModLoader 2026.10.3.1 on Linux) and the .NET 8 SDK to build from source.

1. Clone the repository.
2. Run `bash scripts/gate.sh`. It runs the format check and pure tests, stages the mod sources in `.build/EnemyPathfinding`, builds the mod with tModLoader into a repo-local `.tml-save` folder and writes `dist/enemy-pathfinding.tmod`. Set `TMODLOADER_PATH` if tModLoader is not in the default Linux Steam path.
3. Copy `dist/enemy-pathfinding.tmod` into tModLoader's `Mods` folder, open tModLoader and enable **Enemy Pathfinding** in the mods list.

To build from source inside tModLoader instead, copy the repository into a `ModSources/EnemyPathfinding` folder (the folder name must match the assembly and namespace) and use **Workshop > Develop Mods**.

## Usage

Install and enable the mod on the world host (and on clients in multiplayer, since it is a gameplay mod). No items or world setup are needed.

- When a fighter-AI ground enemy is grounded, blocked and makes no progress toward the player for 30 ticks, the mod samples nearby tiles, plans a path over stand cells and steers the enemy along it.
- The planner walks across floors and platforms, jumps up to the configured maximum jump height, steps off ledges to fall to the first floor below and keeps the enemy's body height clear of ceilings.
- Steering follows waypoints with horizontal control, short jumps for uphill steps and air control to land on ledges. When the route ends, the enemy returns to normal vanilla AI.
- Bosses, town NPCs, critters, flying enemies, enemies in liquids, confused enemies and enemies with custom non-fighter AI are left untouched.

### Configuration

Open **Settings > Mod Configuration > Enemy Pathfinding**.

| Setting | Scope | Default | Range | Description |
| --- | --- | --- | --- | --- |
| Enable enemy pathfinding | Server | On | On/Off | Turns stuck detection and routing on or off. |
| Search range (tiles) | Server | 60 | 16 to 160 | How far from the player an enemy may plan a route. |
| Maximum jump (tiles) | Server | 4 | 1 to 4 | Tallest ledge an enemy may plan to jump up. |
| Show path debug overlay | Client | Off | On/Off | Draws active routes and waypoints in the world. |

### Screenshots

![A zombie at the wall before the route starts](docs/screenshots/arena.png)

![A zombie routed around the wall with the path debug overlay](docs/screenshots/route.png)

![The zombie climbing the floating steps toward the bridge](docs/screenshots/climbing.png)

![The zombie reaches the player on the bridge](docs/screenshots/arrived.png)

The captures come from a real tModLoader client running the built mod in an isolated test arena. A scratch-only helper mod placed the arena and spawned the zombie; the path came from the mod's own planner and steering, with the path debug overlay turned on in the client config.

## How it works

- `Common/PathGrid.cs` and `Common/GridPathfinder.cs` contain the pure tile grid and A* planner over stand cells (feet tiles).
- `Common/StuckTracker.cs`, `Common/PathSteering.cs` and `Common/NavigatorState.cs` contain the pure stuck detection, jump and waypoint rules.
- `Common/EnemyPathfindingSystem.cs` samples world tiles, holds per-enemy route state, applies steering after vanilla AI in `GlobalNPC.PostAI` and draws the optional debug overlay. `Common/EnemyPathfindingConfig.cs` and `Common/EnemyPathfindingClientConfig.cs` hold the configs.

## Tests

`tests/` compiles the pure logic files on their own and needs no tModLoader install:

```bash
dotnet run --project tests
```

`bash scripts/gate.sh` also builds and packages the `.tmod` locally when tModLoader is installed. GitHub Actions has no tModLoader install, so CI runs the format check and 85 pure logic checks, actionlint, zizmor and gitleaks; packaging runs through the gate locally.

More store copy and screenshot links are in [docs/curseforge.md](docs/curseforge.md).

[Contributing](https://github.com/cjber/.github/blob/main/CONTRIBUTING.md) · [Security](https://github.com/cjber/.github/blob/main/SECURITY.md)
