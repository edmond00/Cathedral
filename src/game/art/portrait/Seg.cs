#nullable disable
// What the sculpture knows about its own picture: a segmentation map (which part of the sitter each pixel shows) and
// the pixel positions of the face's features, found on the map itself so that a hidden feature has no position.
using System.Numerics;
using System.Text.Json;
using static Cathedral.Game.PortraitArt.Sdf;

namespace Cathedral.Game.PortraitArt;

enum Seg : byte
{
    Ground, Nimbus, Moon, Face, Lips, Neck, Hand, Sclera, Iris, Pupil, Hair, Brow, Beard, Teeth, Cloth, Metal, Prop, Fur, Glow, Corona, Pattern, Stone, Sky, Star
}

static class SegMap
{
    public static byte[] Build(Bust s, Render r, out Dictionary<string, object> features)
    {
        int px = r.Px, n = px * px;
        float cx = s.FrameX, cy = s.FrameY, half = s.FrameHalf, step = 2 * half / (px - 1);
        var seg = new byte[n];
        var gv = Nrm(V(MathF.Sin(s.GazeX) * MathF.Cos(s.GazeY), MathF.Sin(s.GazeY), MathF.Cos(s.GazeX) * MathF.Cos(s.GazeY)));
        var hc = s.FromHead(V(0, 0.15f, -0.4f));
        Parallel.For(0, px, row =>
        {
            for (int c = 0; c < px; c++)
            {
                int i = row * px + c;
                if (!r.Hit[i])
                {
                    float xr = cx - half + c * step, yr = cy + half - row * step;
                    var g = Seg.Ground;
                    if (Grounds.Handles(s.Ground)) { seg[i] = (byte)Grounds.At(s, xr, yr, s.Seed % 97, hc).k; continue; }
                    if (s.Ground == "nimbus" && MathF.Sqrt(Sq(xr - hc.X) + Sq(yr - hc.Y)) < 1.45f) g = Seg.Nimbus;
                    if (s.Ground == "moon" && MathF.Sqrt(Sq(xr - s.MoonX) + Sq(yr - 0.4f)) < 1.0f) g = Seg.Moon;
                    seg[i] = (byte)g; continue;
                }
                var pl = r.Pl[i];
                Seg k;
                switch ((Mat)(r.Mat[i] - 1))
                {
                    case Mat.Skin:
                    {
                        var qb = s.ToBody(r.Pw[i]);
                        float head = s.HeadBounded(pl), neck = s.Body(qb).neck, hand = 9;
                        foreach (var H in s.Hands) hand = MathF.Min(hand, Bust.HandD(qb, H));
                        if (hand < head && hand < neck) k = Seg.Hand;
                        else if (neck < head - 0.01f) k = Seg.Neck;
                        else
                        {
                            float lips = MathF.Exp(-MathF.Pow(pl.X / (s.MouthW * 0.95f), 4) - Sq((pl.Y - s.My) / 0.055f)) * (pl.Z > 0.4f ? 1 : 0);
                            k = lips > 0.45f ? Seg.Lips : Seg.Face;
                        }
                        break;
                    }
                    case Mat.Eye:
                    {
                        int sx = pl.X > 0 ? 1 : -1;
                        var en = Vector3.Normalize(pl - V(sx * s.EyeSep, s.EyeY + s.EyeDy[sx < 0 ? 0 : 1], s.Ez));
                        float cg = Vector3.Dot(en, gv);
                        k = cg > 0.982f ? Seg.Pupil : cg > 0.87f ? Seg.Iris : Seg.Sclera;
                        break;
                    }
                    case Mat.Hair: k = Seg.Hair; break;
                    case Mat.Beard: k = s.Brows(pl) < 0.015f ? Seg.Brow : Seg.Beard; break;
                    case Mat.Teeth: k = Seg.Teeth; break;
                    case Mat.Cloth: k = Seg.Cloth; break;
                    case Mat.Metal: k = Seg.Metal; break;
                    case Mat.Fur: k = Seg.Fur; break;
                    case Mat.Glow: k = Seg.Glow; break;
                    default: k = Seg.Prop; break;
                }
                seg[i] = (byte)k;
            }
        });

        // ---- the features, from the map: a centroid, a point, an extent
        var f = new Dictionary<string, object>();
        (float x, float y, int count) Centroid(Func<int, bool> sel)
        {
            double sx = 0, sy = 0; int m = 0;
            for (int i = 0; i < n; i++) if (sel(i)) { sx += i % px; sy += i / px; m++; }
            return m == 0 ? (0, 0, 0) : ((float)(sx / m), (float)(sy / m), m);
        }
        void Put(string name, (float x, float y, int count) c, bool withRadius = false)
        {
            if (c.count < 2) return;
            var d = new Dictionary<string, float> { ["x"] = MathF.Round(c.x, 1), ["y"] = MathF.Round(c.y, 1) };
            if (withRadius) d["r"] = MathF.Round(MathF.Sqrt(c.count / MathF.PI), 1);
            f[name] = d;
        }
        // the sitter's right eye is on the picture's left (x < 0 in the head's frame)
        foreach (var (side, sgn) in new[] { ("right", -1), ("left", 1) })
        {
            bool Side(int i) => MathF.Sign(r.Pl[i].X) == sgn;
            Put($"pupil_{side}", Centroid(i => seg[i] == (byte)Seg.Pupil && Side(i)), true);
            Put($"iris_{side}", Centroid(i => (seg[i] == (byte)Seg.Iris || seg[i] == (byte)Seg.Pupil) && Side(i)), true);
            Put($"eye_{side}", Centroid(i => seg[i] is (byte)Seg.Sclera or (byte)Seg.Iris or (byte)Seg.Pupil && Side(i)), true);
            Put($"brow_{side}", Centroid(i => seg[i] == (byte)Seg.Brow && Side(i)));
        }
        Put("mouth", Centroid(i => seg[i] is (byte)Seg.Lips or (byte)Seg.Teeth));
        int Best(Func<int, bool> sel, Func<int, float> score)
        {
            int b = -1; float bs = float.MinValue;
            for (int i = 0; i < n; i++) if (sel(i)) { float v = score(i); if (v > bs) { bs = v; b = i; } }
            return b;
        }
        void Point(string name, int i) { if (i >= 0) f[name] = new Dictionary<string, float> { ["x"] = i % px, ["y"] = i / px }; }
        bool Lip(int i) => seg[i] == (byte)Seg.Lips;
        Point("mouth_corner_right", Best(i => Lip(i) && r.Pl[i].X < 0, i => -r.Pl[i].X));
        Point("mouth_corner_left", Best(i => Lip(i) && r.Pl[i].X > 0, i => r.Pl[i].X));
        Point("nose_tip", Best(i => seg[i] == (byte)Seg.Face && MathF.Abs(r.Pl[i].X) < 0.25f && r.Pl[i].Y > s.My && r.Pl[i].Y < s.EyeY, i => r.Pl[i].Z));
        Point("chin", Best(i => seg[i] is (byte)Seg.Face or (byte)Seg.Beard && MathF.Abs(r.Pl[i].X) < 0.12f && r.Pl[i].Z > 0.2f, i => -r.Pl[i].Y));
        Put("face", Centroid(i => seg[i] == (byte)Seg.Face));
        for (int h = 0; h < s.Hands.Count; h++)
        {
            var H = s.Hands[h];
            Put($"hand_{h}", Centroid(i => seg[i] == (byte)Seg.Hand && (s.ToBody(r.Pw[i]) - H.Bc).Length() < H.Br + 0.05f));
        }
        if (s.Ground == "nimbus")
            f["nimbus"] = new Dictionary<string, float> { ["x"] = MathF.Round((hc.X - (cx - half)) / step, 1), ["y"] = MathF.Round((cy + half - hc.Y) / step, 1),
                                                         ["r"] = MathF.Round(1.45f / step, 1), ["ring"] = MathF.Round(1.21f / step, 1) };
        if (s.Ground == "moon")
            f["moon"] = new Dictionary<string, float> { ["x"] = MathF.Round((s.MoonX - (cx - half)) / step, 1), ["y"] = MathF.Round((cy + half - 0.4f) / step, 1), ["r"] = MathF.Round(1.0f / step, 1) };
        var head = s.FromHead(V(0, 0, 0));
        f["head"] = new Dictionary<string, float> { ["x"] = MathF.Round((head.X - (cx - half)) / step, 1), ["y"] = MathF.Round((cy + half - head.Y) / step, 1) };
        features = f;
        return seg;
    }


    static byte[] F(float[] a) { var b = new byte[a.Length * 4]; Buffer.BlockCopy(a, 0, b, 0, b.Length); return b; }
}
