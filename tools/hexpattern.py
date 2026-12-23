"""Bakes the hex grid behind the mod's menu into one seamless tile.

The menu tiles this PNG over the whole screen, white on transparent, and tints the white down to
a faint line. Imui repeats a texture through its scale-offset, so one cell pair is enough.

Run this after changing SIDE or LINE:

    python tools/hexpattern.py

It writes assets/menu/ATH_Menu_Pattern.png, which is committed, so a build never needs this script.
"""

from __future__ import annotations

import math
from pathlib import Path

from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parent.parent
TILE = ROOT / "assets" / "menu" / "ATH_Menu_Pattern.png"

# The length of one hex edge in pixels of the finished tile.
SIDE = 18
# The line width in pixels of the finished tile.
LINE = 1.2
# Drawn this much larger, then scaled down, so the lines come out smooth.
SUPERSAMPLE = 8


def corners(cx: float, cy: float, side: float) -> list[tuple[float, float]]:
    """A flat-topped hexagon around its center."""
    return [(cx + side * math.cos(math.radians(60 * i)), cy + side * math.sin(math.radians(60 * i))) for i in range(6)]


def main() -> None:
    width = 3 * SIDE
    height = round(math.sqrt(3) * SIDE)
    scale = SUPERSAMPLE
    big = Image.new("L", (width * scale, height * scale), 0)
    draw = ImageDraw.Draw(big)
    side = SIDE * scale
    step_x = 1.5 * side
    step_y = height * scale

    # The tile holds one column pair; drawing the neighbours too makes the edges meet when it repeats.
    for column in range(-1, 4):
        for row in range(-1, 3):
            cx = column * step_x
            cy = row * step_y + (step_y / 2 if column % 2 else 0)
            points = corners(cx, cy, side)
            draw.line(points + [points[0]], fill=255, width=round(LINE * scale), joint="curve")

    alpha = big.resize((width, height), Image.LANCZOS)
    tile = Image.new("RGBA", (width, height), (255, 255, 255, 0))
    tile.putalpha(alpha)
    TILE.parent.mkdir(parents=True, exist_ok=True)
    tile.save(TILE)
    print(f"wrote {TILE} ({width}x{height})")


if __name__ == "__main__":
    main()
