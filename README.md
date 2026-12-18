# Enemy Pathfinding

Enemy Pathfinding is a tModLoader mod for Terraria 1.4.4 that routes stuck hostile ground enemies around walls, cliffs and pits to reach you. Install it on the world host and on clients in multiplayer; there are no items, recipes or world setup.

[![CI](https://github.com/cjber/enemy-pathfinding/actions/workflows/ci.yml/badge.svg)](https://github.com/cjber/enemy-pathfinding/actions/workflows/ci.yml)
[![Release](https://img.shields.io/github/v/release/cjber/enemy-pathfinding)](https://github.com/cjber/enemy-pathfinding/releases)

![A three-storey wooden house at night with a green route line climbing through the floor gaps toward a player upstairs, zombies on the way](docs/screenshots/lead-tower-house.png)

Zombies plan a route up through the house (green line: the mod's path overlay).

![Goblin peons routing through the doorway and up platform stairs of a two-storey wooden house, with the green route overlay](docs/screenshots/house-route.png)

Goblin peons walk in through the doorway, go to the platform stairs and climb through the hole in the floor to reach the player upstairs. The green line is the path debug overlay.

## Install

Requires tModLoader for Terraria 1.4.4 (tested with tModLoader 2026.10.3.1 on Linux).

1. Download `enemy-pathfinding.tmod` from the latest release, or build it from source with `scripts/gate.sh`.
2. Copy the `.tmod` file into tModLoader's `Mods` folder.
3. Open tModLoader and enable **Enemy Pathfinding** under Workshop > Manage Mods.

## Usage

Enable the mod and enter a world. No items or world setup are needed.

- When a fighter-AI ground enemy is grounded, blocked and makes no progress toward the player for 30 ticks by default, the mod samples nearby tiles, plans a path over stand cells and steers the enemy along it.
- The planner walks across floors and platforms, jumps gaps up to three tiles wide and low obstacles, jumps up to the configured maximum jump height, drops up to the configured maximum drop height, avoids pools of liquid when enabled and keeps the enemy's body height clear of ceilings.
- Steering follows waypoints with horizontal control, short jumps for uphill steps, jumps over gaps and air control to land on ledges. When the route ends, the enemy returns to normal vanilla AI.
- Bosses, town NPCs, critters, flying enemies, enemies in liquids, confused enemies, immortal enemies and enemies with custom non-fighter AI are left untouched. Enemy types can be excluded in the settings, which is useful for modded enemies with special AI.
- Closed doors are part of the route for enemies that open or break doors in vanilla, such as goblin peons, and for zombies during a Blood Moon. The enemy presses on the door until it opens. Enemies that ignore doors in vanilla treat them as walls.
- Failed route plans wait progressively longer before retrying, and routes are cleared when the world loads or an enemy changes target.

Open **Settings > Mod Configuration > Enemy Pathfinding** to change these settings.

| Setting | Scope | Default | Range | Description |
| --- | --- | --- | --- | --- |
| Enable enemy pathfinding | Server | On | On/Off | Turns stuck detection and routing on or off. |
| Search range (tiles) | Server | 60 | 16 to 160 | How far from the player an enemy may plan a route. |
| Maximum jump (tiles) | Server | 4 | 1 to 4 | Tallest ledge an enemy may plan to jump up. |
| Maximum drop (tiles) | Server | 18 | 4 to 40 | Deepest ledge an enemy may plan to drop down. |
| Stuck delay (ticks) | Server | 30 | 5 to 120 | How long an enemy must be blocked before it plans a route. |
| Route plans per tick | Server | 2 | 1 to 16 | Most routes that may start in one game tick. Enemies over the limit ask again on the next tick. |
| Avoid liquids | Server | On | On/Off | Routes enemies around pools of water, lava, honey and shimmer. |
| Excluded enemies | Server | Empty | Enemy list | Enemy types that Enemy Pathfinding never steers. |
| Show path debug overlay | Client | Off | On/Off | Draws active routes and waypoints in the world. |

## Compatibility

Works with tModLoader for Terraria 1.4.4 in single player and multiplayer, including worlds with content from other mods. Install the mod on the host and on clients, because steering runs on both sides. Add enemy types from other mods to **Excluded enemies** if their AI should not be steered. The mod does not edit world tiles or save data, routes are held only in memory and nothing extra is written to world saves, and it leaves enemy stats, damage and loot unchanged.

## Screenshots

These captures come from a tModLoader client running the built mod. A test-only helper mod in `tests/capture/` builds the house, spawns the goblins and saves the frame; the route comes from the mod's own planner and steering.

![Goblin peons standing under the upper floor of the house with the mod turned off](docs/screenshots/house-stuck.png)

The same house with Enemy Pathfinding turned off: the goblin peons walk in and stay on the ground floor under the player instead of using the stairs.

## Development

`tests/` compiles the pure logic files without tModLoader:

```bash
dotnet run --project tests
```

`scripts/gate.sh` also runs the whitespace format check, builds the mod with tModLoader into `.tml-save` and packages `dist/enemy-pathfinding.tmod`. It fails when tModLoader is missing; set `TML_DIR` if tModLoader is not in the default Steam folder. `scripts/smoke.sh` starts a headless server on a fresh world, runs the mod's load checks and world routing checks, then stops the server.

`scripts/capture.sh` rebuilds every image in `docs/screenshots` on its own Xvfb display with the capture helper. Run it after the gate.

The pure planner and rules live in `EnemyPathfinding/Common/` and compile without tModLoader. `EnemyPathfinding/Common/EnemyPathfindingSystem.cs` samples world tiles, holds per-enemy route state, applies steering after vanilla AI in `GlobalNPC.PostAI` and draws the optional debug overlay. `EnemyPathfinding/Common/EnemyRules.cs` decides which enemies are eligible.

See [CONTRIBUTING](https://github.com/cjber/.github/blob/main/CONTRIBUTING.md) and [SECURITY](https://github.com/cjber/.github/blob/main/SECURITY.md). Licensed under [MIT](LICENSE).
