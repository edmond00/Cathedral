"""A mind's picture in the box a text is written in, laid out as TerminalPanelUI.RenderSceneBox lays
the scene box out: border, blank, the picture in half cells with its light grey frame, blank, nine
rows of text, the button, border. One PNG per picture in a tools/mind_art run.

    python3 tools/mind_art/mock.py <run.json> <out-dir> [cell=16] [ids regex] [frames regex]

The picture's glyphs are drawn at half the terminal's cell (the fine layer), the box and the text
at the terminal's own. Glyphs come from DejaVu Sans Mono, or FreeMono where DejaVu lacks one, as the
game chooses between its two fonts by coverage.
"""
import json
import os
import re
import sys
import textwrap

from fontTools.ttLib import TTFont
from PIL import Image, ImageDraw, ImageFont

here = os.path.dirname(os.path.abspath(__file__))
fonts = os.path.join(here, "..", "..", "assets", "fonts")
faces = [os.path.join(fonts, "DejaVuSansMono.ttf"), os.path.join(fonts, "FreeMono.ttf")]
cmaps = [set(TTFont(p)["cmap"].getBestCmap().keys()) for p in faces]

data = json.load(open(sys.argv[1]))
out = sys.argv[2]
cell = int(sys.argv[3]) if len(sys.argv) > 3 else 16
ids = re.compile(sys.argv[4]) if len(sys.argv) > 4 else re.compile(".")
frames = re.compile(sys.argv[5], re.I) if len(sys.argv) > 5 else re.compile(".")
os.makedirs(out, exist_ok=True)

big = [ImageFont.truetype(p, cell) for p in faces]
small = [ImageFont.truetype(p, cell // 2) for p in faces]


def face(ch, sized):
    for f, cm in zip(sized, cmaps):
        if ord(ch) in cm:
            return f
    return sized[0]


def rgb(v):
    return tuple(int(round(c * 255)) for c in v)


# Config.Colors as the scene box uses them.
GROUND = (0, 0, 0)
BORDER = rgb((0.35, 0.35, 0.35))       # SeparatorColor, DarkGray35
TITLE = rgb((0.6, 0.6, 0.2))           # ModusMentisHeaderColor, DarkYellowGrey
TEXT = rgb((0.6, 0.6, 0.6))            # NarrativeColor, MediumGray60
FRAME = rgb((0.75, 0.75, 0.75))        # PictureFrameColor, LightGray75
BUTTON, BUTTON_BG = rgb((0, 0, 0)), rgb((0.85, 0.85, 0.85))
DIMMED = rgb((0.09, 0.08, 0.1))        # the map behind, dimmed

TEXT_ROWS = 9                          # TerminalPanelUI.SceneTextRows


def put(d, x, y, ch, fg, bg=None, sized=big, c=cell):
    if bg is not None:
        d.rectangle([x, y, x + c - 1, y + c - 1], fill=bg)
    if ch != " ":
        d.text((x + c * 0.08, y - c * 0.1), ch, fill=fg, font=face(ch, sized))


def box(d, x, y, w, h, ink):
    """BoxStyle.Single, in terminal cells: a line through the middle of the edge cells, as the
    game's atlas draws its box glyphs edge to edge."""
    h2 = cell // 2
    l, t, r, b = x * cell + h2, y * cell + h2, (x + w - 1) * cell + h2, (y + h - 1) * cell + h2
    d.rectangle([l, t, r, b], outline=ink, width=max(1, cell // 12))


for a in data:
    if not ids.search(a["id"]) or not frames.search(a["frame"]):
        continue
    W, H = a["w"], a["h"]
    art_w, art_h = (W + 1) // 2, (H + 1) // 2          # PictureCells.CellsW/H at Scale 2
    width = art_w + 4
    height = 1 + 1 + art_h + 1 + TEXT_ROWS + 3 + 1
    margin = 3
    img = Image.new("RGB", ((width + 2 * margin) * cell, (height + 2 * margin) * cell), DIMMED)
    d = ImageDraw.Draw(img)
    x0, y0 = margin, margin

    d.rectangle([x0 * cell, y0 * cell, (x0 + width) * cell - 1, (y0 + height) * cell - 1], fill=GROUND)
    box(d, x0, y0, width, height, BORDER)
    title = f" {a['area']} "
    tx = x0 + width // 2 - len(title) // 2
    for i, ch in enumerate(title):
        put(d, (tx + i) * cell, y0 * cell, ch, TITLE, GROUND)

    ax, ay = x0 + 2, y0 + 2
    box(d, ax - 1, ay - 1, art_w + 2, art_h + 2, FRAME)
    pal = ["#" + p for p in a["pal"]]
    half = cell // 2
    for i, ch in enumerate(a["g"]):
        px, py = ax * cell + (i % W) * half, ay * cell + (i // W) * half
        d.rectangle([px, py, px + half - 1, py + half - 1], fill=pal[a["bg"][i]])
        if ch != " ":
            put(d, px, py, ch, pal[a["fg"][i]], sized=small, c=half)

    lines = textwrap.wrap(a["sample"], art_w)[:TEXT_ROWS]
    for r, line in enumerate(lines):
        for i, ch in enumerate(line):
            put(d, (x0 + 2 + i) * cell, (ay + art_h + 1 + r) * cell, ch, TEXT)

    btn = "[ CONTINUE ]"
    bx, by = x0 + width // 2 - len(btn) // 2, y0 + height - 2
    for i, ch in enumerate(btn):
        put(d, (bx + i) * cell, by * cell, ch, BUTTON, BUTTON_BG)

    path = os.path.join(out, f"{a['id']}_{a['frame'].lower()}.png")
    img.save(path)
    print(path, img.size)
