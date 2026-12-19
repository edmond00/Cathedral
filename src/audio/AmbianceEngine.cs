using System;

namespace Cathedral.Audio;

/// <summary>What the game asks of a music engine. Two exist; <see cref="AmbianceEngine"/> picks one.</summary>
internal interface IMusicEngine : IDisposable
{
    string CurrentScaleName { get; }
    double CurrentBpm { get; }
    MusicMoodState CurrentMood { get; }
    int ActiveTrackCount { get; }
    bool IsDeviceOpen { get; }
    string DeviceName { get; }
    MusicFilter ActiveFilter { get; }
    bool Start();
    void Stop();
    void SetFilter(MusicFilter filter);
    void SetMood(MusicMoodState mood);
    void SetActiveTrackCount(int count);
    void Transition(float silenceSeconds);
    /// <summary>Somebody confronts the party in the place being played: its standoff, until told otherwise.</summary>
    void SetStandoff(bool on);
    void TriggerGameEvent(GameEventType evt);
    void PlaySoundEffect(SoundEffectType sfx);
    void SetMasterMusicVolume(float v01);
    void SetMasterSfxVolume(float v01);
    void SetMusicWear(bool on);
}

/// <summary>Which composer and instrument play the music (<c>--music-engine</c>).</summary>
public enum MusicEngineKind
{
    /// <summary>
    /// The hierarchical composer and the game's own synthesiser (<see cref="Music.SynthMusicEngine"/>):
    /// one sound on every platform, streamed as PCM through WinMM on Windows and OpenAL elsewhere.
    /// </summary>
    Synth,

    /// <summary>
    /// The first engine: per-note random walks sent as MIDI to the system synthesiser on Windows
    /// (the GS Wavetable Synth) or to MeltySynth and a SoundFont elsewhere. Kept for comparison.
    /// </summary>
    Legacy,
}

/// <summary>
/// The game's music and sound effects. Thread-safe: every method may be called from any thread.
/// Always dispose when done.
///
/// <para>A thin front: the work is done by whichever <see cref="IMusicEngine"/>
/// <see cref="Config.Debug.MusicEngine"/> names. The public surface is the one the game has always
/// used, so nothing outside src/audio knows which is playing.</para>
/// </summary>
public sealed class AmbianceEngine : IDisposable
{
    private readonly IMusicEngine _engine = Config.Debug.MusicEngine == MusicEngineKind.Legacy
        ? new LegacyAmbianceEngine()
        : new Music.SynthMusicEngine();

    public AmbianceEngine()
    {
        Voice.VoiceOut.SpeakingChanged += OnVoiceSpeaking;
    }

    // The player's music volume, and whether a mind's voice is speaking over it: the music is set
    // to the first, lowered by Config.Voice.MusicDuck while the second holds (see VoiceOut).
    private float _musicVolume = 1f;
    private volatile bool _voiceDucked;

    private volatile bool _menuDucked;

    private float EffectiveMusicVolume => _musicVolume
        * (_voiceDucked ? Config.Voice.MusicDuck : 1f)
        * (_menuDucked ? Config.Voice.MenuDuck : 1f);

    private void OnVoiceSpeaking(bool speaking)
    {
        _voiceDucked = speaking;
        _engine.SetMasterMusicVolume(EffectiveMusicVolume);
    }

    /// <summary>Whether the music is lowered for a voice now: <c>inspect music</c>'s <c>voice-duck=</c>.</summary>
    public bool VoiceDucked => _voiceDucked;

    /// <summary>
    /// Lowers the music, without changing it, while a menu is open over a run: the pause menu and
    /// the protagonist's tabs alike. <c>inspect music</c>'s <c>menu-duck=</c>.
    /// </summary>
    public void SetMenuDucked(bool ducked)
    {
        if (_menuDucked == ducked) return;
        _menuDucked = ducked;
        _engine.SetMasterMusicVolume(EffectiveMusicVolume);
    }

    public bool MenuDucked => _menuDucked;

    /// <summary>
    /// Raised by every <see cref="TriggerGameEvent"/> call, before any audio work and
    /// regardless of whether a device is open. Lets non-audio systems react to the
    /// same signal — the glyph renderer hangs its dither pulses off this, so the visual
    /// feedback fires from exactly the same sites as the sound it accompanies.
    /// Raised on the caller's thread; handlers must be thread-safe and quick.
    /// </summary>
    public static event Action<GameEventType>? GameEventFired;

    /// <summary>Most recent mode the music is in.</summary>
    public string CurrentScaleName => _engine.CurrentScaleName;

    /// <summary>Current tempo in BPM.</summary>
    public double CurrentBpm => _engine.CurrentBpm;

    public MusicMoodState CurrentMood => _engine.CurrentMood;

    public int ActiveTrackCount => _engine.ActiveTrackCount;

    public bool IsDeviceOpen => _engine.IsDeviceOpen;

    public string DeviceName => _engine.DeviceName;

    /// <summary>Currently active postprocess filter (or <see cref="MusicFilter.None"/>).</summary>
    public MusicFilter ActiveFilter => _engine.ActiveFilter;

    /// <summary>Opens the output and starts the music. True if anything will hear it (a device, or a capture).</summary>
    public bool Start() => _engine.Start();

    public void Stop() => _engine.Stop();

    /// <summary>Activates or deactivates a postprocess filter. <see cref="MusicFilter.None"/> stops any running one.</summary>
    public void SetFilter(MusicFilter filter) { _asked = _asked with { Filter = filter }; _engine.SetFilter(filter); }

    /// <summary>Sets the target mood; the music glides toward it over a few seconds.</summary>
    public void SetMood(MusicMoodState mood)
    {
        if (_asked.Confronted) _engine.SetStandoff(false);
        _asked = _asked with { Mood = mood, Night = false, Confronted = false };
        _engine.SetMood(mood);
    }

    /// <summary>
    /// Whether the place whose mood was last set is being played at night: its
    /// <see cref="MusicMoodState.AtNight"/> variant. Set by a visit as its period changes; any new
    /// <see cref="SetMood"/> (leaving for the map, the menu, another place) is day again.
    /// </summary>
    public void SetNight(bool night)
    {
        if (_asked.Night == night) return;
        _asked = _asked with { Night = night };
        if (_asked.Mood is { } m) _engine.SetMood(Variant(m, _asked));
    }

    /// <summary>
    /// Whether somebody confronts a member of the party in the place whose mood was last set. The
    /// music is then that place's <b>standoff</b>: an idiom of its own (the composer's, see the
    /// music skill's idioms) in the place's neighbouring key — a drum that beats like a heart, low
    /// strings creeping a semitone, a hollow dark pad, a few cold notes. It begins on a short
    /// silence and ends through the ordinary bridge back to the place. Any new
    /// <see cref="SetMood"/> is no confrontation again.
    /// </summary>
    public void SetConfronted(bool confronted)
    {
        if (_asked.Confronted == confronted) return;
        _asked = _asked with { Confronted = confronted };
        _engine.SetStandoff(confronted);
    }

    /// <summary>The place's mood as the request plays it: at night. A standoff is not a mood but an idiom over it.</summary>
    public static MusicMoodState Variant(MusicMoodState mood, MusicRequest r) => r.Night ? mood.AtNight() : mood;

    /// <summary>Sets the number of active tracks (0–4).</summary>
    public void SetActiveTrackCount(int count) { _asked = _asked with { Tracks = count }; _engine.SetActiveTrackCount(count); }

    /// <summary>
    /// A clean break between two parts of the game: the music fades out over about a second, the
    /// hall rings on into <paramref name="silenceSeconds"/> of silence, and a new piece for the mood
    /// last set begins from its start. Set the new mood and track count first.
    /// </summary>
    public void Transition(float silenceSeconds = 3f) => _engine.Transition(silenceSeconds);

    /// <summary>
    /// What the game last asked of the music: the target mood (not the one still gliding towards
    /// it), the track count and the filter. The pause menu takes it on the way in and hands it back
    /// to <see cref="Restore"/> on the way out, since resuming a phase does not set the music again.
    /// </summary>
    public readonly record struct MusicRequest(MusicMoodState? Mood, int Tracks, MusicFilter Filter, bool Night = false, bool Confronted = false);

    private MusicRequest _asked = new(null, -1, MusicFilter.None);

    public MusicRequest Requested => _asked;

    /// <summary>Asks again for everything a <see cref="Requested"/> carried.</summary>
    public void Restore(MusicRequest r)
    {
        if (r.Mood is { } m) SetMood(m);
        SetNight(r.Night);
        SetConfronted(r.Confronted);
        if (r.Tracks >= 0) SetActiveTrackCount(r.Tracks);
        SetFilter(r.Filter);
    }

    /// <summary>
    /// A game event: its sound effect at once, and its effect on the music at the next beat or bar.
    /// Mood gauges are not modified; they are controlled by the caller.
    /// </summary>
    public void TriggerGameEvent(GameEventType evt)
    {
        if (evt == GameEventType.Transition && !TransitionDue()) return;

        // Before any audio work: the visual response should not depend on whether audio came up.
        GameEventFired?.Invoke(evt);
        _engine.TriggerGameEvent(evt);
    }

    /// <summary>
    /// One press can change mode twice in a row (leaving a place for the map, which at once starts a
    /// journey; a fight that hands back to narration which repaints its map), and two swishes on top of
    /// each other read as a stutter. A transition within <see cref="TransitionDebounceMs"/> of the last
    /// is the same transition.
    /// </summary>
    private bool TransitionDue()
    {
        long now = Environment.TickCount64;
        long last = System.Threading.Interlocked.Read(ref _lastTransitionMs);
        if (now - last < TransitionDebounceMs) return false;
        return System.Threading.Interlocked.CompareExchange(ref _lastTransitionMs, now, last) == last;
    }

    private const long TransitionDebounceMs = 250;
    private long _lastTransitionMs = long.MinValue / 2;

    /// <summary>Fires a short sound effect.</summary>
    public void PlaySoundEffect(SoundEffectType sfx) => _engine.PlaySoundEffect(sfx);

    /// <summary>Sets the master music volume (0..1).</summary>
    public void SetMasterMusicVolume(float v01)
    {
        _musicVolume = Math.Clamp(v01, 0f, 1f);
        _engine.SetMasterMusicVolume(EffectiveMusicVolume);
    }

    /// <summary>Sets the master sound-effects volume (0..1): the stings and the UI ticks.</summary>
    public void SetMasterSfxVolume(float v01)
    {
        _sfxVolume = Math.Clamp(v01, 0f, 1f);
        _engine.SetMasterSfxVolume(v01);
        lock (_washLock) { _wash?.Dispose(); _wash = null; _washOn = false; }      // made again at the new volume
    }

    // The wash under a portrait being made: the brown noise a model call is heard under, a stream of its own
    // beside the filter's, since a face forms over screens whose filter is somebody else's to set (a
    // conversation's, the narration's). Silent while the filter's own wash plays, so the two never double.
    private readonly object _washLock = new();
    private INoiseStream? _wash;
    private bool _washOn;
    private float _sfxVolume = 1f;

    /// <summary>
    /// Whether a face on screen is still being made (<c>PortraitPictures.Pulse</c>): asked every tick, acted on
    /// when it changes. The same wash as a model call's, at the same level.
    /// </summary>
    public void SetPortraitWash(bool forming)
    {
        bool on = forming && !Config.Debug.Silent && _engine.IsDeviceOpen
                  && ActiveFilter is not (MusicFilter.Loading or MusicFilter.DiceRoll or MusicFilter.Traveling);
        lock (_washLock)
        {
            if (on == _washOn) return;
            _washOn = on;
            _wash?.Dispose(); _wash = null;
            if (!on) return;
            try { _wash = AudioOutput.CreateNoise(amplitude: 0.22f * _sfxVolume); _wash.Start(); }
            catch (Exception ex) { Console.Error.WriteLine($"[audio] portrait wash: {ex.Message}"); _wash = null; }
        }
    }

    /// <summary>Whether the portrait wash plays now: <c>inspect music</c>'s <c>portrait-wash=</c>.</summary>
    public bool PortraitWash { get { lock (_washLock) return _washOn; } }

    /// <summary>
    /// The music as a worn copy (reduced rate and bits, rare tape faults: <see cref="Music.Wear"/>)
    /// or clean. Applies at once. The Settings screen's WORN row; <c>--music-clean</c> for a run.
    /// </summary>
    public void SetMusicWear(bool on) { MusicWear = on; _engine.SetMusicWear(on); }

    /// <summary>Whether the music is worn now: what the Settings row shows.</summary>
    public bool MusicWear { get; private set; } = !Config.Debug.MusicClean;

    public void Dispose()
    {
        Voice.VoiceOut.SpeakingChanged -= OnVoiceSpeaking;
        Voice.VoiceOut.Shutdown();
        lock (_washLock) { _wash?.Dispose(); _wash = null; }
        _engine.Dispose();
    }
}
