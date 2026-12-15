# Area art: the gallery and timing harness

The game's area pictures (the scene box's art, `src/game/art/area/`) drawn outside the game. The
project compiles the game's own generators, so what it shows is exactly what the game draws. How
to write a generator is the `area-art` skill.

```bash
cd tools/area_art
dotnet run -c Release -- <out.html|out.json> [sizes=160x80] [filter=.] [seeds=1,2,3] [hours=all|dawn,day,dusk,night] [before.json]
python3 sheet.py <out.json> <out.png> [cols=4] [cell=6]     # a contact sheet to look at
```

- The filter is a regex on the generator's `Name` (the class name less `Art`): `'^(Kitchen|Forge)$'`.
- Every draw is timed (the median of three); anything over 200 ms (60 ms at 80x40 or smaller) is
  listed at the end.
- 160x80 is the game's size: the picture takes 80x40 terminal cells and is drawn in half cells
  (`AreaPictures.Scale`). Sheet it at half the cell you would give an 80x40 picture, so the two
  compare at the size they are seen.
- An `.html` output is a self-contained gallery page, from `gallery.template.html`, with the raw
  pictures written beside it as `.json`. Copy `assets/fonts/DejaVuSansMono.ttf` next to the page:
  it loads the font by relative path.
- Pass an earlier run's `.json` as the last argument and the page shows a before/after section
  comparing the two at the same seeds.

In the game a picture's seed is `GameRng.DerivedSeed("area-art|<location id>|<area key>")` and its
generator is looked up by the area's type in `src/game/art/AreaPictures.cs`; this harness takes the
seed as given.
