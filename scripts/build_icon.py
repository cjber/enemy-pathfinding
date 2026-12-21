#!/usr/bin/env python3
"""Draws the Enemy Pathfinding icons: a hand-placed 40x40 pixel-art carved Lure Totem with sweeping
horns, glowing amber eyes and tribal war-paint on a plain twilight-indigo background.

Writes media/icon-400.png (400x400), EnemyPathfinding/icon.png (80x80) and
EnemyPathfinding/icon_small.png (30x30).
"""

from __future__ import annotations

from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parent.parent
GRID = 40
BACKGROUND = (38, 56, 86)


def draw_totem() -> Image.Image:
    img = Image.new("RGB", (GRID, GRID), BACKGROUND)
    px = img.load()

    out = (18, 12, 10)
    wood_dk = (76, 46, 24)
    wood_md = (114, 72, 38)
    wood_lt = (154, 104, 58)
    wood_hi = (184, 132, 80)
    horn_dk = (112, 36, 28)
    horn_md = (164, 54, 38)
    horn_lt = (212, 178, 138)
    horn_hi = (242, 224, 194)
    eye_out = (168, 56, 16)
    eye_md = (244, 148, 28)
    eye_hi = (255, 236, 120)
    bone_dk = (166, 152, 126)
    bone_lt = (224, 214, 190)
    war_red = (188, 44, 36)
    gold = (228, 176, 62)

    def put(x: int, y: int, c: tuple[int, int, int]) -> None:
        if 0 <= x < GRID and 0 <= y < GRID:
            px[x, y] = c

    def mirror(x: int, y: int, c: tuple[int, int, int]) -> None:
        put(x, y, c)
        put(GRID - 1 - x, y, c)

    # Carved totem pole neck (y=31..36, leaving clean 3px bottom margin).
    for y in range(31, 37):
        for x in range(14, 26):
            c = wood_dk if x in (14, 15, 24, 25) else (wood_lt if x < 19 else wood_md)
            if y in (32, 33) and 16 <= x <= 23:
                c = war_red
            if y == 34 and x in (18, 19, 20, 21):
                c = gold
            put(x, y, c)

    # Main carved wooden totem mask head (y=10..31).
    for y in range(10, 32):
        if y < 13:
            half = 8 + (y - 10)
        elif y <= 22:
            half = 11 if y <= 19 else 10
        else:
            half = max(5, 10 - (y - 22) // 2)
        for x in range(20 - half, 20 + half):
            dx = x - 19.5
            if abs(dx) >= half - 1.5:
                c = wood_dk
            elif dx < -2:
                c = wood_hi if (x + y // 3) % 4 == 0 else wood_lt
            elif dx < 4:
                c = wood_lt if (x % 3 == 0 and y % 4 != 0) else wood_md
            else:
                c = wood_dk if (x % 3 == 0) else wood_md
            put(x, y, c)

    # Carved brow ridge and tribal markings.
    for x in range(11, 29):
        put(x, 14, wood_dk)
        put(x, 13, wood_hi if x < 20 else wood_lt)
    for dx in range(3):
        mirror(17 + dx, 11 + (dx % 2), war_red)
    for y in (22, 23):
        mirror(11, y, war_red)
        mirror(12, y, war_red)
        mirror(13, y, gold if y == 22 else war_red)

    # Sweeping horns (top at y=4, leaving clean 3px top margin after outline).
    for hx, hy, rad in [
        (12, 11, 3),
        (11, 10, 3),
        (10, 9, 3),
        (9, 8, 2),
        (8, 7, 2),
        (7, 6, 2),
        (7, 5, 1),
        (8, 4, 1),
    ]:
        for dy in range(-rad, rad + 1):
            for dx in range(-rad, rad + 1):
                if dx * dx + dy * dy <= rad * rad + 1:
                    col = horn_hi if hy <= 6 else (horn_lt if hy <= 8 else (horn_md if hy <= 9 else horn_dk))
                    mirror(hx + dx, hy + dy, col)

    # Carved ear lugs.
    for y in range(15, 22):
        for x in (7, 8, 9):
            if y in (15, 21) and x == 7:
                continue
            mirror(x, y, wood_lt if y < 18 else wood_dk)
        mirror(8, 18, gold)

    # Glowing angled ember eyes.
    for ex, ey in [
        (12, 16), (13, 16), (14, 17), (15, 17), (16, 18),
        (12, 17), (13, 17), (14, 18), (15, 18),
        (13, 18), (14, 19), (15, 19), (12, 18), (16, 19),
    ]:
        mirror(ex, ey, out)
    for ex, ey, c in [
        (13, 17, eye_hi), (14, 17, eye_hi),
        (13, 18, eye_md), (14, 18, eye_hi), (15, 18, eye_md),
        (14, 19, eye_out), (15, 19, eye_md),
    ]:
        mirror(ex, ey, c)

    # Bone nose plate and fanged totem grin.
    for y in range(21, 25):
        for x in range(18, 22):
            put(x, y, bone_lt if x < 20 else bone_dk)
    put(18, 24, out)
    put(21, 24, out)
    for y in range(26, 30):
        for x in range(14, 26):
            put(x, y, out)
    for fx in (15, 17, 19, 20, 22, 24):
        put(fx, 26, bone_lt)
        if fx in (15, 24):
            put(fx, 27, bone_lt)
            put(fx, 28, bone_dk)
        elif fx in (18, 19, 20, 21):
            put(fx, 29, bone_dk)

    # Clean 1px outline around the silhouette.
    snap = [[px[x, y] for y in range(GRID)] for x in range(GRID)]
    for x in range(GRID):
        for y in range(GRID):
            if snap[x][y] == BACKGROUND:
                for nx, ny in ((x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1)):
                    if 0 <= nx < GRID and 0 <= ny < GRID and snap[nx][ny] != BACKGROUND:
                        put(x, y, out)
                        break

    return img


def main() -> None:
    base = draw_totem()
    (ROOT / "media").mkdir(exist_ok=True)
    base.resize((400, 400), Image.Resampling.NEAREST).save(ROOT / "media" / "icon-400.png", optimize=True)
    base.resize((80, 80), Image.Resampling.NEAREST).save(ROOT / "EnemyPathfinding" / "icon.png", optimize=True)
    base.resize((30, 30), Image.Resampling.BOX).save(ROOT / "EnemyPathfinding" / "icon_small.png", optimize=True)


if __name__ == "__main__":
    main()
