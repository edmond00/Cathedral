# Area art: proof of concept

Procedural ASCII pictures for area types (thicket, cliff, crop, bakery, bedroom, tunnel), each
generated from a seed in pure C#, in the game's three hues. Not wired into the game.

```bash
cd tools/area_art
dotnet run -c Release -- /path/to/out/index.html [60x30,80x40] [before.json]
cp ../../assets/fonts/DejaVuSansMono.ttf /path/to/out/   # the gallery loads it by relative path
```

- `Core.cs`: the sub-pixel canvas, noise, the converter (texture ramps, contours, strokes, box
  frames, stamps), auto-levels, the palette and the grit.
- `Common.cs`: skies, sun and moon, clouds, ridgelines.
- `Outdoor.cs`, `Indoor.cs`: one generator per area type.
- `Program.cs`: renders every generator at several seeds, times them, and writes the gallery.

The PoC uses its own seeded generator (`Rng`) because the seed is its input. An integration would
take that seed from `GameRng.DerivedSeed` and pick the generator by `Area` type.

Each run also writes `index.json` beside the page, the raw pictures. Pass an earlier run's `index.json`
as the third argument and the page shows a before/after section comparing the two at the same seeds.
