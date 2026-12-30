# Changelog

All notable changes to this project are recorded here. The format follows Keep a Changelog.

## [Unreleased]

## [1.4.0] - 2026-12-30

### Added

- Machine translations for French, German, Italian, Polish, Brazilian Portuguese, Russian, Simplified Chinese and Spanish.

### Fixed

- Enemies following a route no longer stall at the top of stairs, ledges and wide pits, such as a pit with a Lure Totem inside.

## [1.3.1] - 2026-12-23

### Changed

- Redrawn mod icon.

### Fixed

- An enemy released by a Lure Totem now turns straight back to you instead of walking away first.

## [1.3.0] - 2026-12-18

### Added

- Lure Totem: a craftable post that hostile ground enemies walk to instead of you, wait at for six seconds, then leave. Enemies within 10 tiles of you ignore it. Build corridors, moats and kill zones around it.
- Surveyor's Lens: carried or worn, it shows the route each enemy is following.

### Changed

- The route overlay is now the Surveyor's Lens instead of a client setting.
- New icon drawn from the Lure Totem.

## [1.2.1] - 2026-12-18

### Fixed

- The path debug overlay now lines up with the world at any zoom level.
- Enemies now find routes that lead away from the player first, such as the stairs at the far end of a house, instead of giving up when the stairs lie outside a narrow area around the enemy and the player.

### Changed

- New pixel art icon: a single zombie.

## [1.2.0] - 2026-12-17

### Added

- Closed doors are now part of the route for the enemies vanilla lets open or break them, such as goblin peons, and for zombies during a Blood Moon. Enemies press on the door until it opens. Enemies that ignore doors in vanilla still treat them as walls.
- New server setting, Route plans per tick (default 2, from 1 to 16): the most routes that may start in one game tick. Enemies over the limit ask again on the next tick.

### Changed

- New pixel art icon.

### Fixed

- A new enemy that took over a freed enemy slot no longer inherits the previous enemy's route, and the debug overlay no longer draws routes for enemies that have died.

## [1.1.0] - 2026-12-17

### Added

- Enemies can now jump across gaps up to three tiles wide and over one-tile obstacles.
- Enemies now avoid pools of water, lava, honey and shimmer, with an option to turn liquid avoidance off.
- New server settings for maximum drop height, stuck delay, liquid avoidance and a list of excluded enemy types for compatibility with modded enemies.
- Failed route plans now wait progressively longer before trying again.

### Fixed

- The enable toggle, search range, maximum jump and path debug overlay settings now take effect instead of being ignored.
- The mod configuration screen now shows the setting labels and tooltips instead of blank text.
- Enemies standing in honey or lava are now left untouched, as intended for all liquids.
- Enemies standing in shimmer, immortal enemies and enemies that take no damage are now left untouched.
- Enemies standing on platforms now count as grounded and can plan routes across platforms.
- Routes are now cleared on world load and when an enemy changes target, and the server now syncs route changes to clients.

## [1.0.0] - 2026-12-16

### Added

- Detect hostile ground enemies using fighter AI that are blocked and make no progress toward the player.
- Route stuck enemies around walls, cliffs and pits with A* tile pathfinding over stand cells, including jumps up to 4 tiles, ledge drops and platforms.
- Steer routed enemies along the path with waypoint jumps and air control, then hand them back to vanilla AI when the route ends.
- Server-side config for enabling pathfinding, search range in tiles and maximum jump height.
- Client-side config toggle that draws each active route and current waypoint in the world.
