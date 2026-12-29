# Enemy Pathfinding

Enemy Pathfinding teaches hostile ground enemies to find their way around walls, cliffs and pits, and gives you the Lure Totem to lead them where you want them. Enable the mod and play: enemies route themselves, and you craft a totem to draw them into a trap.

[![CI](https://github.com/cjber/enemy-pathfinding/actions/workflows/ci.yml/badge.svg)](https://github.com/cjber/enemy-pathfinding/actions/workflows/ci.yml)
[![Release](https://img.shields.io/github/v/release/cjber/enemy-pathfinding)](https://github.com/cjber/enemy-pathfinding/releases)

[Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3858196924) · [Releases](https://github.com/cjber/enemy-pathfinding/releases)

![A three-storey wooden house at night with the Surveyor's Lens route overlay on: a green line runs from a zombie on the second floor to the player on the top floor, with two more zombies below](docs/screenshots/lead-tower-house.png)

Zombies work out a route up through your house to reach you, shown here with the Surveyor's Lens.

## Install

Requires tModLoader for Terraria 1.4.4.

Subscribe on the [Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3858196924), then enable **Enemy Pathfinding** in tModLoader under Workshop > Manage Mods. To install by hand, copy `enemy-pathfinding.tmod` from the latest release into tModLoader's `Mods` folder. For multiplayer, enable it on the server and on every client.

## Quickstart

Enter a world. Enemies route themselves when they get stuck. To lead them, craft a Lure Totem and a Surveyor's Lens (below) and place the totem where you want enemies to gather.

## Enemies find a way to you

When a zombie, skeleton or similar fighter is grounded, blocked and gets no closer for half a second, it plans a route across nearby tiles. It walks floors and platforms, jumps gaps up to three tiles wide and low obstacles, climbs ledges up to 4 tiles high, drops up to 18 tiles and goes around pools of water, lava, honey and shimmer. Closed doors count as part of the route for enemies that open or break them in vanilla, such as goblin peons and, in a Blood Moon, zombies.


Bosses, flying enemies, critters, town NPCs, enemies in liquid, confused or immortal enemies and enemies with custom AI keep vanilla behaviour.

![Goblin peons standing under the upper floor of the house with the mod turned off](docs/screenshots/house-stuck.png)

A two-storey house with Enemy Pathfinding turned off: the goblin peons walk in and stay on the ground floor under the player instead of climbing the platforms.

## Lure Totem

Craft it at a workbench from 10 wood and 3 torches and place it on the ground. Hostile ground enemies within the search range that can reach it walk to the totem instead of you, stand there for six seconds, then go back to hunting and ignore totems for 15 seconds. An enemy within 10 tiles of you still comes for you. Build a pit, a long corridor or a ledge over lava with a totem at the end and the enemies take the route you laid out.

![Zombies standing around a Lure Totem at the bottom of a stone-brick pit with spikes at its edges, torches on the walls](docs/screenshots/lure-totem-pit.png)

Two zombies stand at the totem at the bottom of a spiked pit, drawn there from the surface while the player is elsewhere.

## Surveyor's Lens

Craft it at an anvil from 2 lenses and 5 iron or lead bars. Carry it in your inventory or wear it as an accessory and the route of every enemy is drawn on the world: a line with a marker at each waypoint, and the current waypoint in yellow. Use it to find the gap in a base that enemies are using.

![A Lure Totem placed beside a workbench and an anvil, with the Lure Totem and the Surveyor's Lens in the hotbar](docs/screenshots/items.png)

The Lure Totem is crafted at a workbench and the Surveyor's Lens at an anvil.

## Settings

![Enemy Pathfinding server settings](docs/screenshots/config.png)

Open **Settings > Mod Configuration > Enemy Pathfinding**. All settings are server settings and sync to clients when they join.

| Setting | Default | Range | Description |
| --- | --- | --- | --- |
| Enable enemy pathfinding | On | On/Off | Turns stuck detection and routing on or off. |
| Search range (tiles) | 60 | 16 to 160 | How far from the player an enemy may plan a route. |
| Maximum jump (tiles) | 4 | 1 to 4 | Tallest ledge an enemy may plan to jump up. |
| Maximum drop (tiles) | 18 | 4 to 40 | Deepest ledge an enemy may plan to drop down. |
| Stuck delay (ticks) | 30 | 5 to 120 | How long an enemy must be blocked before it plans a route. |
| Route plans per tick | 2 | 1 to 16 | Most routes that may start in one game tick. |
| Avoid liquids | On | On/Off | Routes enemies around pools of water, lava, honey and shimmer. |
| Excluded enemies | Empty | Enemy list | Enemy types that are never steered. |

## Languages

The mod is available in English, French, German, Italian, Polish, Brazilian Portuguese, Russian, Simplified Chinese and Spanish. All languages except English are machine translated. Corrections are welcome.

## Compatibility

Built for tModLoader on Terraria 1.4.4, in single player and multiplayer. Install it on the host and on every client, because steering runs on both sides. Add enemy types from other mods to **Excluded enemies** if their AI should not be steered. The mod does not edit world tiles or saves apart from the Lure Totem tile, and it leaves enemy stats, damage and loot unchanged. Removing the mod leaves the world loadable; tModLoader keeps the totems as placeholders until the mod is back.

## Development

`tests/` compiles the pure logic files without tModLoader:

```bash
dotnet run --project tests
```

`scripts/gate.sh` also runs the whitespace format check, builds the mod with tModLoader into `.tml-save` and packages `dist/enemy-pathfinding.tmod`. It fails when tModLoader is missing; set `TML_DIR` if tModLoader is not in the default Steam folder. `scripts/smoke.sh` starts a headless server on a fresh world, runs the mod's load checks, item and tile checks and world routing checks, then stops the server.

`scripts/capture.sh` rebuilds every image in `docs/screenshots` on its own Xvfb display with a test-only helper mod in `tests/capture/`. Run it after the gate. `scripts/build_art.py` draws the Lure Totem and Surveyor's Lens sprites and `scripts/build_icon.py` the icons.

The pure planner and rules live in `EnemyPathfinding/Common/` and compile without tModLoader. `EnemyPathfindingSystem.cs` samples world tiles, holds per-enemy route state and applies steering after vanilla AI in `GlobalNPC.PostAI`. `LureRules.cs` decides which totem an enemy walks to and how long it stays, `LureTotemSystem.cs` finds placed totems and `EnemyRules.cs` decides which enemies are eligible. The two items and the totem tile are in `EnemyPathfinding/Content/`.

See [CONTRIBUTING](https://github.com/cjber/.github/blob/main/CONTRIBUTING.md) and [SECURITY](https://github.com/cjber/.github/blob/main/SECURITY.md). Licensed under [MIT](LICENSE).

## Support

Free, with nothing locked behind it. If it saves you time, you can [sponsor me on GitHub](https://github.com/sponsors/cjber), which takes no fees, or [buy me a coffee on Ko-fi](https://ko-fi.com/cjber). For help or bug reports, [join me on Discord](https://discord.gg/FpHugGxRJY) or [open an issue](https://github.com/cjber/enemy-pathfinding/issues).

[![Join me on Discord](https://raw.githubusercontent.com/cjber/forever-core/main/docs/discord-button.png)](https://discord.gg/FpHugGxRJY) [![Sponsor me on GitHub](https://raw.githubusercontent.com/cjber/forever-core/main/docs/github-sponsors-button.png)](https://github.com/sponsors/cjber) [![Support me on Ko-fi](https://raw.githubusercontent.com/cjber/forever-core/main/docs/kofi-button.png)](https://ko-fi.com/cjber)

Made by Cillian Berragan · [cillian.dev](https://cillian.dev/) · [GitHub](https://github.com/cjber)
