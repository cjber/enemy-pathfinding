# Enemy Pathfinding

Gives stuck hostile ground enemies tile-based pathfinding so they walk around walls, cliffs and pits to reach the player instead of pushing into obstacles. Works on fighter-AI enemies such as zombies and skeletons.

When an enemy is grounded, blocked and makes no progress toward the player for 30 ticks, Enemy Pathfinding plans an A* route across nearby tiles. Enemies walk along floors and platforms, jump up to 4 tiles high, drop off ledges, and follow waypoint steering with air control before handing back to vanilla AI. Bosses, flying enemies, critters, town NPCs, enemies in liquids and enemies with custom non-fighter AI keep vanilla behavior.

## Usage

1. Install tModLoader for Terraria 1.4.4 and enable **Enemy Pathfinding**.
2. Join a world. No items or setup are needed; enemies route themselves when stuck.
3. Adjust options under **Settings > Mod Configuration > Enemy Pathfinding**:
   - **Enable enemy pathfinding** (server, on by default)
   - **Search range (tiles)** (server, 60 by default, 16 to 160)
   - **Maximum jump (tiles)** (server, 4 by default, 1 to 4)
   - **Show path debug overlay** (client, off by default)

The server config is synced to clients on join. In multiplayer install the mod on the host and on clients.

![A zombie routed around a wall by floating steps and a bridge to reach the player](https://raw.githubusercontent.com/cjber/enemy-pathfinding/main/docs/screenshots/in-game.png)

![A zombie at the wall before the route starts](https://raw.githubusercontent.com/cjber/enemy-pathfinding/main/docs/screenshots/arena.png)

![The path debug overlay showing the planned route around the wall](https://raw.githubusercontent.com/cjber/enemy-pathfinding/main/docs/screenshots/route.png)

![The zombie climbing the floating steps toward the bridge](https://raw.githubusercontent.com/cjber/enemy-pathfinding/main/docs/screenshots/climbing.png)

![The zombie reaches the player on the bridge](https://raw.githubusercontent.com/cjber/enemy-pathfinding/main/docs/screenshots/arrived.png)

## Compatibility

Built for tModLoader on Terraria 1.4.4. It only steers enemies that use vanilla fighter AI (`aiStyle` 3) without gravity and with a clear target, and leaves their stats, damage and loot unchanged. It does not edit world tiles or save data.

## Source and issues

Source, issues and release notes: https://github.com/cjber/enemy-pathfinding
