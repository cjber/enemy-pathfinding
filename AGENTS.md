# Enemy Pathfinding

Steam Workshop: https://steamcommunity.com/sharedfiles/filedetails/?id=3858196924 (item ID `3858196924`, also the GitHub repo homepage).

tModLoader (Terraria) mod. Enemy Pathfinding routes hostile fighter-AI ground enemies around obstacles with A* tile pathfinding and waypoint steering. Mod sources live in `EnemyPathfinding/`; pure planner and rule files in `EnemyPathfinding/Common/` have no Terraria types so `tests/` runs without tModLoader.

## Commands

- Setup: .NET 8 SDK and tModLoader 1.4.4 (`TML_DIR` overrides the Steam path).
- Gate: `scripts/gate.sh` (whitespace format check, `dotnet run --project tests`, mod build into `.tml-save/`, package to `dist/enemy-pathfinding.tmod`). Fails when tModLoader is missing.
- Tests only: `dotnet run --project tests`.
- Load smoke: `scripts/smoke.sh` after the gate (headless server on a small world, running the `ENEMY_PATHFINDING_TEST=1` checks in `EnemyPathfindingTestSystem`).
- Captures: `scripts/capture.sh` after the gate (tModLoader client on Xvfb with the test-only `tests/capture/EnemyPathfindingCapture` helper, writes every image in `docs/screenshots/`).
- Art: `python3 scripts/build_art.py` rewrites the hand-placed sprites in `EnemyPathfinding/Content/`; `python3 scripts/build_icon.py` rewrites `EnemyPathfinding/icon.png`, `icon_small.png` and `media/icon-400.png` from the Lure Totem sprite.
- Release: push a signed `vX.Y.Z` tag on `main` matching `EnemyPathfinding/build.txt`; `release.yml` builds with the pinned tModLoader and attaches the `.tmod` and CHANGELOG notes to the GitHub release. Workshop updates go to the existing item 3858196924 (never publish a new item): the user publishes from tModLoader's Mod Sources menu on their desktop through their running Steam, pasting the CHANGELOG notes.

## Conventions

- Keep the mod folder, assembly name, root namespace and `Mod` class named `EnemyPathfinding`. tModLoader requires them to match.
- Keep Terraria-free logic in `EnemyPathfinding/Common/` and link new pure files into `tests/EnemyPathfinding.Tests.csproj`.
- User-facing text lives in `EnemyPathfinding/Localization/*.hjson`; do not nest the file under `Mods.EnemyPathfinding`.
- The mod build writes to the repo-local `.tml-save/`, never to your own tModLoader data.
- Do not commit `bin/`, `obj/`, `.build/`, `.run/`, `.tml-save/`, `dist/`, `.research/` or `.tmod` files.
- Use hyphens, commas or colons; no em or en dashes.
- Record player-facing changes under `## [Unreleased]` in `CHANGELOG.md`.

## Standards

- `repo-standards`
- `game-mod`
- `terraria-mod`

## Waivers

None.
