using System;
using System.Collections.Generic;
using Cathedral.Audio.Music;

namespace Cathedral.Audio.Voice;

/// <summary>
/// Turns what the speech model read into a mind's voice: the tape that moves its pitch, the colours
/// of its organs, and the bus every mind shares, which is what makes it a voice inside the head
/// rather than somebody in the room — the voice half breathed (part of it its own whisper) and toned
/// as the skull carries it (warmer under, less air over), a whispered double a few milliseconds
/// behind it, wide round the head, a thought-echo on either side, a small closed space, the room
/// played backwards rising into each word, and a ghost of the voice an octave down. Each layer
/// around the voice sinks while it speaks by a duck of its own and blooms in its pauses: the echo
/// almost away under the words, the whisper and the closed space kept under them. A layer heard
/// only as width is lost on one speaker, which is why the breath, the swell and the ghost are
/// there: without them a voice that its organs colour little still sounded like somebody speaking
/// in the room. Ducked, the shared bus does not level the voices it is shared by.
///
/// <para>Ported from the listening tests the voices were chosen on (the "Modus mentis voices" page),
/// minus what cost too much for a first version: the formant shift and the frequency shifter.</para>
///
/// <para>Nothing here moves a word in time except <see cref="Colour.Stutter"/>, which reports what it
/// inserted, so the text on screen can follow the voice (<see cref="VoiceClip.CharsAt"/>).</para>
/// </summary>
internal static class InnerVoice
{
    private const int Sr = VoiceDsp.Rate;

    /// <summary>
    /// The whole voice from the read phrases: <paramref name="raw"/> at <paramref name="rate"/>, read
    /// slower by the tape's speed, with <paramref name="spans"/> where each phrase lies in it.
    /// </summary>
    public static VoiceClip Render(float[] raw, int rate, List<VoiceClip.Span> spans, VoiceProfile p, string text)
    {
        double tape = Math.Pow(2, p.Semitones / 12.0);
        var x = VoiceDsp.Tape(raw, rate, tape);
        double toOut = Sr / (rate * tape);
        var timeline = new List<VoiceClip.Span>(spans.Count);
        foreach (var s in spans) timeline.Add(s with { T0 = s.T0 * toOut / Sr, T1 = s.T1 * toOut / Sr });

        VoiceDsp.Finish(x);
        var inserts = new List<(int At, int Length)>();
        foreach (var c in p.Colours)
        {
            var added = new List<(int, int)>();
            var y = Apply(x, c, p.Seed, added);
            // A colour that went wrong (a NaN anywhere silences the whole clip) is left out, not heard.
            if (Array.Exists(y, v => !float.IsFinite(v)))
            {
                Console.WriteLine($"[voice] colour {c.Kind} gave a non-finite sample; left out.");
                continue;
            }
            x = y;
            inserts.AddRange(added);
        }
        VoiceDsp.Finish(x);
        if (inserts.Count > 0) timeline = Warp(timeline, inserts);

        // Room before the first word for the swell to rise in: the words move later by as much.
        int lead = p.Swell > 0 ? (int)(Sr * LeadSeconds) : 0;
        if (lead > 0)
        {
            var padded = new float[x.Length + lead];
            Array.Copy(x, 0, padded, lead, x.Length);
            x = padded;
            double shift = lead / (double)Sr;
            for (int i = 0; i < timeline.Count; i++)
                timeline[i] = timeline[i] with { T0 = timeline[i].T0 + shift, T1 = timeline[i].T1 + shift };
        }

        var (l, r) = Bus(x, p);
        FinishStereo(ref l, ref r);
        double speechEnd = timeline.Count > 0 ? timeline[^1].T1 : x.Length / (double)Sr;
        return new VoiceClip(l, r, timeline, speechEnd, text, lead / (double)Sr);
    }

    // ── The colours ────────────────────────────────────────────────────────────

    private static float[] Apply(float[] x, VoiceColour c, uint seed, List<(int, int)> inserts)
    {
        uint s = seed ^ (uint)(c.Kind + 1) * 0x9E3779B9u;
        switch (c.Kind)
        {
            case Colour.Drive:
            {
                float d = Math.Max(0.1f, c.A), t = MathF.Tanh(d);
                var y = new float[x.Length];
                for (int i = 0; i < x.Length; i++) y[i] = MathF.Tanh(x[i] * d) / t;
                return y;
            }
            case Colour.Band: return VoiceDsp.Band(x, c.A, c.B);
            case Colour.LowPass: return VoiceDsp.LowPass(x, c.A);
            case Colour.Comb:
            {
                int d = Math.Max(1, (int)(Sr * c.A / 1000));
                var y = new float[x.Length];
                var z = new float[x.Length];
                for (int i = 0; i < x.Length; i++)
                {
                    z[i] = x[i] + c.B * (i >= d ? z[i - d] : 0);
                    y[i] = (1 - c.C) * x[i] + c.C * z[i] * (1 - c.B);
                }
                return y;
            }
            case Colour.Pulse:
            {
                var y = new float[x.Length];
                for (int i = 0; i < x.Length; i++)
                {
                    float b = MathF.Pow(Math.Max(0f, 0.5f + 0.5f * MathF.Cos(2 * MathF.PI * c.A * i / Sr)), c.C);
                    y[i] = x[i] * (1 - c.B + c.B * b);
                }
                return y;
            }
            case Colour.Wow:
            {
                var y = new float[x.Length];
                for (int i = 0; i < x.Length; i++)
                {
                    float t = i / (float)Sr;
                    float d = Sr / 1000f * (c.B * (1 + MathF.Sin(2 * MathF.PI * c.A * t)) + 0.4f * (1 + MathF.Sin(2 * MathF.PI * 7f * t)));
                    y[i] = VoiceDsp.At(x, i - d);
                }
                return y;
            }
            case Colour.Legion:
            {
                // Each copy's delay swings slowly, which bends its pitch by up to the cents asked for
                // and never lets it run ahead or fall behind: the prototype resampled each copy, and
                // over a long line the copies drifted a tenth of a second apart and blurred the words.
                var rng = new VoiceDsp.Gauss(s);
                int voices = Math.Max(1, (int)c.A);
                var y = (float[])x.Clone();
                for (int v = 0; v < voices; v++)
                {
                    float cents = c.B * (0.6f + 0.4f * rng.Uniform());
                    float rate = 0.25f + 0.35f * rng.Uniform();
                    float phase = 2 * MathF.PI * rng.Uniform();
                    float depth = cents * 0.000578f * Sr / (2 * MathF.PI * rate);
                    float baseD = Sr * (0.3f + 0.7f * rng.Uniform()) * c.C / 1000 + depth;
                    for (int i = 0; i < x.Length; i++)
                        y[i] += 0.6f * VoiceDsp.At(x, i - baseD - depth * MathF.Sin(2 * MathF.PI * rate * i / Sr + phase));
                }
                float g = 1.6f / (1 + 0.6f * voices);
                for (int i = 0; i < y.Length; i++) y[i] *= g;
                return y;
            }
            case Colour.Whisper:
            {
                var w = VoiceDsp.Whisper(x, s);
                var y = new float[x.Length];
                for (int i = 0; i < x.Length; i++) y[i] = (1 - c.A) * x[i] + c.A * w[i];
                return y;
            }
            case Colour.Creak: return Creak(x, c.A, c.B, c.C > 0, s);
            case Colour.Taps:
            {
                int d = (int)(Sr * c.A / 1000), reps = Math.Max(1, (int)c.B);
                var y = new float[x.Length + d * reps];
                Array.Copy(x, y, x.Length);
                var rep = (float[])x.Clone();
                for (int k = 1; k <= reps; k++)
                {
                    rep = VoiceDsp.Band(rep, 250, 2800);
                    for (int i = 0; i < rep.Length; i++) y[k * d + i] += c.D * c.C * rep[i];
                    for (int i = 0; i < rep.Length; i++) rep[i] *= c.C;
                }
                return y;
            }
            case Colour.Layer:
            {
                var sum = VoiceDsp.Shift(x, c.A);
                var y = new float[x.Length];
                for (int i = 0; i < x.Length; i++) y[i] = (1 - c.B * 0.5f) * x[i] + c.B * sum[i];
                return y;
            }
            case Colour.Crush:
            {
                float q = MathF.Pow(2, c.A - 1);
                int hold = Math.Max(1, (int)c.B);
                var y = new float[x.Length];
                for (int i = 0; i < x.Length; i++)
                {
                    int src = i - i % hold;
                    y[i] = MathF.Round(x[src] * q) / q;
                }
                return y;
            }
            case Colour.Hiss:
            {
                var rng = new VoiceDsp.Gauss(s);
                float level = MathF.Pow(10, c.A / 20);
                // Pink-ish: the noise through a one-pole low-pass, at the level asked for.
                var n = new float[x.Length];
                float z = 0, peak = 1e-9f;
                for (int i = 0; i < n.Length; i++) { z = 0.97f * z + 0.03f * rng.Next(); n[i] = z; peak = Math.Max(peak, Math.Abs(z)); }
                var y = new float[x.Length];
                for (int i = 0; i < x.Length; i++) y[i] = x[i] + n[i] / peak * level;
                return y;
            }
            case Colour.Stutter: return Stutter(x, c.A, c.B, c.C, Math.Max(1, (int)c.D), s, inserts);
            case Colour.Dropout:
            {
                var rng = new VoiceDsp.Gauss(s);
                int blk = Sr * 40 / 1000, f = Sr * 4 / 1000;
                var y = (float[])x.Clone();
                for (int i = 0; i + blk < x.Length; i += blk)
                {
                    if (rng.Uniform() >= c.A) continue;
                    float floor = rng.Uniform() < 0.5f ? 0.12f : 0.02f;
                    for (int k = 0; k < blk; k++)
                    {
                        float crushed = MathF.Round(y[i + k - k % 4] * 16) / 16;
                        float g = k < f ? 1 + (floor - 1) * k / f : k >= blk - f ? floor + (1 - floor) * (k - (blk - f)) / f : floor;
                        y[i + k] = (0.6f * crushed + 0.4f * y[i + k]) * g;
                    }
                }
                return y;
            }
            case Colour.Room:
            {
                var wet = Room(x, c.A, s, reverse: false);
                var y = new float[wet.Length];
                for (int i = 0; i < y.Length; i++) y[i] = (1 - c.B * 0.5f) * (i < x.Length ? x[i] : 0) + c.B * wet[i];
                return y;
            }
            case Colour.Swell:
            {
                var wet = Room(x, c.A, s, reverse: true);
                var y = new float[x.Length];
                for (int i = 0; i < y.Length; i++) y[i] = (1 - c.B * 0.4f) * x[i] + c.B * wet[i];
                return y;
            }
            case Colour.Forethought:
            {
                var w = VoiceDsp.Band(VoiceDsp.Whisper(x, s), 900, 7000);
                int d = (int)(Sr * c.A / 1000);
                var y = (float[])x.Clone();
                for (int i = 0; i + d < x.Length; i++) y[i] += c.B * w[i + d];
                return y;
            }
        }
        return x;
    }

    private static float[] Creak(float[] x, float rate, float depth, bool ends, uint seed)
    {
        var rng = new VoiceDsp.Gauss(seed);
        int n = x.Length;
        var g = new float[n];
        int w = Math.Max(3, (int)(Sr / rate * 0.45f));
        double t = 0;
        while (t < n)
        {
            int i = (int)t;
            for (int k = 0; k < w && i + k < n; k++) g[i + k] += 0.5f - 0.5f * MathF.Cos(2 * MathF.PI * k / (w - 1));
            t += Sr / rate * (1 + (rng.Uniform() * 2 - 1) * 0.35f);
        }
        for (int i = 0; i < n; i++) g[i] = Math.Min(g[i], 1f);
        var y = new float[n];
        if (!ends)
        {
            for (int i = 0; i < n; i++) y[i] = x[i] * (1 - depth + depth * g[i]);
            return y;
        }
        // Strongest where the voice fades: an envelope at 6 Hz, against its own 95th percentile.
        var env = new float[n];
        var lp = VoiceDsp.Biquad.Low(6f);
        for (int i = 0; i < n; i++) env[i] = lp.Step(Math.Abs(x[i]));
        float p95 = VoiceDsp.Percentile(env, 95) + 1e-9f;
        for (int i = 0; i < n; i++)
        {
            float e = env[i] / p95;
            float amt = depth * MathF.Pow(Math.Clamp(1f - 1.6f * e, 0f, 1f), 0.7f) + 0.25f * depth;
            y[i] = x[i] * (1 - amt + amt * g[i]);
        }
        return y;
    }

    private static float[] Stutter(float[] x, float prob, float grainLo, float grainHi, int maxRepeats, uint seed, List<(int, int)> inserts)
    {
        var rng = new VoiceDsp.Gauss(seed);
        int step = Sr * 90 / 1000;
        var outp = new List<float>(x.Length + x.Length / 8);
        for (int i = 0; i < x.Length; i += step)
        {
            int end = Math.Min(x.Length, i + step);
            for (int k = i; k < end; k++) outp.Add(x[k]);
            if (rng.Uniform() >= prob || VoiceDsp.Rms(x, i, end) <= 0.02f) continue;
            int g = (int)(Sr * (grainLo + (grainHi - grainLo) * rng.Uniform()) / 1000);
            int from = end - g >= 0 ? end - g : i;
            int len = end - from;
            int reps = 1 + (int)(rng.Uniform() * maxRepeats);
            int at = outp.Count;
            for (int r = 0; r < reps; r++)
                for (int k = 0; k < len; k++)
                    outp.Add(x[from + k] * MathF.Sqrt(Math.Max(0f, MathF.Sin(MathF.PI * k / Math.Max(1, len - 1)))));   // sin(pi) is a hair under 0
            inserts.Add((end, outp.Count - at));
        }
        return outp.ToArray();
    }

    /// <summary>The timeline moved on by what a stutter inserted: each span later by every insert before it.</summary>
    private static List<VoiceClip.Span> Warp(List<VoiceClip.Span> spans, List<(int At, int Length)> inserts)
    {
        double Move(double t)
        {
            double at = t * Sr, add = 0;
            foreach (var (a, n) in inserts) if (a <= at) add += n;
            return (at + add) / Sr;
        }
        var y = new List<VoiceClip.Span>(spans.Count);
        foreach (var s in spans) y.Add(s with { T0 = Move(s.T0), T1 = Move(s.T1) });
        return y;
    }

    /// <summary>
    /// The music's hall (<see cref="Reverb"/>) made small: a closed space at <paramref name="size"/>
    /// (0.1 a cell, 1 a nave), dark above 2.8 kHz, as loud as what went in. Reversed, the voice comes
    /// out of its own echo.
    /// </summary>
    private static float[] Room(float[] x, float size, uint seed, bool reverse)
    {
        // The prototype's room was a burst of noise decaying to -60 dB over 0.15 s + 2.6 s a unit of size.
        float t60 = 0.15f + 2.6f * Math.Clamp(size, 0.02f, 1.5f);
        int tail = (int)(Sr * t60);
        var src = new float[x.Length + tail];
        for (int i = 0; i < x.Length; i++) src[i] = reverse ? x[x.Length - 1 - i] : x[i];
        var rev = new Reverb(0.35f + 0.6f * Math.Clamp(size, 0f, 1f));
        rev.Set(t60, 2800f, 0.004f);
        var l = new float[src.Length];
        var r = new float[src.Length];
        rev.Process(src, src, l, r, src.Length);
        var wet = new float[src.Length];
        bool left = (seed & 1) == 0;
        for (int i = 0; i < wet.Length; i++) wet[i] = left ? l[i] : r[i];
        float g = VoiceDsp.Rms(x) / (VoiceDsp.Rms(wet) + 1e-9f);
        for (int i = 0; i < wet.Length; i++) wet[i] *= g;
        if (!reverse) return wet;
        var y = new float[x.Length];
        for (int i = 0; i < x.Length; i++) y[i] = wet[x.Length - 1 - i];
        return y;
    }

    // ── The bus every mind shares ──────────────────────────────────────────────

    /// <summary>Seconds of swell before a clip's first word (<see cref="VoiceClip.Lead"/>).</summary>
    private const float LeadSeconds = 0.14f;

    private static (float[] L, float[] R) Bus(float[] x, VoiceProfile p)
    {
        // A thought is half breathed: part of the voice is its own whisper, in the middle with it.
        if (p.Breath > 0)
        {
            var b = VoiceDsp.Whisper(x, p.Seed ^ 31u);
            var y = new float[x.Length];
            for (int i = 0; i < x.Length; i++) y[i] = (1 - p.Breath) * x[i] + p.Breath * b[i];
            x = y;
        }

        // Heard from inside: the skull carries the low of a voice and loses its air.
        if (p.Near > 0)
        {
            x = (float[])x.Clone();
            VoiceDsp.Biquad.LowShelf(220, Math.Min(5f, 3f * p.Near)).Run(x);
            VoiceDsp.Biquad.HighShelf(5000, -Math.Min(7f, 4f * p.Near)).Run(x);
        }

        int n = x.Length + (int)(Sr * 1.6);
        var l = new float[n];
        var r = new float[n];
        var e = p.Duck > 0 || p.WhisperDuck > 0 || p.SkullDuck > 0 || p.Swell > 0 ? VoiceDsp.Envelope(x) : null;
        float p95 = e != null ? VoiceDsp.Percentile(e, 95) + 1e-9f : 1f;

        // A whispered double, a few milliseconds behind, a different wave on each side.
        if (p.WhisperMix > 0)
        {
            var w = VoiceDsp.Band(VoiceDsp.Whisper(x, p.Seed ^ 29u), 1400, 9000);
            var wr = VoiceDsp.Decorrelate(w);
            int dl = Sr * 17 / 1000, dr = Sr * 26 / 1000;
            var bl = new float[n];
            var br = new float[n];
            for (int i = 0; i < w.Length; i++) { bl[i + dl] = p.WhisperMix * w[i]; br[i + dr] = p.WhisperMix * wr[i]; }
            Mix(l, r, bl, br, p.WhisperDuck, e, p95, x.Length);
        }

        // The thought-echo: band-passed repeats, a little apart on the two sides.
        if (p.EchoMix > 0)
        {
            var bl = new float[n];
            var br = new float[n];
            Echo(x, bl, p.EchoMs, p.EchoFeedback, p.EchoMix);
            Echo(x, br, p.EchoMsRight, p.EchoFeedback, p.EchoMix);
            Mix(l, r, bl, br, p.Duck, e, p95, x.Length);
        }

        // The skull: a small dark room, a different reflection on each side.
        if (p.SkullMix > 0)
        {
            var wl = Room(x, p.SkullSize, p.Seed ^ 40u, reverse: false);
            var wr = Room(x, p.SkullSize, p.Seed ^ 43u, reverse: false);
            var bl = new float[n];
            var br = new float[n];
            for (int i = 0; i < Math.Min(n, wl.Length); i++) { bl[i] = p.SkullMix * wl[i]; br[i] = p.SkullMix * wr[i]; }
            Mix(l, r, bl, br, p.SkullDuck, e, p95, x.Length);
        }

        // The swell: the room played backwards, rising into each word before it is said, a
        // different reflection on each side, and sunk a little under the words it rises into.
        if (p.Swell > 0)
        {
            var wl = Room(x, SwellSize, p.Seed ^ 50u, reverse: true);
            var wr = Room(x, SwellSize, p.Seed ^ 53u, reverse: true);
            var bl = new float[n];
            var br = new float[n];
            for (int i = 0; i < x.Length; i++) { bl[i] = p.Swell * wl[i]; br[i] = p.Swell * wr[i]; }
            Mix(l, r, bl, br, SwellDuck, e, p95, x.Length);
        }

        // The ghost: the voice an octave down, dark and faint, in the middle under it.
        if (p.Ghost > 0)
        {
            var g = VoiceDsp.LowPass(VoiceDsp.Shift(x, -12), 900);
            float scale = p.Ghost * VoiceDsp.Rms(x) / (VoiceDsp.Rms(g) + 1e-9f);
            for (int i = 0; i < x.Length; i++) { l[i] += scale * g[i]; r[i] += scale * g[i]; }
        }

        for (int i = 0; i < x.Length; i++) { l[i] += x[i]; r[i] += x[i]; }
        return (l, r);
    }

    /// <summary>The swell's room: long enough to rise, short enough not to blur the word before.</summary>
    private const float SwellSize = 0.12f, SwellDuck = 0.6f;

    /// <summary>
    /// Adds a layer to the bus, sunk by <paramref name="duck"/> as the voice speaks (its envelope
    /// against its own 95th percentile), and whole after the voice has ended.
    /// </summary>
    private static void Mix(float[] l, float[] r, float[] bl, float[] br, float duck, float[]? e, float p95, int voiced)
    {
        for (int i = 0; i < l.Length; i++)
        {
            float g = duck > 0 && e != null && i < voiced ? 1 - duck * Math.Clamp(e[i] / p95, 0f, 1f) : 1f;
            l[i] += g * bl[i];
            r[i] += g * br[i];
        }
    }

    /// <summary>Repeats of <paramref name="x"/> every <paramref name="ms"/>, each band-passed again and lower by the feedback.</summary>
    private static void Echo(float[] x, float[] into, float ms, float fb, float mix)
    {
        int d = Math.Max(1, (int)(Sr * ms / 1000));
        var rep = (float[])x.Clone();
        for (int k = 1; k <= 7 && k * d < into.Length; k++)
        {
            var hp = VoiceDsp.Biquad.High(320); var lp = VoiceDsp.Biquad.Low(2600);
            for (int i = 0; i < rep.Length; i++) rep[i] = lp.Step(hp.Step(rep[i])) * fb;
            int len = Math.Min(rep.Length, into.Length - k * d);
            for (int i = 0; i < len; i++) into[k * d + i] += mix * rep[i];
        }
    }

    /// <summary>Trims the silent tail, brings the middle to a loudness, a gentle limiter, peaks under 0.95.</summary>
    private static void FinishStereo(ref float[] l, ref float[] r, float targetRms = 0.11f)
    {
        int end = l.Length;
        while (end > 0 && Math.Abs(0.5f * (l[end - 1] + r[end - 1])) <= 1e-4f) end--;
        end = Math.Min(l.Length, end + Sr / 20);
        Array.Resize(ref l, end);
        Array.Resize(ref r, end);
        double s = 0;
        for (int i = 0; i < end; i++) { float m = 0.5f * (l[i] + r[i]); s += m * m; }
        float g = targetRms / ((float)Math.Sqrt(s / Math.Max(1, end)) + 1e-9f);
        float t = MathF.Tanh(1.3f), peak = 0;
        for (int i = 0; i < end; i++)
        {
            l[i] = MathF.Tanh(l[i] * g * 1.3f) / t;
            r[i] = MathF.Tanh(r[i] * g * 1.3f) / t;
            peak = Math.Max(peak, Math.Max(Math.Abs(l[i]), Math.Abs(r[i])));
        }
        if (peak > 0.95f)
            for (int i = 0; i < end; i++) { l[i] *= 0.95f / peak; r[i] *= 0.95f / peak; }
    }
}
