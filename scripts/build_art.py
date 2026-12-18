#!/usr/bin/env python3
"""Draws the Lure Totem and Surveyor's Lens sprites as explicit pixel grids.

Every pixel is placed by hand in the grids below, at Terraria's native 16 px tile size. Nothing is
tinted, scaled or filtered from a vanilla texture. Writes the tile sheet and the two item sprites;
scripts/build_icon.py draws the icon from the TOTEM grid.
"""
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parent.parent
CONTENT = ROOT / "EnemyPathfinding" / "Content"

PALETTE = {
    ".": None,
    "O": (28, 18, 16),  # outline
    "W": (128, 84, 46),  # wood
    "w": (170, 118, 66),  # wood light
    "d": (82, 52, 30),  # wood shadow
    "R": (168, 44, 36),  # red paint
    "r": (104, 26, 28),  # red shadow
    "E": (255, 168, 36),  # ember
    "e": (255, 232, 130),  # ember core
    "B": (216, 202, 170),  # bone
    "b": (160, 146, 120),  # bone shadow
    "G": (62, 190, 96),  # route green
    "Y": (236, 196, 72),  # brass
    "y": (176, 134, 40),  # brass shadow
    "H": (255, 238, 150),  # brass highlight
    "L": (150, 210, 236),  # glass
    "l": (206, 236, 250),  # glass glint
    "g": (88, 150, 180),  # glass shade
    "K": (60, 44, 32),  # handle
}

# 16 wide, 32 tall: a horned, carved post with two ember eyes, a rune band and a wide foot.
TOTEM = [
    "..O..........O..",
    "..OrO......OrO..",
    "..OrrOOOOOOrrO..",
    "...OROwwWWWdOO..",
    "..OOwwWWWWWWdOO.",
    ".OWwWOOWWWWOOWdO",
    ".OWWOeEOWWOEeOdO",
    ".OWWOEEOWWOEEOdO",
    ".OWWWOOWWWWOOWdO",
    ".OdWWWWWBBWWWWdO",
    "..OdWWWBbbBWWdO.",
    "..OdWWWBBBBWWdO.",
    "..OOdWWOBBOWdOO.",
    "...OOdWWOOWWdO..",
    "....OOdWWWWdOO..",
    ".....OOdWWdOO...",
    ".....OwWWWWdO...",
    ".....OwWRRWdO...",
    ".....OwWRRWdO...",
    ".....OwWWWWdO...",
    ".....OwWrrWdO...",
    ".....OwWRRWdO...",
    ".....OwWRRWdO...",
    ".....OwWWWWdO...",
    ".....OwWWWWdO...",
    "....OOwWWWWdOO..",
    "...OwwWWWWWWdO..",
    "..OwWWWWWWWWdO..",
    "..OwWWWRRWWWdO..",
    ".OwWWWWWWWWWWdO.",
    ".OWWWWWWWWWWWdO.",
    ".OOOOOOOOOOOOOO.",
]

LENS = [
    "..........OOOOOO......",
    "........OOYYYYYYOO....",
    "......OOYHHYYYYYYyOO..",
    ".....OYHYLLLLLLLLYyyO.",
    "....OYHLLllLLLLLGLgyO.",
    "....OYLLlLLLLLLGGLLgyO",
    "...OYYLLLLLLLLGGLLLgyO",
    "...OYLLLLLLLLGGLLLLgyO",
    "...OYLLLLLGGGGLLLLLgyO",
    "...OYLLLLGGLLLLLLLLgyO",
    "...OYLLGGGLLLLLLLLggyO",
    "...OYLGGLLLLLLLLLLggyO",
    "....OYLLLLLLLLLLLggyO.",
    "....OyYLLLLLLLLggyyOK.",
    ".....OyyYLLggggyyOOKK.",
    "......OOyyyyyyyOO.KKO.",
    "........OOOOOOOO.KKO..",
    "................KKO...",
    "...............KKO....",
    "..............KKO.....",
    ".............KKO......",
    "............OOO.......",
]


def render(rows, pad=0):
    width = max(len(r) for r in rows)
    for r in rows:
        assert len(r) == width, (len(r), width, r)
    img = Image.new("RGBA", (width, len(rows)), (0, 0, 0, 0))
    for y, row in enumerate(rows):
        for x, ch in enumerate(row):
            if PALETTE[ch] is not None:
                img.putpixel((x, y), PALETTE[ch] + (255,))
    return img


def main() -> None:
    assert len(TOTEM) == 32
    totem = render(TOTEM)
    # Tile sheet for a 1x2 tile: 16 px cell, 2 px padding, then the 18 px style row of Style1x2.
    sheet = Image.new("RGBA", (16, 36), (0, 0, 0, 0))
    sheet.paste(totem.crop((0, 0, 16, 16)), (0, 0))
    sheet.paste(totem.crop((0, 16, 16, 32)), (0, 18))
    sheet.save(CONTENT / "LureTotemTile.png")
    totem.save(CONTENT / "LureTotem.png")
    render(LENS).save(CONTENT / "SurveyorsLens.png")


if __name__ == "__main__":
    main()
