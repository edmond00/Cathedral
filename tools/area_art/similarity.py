"""Which kinds draw the same picture whatever the seed, and which kinds look alike.

    python3 tools/area_art/similarity.py <run.json> [top=40]

The JSON is what tools/area_art writes (`dotnet run -- out.json 160x80 '.' 1,2,3 day`): run it on
several seeds of one hour. Each picture is brought down to a 32x16 thumbnail of its light (each
cell's ink read off the game's font, mixed between its ground and its glyph colour), and two
thumbnails are compared by their correlation. The first list is the kinds whose seeds are most
alike, the second the pairs of kinds most alike over the same seeds. Near 1 is one picture.
"""
import itertools, json, os, sys

import numpy as np
from PIL import Image, ImageDraw, ImageFont

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
FONT = ImageFont.truetype(os.path.join(ROOT, 'assets', 'fonts', 'DejaVuSansMono.ttf'), 12)
_ink = {}


def ink(ch):
    if ch not in _ink:
        im = Image.new('L', (8, 14))
        ImageDraw.Draw(im).text((0, -1), ch, fill=255, font=FONT)
        _ink[ch] = np.asarray(im).mean() / 255
    return _ink[ch]


def lum(h):
    r, g, b = int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16)
    return (0.3 * r + 0.59 * g + 0.11 * b) / 255


def thumb(a):
    w, h = a['w'], a['h']
    pal = [lum(p) for p in a['pal']]
    L = np.zeros(w * h)
    for i, ch in enumerate(a['g']):
        bg, fg = pal[a['bg'][i]], pal[a['fg'][i]]
        k = ink(ch) if ch != ' ' else 0
        L[i] = bg + (fg - bg) * min(1, k * 2.2)
    return L.reshape(h, w).reshape(16, h // 16, 32, w // 32).mean(axis=(1, 3))


def corr(x, y):
    x = (x - x.mean()).ravel(); y = (y - y.mean()).ravel()
    return float(x @ y / np.sqrt((x @ x) * (y @ y) + 1e-9))


def main():
    data = json.load(open(sys.argv[1]))
    top = int(sys.argv[2]) if len(sys.argv) > 2 else 40
    T = {(a['area'], a['seed']): thumb(a) for a in data}
    areas = sorted({a for a, _ in T})
    seeds = sorted({s for _, s in T})
    within = []
    for a in areas:
        ss = [s for (b, s) in T if b == a]
        cs = [corr(T[(a, i)], T[(a, j)]) for i, j in itertools.combinations(ss, 2)]
        if cs: within.append((np.mean(cs), a))
    within.sort(reverse=True)
    print('MOST ALIKE ACROSS SEEDS:')
    for c, a in within[:top]: print(f'  {c:.2f} {a}')
    pairs = []
    for a, b in itertools.combinations(areas, 2):
        cs = [corr(T[(a, s)], T[(b, s)]) for s in seeds if (a, s) in T and (b, s) in T]
        if cs: pairs.append((np.mean(cs), a, b))
    pairs.sort(reverse=True)
    print('MOST ALIKE PAIRS OF KINDS:')
    for c, a, b in pairs[:top]: print(f'  {c:.2f} {a} ~ {b}')


if __name__ == '__main__':
    main()
