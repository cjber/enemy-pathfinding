#!/usr/bin/env python3
"""Draws the Enemy Pathfinding icons as explicit pixel grids.

A small zombie stands at the foot of stepped dirt and stone blocks, with a dotted path of
markers climbing the steps. Every pixel is placed by the grids below on a flat background; the
80 px and 400 px icons are whole-number nearest-neighbour scales of one 40 px grid, and the
30 px icon has its own 30 px grid.
"""
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parent.parent

BACKGROUND = (84, 132, 196)
PALETTE = {
    ".": None,
    "O": (28, 26, 36),  # outline
    "G": (118, 160, 78),  # zombie skin
    "g": (82, 118, 58),  # zombie skin shadow
    "E": (170, 40, 40),  # eyes
    "D": (46, 40, 44),  # mouth
    "S": (66, 98, 150),  # shirt
    "s": (46, 70, 116),  # shirt shadow
    "P": (92, 70, 52),  # trousers
    "H": (36, 60, 40),  # hair
    "a": (110, 196, 72),  # grass light
    "b": (62, 148, 52),  # grass dark
    "d": (150, 106, 72),  # dirt
    "e": (118, 82, 54),  # dirt dark
    "t": (134, 134, 144),  # stone
    "u": (104, 104, 116),  # stone dark
    "m": (80, 255, 120),  # path marker
    "y": (255, 232, 72),  # current marker
}

# Zombie in vanilla proportions (small head, arms held out), 10 wide and 16 tall.
ZOMBIE_16 = [
    "..OOOO....",
    ".OHHHHO...",
    ".OGEGEO...",
    ".OGGGGO...",
    ".OGDDgO...",
    "..OgGO....",
    ".OSSSSO...",
    ".OSSSSOOO.",
    ".OSsSSGGGO",
    ".OSSSSOOO.",
    ".OSsSSO...",
    ".OSSSSO...",
    ".OPPPPO...",
    ".OPPOPPO..",
    ".OPO.OPO..",
    ".OOO.OOO..",
]

# The same zombie redrawn for the 30 px icon, 8 wide and 12 tall.
ZOMBIE_12 = [
    "..OOOO..",
    ".OGEGEO.",
    ".OGGGgO.",
    "..OOOO..",
    ".OSSSSOO",
    ".OSSSGGO",
    ".OSsSSOO",
    ".OSSSSO.",
    ".OPPPPO.",
    ".OPOOPO.",
    ".OPO.OPO",
    ".OOO.OOO",
]

DIRT = [
    "ddddde",
    "dedddd",
    "dddedd",
    "ddddde",
    "edddde",
    "eeeeee",
]
STONE = [
    "ttttuu",
    "tuttut",
    "ttttut",
    "tutttt",
    "ttutuu",
    "uuuuuu",
]


def blank(size: int):
    return [[None] * size for _ in range(size)]


def paint(canvas, sprite, x0: int, y0: int) -> None:
    for dy, row in enumerate(sprite):
        for dx, ch in enumerate(row):
            colour = PALETTE[ch]
            if colour is not None:
                canvas[y0 + dy][x0 + dx] = colour


def terrain_pixel(level: int, height: int, dx: int, dy: int) -> str:
    """One pixel of a block: grass-topped dirt on the top block, stone above a dirt base below it."""
    if level == height - 1:
        if dy == 0:
            return "a"
        if dy == 1:
            return "b" if dx % 2 else "e"
        return DIRT[dy][dx]
    return DIRT[dy][dx] if level == 0 else STONE[dy][dx]


def scene(size, block_px, heights, zombie, zombie_x, spots):
    """heights gives each block-wide column's height in blocks; spots are (x, y) marker corners."""
    canvas = blank(size)
    terrain = set()
    for col, height in enumerate(heights):
        for level in range(height):
            y0 = size - (level + 1) * block_px
            for dy in range(block_px):
                for dx in range(block_px):
                    x = col * block_px + dx
                    if x >= size:
                        continue
                    canvas[y0 + dy][x] = PALETTE[terrain_pixel(level, height, dx, dy)]
                    terrain.add((x, y0 + dy))

    # Dark outline on the terrain edge that touches the background.
    edge = PALETTE["O"]
    for x, y in sorted(terrain):
        for nx, ny in ((x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1)):
            if 0 <= nx < size and 0 <= ny < size and (nx, ny) not in terrain:
                canvas[y][x] = edge
                break

    paint(canvas, zombie, zombie_x, size - block_px - len(zombie))
    for index, (x, y) in enumerate(spots):
        colour = PALETTE["y"] if index == 0 else PALETTE["m"]
        for dy in range(2):
            for dx in range(2):
                canvas[y + dy][x + dx] = colour
    return canvas


def icon_40():
    heights = [1, 1, 2, 3, 4, 4, 4]
    spots = [(14, 25), (20, 19), (26, 13), (32, 13), (37, 13)]
    return scene(40, 6, heights, ZOMBIE_16, 1, spots)


def icon_30():
    heights = [1, 1, 2, 3, 4, 4, 4, 4]
    spots = [(10, 19), (14, 15), (18, 11), (23, 11), (27, 11)]
    return scene(30, 4, heights, ZOMBIE_12, 0, spots)


def to_image(canvas) -> Image.Image:
    size = len(canvas)
    image = Image.new("RGBA", (size, size), BACKGROUND + (255,))
    for y, row in enumerate(canvas):
        for x, colour in enumerate(row):
            if colour is not None:
                image.putpixel((x, y), colour + (255,))
    return image


def main() -> None:
    base = to_image(icon_40())
    base.resize((80, 80), Image.NEAREST).save(ROOT / "EnemyPathfinding" / "icon.png")
    (ROOT / "media").mkdir(exist_ok=True)
    base.resize((400, 400), Image.NEAREST).save(ROOT / "media" / "icon-400.png")
    to_image(icon_30()).save(ROOT / "EnemyPathfinding" / "icon_small.png")


if __name__ == "__main__":
    main()
