# Changelog

All notable changes to this project are recorded here. The format follows Keep a Changelog.

## [Unreleased]

### Fixed

- The enable toggle, search range, maximum jump and path debug overlay settings now take effect instead of being ignored.
- The mod configuration screen now shows the setting labels and tooltips instead of blank text.
- Enemies standing in honey or lava are now left untouched, as intended for all liquids.

## [1.0.0] - 2026-12-16

### Added

- Detect hostile ground enemies using fighter AI that are blocked and make no progress toward the player.
- Route stuck enemies around walls, cliffs and pits with A* tile pathfinding over stand cells, including jumps up to 4 tiles, ledge drops and platforms.
- Steer routed enemies along the path with waypoint jumps and air control, then hand them back to vanilla AI when the route ends.
- Server-side config for enabling pathfinding, search range in tiles and maximum jump height.
- Client-side config toggle that draws each active route and current waypoint in the world.
