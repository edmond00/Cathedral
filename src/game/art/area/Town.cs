#nullable disable
namespace Cathedral.Game.AreaArt;

public enum Side { None, Houses, Wall, Water, Hedge, Fence, Arcade }

/// <summary>
/// The settlement kit: a street, a quay, a yard or a square seen down its length. Each side is a
/// plane parallel to the line of sight (house fronts, a curtain wall, a hedge, a quay's water) and is
/// painted by inverting the perspective: a pixel on the left of the vanishing point lies on the left
/// plane at depth <c>Z = F·X / (Vx − x)</c>, and its height above the ground follows. Windows, doors,
/// timbers and roofs are then patterns in (Z, height), so they shrink to the vanishing point on their
/// own. A <see cref="Land"/> underneath gives the sky, the ground and everything standing in the street.
/// </summary>
public sealed class Town
{
    public readonly Land L;
    public readonly Canvas C;
    public readonly Rng R;
    public readonly Noise N;
    public readonly Light Li;
    public readonly int W, H;
    public readonly float K;
    /// <summary>Focal length (cells), eye height (world units), the street's half width.</summary>
    public float F, Eye = 1.6f, HalfWidth = 5f;
    public float Vx;
    public float Vy => L.Horizon;

    public Town(Canvas c, Tod tod)
    {
        L = new Land(c, tod);
        C = c; R = c.Rng; N = c.N; Li = L.Li; W = c.W; H = c.H; K = L.K;
        F = W * 0.55f;
        Vx = W * R.R(0.42f, 0.58f);
        L.Vx = Vx;   // the ground's lines meet where the street's do
    }

    public string Caption => L.Caption;

    byte M(string name, string[] ramp, Edge e, int z, float bg = 1f) => C.Mat(name, ramp, e, z, bg: bg);

    /// <summary>Screen y of a world height Y (0 the ground, up positive) at depth Z.</summary>
    public float ScreenY(float Y, float Z) => Vy + (Eye - Y) * F / Z;
    /// <summary>Screen x of a lateral offset X at depth Z.</summary>
    public float ScreenX(float X, float Z) => Vx + X * F / Z;
    /// <summary>The depth of the ground at screen row y.</summary>
    public float GroundZ(float y) => Eye * F / MathF.Max(0.01f, y - Vy);

    /// <summary>
    /// One side of the street. <paramref name="left"/> picks the side; <paramref name="kind"/> what
    /// stands there; <paramref name="height"/> its usual height in world units (a man is 1.7).
    /// </summary>
    public void Flank(bool left, Side kind, float height = 7f, float offset = 0f, float zEnd = 60f)
    {
        L.BeforeNear();
        if (kind == Side.None) return;
        float X = (HalfWidth + offset) * (left ? -1 : 1);
        float o = R.R(0, 100);
        // Houses: a run of fronts, each its own width, height, wall and roof.
        var houses = new List<(float z0, float z1, float h, int wall, bool timber, bool lit)>();
        float zz = 1.2f;
        var hr = C.Sub("houses" + left);
        while (zz < zEnd)
        {
            float w = hr.R(4, 8);
            houses.Add((zz, zz + w, height * hr.R(0.7f, 1.25f), hr.I(0, 3), hr.Chance(0.5f), hr.Chance(0.45f)));
            zz += w + (hr.Chance(0.2f) ? hr.R(0.5f, 2f) : 0);
        }
        string[] wallRamp = kind switch
        {
            Side.Hedge => Ramps.Foliage,
            Side.Fence => Ramps.Wood,
            Side.Wall => Ramps.Stone,
            _ => Ramps.Plaster,
        };
        byte wallM = M($"front{left}", wallRamp, Edge.Contour, 4);
        byte[] walls = { wallM, wallM, wallM };
        byte roof = M($"roof{left}", Ramps.Tile, Edge.Contour, 6);
        byte timber = M($"timber{left}", Ramps.Wood, Edge.None, 7);
        byte glass = M($"win{left}", new[] { " ", ".", "▪", "■" }, Edge.None, 8, bg: 1.6f);
        byte door = M($"door{left}", Ramps.Wood, Edge.None, 8);
        byte water = kind == Side.Water ? L.Water((x, y) => true, 0.6f) : (byte)0;
        if (kind == Side.Water) return;
        bool facingLight = left ? L.Sun.x > Vx : L.Sun.x < Vx;
        float face = facingLight ? 1f : 0.62f;
        C.Paint((float x, float y, ref Px p) =>
        {
            float dx = x - Vx;
            if (left ? dx > -0.05f : dx < 0.05f) return;
            float Z = F * MathF.Abs(X) / MathF.Abs(dx);
            if (Z < 0.8f || Z > zEnd) return;
            float Y = Eye - (y - Vy) * Z / F;
            if (Y < 0) return;
            float lum, ty = 0.05f, tp = 0.05f;
            byte m;
            float fog = MathF.Min(1, Z / zEnd);
            if (kind is Side.Hedge or Side.Fence or Side.Wall)
            {
                float hh = kind == Side.Hedge ? height * (0.8f + 0.3f * N.Fbm(o + Z * 0.3f, 1, 2)) : height;
                if (kind == Side.Wall) { float merlon = (Z * 0.8f) % 2f; if (Y > hh && !(Y < hh + 0.8f && merlon < 1)) return; }
                else if (Y > hh) return;
                if (kind == Side.Fence && ((Z * 2.5f) % 1f > 0.3f) && Y % 0.6f > 0.15f) return;
                m = walls[0];
                float tex = N.Fbm(o + Z * 0.8f, Y * 1.2f, 3);
                lum = (0.15f + 0.45f * face * tex) * Li.K + 0.04f;
                if (kind == Side.Wall)
                {
                    int course = (int)(Y / 0.55f);
                    float b = (Z + (course & 1) * 0.5f) / 1.1f;
                    if (Y % 0.55f < 0.09f || b - MathF.Floor(b) < 0.06f) lum *= 0.55f;
                }
                ty = kind == Side.Hedge ? 0.15f : 0.08f;
            }
            else
            {
                var hs = houses.FirstOrDefault(h => Z >= h.z0 && Z < h.z1);
                if (hs.z1 == 0)
                {
                    // A gap between two houses: the shadowed wall of the ginnel behind, not a hole.
                    if (Y > height * 0.9f) return;
                    m = walls[0]; lum = (0.1f + 0.08f * N.Fbm(o + Z, Y, 2)) * (0.35f + 0.65f * Li.K) + 0.03f;
                    goto haze;
                }
                float u = (Z - hs.z0) / (hs.z1 - hs.z0);
                float hh = hs.h;
                // A gable end towards the street or eaves: roofs rise above the wall plate.
                float roofTop = hh + 2.2f * (1 - MathF.Abs(u - 0.5f) * 2);
                if (Y > roofTop) return;
                if (Y > hh) { m = roof; lum = (0.12f + 0.25f * face) * Li.K + 0.04f; ty = 0.3f; tp = 0.12f; }
                else
                {
                    m = walls[hs.wall];
                    float tex = N.Fbm(o + Z * 0.6f, Y * 0.8f, 3);
                    float tone = 0.75f + 0.25f * hs.wall;      // each front its own tone
                    lum = (0.3f + 0.3f * face * tone + 0.1f * tex) * (0.35f + 0.65f * Li.K) + 0.05f;
                    bool detail = Z < 22;
                    // Windows on each storey, a door at the foot.
                    float storey = Y / 2.6f, sf = storey - MathF.Floor(storey);
                    float bay = u * MathF.Max(1, MathF.Round((hs.z1 - hs.z0) / 2.4f));
                    float bf = bay - MathF.Floor(bay);
                    bool isDoor = detail && storey < 1 && MathF.Floor(bay) == 0 && bf > 0.3f && bf < 0.75f && sf < 0.82f;
                    bool isWin = detail && !isDoor && sf > 0.35f && sf < 0.8f && bf > 0.3f && bf < 0.7f;
                    // A door of dark wood and a window of glass that gives back the sky: darker than the
                    // front, never black, or every near window is a hole cut in the picture.
                    if (isDoor) { m = door; lum *= 0.45f; ty = 0.3f; }
                    else if (isWin)
                    {
                        m = glass;
                        bool on = hs.lit && (Li.Dark || Li.Low) && N.H((int)bay + (int)(storey * 7), (int)hs.z0) > 0.35f;
                        lum = on ? 0.95f : lum * (0.5f + 0.2f * tex); ty = on ? 1 : 0; tp = on ? 0 : 0.25f;
                    }
                    else if (detail && hs.timber && (bf < 0.06f || sf < 0.06f))
                    {
                        m = timber; lum *= 0.45f; ty = 0.35f;
                    }
                }
            }
            // Distance haze.
            haze:
            var (fl, fy, fp) = L.Far(0.95f);
            float hz = fog * fog * 0.7f;
            p.M = m; p.L = lum + (fl * 0.85f - lum) * hz;
            (ty, tp) = (ty + (fy - ty) * hz, MathF.Max(tp, Li.Dark ? 0.45f : Li.P * 0.6f));
            p.Y = ty; p.P = tp;
        }, left ? 0 : Vx, 0, left ? Vx : W, H);
        // Lit windows glow a little into the street.
        if (Li.Dark || Li.Low)
            foreach (var hs in houses.Where(h => h.lit && h.z0 < 14))
            {
                float z = (hs.z0 + hs.z1) / 2;
                C.Glow(ScreenX(X, z), ScreenY(1.8f, z), 6 * K / MathF.Max(1, z * 0.2f), 0.18f, 1, 0);
            }
    }

    /// <summary>The ground of the street (and of the sides' feet) in perspective.</summary>
    public void Street(GroundKind g = GroundKind.Cobble, float gutter = 0)
    {
        L.Ground(g);
        if (gutter > 0)
        {
            byte ch = M("gutter", Ramps.Water, Edge.None, 3);
            C.Paint((float x, float y, ref Px p) =>
            {
                if (y <= Vy) return;
                float Z = GroundZ(y), X = (x - Vx) * Z / F;
                if (MathF.Abs(X) > gutter) return;
                p.M = ch; p.L = 0.12f + 0.2f * N.Fbm(x * 0.4f, y, 2) * Li.K; p.P = MathF.Max(p.P, 0.35f);
            }, 0, Vy, W, H);
        }
    }

    /// <summary>What closes the end of the street: a far front of houses, a gate, a tower, nothing.</summary>
    public void Closing(Side kind, float height = 8, float width = 14, float z = 30)
    {
        float x0 = ScreenX(-width, z), x1 = ScreenX(width, z), yb = ScreenY(0, z), yt = ScreenY(height, z);
        byte m = M("closing", kind == Side.Wall ? Ramps.Stone : Ramps.Plaster, Edge.Contour, 3);
        var (fl, fy, fp) = L.Far(0.95f);
        C.Paint((float x, float y, ref Px p) =>
        {
            float u = (x - x0) / (x1 - x0);
            float top = kind == Side.Houses ? yt - (yb - yt) * 0.25f * MathF.Abs(MathF.Sin(u * 9)) : yt;
            if (kind == Side.Wall && (u * 14) % 2 < 1) top += (yb - yt) * 0.1f;
            if (y < top) return;
            p.M = m; p.L = fl * 0.55f + 0.1f * N.Fbm(x, y, 2); p.Y = fy * 0.6f; p.P = MathF.Max(fp, Li.Dark ? 0.5f : 0.1f);
        }, x0, yt - (yb - yt) * 0.3f - 1, x1, yb);
    }

    /// <summary>A thing standing in the street at lateral X and depth Z, as a nine-slice prop.</summary>
    public void Thing(string[][] rows, int midFrom, int midTo, float X, float Z, float w, float h, float yT = 0.4f, float pT = 0)
    {
        float s = F / Z / (W * 0.55f / 8f); // a unit's width in cells, relative
        int iw = Math.Max(2, (int)MathF.Round(w * F / Z * 0.25f)), ih = Math.Max(2, (int)MathF.Round(h * F / Z * 0.25f));
        float x = ScreenX(X, Z) - iw / 2f, y = ScreenY(0, Z) - ih;
        byte m = M($"tthing{C.Mats.Count}", Ramps.Wood, Edge.None, 9);
        var (ty, tp) = Li.Tint(yT, pT);
        C.Prop(m, x, y, iw, ih, rows, midFrom, midTo, (ch, i, j) => Props.Shade(ch) * (0.4f + 0.6f * Li.K), ty, tp, 0.15f + 0.25f * Li.K);
    }

    /// <summary>A street lamp or a torch on a bracket, lit in the dark hours.</summary>
    public void Lamp(float X, float Z)
    {
        float x = ScreenX(X, Z), y = ScreenY(3.2f, Z);
        byte post = M($"lamppost{C.Mats.Count}", new[] { "." }, Edge.Linear, 9);
        C.Line(post, x, ScreenY(0, Z), x, y, MathF.Max(0.4f, 3 / Z), 0.2f, 0.2f);
        bool on = Li.Dark || Li.Low;
        C.Stamp((int)x, (int)y - 1, on ? '♦' : '◊', on ? 1f : 0.3f, on ? 1 : 0.2f);
        if (on) C.Glow(x, y, 14 * K / Z, 0.4f, 1, 0);
    }
}

/// <summary>A settlement exterior composed with the <see cref="Town"/> kit.</summary>
public abstract class TownArt : AreaArtGenerator
{
    protected sealed override string Draw(Canvas c, Tod tod)
    {
        var t = new Town(c, tod);
        // A street's landmark stands at its end, over the far roofs. A town or a village is all round
        // its own streets already, and a farm has none.
        t.L.LandmarkX = () => t.Vx;
        if (c.Around.Landmark is Landmark.Town or Landmark.Village or Landmark.Farm) t.L.NoLandmark();
        Compose(t);
        return t.Caption;
    }

    protected abstract void Compose(Town t);
}
