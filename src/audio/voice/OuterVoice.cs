using System;
using Cathedral.Audio.Music;

namespace Cathedral.Audio.Voice;

/// <summary>
/// Where a voice heard OUTSIDE the head stands: somebody of the place speaking, not a mind. The
/// opposite of the inner bus in every respect: placed to one side and not in the middle, the room
/// round it never ducked (a real room does not hold its breath while somebody speaks), the warmth a
/// voice has close to the ear taken off, and the air between taking its top.
/// </summary>
/// <param name="Distance">0 at arm's length, 1 across a hall: less of the voice and more of the room,
/// a later room, the top taken by the air.</param>
/// <param name="Cold">0 warm, 1 cold: the low and the low middle taken off, the room harder and brighter.</param>
/// <param name="Room">The room's size, 0.1 a cell to 1 a nave.</param>
/// <param name="Side">-1 to the left, +1 to the right, 0 in front.</param>
/// <param name="Presence">dB the voice's middle (about 2.5 kHz) is lifted by, which is what keeps a far voice's words.</param>
public sealed record VoiceSpace(float Distance, float Cold, float Room, float Side, float Presence = 2f);

/// <summary>
/// The bus of a voice outside the head (<see cref="VoiceSpace"/>), in place of the inner bus
/// (<see cref="InnerVoice"/>). Tried on a proposals page against a colder room, a further one and
/// one that followed the affinity; the developer chose a few steps away in a plain room, slightly
/// cool (<c>NpcVoices.Stranger</c>), the clearest of the four: a recogniser heard 0.82 of the words
/// against 0.87 read dry.
/// </summary>
internal static class OuterVoice
{
    private const int Sr = VoiceDsp.Rate;

    /// <summary>
    /// The voice <paramref name="x"/> (mono, at <see cref="VoiceDsp.Rate"/>) heard where
    /// <paramref name="s"/> puts it: a stereo pair as long as the voice and the room's tail after it.
    /// <paramref name="seed"/> places the first reflections, the same for the same voice every time.
    /// </summary>
    public static (float[] L, float[] R) Bus(float[] x, VoiceSpace s, uint seed)
    {
        float dist = Math.Clamp(s.Distance, 0f, 1f), cold = Math.Clamp(s.Cold, 0f, 1f);
        x = (float[])x.Clone();

        // The tone of a voice heard from a step or more away: no proximity, the low middle thinner
        // the colder, the middle lifted for the words, the top lost to the air.
        VoiceDsp.Biquad.High(80 + 90 * cold, 0.6f).Run(x);
        VoiceDsp.Biquad.Peak(330, -1.5f - 4.5f * cold, 0.8f).Run(x);
        if (s.Presence != 0) VoiceDsp.Biquad.Peak(2600, s.Presence, 0.9f).Run(x);
        float air = 12500f * MathF.Pow(4300f / 12500f, dist);
        VoiceDsp.Biquad.Low(air, 0.6f).Run(x);
        VoiceDsp.Biquad.Low(air * 1.25f, 0.6f).Run(x);

        int n = x.Length + (int)(Sr * (0.5f + 2.2f * s.Room));
        var l = new float[n];
        var r = new float[n];

        // The voice itself: placed by a difference of level and of time between the ears.
        float side = Math.Clamp(s.Side, -1f, 1f);
        float near = 1f, far = 1f - 0.32f * MathF.Abs(side);
        int itd = (int)(Sr * 0.00035f * MathF.Abs(side));
        float gl = side <= 0 ? near : far, gr = side <= 0 ? far : near;
        int dl = side > 0 ? itd : 0, dr = side < 0 ? itd : 0;
        float direct = 1f - 0.3f * dist;
        for (int i = 0; i < x.Length; i++) { l[i + dl] += direct * gl * x[i]; r[i + dr] += direct * gr * x[i]; }

        // The first reflections: the walls and the floor, a few milliseconds behind and each a
        // little darker; different on each side, so the room is round the voice and not on it.
        float erMix = 0.14f + 0.14f * cold + 0.10f * dist;
        var rng = new VoiceDsp.Gauss(seed ^ 0x5EEDu);
        var dark = VoiceDsp.LowPass(x, 5200f - 2000f * (1 - cold));
        for (int k = 0; k < 6; k++)
        {
            float ms = 4f + 7f * k * (0.6f + 0.8f * s.Room) + rng.Uniform() * 3f;
            float g = erMix * MathF.Pow(0.78f, k) * (k % 2 == 0 ? 1f : -1f);
            int d = (int)(Sr * ms / 1000);
            var into = rng.Uniform() < 0.5f ? l : r;
            for (int i = 0; i < dark.Length && i + d < n; i++) into[i + d] += g * dark[i];
        }

        // The room: later the further, brighter and longer the colder (stone), sunk a little under
        // the words (at full, a far voice lost three words in five) and whole between them.
        float t60 = 0.22f + 1.1f * s.Room + 0.25f * cold;
        float pre = 0.006f + 0.03f * dist;
        var rev = new Reverb(0.35f + 0.6f * Math.Clamp(s.Room, 0f, 1f));
        rev.Set(t60, 2600f + 3200f * cold, pre);
        var src = new float[n];
        Array.Copy(x, src, x.Length);
        var wl = new float[n];
        var wr = new float[n];
        rev.Process(src, src, wl, wr, n);
        float tailMix = 0.08f + 0.24f * dist + 0.05f * cold;
        float g0 = tailMix * VoiceDsp.Rms(x) / (0.5f * (VoiceDsp.Rms(wl) + VoiceDsp.Rms(wr)) + 1e-9f);
        var e = VoiceDsp.Envelope(x);
        float p95 = VoiceDsp.Percentile(e, 95) + 1e-9f;
        for (int i = 0; i < n; i++)
        {
            float g = i < x.Length ? 1 - TailDuck * Math.Clamp(e[i] / p95, 0f, 1f) : 1f;
            l[i] += g * g0 * wl[i]; r[i] += g * g0 * wr[i];
        }
        return (l, r);
    }

    /// <summary>How far the room's tail sinks while a word is said.</summary>
    private const float TailDuck = 0.45f;

    /// <summary>The loudness a voice is brought to: a far voice is a little quieter.</summary>
    public static float Level(VoiceSpace s) => 0.11f * (1f - 0.22f * Math.Clamp(s.Distance, 0f, 1f));
}
