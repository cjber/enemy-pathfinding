#!/usr/bin/env python3
"""Draws the Enemy Pathfinding icons from the Lure Totem sprite.

The subject is the top of the mod's own totem sprite (scripts/build_art.py) on a flat background.
The 80 px and 400 px icons are whole-number nearest-neighbour scales of the 20 px grid, and the
30 px icon draws the same grid once on a 30 px canvas.
"""
from pathlib import Path

from PIL import Image

from build_art import PALETTE, TOTEM

ROOT = Path(__file__).resolve().parent.parent

BACKGROUND = (84, 132, 196)

# The horns, face and top of the pole: 16 wide, 18 tall.
TOTEM_HEAD = TOTEM[:18]


def grid(size: int, x0: int, y0: int):
    canvas = [[None] * size for _ in range(size)]
    for dy, row in enumerate(TOTEM_HEAD):
        for dx, ch in enumerate(row):
            if PALETTE[ch] is not None:
                canvas[y0 + dy][x0 + dx] = PALETTE[ch]
    return canvas


def to_image(canvas) -> Image.Image:
    size = len(canvas)
    image = Image.new("RGBA", (size, size), BACKGROUND + (255,))
    for y, row in enumerate(canvas):
        for x, colour in enumerate(row):
            if colour is not None:
                image.putpixel((x, y), colour + (255,))
    return image


def main() -> None:
    base = to_image(grid(20, 2, 1))
    base.resize((80, 80), Image.NEAREST).save(ROOT / "EnemyPathfinding" / "icon.png")
    (ROOT / "media").mkdir(exist_ok=True)
    base.resize((400, 400), Image.NEAREST).save(ROOT / "media" / "icon-400.png")
    to_image(grid(30, 7, 6)).save(ROOT / "EnemyPathfinding" / "icon_small.png")


if __name__ == "__main__":
    main()
