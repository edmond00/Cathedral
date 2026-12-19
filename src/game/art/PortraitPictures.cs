using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Threading;
using Cathedral.Game.Narrative;
using Cathedral.Game.Npc;
using Cathedral.Game.PortraitArt;

namespace Cathedral.Game.AreaArt;

/// <summary>
/// The face of a party member or of a person met: an 80x80 picture drawn in the terminal's half
/// cells, so it takes 40x40 of its own (<see cref="CellsW"/>, <see cref="CellsH"/>), whatever
/// <c>--area-art-coarse</c> says. Shown on the Semblance tab, in the creation's portrait screen, over
/// the species screen and at the head of a conversation.
///
/// <para><b>One seed, one face, at every age.</b> A person is drawn from their
/// <see cref="PartyMember.PortraitSeed"/> and from what they are now: their sex (the gender stat),
/// their years (the clock against their birth), and their people's look (<see cref="People"/>: skin,
/// eyes, hair and its shape, the eyes' shape). The same person met ten years later is the same face
/// grown older. A beast is drawn by its species (<see cref="KindOf"/>).</para>
///
/// <para><b>What they wear and hold follows who they are.</b> A person made from an archetype is drawn
/// from their walk of life's outfit (<see cref="RoleOf"/>: the archetype's <see cref="SocialCategory"/>):
/// a soldier's helm and spear, a beggar's kerchief and bowl. The protagonist, of no archetype, draws
/// from the whole wardrobe.</para>
///
/// <para><b>A face is seen being made.</b> A portrait takes one to two seconds; a screen that asks
/// with <see cref="Show"/> is handed, until it is done, the latest frame of its making (the depth
/// closing in, the clay, the shadow, the light), cut into characters as the face will be. Every
/// face asked for at once is drawn at once: a conversation's two faces form side by side.</para>
///
/// <para>The kit is <c>src/game/art/portrait/</c> (<c>Cathedral.Game.PortraitArt</c>), compiled by the
/// game and by <c>tools/portrait_art</c>; this file lives outside it because it names game types.</para>
/// </summary>
public static class PortraitPictures
{
    /// <summary>The room a portrait takes, in the terminal's cells.</summary>
    public const int CellsW = 40;
    public const int CellsH = 40;

    /// <summary>Its size in its own cells: always the half cells, 80x80.</summary>
    public const int Width = CellsW * 2;
    public const int Height = CellsH * 2;

    /// <summary>A face as a screen should draw it now: the portrait once <see cref="Done"/>, the latest frame of its
    /// making before that (null until the first), and a count that moves with every new picture.</summary>
    public readonly record struct Face(Art? Art, bool Done, int Version);

    // One drawing of a face at an age, kept only while it is shown (Sweep). The frames of its making are kept only
    // while it is being made, and only when a screen asked for them before it began.
    private sealed class Job
    {
        public readonly Lazy<Art?> Final;
        public volatile Art? Frame;
        public volatile bool Record;
        public int Version = Interlocked.Add(ref _versions, 1 << 16);      // apart from every other drawing's, so a
        int _started;                                                        // screen never takes a new face for the old
        public readonly long Born = Environment.TickCount64;
        public Job(Func<Job, Art?> draw) => Final = new Lazy<Art?>(() => draw(this), LazyThreadSafetyMode.ExecutionAndPublication);
        public bool Started => Volatile.Read(ref _started) != 0;
        public long SeenAt;        // when a screen last asked for it (Environment.TickCount64), 0: never
        public int Heard = -1;     // the version last ticked for (Pulse)
        public void Publish(Art frame) { Frame = frame; Interlocked.Increment(ref Version); }
        public Face Face => Final.IsValueCreated ? new(Final.Value, true, Version + 1) : new(Frame, false, Version);
        /// <summary>Sets it drawing on a thread of its own, once.</summary>
        public void Start()
        {
            if (Interlocked.Exchange(ref _started, 1) == 0) Task.Run(() => Final.Value);
        }
        /// <summary>Draws it on the calling thread, unless it was set drawing already.</summary>
        public void RunHere()
        {
            if (Interlocked.Exchange(ref _started, 1) == 0) _ = Final.Value;
        }
    }

    private static int _versions;
    private static readonly ConcurrentDictionary<string, Job> _cache = new();

    /// <summary>How long a face may go unasked for before it is thrown away: a screen asks every frame it draws, so
    /// a face unasked for this long is no longer shown, and the next screen to show it draws it again, from the
    /// start and with its frames.</summary>
    private const long ForgetMs = 1000;
    /// <summary>How long a face set drawing ahead of being shown (<see cref="Warm"/>) is kept for a screen to ask.</summary>
    private const long WarmMs = 20000;

    /// <summary>
    /// <b>A face is drawn each time it is shown, never kept.</b> Asked by <see cref="Pulse"/> every tick: a finished
    /// face no screen has asked for in <see cref="ForgetMs"/> (or, drawn ahead and never shown, in <see cref="WarmMs"/>)
    /// is forgotten, and one still being made that nobody watches is no longer filmed. Closing the Semblance tab and
    /// opening it again, a second conversation with somebody, looking at another people and back: each draws the face
    /// afresh, its making seen and heard. A screen that keeps asking (a conversation's two faces) keeps its face.
    /// </summary>
    private static void Sweep(long now)
    {
        foreach (var (key, job) in _cache)
        {
            long seen = Volatile.Read(ref job.SeenAt);
            bool gone = seen > 0 ? now - seen > ForgetMs : job.Started && now - job.Born > WarmMs;
            if (!gone) continue;
            if (job.Final.IsValueCreated) _cache.TryRemove(new KeyValuePair<string, Job>(key, job));
            else if (seen > 0) job.Record = false;
        }
    }

    // A frame is asked for only while somebody watches the face (Record), so a face drawn ahead of being shown is
    // filmed from the moment it is, and no longer once it is not. Under --cli nothing is filmed.
    private static Job JobOf(string key, Func<Action<Art>?, Func<bool>?, Art?> draw)
        => _cache.GetOrAdd(key, _ => new Job(j => Films ? draw(j.Publish, () => j.Record) : draw(null, null)));

    // The species screen's samples are drawn one at a time, never two at once: they are never shown together. The one
    // looked at last is the next drawn once the one being drawn is done; one looked at and left before its turn is
    // not drawn at all.
    private static readonly object _lane = new();
    private static Job? _next, _watched;
    private static bool _laneRunning;

    private static void Enqueue(Job job)
    {
        lock (_lane)
        {
            if (job.Started) return;
            _next = job;
            if (_laneRunning) return;
            _laneRunning = true;
        }
        Task.Run(Lane);
    }

    private static void Lane()
    {
        while (true)
        {
            Job? next;
            lock (_lane)
            {
                next = _next is { Started: false } u ? u : null;
                _next = null;
                if (next == null) { _laneRunning = false; return; }
            }
            next.RunHere();
        }
    }

    /// <summary>The portrait of <paramref name="member"/> as they are today, drawn now if it is not yet.</summary>
    public static Art? For(PartyMember member) => JobOf(Recipe(member)).Final.Value;

    /// <summary>
    /// The portrait of <paramref name="member"/> as a screen should draw it this frame, having set it drawing, with
    /// its frames, if it was not yet: a screen must not wait the second or two a face takes.
    /// </summary>
    public static Face Show(PartyMember member) => Watch(JobOf(Recipe(member)));

    /// <summary>The finished portrait of <paramref name="member"/>, or null while it is being made (set going if not).</summary>
    public static Art? Ready(PartyMember member) => Show(member) is { Done: true } f ? f.Art : null;

    /// <summary>Sets <paramref name="members"/>' portraits drawing at once, side by side, with their frames: for
    /// faces about to be shown together (a conversation's two).</summary>
    public static void Warm(IEnumerable<PartyMember> members)
    {
        foreach (var m in members) { var job = JobOf(Recipe(m)); job.Record = Films; job.Start(); }      // not yet on screen
    }

    /// <summary>Whether a face shown is filmed: always in play, under <c>--cli</c> only with <c>--portrait-frames</c>
    /// (or <c>--record</c>), as every other picture there is shown whole at once.</summary>
    public static bool Films => !Cathedral.Game.Cli.CliMode.IsActive || Cathedral.Game.Record.RecordMode.IsActive || Cathedral.Config.Debug.PortraitFramesForced;

    private static Face Watch(Job job)
    {
        job.Record = Films;
        job.Start();
        Seen(job);
        return job.Face;
    }

    // ---- what is heard while a face forms: the wash under it, a tick for each frame
    private static readonly ConcurrentDictionary<Job, byte> _onScreen = new();
    private const long OnScreenMs = 300;      // a screen asks every frame it draws; one that stopped asking is gone

    private static void Seen(Job job)
    {
        Volatile.Write(ref job.SeenAt, Environment.TickCount64);
        _onScreen.TryAdd(job, 0);
    }

    /// <summary>
    /// Asked every tick by the game: whether a face a screen shows is still being made (the noise of a model
    /// call is heard under it), and whether one of them was handed a new frame since the last ask (the hover's
    /// tick is heard for it, the finished picture's coming counted as one). Only filmed faces count: one drawn
    /// whole at once (under <c>--cli</c>) makes no sound.
    /// </summary>
    public static (bool Forming, bool NewFrame) Pulse()
    {
        bool forming = false, frame = false;
        long now = Environment.TickCount64;
        Sweep(now);
        foreach (var job in _onScreen.Keys)
        {
            var f = job.Face;
            bool shown = now - Volatile.Read(ref job.SeenAt) < OnScreenMs;
            if (!shown || f.Done) _onScreen.TryRemove(job, out _);
            if (!shown || !job.Record) continue;
            if (job.Heard >= 0 && f.Version != job.Heard) frame = true;
            job.Heard = f.Version;
            if (!f.Done) forming = true;
        }
        return (forming, frame);
    }

    private static Job JobOf((string Key, Func<Action<Art>?, Func<bool>?, Art?> Draw) r) => JobOf(r.Key, r.Draw);

    /// <summary>
    /// A face of <paramref name="people"/>, by seed, sex and age, drawn as an ethnographic plate
    /// (<see cref="Plate"/>): the species screen's sample. Every people is shown in the one composition,
    /// numbered by its place in the world's list and captioned with its name, so the screen reads as one
    /// atlas and only the faces differ.
    /// </summary>
    public static Art? Sample(People people, bool male, float age01, uint seed)
        => JobOf(SampleRecipe(people, male, age01, seed)).Final.Value;

    /// <summary>A sample of <paramref name="people"/> as a screen should draw it now, filmed: the next drawn on the
    /// samples' lane, after the one being drawn, if any. The sample looked at before is no longer filmed.</summary>
    public static Face ShowSample(People people, bool male, float age01, uint seed)
    {
        var job = JobOf(SampleRecipe(people, male, age01, seed));
        lock (_lane)
        {
            if (_watched != job && _watched != null) _watched.Record = false;
            _watched = job;
        }
        job.Record = Films;
        Enqueue(job);
        Seen(job);
        return job.Face;
    }

    private static (string Key, Func<Action<Art>?, Func<bool>?, Art?> Draw) SampleRecipe(People people, bool male, float age01, uint seed)
    {
        var a = ArgsOf(people, male, age01, seed, null);
        var plate = new Plate { Number = people.Index + 1, Caption = people.Name };
        return ($"plate|{plate.Number}|{plate.Caption}|" + KeyOf(a, seed), (f, g) => DrawHuman(a, seed, plate, f, g));
    }

    public static Art? Human(HumanArgs a, uint seed) => JobOf(KeyOf(a, seed), (f, g) => DrawHuman(a, seed, null, f, g)).Final.Value;

    public static Art? Beast(Kind kind, uint seed) => JobOf($"beast|{kind}|{seed}", (f, g) => DrawBeast(kind, seed, f, g)).Final.Value;

    private static (string Key, Func<Action<Art>?, Func<bool>?, Art?> Draw) Recipe(PartyMember m)
    {
        uint seed = m.PortraitSeed;
        if (m.Species is HumanSpecies)
        {
            var a = ArgsOf(m);
            return (KeyOf(a, seed), (f, g) => DrawHuman(a, seed, null, f, g));
        }
        var kind = KindOf(m.Species) ?? Kind.Wolf;
        return ($"beast|{kind}|{seed}", (f, g) => DrawBeast(kind, seed, f, g));
    }

    // A year of age is a new face; a day is not.
    private static string KeyOf(HumanArgs a, uint seed)
        => $"human|{seed}|{a.Sex}|{a.Skin}|{a.Eyes}|{a.Hair}|{a.HairShape}|{a.EyeShape}|{a.Role}|{MathF.Round(a.AgeValue * 56)}";

    /// <summary>What a person's portrait is drawn from: sex, years, their people's look and their walk of life.</summary>
    public static HumanArgs ArgsOf(PartyMember m)
    {
        bool male = Cathedral.Game.Npc.NpcLabelResolver.GenderIsMale(m);
        double years = m.GetAgeDays() / LifetimeStat.DaysPerYear;
        float age01 = Age01Of(years);
        var role = RoleOf(m);
        if (m.People != null) return ArgsOf(m.People, male, age01, m.PortraitSeed, role);

        // A person of no people (made with no world published): a look of their own, from the seed.
        var r = new Random(unchecked((int)m.PortraitSeed ^ 0x51A7E));
        T Pick<T>() where T : struct, Enum { var all = Enum.GetValues<T>(); return all[r.Next(all.Length)]; }
        return new HumanArgs(male ? Sex.M : Sex.F, BandOf(age01), Pick<SkinColor>(), Pick<EyeColor>(), Pick<HairColor>(),
                             Pick<HairShape>(), Pick<EyeShape>()) { Age01 = age01, Greying = true, Role = role };
    }

    private static HumanArgs ArgsOf(People p, bool male, float age01, uint seed, Role? role)
        => new(male ? Sex.M : Sex.F, BandOf(age01), p.Skin, p.Eyes, p.Hair, p.HairShape, p.EyeShape) { Age01 = age01, Greying = true, Role = role };

    /// <summary>
    /// The outfit a person is drawn from: their archetype's social standing, the same eight walks of life. Null for
    /// whoever no archetype made (the protagonist), who may wear and hold anything.
    /// </summary>
    public static Role? RoleOf(PartyMember m) => (m as EnemyCombatant)?.ArchetypeId is { } id ? RoleOf(NamedNpcArchetype.SocialOf(id)) : null;

    public static Role? RoleOf(SocialCategory? social) => social switch
    {
        SocialCategory.Bourgeois => Role.Bourgeois,
        SocialCategory.Aristocrat => Role.Aristocrat,
        SocialCategory.Peasant => Role.Peasant,
        SocialCategory.Military => Role.Military,
        SocialCategory.Urban => Role.Urban,
        SocialCategory.Religious => Role.Religious,
        SocialCategory.Outlaw => Role.Outlaw,
        SocialCategory.Pauper => Role.Pauper,
        _ => null,
    };

    /// <summary>The kit's age (0 a youth of about sixteen, 1 past seventy) for an age in years.</summary>
    public static float Age01Of(double years) => (float)Math.Clamp((years - 16) / 56, 0, 1);

    private static AgeBand BandOf(float age01) => age01 < 0.3f ? AgeBand.Young : age01 < 0.7f ? AgeBand.Adult : AgeBand.Old;

    private static Art? DrawHuman(HumanArgs a, uint seed, Plate? plate, Action<Art>? onFrame, Func<bool>? filming)
    {
        try
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            var art = Sitters.Draw(a, seed, plate, onFrame, filming);
            Console.WriteLine($"[portrait-art] {(plate != null ? "plate" : a.Role?.ToString() ?? "person")} seed {seed}: {sw.ElapsedMilliseconds} ms{(onFrame != null ? ", filmed" : "")}");
            return art;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"[portrait-art] {a} seed {seed} failed: {ex.Message}");
            return null;
        }
    }

    private static Art? DrawBeast(Kind kind, uint seed, Action<Art>? onFrame, Func<bool>? filming)
    {
        try
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            var art = Beasts.Draw(kind, seed, onFrame, filming);
            Console.WriteLine($"[portrait-art] {kind} seed {seed}: {sw.ElapsedMilliseconds} ms{(onFrame != null ? ", filmed" : "")}");
            return art;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"[portrait-art] {kind} seed {seed} failed: {ex.Message}");
            return null;
        }
    }

    /// <summary>The kit's beast or reptile for a species, by type; null for a person or a species with none.</summary>
    public static Kind? KindOf(Species species) => species switch
    {
        WolfSpecies => Kind.Wolf,
        FoxSpecies => Kind.Fox,
        CatSpecies => Kind.Cat,
        DogSpecies => Kind.Dog,
        BearSpecies => Kind.Bear,
        BoarSpecies => Kind.Boar,
        LionSpecies => Kind.Lion,
        TigerSpecies => Kind.Tiger,
        JaguarSpecies => Kind.Jaguar,
        PumaSpecies => Kind.Puma,
        SnowLeopardSpecies => Kind.SnowLeopard,
        HyenaSpecies => Kind.Hyena,
        WarthogSpecies => Kind.Warthog,
        CrocodileSpecies => Kind.Crocodile,
        GiantMonitorSpecies => Kind.GiantMonitor,
        HornedLizardSpecies => Kind.HornedLizard,
        CaveLizardSpecies => Kind.CaveLizard,
        CarnotaurusSpecies => Kind.Carnotaurus,
        StegosaurusSpecies => Kind.Stegosaurus,
        TriceratopsSpecies => Kind.Triceratops,
        AnkylosaurusSpecies => Kind.Ankylosaurus,
        _ => null,
    };

    /// <summary>Every species a party member can be but a person, with its kit kind (the audit's check).</summary>
    public static IEnumerable<(string Name, Kind? Kind)> SpeciesKinds()
        => SpeciesRegistry.All.Where(s => s is not HumanSpecies).Select(s => (s.DisplayName, KindOf(s)));
}
