using System;
using System.Collections.Generic;

namespace Cathedral.Audio.Voice;

/// <summary>
/// The small filters the voice is shaped with, offline, a whole clip at a time. Not the music's
/// (<see cref="Music.Svf"/>, <see cref="Music.Reverb"/>): those run a block at a time on the audio
/// thread and keep state for it; a voice is rendered once, on a worker, before it is played.
/// </summary>
internal static class VoiceDsp
{
    public const int Rate = 32000;

    /// <summary>A biquad (RBJ cookbook), run in place over a whole buffer.</summary>
    public struct Biquad
    {
        private float _b0, _b1, _b2, _a1, _a2, _z1, _z2;

        public static Biquad Low(float hz, float q = 0.7071f) => Make(hz, q, low: true);
        public static Biquad High(float hz, float q = 0.7071f) => Make(hz, q, low: false);

        /// <summary>A shelf (slope 1): everything under <paramref name="hz"/> raised or lowered by <paramref name="db"/>.</summary>
        public static Biquad LowShelf(float hz, float db) => Shelf(hz, db, low: true);

        /// <summary>A shelf (slope 1): everything over <paramref name="hz"/> raised or lowered by <paramref name="db"/>.</summary>
        public static Biquad HighShelf(float hz, float db) => Shelf(hz, db, low: false);

        /// <summary>A peak (RBJ): <paramref name="db"/> at <paramref name="hz"/>, as wide as <paramref name="q"/> says.</summary>
        public static Biquad Peak(float hz, float db, float q)
        {
            double A = Math.Pow(10, db / 40.0);
            double w = 2 * Math.PI * Math.Clamp(hz, 10f, Rate * 0.49f) / Rate;
            double cos = Math.Cos(w), alpha = Math.Sin(w) / (2 * q);
            double a0 = 1 + alpha / A;
            return new Biquad
            {
                _b0 = (float)((1 + alpha * A) / a0), _b1 = (float)(-2 * cos / a0), _b2 = (float)((1 - alpha * A) / a0),
                _a1 = (float)(-2 * cos / a0), _a2 = (float)((1 - alpha / A) / a0),
            };
        }

        private static Biquad Shelf(float hz, float db, bool low)
        {
            double A = Math.Pow(10, db / 40.0);
            double w = 2 * Math.PI * Math.Clamp(hz, 10f, Rate * 0.49f) / Rate;
            double cos = Math.Cos(w), alpha = Math.Sin(w) / 2 * Math.Sqrt(2), sq = 2 * Math.Sqrt(A) * alpha;
            double s = low ? 1 : -1;   // the high shelf is the low one with the cosine's sign turned
            double b0 = A * ((A + 1) - s * (A - 1) * cos + sq);
            double b1 = s * 2 * A * ((A - 1) - s * (A + 1) * cos);
            double b2 = A * ((A + 1) - s * (A - 1) * cos - sq);
            double a0 = (A + 1) + s * (A - 1) * cos + sq;
            double a1 = -s * 2 * ((A - 1) + s * (A + 1) * cos);
            double a2 = (A + 1) + s * (A - 1) * cos - sq;
            return new Biquad
            {
                _b0 = (float)(b0 / a0), _b1 = (float)(b1 / a0), _b2 = (float)(b2 / a0),
                _a1 = (float)(a1 / a0), _a2 = (float)(a2 / a0),
            };
        }

        private static Biquad Make(float hz, float q, bool low)
        {
            double w = 2 * Math.PI * Math.Clamp(hz, 10f, Rate * 0.49f) / Rate;
            double cos = Math.Cos(w), alpha = Math.Sin(w) / (2 * q);
            double a0 = 1 + alpha;
            double b0 = low ? (1 - cos) / 2 : (1 + cos) / 2;
            double b1 = low ? 1 - cos : -(1 + cos);
            return new Biquad
            {
                _b0 = (float)(b0 / a0), _b1 = (float)(b1 / a0), _b2 = (float)(b0 / a0),
                _a1 = (float)(-2 * cos / a0), _a2 = (float)((1 - alpha) / a0),
            };
        }

        public float Step(float x)
        {
            float y = _b0 * x + _z1;
            _z1 = _b1 * x - _a1 * y + _z2;
            _z2 = _b2 * x - _a2 * y;
            return y;
        }

        public void Run(float[] x) { for (int i = 0; i < x.Length; i++) x[i] = Step(x[i]); }
    }

    /// <summary>A fourth-order Butterworth band (two sections at each edge), in place.</summary>
    public static float[] Band(float[] x, float lo, float hi)
    {
        var y = (float[])x.Clone();
        Biquad.High(lo, 0.5412f).Run(y); Biquad.High(lo, 1.3066f).Run(y);
        Biquad.Low(hi, 0.5412f).Run(y); Biquad.Low(hi, 1.3066f).Run(y);
        return y;
    }

    /// <summary>A second-order low-pass, in place.</summary>
    public static float[] LowPass(float[] x, float hz)
    {
        var y = (float[])x.Clone();
        Biquad.Low(hz).Run(y);
        return y;
    }

    /// <summary>
    /// The same sound with its phases scattered (three Schroeder all-passes, a few milliseconds each):
    /// as loud and as coloured, but no longer the same wave, so the two sides of a layer built from
    /// one source are heard round the head and not as one point between the ears.
    /// </summary>
    public static float[] Decorrelate(float[] x, float g = 0.6f)
    {
        var y = (float[])x.Clone();
        foreach (float ms in new[] { 2.9f, 4.3f, 6.1f })
        {
            int d = Math.Max(1, (int)(Rate * ms / 1000));
            var src = (float[])y.Clone();
            for (int i = 0; i < y.Length; i++)
                y[i] = -g * src[i] + (i >= d ? src[i - d] + g * y[i - d] : 0f);
        }
        return y;
    }

    /// <summary>
    /// <paramref name="x"/> moved by <paramref name="semitones"/> and as long as it was: two taps
    /// sliding along a 60 ms delay, each faded in and out as it wraps. Rough, which a layer under a
    /// voice wants.
    /// </summary>
    public static float[] Shift(float[] x, float semitones)
    {
        double ratio = Math.Pow(2, semitones / 12.0);
        int w = Rate * 60 / 1000;
        var y = new float[x.Length];
        for (int i = 0; i < x.Length; i++)
        {
            double ph = ((1 - ratio) * i / w) % 1.0;
            if (ph < 0) ph += 1;
            float sum = 0;
            for (int tap = 0; tap < 2; tap++)
            {
                double q = (ph + tap * 0.5) % 1.0;
                sum += At(x, i - q * w) * MathF.Sin(MathF.PI * (float)q);
            }
            y[i] = sum;
        }
        return y;
    }

    public static float Rms(float[] x, int from = 0, int to = -1)
    {
        if (to < 0) to = x.Length;
        double s = 0;
        for (int i = from; i < to; i++) s += x[i] * x[i];
        return to > from ? (float)Math.Sqrt(s / (to - from)) : 0f;
    }

    /// <summary>
    /// Reads <paramref name="x"/> at a fractional position, four-point Hermite: the resampler of the
    /// tape (a pitch is a speed) and of the delays that move.
    /// </summary>
    public static float At(float[] x, double pos)
    {
        int i = (int)Math.Floor(pos);
        float t = (float)(pos - i);
        float xm1 = Get(x, i - 1), x0 = Get(x, i), x1 = Get(x, i + 1), x2 = Get(x, i + 2);
        float c1 = 0.5f * (x1 - xm1);
        float c2 = xm1 - 2.5f * x0 + 2f * x1 - 0.5f * x2;
        float c3 = 0.5f * (x2 - xm1) + 1.5f * (x0 - x1);
        return ((c3 * t + c2) * t + c1) * t + x0;
    }

    private static float Get(float[] x, int i) => (uint)i < (uint)x.Length ? x[i] : 0f;

    /// <summary>
    /// The tape: <paramref name="x"/>, recorded at <paramref name="rate"/>, played at
    /// <paramref name="speed"/> times its speed and taken at <see cref="Rate"/>. Pitch and pace move
    /// together, as they do on a tape; the synthesiser is asked for the voice slower by as much, so
    /// only the pitch is left moved.
    /// </summary>
    public static float[] Tape(float[] x, int rate, double speed)
    {
        double step = rate * speed / Rate;
        int n = (int)(x.Length / step);
        var y = new float[n];
        // Downward, the source holds more than the output can: a low-pass at the new Nyquist first.
        if (step > 1.0)
        {
            x = (float[])x.Clone();
            float hz = (float)(rate / step * 0.45);
            Biquad.Low(hz, 0.5412f).Run(x); Biquad.Low(hz, 1.3066f).Run(x);
        }
        for (int j = 0; j < n; j++) y[j] = At(x, j * step);
        return y;
    }

    /// <summary>
    /// Mono, centred, to a loudness and under a gentle limiter: what every voice is brought to before
    /// and after its colours, so a colour that adds or takes away level does not move the voice.
    /// </summary>
    public static void Finish(float[] y, float targetRms = 0.11f)
    {
        if (y.Length == 0) return;
        double mean = 0;
        foreach (var v in y) mean += v;
        mean /= y.Length;
        for (int i = 0; i < y.Length; i++) y[i] -= (float)mean;
        float g = targetRms / (Rms(y) + 1e-9f);
        float t = MathF.Tanh(1.3f);
        float peak = 0;
        for (int i = 0; i < y.Length; i++) { y[i] = MathF.Tanh(y[i] * g * 1.3f) / t; peak = Math.Max(peak, Math.Abs(y[i])); }
        if (peak > 0.95f) for (int i = 0; i < y.Length; i++) y[i] *= 0.95f / peak;
    }

    /// <summary>
    /// The voice with its pitch taken out: white noise shaped, frame by frame, by the voice's own
    /// vocal tract (linear prediction, order a millisecond's samples and four). A whisper of the same
    /// words, which is what lies under every mind's voice.
    /// </summary>
    public static float[] Whisper(float[] x, uint seed)
    {
        const float pre = 0.95f;
        int order = Rate / 1000 + 4, n = Rate * 30 / 1000, hop = Rate / 100;
        var win = new float[n];
        double winEnergy = 0;
        for (int i = 0; i < n; i++) { win[i] = 0.5f - 0.5f * MathF.Cos(2 * MathF.PI * i / (n - 1)); winEnergy += win[i] * win[i]; }
        var xe = new float[x.Length];
        for (int i = 0; i < x.Length; i++) xe[i] = x[i] - (i > 0 ? pre * x[i - 1] : 0);
        var outp = new float[x.Length + n];
        var norm = new float[x.Length + n];
        var exc = new float[x.Length + n];
        var rng = new Gauss(seed);
        for (int i = 0; i < exc.Length; i++) exc[i] = rng.Next();
        var s = new float[n];
        var r = new double[order + 1];
        var a = new double[order + 1];
        var tmp = new double[order + 1];
        var mem = new double[order];
        for (int i = 0; i + n < x.Length; i += hop)
        {
            for (int k = 0; k < n; k++) s[k] = xe[i + k] * win[k];
            for (int lag = 0; lag <= order; lag++)
            {
                double acc = 0;
                for (int k = lag; k < n; k++) acc += s[k] * s[k - lag];
                r[lag] = acc;
            }
            if (r[0] < 1e-7) continue;
            r[0] *= 1.0001;
            double err = Levinson(r, a, tmp, order);
            double g = Math.Sqrt(Math.Max(err, 1e-12) / winEnergy);
            // y = g / A(z) over this frame's noise, from rest, as lfilter does.
            Array.Clear(mem);
            for (int k = 0; k < n; k++)
            {
                double y = g * exc[i + k];
                for (int j = 1; j <= order; j++) y -= a[j] * (k - j >= 0 ? mem[(k - j) % order] : 0);
                mem[k % order] = y;
                outp[i + k] += (float)y * win[k];
                norm[i + k] += win[k] * win[k];
            }
        }
        var w = new float[x.Length];
        float prev = 0;
        for (int i = 0; i < x.Length; i++)
        {
            float v = outp[i] / Math.Max(norm[i], 1e-3f);
            prev = v + pre * prev;        // de-emphasis
            w[i] = prev;
        }
        w = Band(w, 250, 9000);
        float scale = Rms(x) / (Rms(w) + 1e-9f);
        for (int i = 0; i < w.Length; i++) w[i] *= scale;
        return w;
    }

    /// <summary>Levinson-Durbin: the predictor <paramref name="a"/> (a[0] = 1) and the residual energy.</summary>
    private static double Levinson(double[] r, double[] a, double[] tmp, int order)
    {
        Array.Clear(a);
        a[0] = 1;
        double err = r[0];
        for (int i = 1; i <= order; i++)
        {
            double acc = r[i];
            for (int j = 1; j < i; j++) acc += a[j] * r[i - j];
            double k = -acc / err;
            Array.Copy(a, tmp, i);
            for (int j = 1; j < i; j++) a[j] = tmp[j] + k * tmp[i - j];
            a[i] = k;
            err *= 1 - k * k;
            if (err <= 0) { err = 1e-12; break; }
        }
        return err;
    }

    /// <summary>A peak follower, attack 10 ms and release 250 ms, read a hop at a time.</summary>
    public static float[] Envelope(float[] x, float att = 0.01f, float rel = 0.25f, int hop = 64)
    {
        var e = new float[x.Length];
        float ah = MathF.Exp(-hop / (att * Rate)), rh = MathF.Exp(-hop / (rel * Rate));
        float v = 0;
        for (int i = 0; i < x.Length; i += hop)
        {
            float pk = 0;
            int end = Math.Min(x.Length, i + hop);
            for (int k = i; k < end; k++) pk = Math.Max(pk, Math.Abs(x[k]));
            v = pk > v ? ah * v + (1 - ah) * pk : rh * v + (1 - rh) * pk;
            for (int k = i; k < end; k++) e[k] = v;
        }
        return e;
    }

    public static float Percentile(float[] x, float p)
    {
        if (x.Length == 0) return 0;
        var c = (float[])x.Clone();
        Array.Sort(c);
        return c[Math.Clamp((int)(p / 100f * (c.Length - 1)), 0, c.Length - 1)];
    }

    /// <summary>
    /// <paramref name="x"/> with its formants moved by <paramref name="ratio"/> and its pitch where it
    /// was: the size of the head and not the note. Above 1 a smaller head (a child, an insect), under
    /// 1 a bigger one (a giant). Each frame's spectral envelope (the log spectrum, its cepstrum cut
    /// under the pitch's quefrency) is read again stretched, and the frame is weighed by the stretched
    /// envelope over its own; the phases are left as they were, so nothing moves in time.
    /// </summary>
    public static float[] Formant(float[] x, float ratio)
    {
        if (MathF.Abs(ratio - 1) < 1e-3f || x.Length == 0) return (float[])x.Clone();
        const int n = FormantFrame, hop = n / 4, half = n / 2;
        var win = new float[n];
        for (int i = 0; i < n; i++) win[i] = 0.5f - 0.5f * MathF.Cos(2 * MathF.PI * i / n);
        int len = x.Length + 2 * n;
        var pad = new float[len];
        Array.Copy(x, 0, pad, n, x.Length);
        var outp = new float[len];
        var norm = new float[len];
        var re = new double[n]; var im = new double[n];
        var cr = new double[n]; var ci = new double[n];
        var env = new double[half + 1]; var gain = new double[half + 1];
        for (int at = 0; at + n <= len; at += hop)
        {
            for (int i = 0; i < n; i++) { re[i] = pad[at + i] * win[i]; im[i] = 0; }
            Fft(re, im, false);
            // The cepstrum of the log magnitude, liftered: the smooth envelope under the harmonics.
            for (int i = 0; i < n; i++) { cr[i] = Math.Log(Math.Sqrt(re[i] * re[i] + im[i] * im[i]) + 1e-9); ci[i] = 0; }
            Fft(cr, ci, true);
            for (int i = FormantLifter; i < n - FormantLifter + 1; i++) { cr[i] = 0; ci[i] = 0; }
            Fft(cr, ci, false);
            for (int k = 0; k <= half; k++) env[k] = cr[k];
            for (int k = 0; k <= half; k++)
            {
                double src = k / ratio;
                double e;
                if (src >= half) e = env[half] - 4.6; // past the top: what moved out leaves the floor, -40 dB
                else { int i0 = (int)src; double t = src - i0; e = env[i0] * (1 - t) + env[i0 + 1] * t; }
                // Never more than +6 dB a bin: a smaller head reads the band's top from where little
                // was, and at +12 dB the hiss there was raised with it and the words lost their edges.
                gain[k] = Math.Exp(Math.Min(e - env[k], 0.69));
            }
            for (int k = 0; k <= half; k++) { re[k] *= gain[k]; im[k] *= gain[k]; }
            for (int k = 1; k < half; k++) { re[n - k] = re[k]; im[n - k] = -im[k]; }
            Fft(re, im, true);
            for (int i = 0; i < n; i++) { outp[at + i] += (float)re[i] * win[i]; norm[at + i] += win[i] * win[i]; }
        }
        var y = new float[x.Length];
        for (int i = 0; i < x.Length; i++) y[i] = outp[i + n] / Math.Max(norm[i + n], 1e-3f);
        return y;
    }

    /// <summary>The formant shift's frame (32 ms) and the quefrency it cuts at (1.5 ms, well under any voice's period).</summary>
    private const int FormantFrame = 1024, FormantLifter = 48;

    /// <summary>In-place radix-2 FFT of a power-of-two length; the inverse is scaled by 1/n.</summary>
    public static void Fft(double[] re, double[] im, bool inverse)
    {
        int n = re.Length;
        for (int i = 1, j = 0; i < n; i++)
        {
            int bit = n >> 1;
            for (; (j & bit) != 0; bit >>= 1) j ^= bit;
            j ^= bit;
            if (i < j) { (re[i], re[j]) = (re[j], re[i]); (im[i], im[j]) = (im[j], im[i]); }
        }
        for (int size = 2; size <= n; size <<= 1)
        {
            double ang = 2 * Math.PI / size * (inverse ? 1 : -1);
            double wr = Math.Cos(ang), wi = Math.Sin(ang);
            for (int s = 0; s < n; s += size)
            {
                double cr = 1, ci = 0;
                for (int k = 0; k < size / 2; k++)
                {
                    int a = s + k, b = a + size / 2;
                    double tr = re[b] * cr - im[b] * ci, ti = re[b] * ci + im[b] * cr;
                    re[b] = re[a] - tr; im[b] = im[a] - ti;
                    re[a] += tr; im[a] += ti;
                    double ncr = cr * wr - ci * wi; ci = cr * wi + ci * wr; cr = ncr;
                }
            }
        }
        if (inverse) for (int i = 0; i < n; i++) { re[i] /= n; im[i] /= n; }
    }

    /// <summary>Gaussian noise from a seed (Box-Muller over xorshift): a voice's effects are the same every time.</summary>
    public struct Gauss
    {
        private uint _s;
        private float _spare;
        private bool _has;

        public Gauss(uint seed) { _s = seed * 2654435761u | 1u; _spare = 0; _has = false; }

        public float Uniform()
        {
            _s ^= _s << 13; _s ^= _s >> 17; _s ^= _s << 5;
            return ((_s >> 8) + 0.5f) * (1f / 16777216f);
        }

        public float Next()
        {
            if (_has) { _has = false; return _spare; }
            float u = Uniform(), v = Uniform();
            float m = MathF.Sqrt(-2f * MathF.Log(u));
            _spare = m * MathF.Sin(2 * MathF.PI * v);
            _has = true;
            return m * MathF.Cos(2 * MathF.PI * v);
        }
    }
}
