# Enemy Pathfinding

Server-side tModLoader mod for Terraria 1.4.4, written in C# on .NET 8. Screenshot of the planned layout: `docs/screenshots/`.

## Commands

- Setup: .NET 8 SDK and tModLoader installed through Steam (`TMODLOADER_PATH` overrides the default Linux install path).
- Tests without tModLoader: `dotnet run --project tests`.
- Gate: `bash scripts/gate.sh` runs the pure tests, builds the mod and packages `dist/enemy-pathfinding.tmod`.
- Format check: `dotnet format tests/EnemyPathfinding.Tests.csproj --verify-no-changes`.

## Conventions

- Keep the mod folder, assembly name, root namespace and `Mod` class named `EnemyPathfinding`. tModLoader requires them to match.
- Terraria-free rules live in `Common/` and are linked into `tests/`; link new pure files there.
- Do not commit `bin/`, `obj/`, `.build/`, `.run/`, `dist/` or `.tmod` files.
- GitHub Actions has no tModLoader install, so CI runs the pure tests, format check, actionlint, zizmor and gitleaks; packaging runs through `scripts/gate.sh` locally.
- Use hyphens, commas or colons; no em or en dashes.
- Record user-facing changes under `## [Unreleased]` in `CHANGELOG.md`.

## Standards

Follow the `repo-standards` pack.
