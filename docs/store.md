# Enemy Pathfinding

Routes stuck hostile ground enemies around walls, cliffs and pits so they reach the player instead of pushing into obstacles. Works on fighter-AI enemies such as zombies and skeletons.

![A zombie routed around a wall by floating steps and a bridge to reach the player](https://raw.githubusercontent.com/cjber/enemy-pathfinding/main/docs/screenshots/in-game.png)

A zombie that was blocked by a wall follows the planned route up floating steps and across a bridge to the player.

When an enemy is grounded, blocked and makes no progress toward the player for 30 ticks by default, Enemy Pathfinding plans a route across nearby tiles. Enemies walk along floors and platforms, jump across gaps up to three tiles wide and over low obstacles, jump up to 4 tiles high by default, drop up to 18 tiles by default, avoid pools of water, lava, honey and shimmer, route through closed doors that the enemy opens in vanilla, and follow waypoints with air control before returning to normal AI. Bosses, flying enemies, critters, town NPCs, enemies in liquids, confused enemies, immortal enemies and enemies with custom non-fighter AI keep vanilla behavior. Enemy types can be excluded in the settings.

## Usage

1. Install tModLoader for Terraria 1.4.4 and enable **Enemy Pathfinding**.
2. Join a world. No items or setup are needed; enemies route themselves when stuck.
3. Adjust options under **Settings > Mod Configuration > Enemy Pathfinding**:
   - **Enable enemy pathfinding** (server, on by default)
   - **Search range (tiles)** (server, 60 by default, 16 to 160)
   - **Maximum jump (tiles)** (server, 4 by default, 1 to 4)
   - **Maximum drop (tiles)** (server, 18 by default, 4 to 40)
   - **Stuck delay (ticks)** (server, 30 by default, 5 to 120)
   - **Route plans per tick** (server, 2 by default, 1 to 16)
   - **Avoid liquids** (server, on by default)
   - **Excluded enemies** (server, empty by default)
   - **Show path debug overlay** (client, off by default)

The server settings sync to clients when they join. In multiplayer, install the mod on the host and on clients.

![A zombie at the wall before the route starts](https://raw.githubusercontent.com/cjber/enemy-pathfinding/main/docs/screenshots/arena.png)

The zombie starts on the ground beside the wall, with the player on the bridge above.

![The path debug overlay showing the planned route around the wall](https://raw.githubusercontent.com/cjber/enemy-pathfinding/main/docs/screenshots/route.png)

The debug overlay shows the planned route away from the wall, up the floating steps and across the bridge.

![The zombie climbing the floating steps toward the bridge](https://raw.githubusercontent.com/cjber/enemy-pathfinding/main/docs/screenshots/climbing.png)

The zombie follows the waypoints up the floating steps.

![The zombie reaches the player on the bridge](https://raw.githubusercontent.com/cjber/enemy-pathfinding/main/docs/screenshots/arrived.png)

The zombie reaches the player on the bridge.

## Compatibility

Built for tModLoader on Terraria 1.4.4. It works with other mods that add enemies; add their enemy types to **Excluded enemies** if their AI should not be steered. It keeps enemy stats, damage and loot unchanged and does not edit world tiles or save data.

Source, issues and release notes: https://github.com/cjber/enemy-pathfinding
