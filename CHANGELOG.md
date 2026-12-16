# Changelog

All notable changes to this project are recorded here. The format follows Keep a Changelog.

## [Unreleased]

## [1.0] - 2026-12-16

- Detect hostile ground enemies using fighter AI that are blocked and make no progress toward the player.
- Route stuck enemies around walls, cliffs and pits with A* tile pathfinding over stand cells, including jumps up to 4 tiles, ledge drops and platforms.
- Steer routed enemies along the path with waypoint jumps and air control, then hand them back to vanilla AI when the route ends.
- Server-side config for enabling pathfinding, search range in tiles and maximum jump height.
- Client-side config toggle that draws each active route and current waypoint in the world.
