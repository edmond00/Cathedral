using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Cathedral.Audio;
using Cathedral.Game.AreaArt;
using Cathedral.Game.Narrative;
using Cathedral.Game.Narrative.Preview;
using Cathedral.Game.Scene;

namespace Cathedral.Game;

// The scene box: the picture of where the played member stands at the hour, and the text a mind
// writes of the whole place under it.
public partial class NarrativeController
{
    /// <summary>A scene told: its picture, the mind that wrote it, and what it wrote.</summary>
    private sealed record SceneTold(Area Area, TimePeriod Period, ScenePicture? Picture, ModusMentis Mind, string Text, TimePeriod? From = null, bool Passed = false);

    // Where a wait's passage of the hours was last watched, and the hour it ended on: the scene told
    // there next stands on that picture whole rather than turning the place into its hour again.
    private (Guid Area, TimePeriod Period)? _passedTo;

    // The (area, hour) whose scene has been asked for this visit, and the scenes told, newest last.
    private readonly HashSet<(Guid Area, TimePeriod Period)> _scenesAsked = new();
    private readonly List<SceneTold> _scenesTold = new();
    private readonly Random _sceneRandom = GameRng.Stream("scene-observation");
    // The preview part the scene box is, while it is up.
    private PreviewPart? _scenePart;

    /// <summary>Whether the box on screen is the scene box.</summary>
    private bool SceneBoxUp => _scenePart != null && _previewSession.IsActive && _previewSession.Snapshot() is var snap
                               && snap.Title == _scenePart.Title && snap.Picture is not { IsMind: true };

    /// <summary>
    /// Whether the scene box opens by itself. Not under <c>--cli</c> unless asked
    /// (<see cref="Config.Debug.SceneObservationForced"/>). In the childhood it opens once, on the
    /// first memory: every later one grows the tree on the same picture (<see cref="ScenePending"/>).
    /// </summary>
    private bool SceneOpensBySelf
        => Config.Debug.SceneObservation
        && (!Cli.CliMode.IsActive || Config.Debug.SceneObservationForced)
        && _scene.Phase is NarrationPhase.Exploration or NarrationPhase.GetUp or NarrationPhase.ChildhoodReminescence;

    /// <summary>
    /// Opens the scene box when the played member stands somewhere at an hour whose scene they have
    /// not been told this visit: on arrival, on a first stand in an area, on a change of hour, on a
    /// switch to a member standing elsewhere. Asked every tick, and only while nothing else holds
    /// the screen, so it waits for a walk, a result or a time box to end.
    /// </summary>
    private void SettleScene()
    {
        // Where the box does not open by itself, standing somewhere is what seeing it is: the menu
        // maps draw each card at the hour it was last stood in.
        if (_scene.Phase == NarrationPhase.Exploration)
            foreach (var mind in _minds.Values)
            {
                // Standing somewhere at an hour is knowing it there: its card carries that hour.
                _scene.KnownHours.Add(Cathedral.Game.Scene.Scene.HourKey(mind.Pov.Where, Period));
                if (!SceneOpensBySelf) _scene.SeenPeriods[mind.Pov.Where.StableKey] = Period;
            }
        if (!ScenePending) return;
        _scenesAsked.Add((_pov.Where.Id, Period));
        _ = TellSceneAsync(_pov.Where, Period);
    }

    /// <summary>
    /// Whether the scene box would open on the next tick. The CLI's <c>wait</c> holds while it is:
    /// a walk or a result ending frees the screen one tick before the box takes it.
    /// </summary>
    private bool ScenePending
        => SceneOpensBySelf && !Busy && !SpentBoxUp && PendingPhaseTransition == null
        && !_scenesAsked.Contains((_pov.Where.Id, Period))
        // The childhood is told once, on the first memory: a memory reached for is a branch of the
        // tree on the picture already there, not a place to be looked at again.
        && !(_scene.Phase == NarrationPhase.ChildhoodReminescence && _memoryTip != null);

    /// <summary><see cref="ScenePending"/>, for the CLI's idle test.</summary>
    public bool CliScenePending => ScenePending;

    /// <summary>
    /// The mind that tells a scene: one of the played member's observing minds, drawn at random —
    /// a general one when there is one, a will looking only toward what it wants. None that the
    /// body can no longer carry.
    /// </summary>
    private ModusMentis? SceneMind()
    {
        var usable = _active.GetObservationModiMentis().Where(m => !_active.IsModusMentisBroken(m)).ToList();
        var general = usable.Where(m => !m.IsWill).ToList();
        var pool = general.Count > 0 ? general : usable;
        return pool.Count == 0 ? null : pool[_sceneRandom.Next(pool.Count)];
    }

    /// <summary>
    /// Tells the scene of <paramref name="area"/> at <paramref name="period"/>: the picture appears
    /// glyph by glyph while the text is written under it. Free — no noetic point, nothing on the
    /// trees — and gated by CONTINUE like every text. The get-up opens on the sleeper under the tree;
    /// the childhood on its one figure, with no hour to it, and on what has been lost
    /// (<see cref="NeutralNarration.Awakening"/>).
    /// </summary>
    private async Task TellSceneAsync(Area area, TimePeriod period)
    {
        try
        {
            var mind = SceneMind();
            if (mind == null) return;
            bool waking = _scene.Phase == NarrationPhase.GetUp;
            bool remembering = _scene.Phase == NarrationPhase.ChildhoodReminescence;
            var art = AreaPictures.For(area, _locationId, period, waking ? AreaPictures.Sleeper : null, _scene);
            // Seen before at another hour (this visit or an earlier one): the picture of that hour
            // dissolves into this one, as the time box turns one hour into the next.
            Cathedral.Game.AreaArt.Art? before = null;
            TimePeriod? from = null;
            bool passed = _passedTo == (area.Id, period);
            _passedTo = null;
            if (!passed && !waking && !remembering && art != null && _scene.SeenPeriods.TryGetValue(area.StableKey, out var last) && last != period)
            {
                before = AreaPictures.For(area, _locationId, last, null, _scene);
                if (before != null) from = last;
            }
            if (!waking) _scene.SeenPeriods[area.StableKey] = period;
            // A memory has no hour.
            var picture = art != null ? new ScenePicture(art, remembering ? area.DisplayName : $"{area.DisplayName} · {period}", whole: passed, from: before) : null;

            _previewSession.Reset();
            // Under the place's picture, not the mind's; but the mind writes it, and says it aloud as
            // it writes, a clause at a time, as it says every text it writes.
            var part = _previewSession.BeginAccumulatingPart(PreviewTitles.For(mind));
            part.Picture = picture;
            part.Speaker = SpokenVoice.Of(mind);
            _scenePart = part;

            string? description = null;
            if (area.Descriptions.Count > 0)
                description = area.Descriptions[SceneViewAdapter.DescriptionRng(area, _locationId).Next(area.Descriptions.Count)];
            // Confronted where it is told, the scene is the confrontation: who stands in the way and
            // why, in place of what the place is like.
            var confrontation = waking || remembering ? null : ConfrontationAt(area, _active);
            string neutral = waking ? NeutralNarration.SceneWaking(period.Phrase())
                           : remembering ? NeutralNarration.Awakening
                           : confrontation != null
                               ? NeutralNarration.SceneConfronted(area.ContextDescription, period.Phrase(), confrontation.Kind,
                                                                  NeutralNarration.NpcPhrase(confrontation.Npc, _active))
                           : NeutralNarration.SceneOverview(area.ContextDescription, period.Phrase(), description);

            var text = await _observationController.DescribeSceneAsync(mind, neutral, part);
            if (string.IsNullOrWhiteSpace(text))
            {
                Console.Error.WriteLine($"NarrativeController: the scene of '{area.DisplayName}' {period.Phrase()} could not be written");
                _previewSession.Reset();
                return;
            }
            var told = new SceneTold(area, period, picture, mind, text, from, passed);
            _scenesTold.Add(told);
            Console.WriteLine($"NarrativeController: [{mind.DisplayName}] told the scene of '{area.DisplayName}' {period.Phrase()}"
                            + (art != null ? $" under {art.Caption}" : " with no picture"));
            CommitOnContinue(part, () =>
            {
                _scenePart = null;
                Chronicle(new NarrationBlock(NarrationBlockType.Observation, mind, text, Actions: null));
                _ambianceEngine?.PlaySoundEffect(SoundEffectType.NarrativeReveal);
            });
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"NarrativeController: telling the scene failed: {ex.Message}");
            _previewSession.Reset();
        }
    }

    /// <summary>
    /// Whether <paramref name="area"/>'s card may carry its picture: its scene was shown whole this
    /// visit, or it was seen on an earlier one — the place remembers it, and a card the party already
    /// knows is not three dots again until its scene is told anew.
    /// </summary>
    private bool StripShown(Area area)
        => _seenBefore.Contains(area.StableKey)
        || _scenesTold.Any(s => s.Area.Id == area.Id && s.Picture is { Revealed: true })
        // Every memory is a scene of its own on the one picture, told whole on the first.
        || _scene.Phase == NarrationPhase.ChildhoodReminescence && _scenesTold.Any(s => s.Picture is { Revealed: true });

    /// <summary>The areas the mental map had an hour for when the visit began (<see cref="Scene.Scene.SeenPeriods"/>).</summary>
    private HashSet<string> _seenBefore = new();

    /// <summary>
    /// The scene told of where the played member stands, to be shown again: of this hour if it was
    /// told, else the last told there.
    /// </summary>
    private SceneTold? SceneHere()
        => _scenesTold.LastOrDefault(s => s.Area.Id == _pov.Where.Id && s.Period == Period)
        ?? _scenesTold.LastOrDefault(s => s.Area.Id == _pov.Where.Id);

    /// <summary>
    /// The scene opened again by a click on its eye (<see cref="SceneSymbol"/>): its picture whole,
    /// its text and a CONTINUE that closes it. Null while none is open.
    /// </summary>
    private SceneTold? _sceneOpen;
    private (int X, int Y, int Width) _sceneOpenRegion;
    private bool _sceneOpenHovered;

    /// <summary>The scene where the member stands can be opened again: one was told there, with a picture.</summary>
    private bool CanOpenScene => SceneHere() is { Picture: not null };

    /// <summary>A click on the eye: the scene told where the member stands, opened whole.</summary>
    private void OpenScene()
    {
        if (SceneHere() is not { Picture: { } picture } told) return;
        picture.RevealAll();
        _sceneOpen = told;
        _sceneOpenHovered = false;
    }

    /// <summary>Its CONTINUE, or Escape: back to the map.</summary>
    private void CloseScene()
    {
        _sceneOpen = null;
        _sceneOpenRegion = default;
        _sceneOpenHovered = false;
    }

    /// <summary>The scene opened again, whole, with its CONTINUE.</summary>
    private void RenderSceneOpen(SceneTold told)
    {
        _sceneOpenRegion = _ui.RenderSceneBox(told.Picture!, PreviewTitles.For(told.Mind), new[] { told.Text },
                                              writing: false, button: true, continueHovered: _sceneOpenHovered);
    }

    /// <summary>
    /// A glyph tick each time something more comes on screen in the preview box: a step of the
    /// picture being drawn, or a word of the text written under it once the picture is whole. The
    /// two never run together (the text waits for its picture), so one is asked and then the other.
    /// </summary>
    private void TickPreview(PreviewSnapshot snap)
    {
        bool drawn = snap.Picture is { } picture && picture.TickDue();
        bool written = snap.Reveal is { } reveal && reveal.TickDue();
        if (drawn || written) _ambianceEngine?.PlaySoundEffect(SoundEffectType.GlyphTick);
    }

    /// <summary>
    /// A press on the box while it is behind: the picture still appearing is shown whole, or else the
    /// text written so far. True when it showed anything.
    /// </summary>
    private bool FinishScenePicture() => _previewSession.FinishShowing();
}
