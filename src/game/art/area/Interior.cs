#nullable disable
namespace Cathedral.Game.AreaArt;

public static class Interior
{
    public static readonly string[] PlasterRamp = { " ", " ", ".", "·", ":", "∙", ";" };
    public static readonly string[] WoodRamp = { " ", ".", "-", "=", "≡", "▬" };
    public static readonly string[] ClothRamp = { " ", ".", ":", "-", "~", "≈", "=" };

    /// <summary>Courses of brick drawn as an ASCII artist would: |___|___| staggered, one course a row.</summary>
    public static void Brick(Canvas c, byte brick, byte mortar, Func<float, float, bool> where, Func<float, float, float> lum, float yT, float pT, float courseH = 1f, float brickW = 4f)
    {
        c.Paint((float x, float y, ref Px p) =>
        {
            if (!where(x, y)) return;
            float l = lum(x, y);
            int course = (int)MathF.Floor(y / courseH);
            float b = c.N.H((int)((x + (course & 1) * brickW * 0.5f) / brickW), course);
            p.M = brick; p.L = l * (0.75f + 0.4f * b); p.Y = yT; p.P = pT;
        });
        int bw = (int)brickW;
        for (int cy = 0; cy < c.H; cy++)
            for (int cx = 0; cx < c.W; cx++)
            {
                if (!where(cx + 0.5f, cy + 0.5f)) continue;
                int off = (cy & 1) * bw / 2;
                bool joint = (cx + off) % bw == 0;
                // The patch's ragged edge loses its mortar first, as old plaster does.
                if (!where(cx - 0.5f, cy + 0.5f) || !where(cx + 1.5f, cy + 0.5f)) continue;
                c.StampLit(brick, cx, cy, joint ? '|' : '_', joint ? 0.55f : 0.45f, yT, pT);
            }
    }

    /// <summary>Floor boards in one-point perspective below floorY.</summary>
    public static void Boards(Canvas c, byte board, byte seam, float floorY, float vpx, float vpy, float gap, Func<float, float, float> lum, float yT, float pT)
    {
        c.Paint((float x, float y, ref Px p) =>
        {
            if (y < floorY) return;
            float u = (x - vpx) / (y - vpy) * gap;
            float f = u - MathF.Floor(u);
            float z = 1 / (y - vpy) * 30;
            float jointZ = z * 0.5f + MathF.Floor(u) * 0.37f;
            bool end = (jointZ - MathF.Floor(jointZ)) < 0.04f;
            bool line = f < 0.06f * (1 + (y - floorY) * 0.05f) || end;
            float grain = c.N.Fbm(u * 3, z * 0.8f, 3);
            p.M = line ? seam : board; p.L = lum(x, y) * (line ? 0.4f : 0.75f + 0.45f * grain); p.Y = yT; p.P = pT;
        }, 0, floorY, c.W, c.H);
    }
}
