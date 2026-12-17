#!/usr/bin/env python3
"""Draws the Enemy Pathfinding icons as explicit pixel grids.

One subject: the head and shoulders of a vanilla-style zombie (messy dark hair, green skin, torn
blue shirt, red eyes) on a flat background. Every pixel is placed by the grid below; the 80 px and
400 px icons are whole-number nearest-neighbour scales of the 20 px grid, and the 30 px icon draws
the same grid once on a 30 px canvas.
"""
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parent.parent

BACKGROUND = (84, 132, 196)
PALETTE = {
    ".": None,
    "O": (26, 24, 34),  # outline
    "H": (46, 36, 40),  # hair
    "h": (74, 58, 56),  # hair highlight
    "k": (28, 22, 26),  # hair shadow
    "L": (168, 196, 120),  # skin light
    "G": (122, 156, 84),  # skin
    "g": (84, 112, 62),  # skin shadow
    "W": (236, 232, 222),  # eye white
    "R": (190, 36, 36),  # eye
    "D": (52, 28, 32),  # mouth
    "S": (70, 104, 162),  # shirt
    "l": (104, 140, 196),  # shirt light
    "s": (44, 70, 118),  # shirt shadow
}

# 16 wide, 19 tall, placed one pixel down and two across on the 20 px grid.
ZOMBIE_BUST = [
    "....OOOOOOOO....",
    "...OHHhHHhkHO...",
    "..OHHhHHHHhkHO..",
    "..OHkHHHHHHHHO..",
    "..OHhGLGGGGHHO..",
    "..OGGLGGGGGGGO..",
    "..OGWRGGGWRGGO..",
    "..OGGGGGGGGGgO..",
    "..OgGGGLGGGGgO..",
    "...OGDDDDDDGO...",
    "...OgGDDDDGgO...",
    "....OgGGGGgO....",
    "....OOggggOO....",
    "..OOSSsOOsSSOO..",
    ".OSSlSSSSSSSsSO.",
    ".OSlSSSSSSSsSSO.",
    ".OSSSSsSSSSSSsO.",
    ".OSSSSSSSSsSSSO.",
    ".OsSSSSSSSSSSsO.",
]


def paint(canvas, sprite, x0: int, y0: int) -> None:
    for dy, row in enumerate(sprite):
        for dx, ch in enumerate(row):
            colour = PALETTE[ch]
            if colour is not None:
                canvas[y0 + dy][x0 + dx] = colour


def grid(size: int, x0: int, y0: int):
    canvas = [[None] * size for _ in range(size)]
    paint(canvas, ZOMBIE_BUST, x0, y0)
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
    to_image(grid(30, 7, 5)).save(ROOT / "EnemyPathfinding" / "icon_small.png")


if __name__ == "__main__":
    main()
