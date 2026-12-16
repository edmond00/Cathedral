"""The speaker space: where, in the voice model's table of 904 speakers, a voice gets lower or higher,
darker or brighter, slower or faster, flatter or livelier, firmer or breathier.

Every mind is read by a speaker of its own, written into that table (MindVoiceDesign.cs): a real
speaker near the voice its persona asks for, moved the rest of the way along these five directions.
This tool finds the directions and writes them into src/game/narrative/voice/SpeakerSpace.cs.

    python tools/voice/speaker_space.py survey        # every speaker read and measured (slow: ~40 min on 4 cores)
    python tools/voice/speaker_space.py fit           # the directions, from the survey; prints how well they predict
    python tools/voice/speaker_space.py emit          # fits, and writes SpeakerSpace.cs

Needs models/voice/ (tools/voice/fetch_voice.ps1 or tools/linux/fetch-assets.sh --voice) and
`pip install numpy onnx` (fit, emit), plus `piper-tts pyworld` for the survey.

What each trait is, as the survey measures it on lines the speaker reads:
  f0        median pitch (Hz), fitted on its log
  centroid  spectral centroid (Hz): dark to bright
  dur       how long two fixed lines take (s): fast to slow
  range     standard deviation of the pitch in semitones: flat to lively
  breath    spectral flatness 1-4 kHz in voiced frames: firm to breathy

Piper reads a line a little differently each time (the noise the game reads with is random), so a
survey made again differs from this one by a few tenths of a second in pace and a little in the
rest; the pitch and brightness, read at the model's quieter settings, come back nearly the same.

The fit is a ridge regression (lambda 30) of each trait, standardised over the 904 speakers, on the
centred table. Held out (trained on 700, tested on 204) it predicted f0 at r 0.99, centroid 0.91,
breath 0.85, range 0.79, dur 0.69. A direction is the regression's weights made unit; its gain is
their length: how many standard deviations of the trait one unit of movement buys.
"""
import json, sys
from pathlib import Path
import numpy as np

ROOT = Path(__file__).resolve().parents[2]
MODEL = ROOT / 'models/voice/en_US-libritts_r-medium.onnx'
SURVEY = Path(__file__).with_name('speaker_survey.json')
OUT = ROOT / 'src/game/narrative/voice/SpeakerSpace.cs'
TRAITS = ['f0', 'centroid', 'dur', 'range', 'breath']
LAMBDA = 30.0


def table():
    import onnx
    m = onnx.load(str(MODEL))
    w = [i for i in m.graph.initializer if i.name == 'emb_g.weight'][0]
    return np.frombuffer(w.raw_data, np.float32).reshape(tuple(w.dims)).astype(np.float64)


# ---------------------------------------------------------------- survey

SCREEN = "The stone remembers what the river forgot, and it will not forgive."
LINES = ["Keep the purse closed until he blinks, and watch the door behind him.",
         "The water has gone still under the bridge. Something waits beneath it, and it is patient."]


def _f0_centroid(x, sr):
    n, h = int(0.04 * sr), int(0.01 * sr)
    f0s, cents = [], []
    rms_all = np.sqrt(np.mean(x ** 2)) + 1e-9
    freqs, win = np.fft.rfftfreq(n, 1 / sr), np.hanning(n)
    lo, hi = int(sr / 400), int(sr / 55)
    for i in range(0, len(x) - n, h):
        s = x[i:i + n]
        if np.sqrt(np.mean(s ** 2)) < 0.5 * rms_all:
            continue
        s = s - s.mean()
        ac = np.correlate(s, s, 'full')[n - 1:]
        if ac[0] <= 0:
            continue
        ac = ac / ac[0]
        k = lo + int(np.argmax(ac[lo:hi]))
        if ac[k] > 0.45:
            f0s.append(sr / k)
        mag = np.abs(np.fft.rfft(s * win))
        cents.append(float(np.sum(freqs * mag) / (np.sum(mag) + 1e-9)))
    return float(np.median(f0s)) if f0s else 0.0, float(np.median(cents)) if cents else 0.0


def _range_breath(y, sr):
    import pyworld as pw
    x = y.astype(np.float64)
    f, t = pw.dio(x, sr, f0_floor=50, f0_ceil=450, frame_period=10)
    f = pw.stonemask(x, f, t, sr)
    v = f > 0
    st = 12 * np.log2(f[v] / np.median(f[v])) if v.sum() > 10 else np.zeros(1)
    hop, n = int(sr * 0.01), 1024
    fr = np.fft.rfftfreq(n, 1 / sr)
    band = (fr > 1000) & (fr < 4000)
    flats = []
    for i in np.nonzero(v)[0]:
        s = int(i * hop)
        seg = x[s:s + n]
        if len(seg) < n:
            break
        p = np.abs(np.fft.rfft(seg * np.hanning(n)))[band] ** 2 + 1e-12
        flats.append(np.exp(np.mean(np.log(p))) / np.mean(p))
    return float(np.std(st)), float(np.median(flats)) if flats else 0.0


def survey(sids):
    from piper import PiperVoice, SynthesisConfig
    voice = PiperVoice.load(str(MODEL))

    def read(text, cfg):
        chunks = list(voice.synthesize(text, syn_config=cfg))
        return np.concatenate([c.audio_float_array for c in chunks]).astype(np.float32), chunks[0].sample_rate

    out = []
    for sid in sids:
        # The pitch and brightness at the model's own settings (its .onnx.json), the rest at the game's
        # (VoiceModel: noise 0.667, 0.8), as the survey was first made.
        x, sr = read(SCREEN, SynthesisConfig(speaker_id=sid))
        f0, centroid = _f0_centroid(x, sr)
        ranges, breaths, dur = [], [], 0.0
        for line in LINES:
            y, sr = read(line, SynthesisConfig(speaker_id=sid, length_scale=1.0, noise_scale=0.667, noise_w_scale=0.8))
            r, b = _range_breath(y, sr)
            ranges.append(r); breaths.append(b); dur += len(y) / sr
        out.append(dict(sid=sid, f0=round(f0, 1), centroid=round(centroid), dur=round(dur, 2),
                        range=round(float(np.mean(ranges)), 4), breath=round(float(np.mean(breaths)), 4)))
        print(out[-1], flush=True)
    return out


# ---------------------------------------------------------------- fit and emit

def fit():
    W = table()
    rows = {r['sid']: r for r in json.loads(SURVEY.read_text())}
    mu = W.mean(0)
    X = W - mu
    n = len(W)
    idx = np.random.default_rng(0).permutation(n)
    tr, te = idx[:700], idx[700:]
    space = dict(width=W.shape[1], speakers=n, traits={}, z={})
    for k in TRAITS:
        y = np.array([rows[i][k] for i in range(n)], float)
        if k == 'f0':
            y = np.log(y)
        m, s = y.mean(), y.std()
        yz = (y - m) / s
        w = np.linalg.solve(X.T @ X + LAMBDA * np.eye(X.shape[1]), X.T @ yz)
        wt = np.linalg.solve(X[tr].T @ X[tr] + LAMBDA * np.eye(X.shape[1]), X[tr].T @ yz[tr])
        print(f'{k:9s} fit r={np.corrcoef(X @ w, yz)[0, 1]:.2f}  held-out r={np.corrcoef(X[te] @ wt, yz[te])[0, 1]:.2f}'
              f'  mean {m:.3f} sd {s:.3f}')
        space['traits'][k] = dict(mean=float(m), sd=float(s), gain=float(np.linalg.norm(w)),
                                  direction=[float(v) for v in w / np.linalg.norm(w)])
        space['z'][k] = [round(float(v), 4) for v in yz]
    return space


def emit():
    space = fit()
    t = space['traits']

    def floats(vs, per=8, fmt='{:.7g}f'):
        items = [fmt.format(v) for v in vs]
        return ',\n'.join('            ' + ', '.join(items[i:i + per]) for i in range(0, len(items), per))

    dirs = ',\n'.join(f'        new float[]\n        {{\n{floats(t[k]["direction"])}\n        }}' for k in TRAITS)
    zs = ',\n'.join(f'        new float[]\n        {{\n{floats(space["z"][k], 12, "{:.4g}f")}\n        }}' for k in TRAITS)
    cs = f'''// GENERATED by tools/voice/speaker_space.py emit -- do not edit by hand.
// The five directions of the voice model's speaker table that move a voice's pitch, brightness,
// pace, liveliness and breathiness, and where each of its {space["speakers"]} speakers stands on them.

namespace Cathedral.Game.Narrative;

/// <summary>
/// Where, in the speaker table of the voice model, a voice is lower or higher (<see cref="Trait.F0"/>),
/// darker or brighter, faster or slower, flatter or livelier, firmer or breathier: the five
/// directions a designed voice is moved along (<see cref="MindVoiceDesign"/>). Fitted on a survey of
/// every speaker by <c>tools/voice/speaker_space.py</c>, which writes this file.
/// </summary>
public static class SpeakerSpace
{{
    /// <summary>A trait a voice is placed by, in the order of every table here.</summary>
    public enum Trait {{ F0, Centroid, Dur, Range, Breath }}

    public const int Traits = 5;

    /// <summary>The length of a row of the speaker table.</summary>
    public const int Width = {space["width"]};

    /// <summary>The speakers the table holds.</summary>
    public const int Speakers = {space["speakers"]};

    /// <summary>The mean and standard deviation of each trait over the speakers (the pitch as its log, in Hz).</summary>
    public static readonly (float Mean, float Sd)[] Population =
    {{
        {", ".join(f"({t[k]['mean']:.6g}f, {t[k]['sd']:.6g}f)" for k in TRAITS)},
    }};

    /// <summary>Standard deviations of the trait one unit of movement along its direction buys.</summary>
    public static readonly float[] Gain = {{ {", ".join(f"{t[k]['gain']:.6g}f" for k in TRAITS)} }};

    /// <summary>Each trait's direction in the table, unit length. They are not orthogonal: pitch and breath share some.</summary>
    public static readonly float[][] Direction =
    {{
{dirs}
    }};

    /// <summary>Where each speaker stands on each trait, in standard deviations from the mean: [trait][speaker].</summary>
    public static readonly float[][] Z =
    {{
{zs}
    }};
}}
'''
    OUT.write_text(cs)
    print(f'wrote {OUT.relative_to(ROOT)} ({len(cs) // 1024} KB)')


if __name__ == '__main__':
    what = sys.argv[1] if len(sys.argv) > 1 else ''
    if what == 'survey':
        part, parts = (int(sys.argv[2]), int(sys.argv[3])) if len(sys.argv) > 3 else (0, 1)
        rows = survey(range(part, 904, parts))
        path = SURVEY if parts == 1 else SURVEY.with_name(f'speaker_survey_{part}.json')
        path.write_text('[\n' + ',\n'.join(json.dumps(r, separators=(',', ':')) for r in rows) + '\n]\n')
        print(f'wrote {path.name}; with several parts, join them into {SURVEY.name} by sid')
    elif what == 'fit':
        fit()
    elif what == 'emit':
        emit()
    else:
        print(__doc__)
