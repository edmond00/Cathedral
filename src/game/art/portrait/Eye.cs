#nullable disable
using System.Numerics;
using Cathedral.Game.AreaArt;

namespace Cathedral.Game.PortraitArt;

/// <summary>
/// One eye, painted on the head in the head's own frame: the opening between the lids (its shape is
/// the eye shape argument), the ball, the iris in the eye colour, the pupil, the lash line, the crease,
/// and a glint stamped last. Coordinates along the eye's axis: u = -1 at the inner corner, +1 at the outer.
/// </summary>
public sealed class Eye
{
    public readonly float Cx, Cy;
    readonly int _sd;
    readonly float _w, _h, _tilt, _cos, _sin, _icx, _icy, _ri, _rp, _rp2;
    readonly Shape _s;

    public Eye(Shape s, int sd, Genome g)
    {
        _s = s; _sd = sd;
        Cx = sd * s.EyeSep; Cy = s.EyeY + g.AsymEye * 0.012f * sd;
        _w = s.EyeW; _h = s.EyeH; _tilt = s.Tilt + g.AsymEye * 0.03f * sd;
        _cos = MathF.Cos(_tilt); _sin = MathF.Sin(_tilt);
        _icx = g.GazeX * sd * _w * 0.4f;
        _icy = _h * 0.12f + g.GazeY * _h * 0.45f;
        _ri = _w * 0.47f * s.IrisK;
        float pk = g.PupilK;
        if (g.Has("pupils")) pk = (g.Expr & 1) == 0 ? 0.16f : 0.74f;
        _rp = _ri * pk;
        // Unequal pupils, for the strange: the left one wider.
        _rp2 = g.Has("pupils") && g.Catch == 2 && sd < 0 ? _ri * 0.62f : _rp;
    }

    (float xa, float ya) Axis(float X, float Y)
    {
        float xl = (X - Cx) * _sd, yl = Y - Cy;
        return (xl * _cos - yl * _sin, xl * _sin + yl * _cos);
    }

    (float X, float Y) Head(float xa, float ya)
    {
        float xl = xa * _cos + ya * _sin, yl = -xa * _sin + ya * _cos;
        return (Cx + xl * _sd, Cy + yl);
    }

    float Upper(float u)
    {
        float q = MathF.Max(0, 1 - u * u);
        float y = -_h * MathF.Pow(q, 0.62f) * (1 + Skew * u);
        y += _s.Hood * _h * 0.6f * q * Look.Smooth(-0.3f, 0.8f, u);
        y += _s.Epicanthus * _h * 0.75f * Look.Smooth(-0.25f, -1f, u) * MathF.Pow(q, 0.3f);
        return y;
    }

    float Skew => _s.Skew;

    float Lower(float u)
    {
        float q = MathF.Max(0, 1 - u * u);
        return _h * _s.LowerK * MathF.Pow(q, 0.85f) * (1 - 0.15f * u);
    }

    static bool Org => Overrides.Style == SculptStyle.Organic;

    public void Paint(ref Px px, Vector3 p, Vector3 n, float diff, float skinLit, float skinL,
        byte mSclera, byte mIris, byte mPupil, byte mLid, byte mCrease, EyeColor color, Genome g, Shape s, Hue accent, Noise nz)
    {
        var (xa, ya) = Axis(p.X, p.Y);
        float u = xa / _w;
        if (u < -1.3f || u > 1.45f || ya < -_h * 2.4f || ya > _h * 2.2f) return;
        float yu = Upper(u), yl = Lower(u);
        float lash = s.Lash;

        if (MathF.Abs(u) < 1 && ya > yu && ya < yl)
        {
            float shadow = Look.Smooth(0, _h * 0.8f, ya - yu);
            float dx = xa - _icx, dy = ya - _icy;
            float rr = MathF.Sqrt(dx * dx + dy * dy) / _ri;
            float rp = (_sd < 0 ? _rp2 : _rp) / _ri;
            if (rr < rp)
            {
                px.M = mPupil; px.L = 0.02f; px.Y = 0; px.P = 0.1f;
                return;
            }
            if (rr < 1)
            {
                var (ty, tp) = Humans.EyeTint(color);
                float baseL = color switch { EyeColor.Black => 0.07f, EyeColor.Mauve => 0.62f, EyeColor.Golden => 0.62f, EyeColor.Yellow => 0.9f, _ => 0.52f };
                float ang = MathF.Atan2(dy, dx);
                float fiber = 0.72f + 0.28f * (0.5f + 0.5f * MathF.Sin(ang * 13 + 4 * nz.Fbm(ang * 2, rr * 3, 2)));
                float limbal = rr > 0.8f ? 0.5f : 1;
                float inner = (color is EyeColor.Golden or EyeColor.Yellow) && rr < rp + 0.25f ? 1.2f : 1;
                float L = baseL * fiber * limbal * inner * (0.45f + 0.55f * shadow) + 0.04f;
                if (s.Bags > 0.5f && rr > 0.86f) { L += 0.2f * s.Bags; ty *= 0.4f; tp *= 0.4f; }
                if (g.Has("glowing eyes")) L = MathF.Min(1, L * 1.35f + 0.15f);
                px.M = mIris; px.L = L; px.Y = ty; px.P = tp;
                return;
            }
            // The white, never quite white: shadowed under the lid, rounder toward the middle.
            float L2 = (Org ? 0.42f + 0.22f * diff : 0.62f + 0.25f * diff) * (0.45f + 0.55f * shadow) * (0.8f + 0.2f * (1 - MathF.Abs(u)));
            var (sy, sp) = g.Has("glowing eyes") || g.Has("veins") ? Look.T(accent, 0.35f) : (0f, 0.04f);
            px.M = mSclera; px.L = L2; px.Y = sy; px.P = sp;
            // The inner corner, wet and purple.
            if (u < -0.82f) { px.P = 0.6f; px.Y = 0; px.L = L2 * 0.8f; }
            return;
        }

        // The lash line along the upper lid, a wing past the outer corner.
        if (u >= -1.02f && u <= 1.0f && ya <= yu + 0.006f && ya > yu - lash * (0.7f + 0.3f * Look.Smooth(-1, 0.6f, u)))
        { px.M = mLid; px.L = Org ? skinLit * 0.32f : 0.06f + 0.05f * skinL; px.Y = 0; px.P = 0.15f; return; }
        if (u > 1.0f && u < 1.28f)
        {
            float wy = -(u - 1) * _h * 0.9f;
            float th = lash * 0.9f * (1.28f - u) / 0.28f;
            if (!Org && ya < wy + 0.004f && ya > wy - th) { px.M = mLid; px.L = 0.06f; px.Y = 0; px.P = 0.15f; return; }
        }
        // The lower lid's rim.
        if (MathF.Abs(u) < 0.95f && ya >= yl && ya < yl + 0.014f) { px.M = mCrease; px.L = skinLit * 0.65f; return; }
        // The crease of the upper lid (hidden in a slanted eye, deep in an old one).
        if (s.Epicanthus < 0.1f && MathF.Abs(u) < 0.85f)
        {
            float cy = yu - 0.05f - 0.012f * (1 - u * u) + 0.02f * s.Hood;
            if (MathF.Abs(ya - cy) < 0.008f + 0.004f * s.Hood) { px.M = mCrease; px.L = skinLit * 0.6f; return; }
        }
        // Bags under an old eye.
        if (s.Bags > 0.4f && MathF.Abs(u) < 0.8f && MathF.Abs(ya - (yl + 0.07f)) < 0.008f) { px.M = mCrease; px.L = skinLit * 0.65f; }
    }

    /// <summary>The glint: one bright glyph on the iris, toward the light. "Stillness" takes it away.</summary>
    public void Glint(Canvas c, Sculpt sc, Group head, Genome g)
    {
        if (g.Has("stillness")) return;
        var key = g.Rig.Key;
        float xa = _icx + key.X * _sd * _ri * 0.4f, ya = _icy - _ri * 0.38f;
        float u = xa / _w;
        if (ya < Upper(u)) ya = Upper(u) + _ri * 0.15f;
        var (X, Y) = Head(xa, ya);
        var v = head.ToView(new Vector3(X, Y, 0.8f));
        if (v.Z < 0.2f) return;
        var (cx, cy) = sc.Cell(v);
        char ch = g.Catch switch { 0 => '•', 1 => '°', 2 => '·', _ => '+' };
        c.Stamp((int)cx, (int)cy, ch, 1f, 0, 0);
    }
}
