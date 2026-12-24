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
/// minus what cost too much for a first version: the frequency shifter. The formant shift came later, as the body (<see cref="Colour.Formant"/>).</para>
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
            // What is drawn as it happens (a stutter, a hole, a word backwards, a fault of the tape)
            // is drawn afresh each clause; with the mind's seed alone every clause caught, reversed or
            // dragged at the same places. The rest of a voice's colours are its own, the same in every clause.
            uint seed = c.Kind is Colour.Stutter or Colour.Dropout or Colour.Reverse or Colour.Wear
                ? p.Seed ^ (uint)(p.Clause + 1) * 2654435761u
                : p.Seed;
            var y = Apply(x, c, seed, added);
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
        int lead = p.Swell > 0 && p.Space == null ? (int)(Sr * LeadSeconds) : 0;
        if (lead > 0)
        {
            var padded = new float[x.Length + lead];
            Array.Copy(x, 0, padded, lead, x.Length);
            x = padded;
            double shift = lead / (double)Sr;
            for (int i = 0; i < timeline.Count; i++)
                timeline[i] = timeline[i] with { T0 = timeline[i].T0 + shift, T1 = timeline[i].T1 + shift };
        }

        // A voice outside the head (somebody of the place) stands in a room instead of the inner bus.
        var (l, r) = p.Space is { } space ? OuterVoice.Bus(x, space, p.Seed) : Bus(x, p);
        FinishStereo(ref l, ref r, p.Space is { } sp ? OuterVoice.Level(sp) : 0.11f);
        double speechEnd = timeline.Count > 0 ? timeline[^1].T1 : x.Length / (double)Sr;
        return new VoiceClip(l, r, timeline, speechEnd, text, lead / (double)Sr);
    }

    /// <summary>A phrase at <paramref name="rate"/> moved by <paramref name="semitones"/>, its length kept: a possessor's pitch.</summary>
    public static float[] Repitch(float[] y, int rate, float semitones)
    {
        var x = VoiceDsp.Tape(y, rate, 1);
        var shifted = VoiceDsp.Shift(x, semitones);
        return VoiceDsp.Tape(shifted, Sr, (double)Sr / rate) is var back && back.Length > 0 ? back : y;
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
            case Colour.Formant: return VoiceDsp.Formant(x, c.A);
            case Colour.Growl:
            {
                // The voice an octave down, its level torn by a low noise (about 40 Hz: a rattle in
                // the throat, not a tone), driven and darkened, laid under the voice at its loudness.
                var sub = VoiceDsp.Shift(x, -12);
                var rng = new VoiceDsp.Gauss(s);
                float a = 1 - MathF.Exp(-2 * MathF.PI * 40f / Sr), n = 0, nPeak = 1e-6f;
                var tear = new float[x.Length];
                for (int i = 0; i < x.Length; i++) { n += a * (rng.Next() - n); tear[i] = n; nPeak = Math.Max(nPeak, MathF.Abs(n)); }
                for (int i = 0; i < x.Length; i++)
                    sub[i] = MathF.Tanh(2.5f * sub[i] * Math.Max(0f, 1 + 0.9f * tear[i] / nPeak)) / MathF.Tanh(2.5f);
                VoiceDsp.Biquad.Low(1800).Run(sub);
                float g = c.A * VoiceDsp.Rms(x) / Math.Max(1e-6f, VoiceDsp.Rms(sub));
                var y = new float[x.Length];
                for (int i = 0; i < x.Length; i++) y[i] = x[i] + g * sub[i];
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
            case Colour.Reverse: return Reverse(x, c.A, c.B, c.C, s);
            case Colour.Chant: return Chant(x, c.A, c.B);
            case Colour.Wear: return Wear(x, c.A, c.B, s, inserts);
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

    /// <summary>
    /// Now and then a word backwards: with <paramref name="chance"/> a clip, a stretch of
    /// <paramref name="lo"/> to <paramref name="hi"/> ms where the voice is speaking, its ends moved to
    /// the quietest point near them, played in reverse with short fades. Its length is kept, so the
    /// text still follows the voice.
    /// </summary>
    private static float[] Reverse(float[] x, float chance, float lo, float hi, uint seed)
    {
        var rng = new VoiceDsp.Gauss(seed);
        if (rng.Uniform() >= chance) return x;
        var e = VoiceDsp.Envelope(x, 0.005f, 0.05f, 32);
        float p95 = VoiceDsp.Percentile(e, 95) + 1e-9f;
        int len = Math.Min((int)(Sr * (lo + (hi - lo) * rng.Uniform()) / 1000), x.Length * 6 / 10);
        int first = (int)(x.Length * 0.1), last = (int)(x.Length * 0.9) - len;
        if (last <= first) return x;
        int start = -1;
        for (int tries = 0; tries < 20 && start < 0; tries++)
        {
            int c = first + (int)((last - first) * rng.Uniform());
            if (e[c + len / 2] > 0.4f * p95) start = c;
        }
        if (start < 0) return x;
        int Quiet(int at)
        {
            int w = Sr * 50 / 1000, best = at;
            for (int k = Math.Max(0, at - w); k < Math.Min(x.Length, at + w); k++) if (e[k] < e[best]) best = k;
            return best;
        }
        int a = Quiet(start), b = Quiet(start + len);
        if (b - a < Sr / 10) return x;
        var y = (float[])x.Clone();
        int f = Sr * 8 / 1000;
        for (int k = 0; k < b - a; k++)
        {
            float g = Math.Min(1f, Math.Min(k, b - a - 1 - k) / (float)f);
            y[a + k] = g * x[b - 1 - k] + (1 - g) * x[a + k];
        }
        return y;
    }

    /// <summary>
    /// The pitch held on one note, as a cantor recites: the voice's pitch followed (an autocorrelation
    /// every 10 ms) and moved toward its own middle, keeping <paramref name="keep"/> of its movement,
    /// then falling <paramref name="cadence"/> semitones over the last of the voice, as a psalm tone
    /// closes. The moving shifter is the tape's two-tap one with a ratio that follows the pitch.
    /// </summary>
    private static float[] Chant(float[] x, float keep, float cadence)
    {
        // Followed at a quarter of the rate, under 1 kHz: a voice's pitch lies below 400 Hz and the
        // formants above only lead the tracker astray. At the full rate it cost as much as the rest
        // of the voice did; the lag between two samples is then read between them (a parabola).
        const int dec = 4;
        int rs = Sr / dec, hopX = Sr / 100;
        var lp = VoiceDsp.Band(x, 50, 1000);
        var d = new float[lp.Length / dec];
        for (int i = 0; i < d.Length; i++) d[i] = lp[i * dec];
        int hop = rs / 100, win = rs * 40 / 1000, minLag = rs / 400, maxLag = rs / 60;
        int frames = Math.Max(1, (d.Length - win) / hop);
        var f0 = new float[frames];
        var r = new double[maxLag + 2];
        float level = VoiceDsp.Rms(d);
        for (int f = 0; f < frames; f++)
        {
            int at = f * hop;
            if (VoiceDsp.Rms(d, at, at + win) < 0.25f * level) continue;
            double e0 = 0;
            for (int i = 0; i < win; i++) e0 += d[at + i] * d[at + i];
            double best = 0; int lag = 0;
            for (int l = minLag - 1; l <= maxLag + 1; l++)
            {
                double c = 0, el = 0;
                for (int i = 0; i + l < win; i++) { c += d[at + i] * d[at + i + l]; el += d[at + i + l] * d[at + i + l]; }
                r[l] = c / (Math.Sqrt(e0 * el) + 1e-12);
                if (l >= minLag && l <= maxLag && r[l] > best) { best = r[l]; lag = l; }
            }
            if (best <= 0.5 || lag == 0) continue;
            double den = r[lag - 1] - 2 * r[lag] + r[lag + 1];
            double off = den < 0 ? Math.Clamp(0.5 * (r[lag - 1] - r[lag + 1]) / den, -0.5, 0.5) : 0;
            f0[f] = (float)(rs / (lag + off));
        }
        var voiced = new List<float>();
        foreach (var v in f0) if (v > 0) voiced.Add(v);
        if (voiced.Count < 5) return x;
        voiced.Sort();
        float target = voiced[voiced.Count / 2];
        // Octave slips of the tracker pulled back toward the middle, then a running median of five.
        for (int f = 0; f < frames; f++)
            if (f0[f] > 0) { while (f0[f] > 1.6f * target) f0[f] /= 2; while (f0[f] < 0.62f * target) f0[f] *= 2; }
        var med = new float[frames];
        for (int f = 0; f < frames; f++)
        {
            var w = new List<float>();
            for (int k = Math.Max(0, f - 2); k <= Math.Min(frames - 1, f + 2); k++) if (f0[k] > 0) w.Add(f0[k]);
            if (w.Count == 0) continue;
            w.Sort(); med[f] = w[w.Count / 2];
        }
        int lastVoiced = Array.FindLastIndex(med, v => v > 0);
        int cadFrames = 40;
        var ratio = new float[frames];
        float held = 1;
        for (int f = 0; f < frames; f++)
        {
            if (med[f] > 0)
            {
                float t = target;
                int intoCad = f - (lastVoiced - cadFrames);
                if (intoCad > 0) t *= MathF.Pow(2, -cadence * Math.Min(1f, intoCad / (float)cadFrames) / 12f);
                // The pitch it would have, kept a little of its own movement: f0^keep * t^(1-keep).
                held = Math.Clamp(MathF.Pow(med[f], keep) * MathF.Pow(t, 1 - keep) / med[f], 0.75f, 1.33f);
            }
            ratio[f] = held;
        }
        // The ratio smoothed so the shifter does not click, then the two-tap shifter with it moving.
        var smooth = new float[x.Length];
        float z = ratio[0];
        for (int i = 0; i < x.Length; i++)
        {
            int f = Math.Min(frames - 1, i / hopX);
            z += 0.004f * (ratio[f] - z);
            smooth[i] = z;
        }
        int wlen = Sr * 45 / 1000;
        var y = new float[x.Length];
        double ph = 0;
        for (int i = 0; i < x.Length; i++)
        {
            ph = (ph + (1 - smooth[i]) / wlen) % 1.0;
            if (ph < 0) ph += 1;
            float sum = 0;
            for (int tap = 0; tap < 2; tap++)
            {
                double q = (ph + tap * 0.5) % 1.0;
                sum += VoiceDsp.At(x, i - q * wlen) * MathF.Sin(MathF.PI * (float)q);
            }
            y[i] = sum;
        }
        return y;
    }

    /// <summary>
    /// A worn tape's faults, after the soundtrack's (<see cref="Cathedral.Audio.Music.Wear"/>), stronger
    /// for a voice and without its skip, which is a broken mind's catch: with <paramref name="chance"/>
    /// a clip, a warble (the pitch wobbling up to a semitone for half a second or more) or a drag (the
    /// tape catching: slower and lower for a moment, then back). A drag lengthens the voice, and says
    /// where, so the text follows.
    /// </summary>
    private static float[] Wear(float[] x, float chance, float depth, uint seed, List<(int, int)> inserts)
    {
        var rng = new VoiceDsp.Gauss(seed);
        if (rng.Uniform() >= chance || x.Length < Sr * 6 / 10) return x;
        bool drag = rng.Uniform() < 0.5f;
        int len = (int)(Sr * (drag ? 0.5f + 0.3f * rng.Uniform() : 0.6f + 0.4f * rng.Uniform()));
        len = Math.Min(len, x.Length * 85 / 100);
        int start = (int)((x.Length - len) * (0.15f + 0.6f * rng.Uniform()));
        if (!drag)
        {
            var y = (float[])x.Clone();
            float rate = 5f + 2f * rng.Uniform();
            // A delay swinging by d makes a pitch swing of d * 2pi * rate: a semitone at depth 1.
            float d = depth * 0.06f * Sr / (2 * MathF.PI * rate);
            for (int k = 0; k < len; k++)
            {
                float env = MathF.Sin(MathF.PI * k / len);
                y[start + k] = VoiceDsp.At(x, start + k - d * env * (1 + MathF.Sin(2 * MathF.PI * rate * k / Sr)));
            }
            return y;
        }
        var outp = new List<float>(x.Length + len);
        for (int i = 0; i < start; i++) outp.Add(x[i]);
        double pos = start;
        float sag = 1 - depth * 0.2f;   // three and a half semitones at depth 1
        while (pos < start + len)
        {
            double u = (pos - start) / len;
            // Catches fast, recovers slowly, as the soundtrack's drag.
            double r = u < 0.25 ? 1 - (1 - sag) * u / 0.25 : sag + (1 - sag) * Math.Pow((u - 0.25) / 0.75, 1.5);
            outp.Add(VoiceDsp.At(x, pos));
            pos += r;
        }
        int added = outp.Count - len - start;
        for (int i = start + len; i < x.Length; i++) outp.Add(x[i]);
        if (added > 0) inserts.Add((start, added));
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
