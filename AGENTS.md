# Enemy Pathfinding

Server-side-style gameplay tModLoader mod for Terraria 1.4.4, written in C# on .NET 8. Hostile ground enemies using fighter AI (`aiStyle` 3) that get blocked and make no progress toward the player are routed around the obstacle with A* tile pathfinding and waypoint steering. The pure planner and rules live in `Common/` and compile without tModLoader for the tests.

## Commands

- Setup: .NET 8 SDK and tModLoader installed through Steam (`TMODLOADER_PATH` overrides the default Linux install path).
- Tests without tModLoader: `dotnet run --project tests`.
- Format check: `dotnet format whitespace . --folder --verify-no-changes` and `dotnet format tests/EnemyPathfinding.Tests.csproj --verify-no-changes`.
- Gate: `bash scripts/gate.sh` runs the format check and pure tests, stages the mod sources in `.build/EnemyPathfinding`, builds with tModLoader into `.tml-save` and packages `dist/enemy-pathfinding.tmod`.
- Release: none yet; the packaged mod is `dist/enemy-pathfinding.tmod`.

## Conventions

- Keep the mod folder, assembly name, root namespace and `Mod` class named `EnemyPathfinding`. tModLoader requires them to match.
- Keep Terraria-free logic in `Common/` and link new pure files into `tests/EnemyPathfinding.Tests.csproj`.
- Do not commit `bin/`, `obj/`, `.build/`, `.run/`, `.tml-save/`, `dist/`, `.research/` or `.tmod` files.
- GitHub Actions has no tModLoader install, so CI runs the format check, pure tests, actionlint, zizmor and gitleaks; packaging runs through `scripts/gate.sh` locally.
- Use hyphens, commas or colons; no em or en dashes.
- Record user-facing changes under `## [Unreleased]` in `CHANGELOG.md`.

## Standards

Follow the `repo-standards` pack.
