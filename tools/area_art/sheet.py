"""Contact sheet of area pictures: every picture in a run's JSON, as one PNG with a label each.

    python3 tools/area_art/sheet.py <run.json> <out.png> [cols=4] [cell=10]

The JSON is what tools/area_art writes beside its gallery (`dotnet run -- out.json ...`). The glyphs
are drawn in DejaVu Sans Mono from assets/fonts, or in FreeMono for a glyph DejaVu lacks (as the game
chooses between its two fonts by coverage; needs fontTools, else DejaVu draws everything), at square
cells as the game's terminal draws them. An agent reads the PNG to judge a picture; the text alone says nothing
about how it looks.
"""
import json
import os
import sys

from PIL import Image, ImageDraw, ImageFont

here = os.path.dirname(os.path.abspath(__file__))
fonts = os.path.join(here, "..", "..", "assets", "fonts")
font_path = os.path.join(fonts, "DejaVuSansMono.ttf")
fallback_path = os.path.join(fonts, "FreeMono.ttf")
try:
    from fontTools.ttLib import TTFont
    covered = set(TTFont(font_path)["cmap"].getBestCmap())
except ImportError:
    covered = None

data = json.load(open(sys.argv[1]))
out = sys.argv[2]
cols = int(sys.argv[3]) if len(sys.argv) > 3 else 4
cell = int(sys.argv[4]) if len(sys.argv) > 4 else 10
cols = min(cols, len(data))
font = ImageFont.truetype(font_path, cell)
fallback = ImageFont.truetype(fallback_path, cell)


def face(ch):
    return font if covered is None or ord(ch) in covered else fallback

label = ImageFont.truetype(font_path, 12)

w, h = data[0]["w"], data[0]["h"]
pw, ph = w * cell, h * cell + 16
rows = (len(data) + cols - 1) // cols
img = Image.new("RGB", (pw * cols + (cols - 1) * 6, rows * ph + (rows - 1) * 6), (20, 20, 20))
d = ImageDraw.Draw(img)
for k, a in enumerate(data):
    ox, oy = (k % cols) * (pw + 6), (k // cols) * (ph + 6)
    d.text((ox, oy), f"{a['area']} s{a['seed']} {a.get('hour', '')} {a['ms']}ms {a['caption'][:40]}",
           fill=(200, 200, 120), font=label)
    pal = ["#" + p for p in a["pal"]]
    for i in range(len(a["g"])):
        x, y = ox + (i % w) * cell, oy + 16 + (i // w) * cell
        d.rectangle([x, y, x + cell - 1, y + cell - 1], fill=pal[a["bg"][i]])
    for i, ch in enumerate(a["g"]):
        if ch != " ":
            x, y = ox + (i % w) * cell, oy + 16 + (i // w) * cell
            d.text((x + 1, y - 1), ch, fill=pal[a["fg"][i]], font=face(ch))
img.save(out)
print(out, img.size)
