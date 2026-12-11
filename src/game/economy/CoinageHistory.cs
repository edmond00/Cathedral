using System;
using System.Collections.Generic;
using System.Linq;
using Cathedral.Game.History;
using Cathedral.Game.History.Generation;

namespace Cathedral.Game.Economy;

/// <summary>
/// Tells the story of a world's money by reading its finished history in order: who struck coins,
/// who took up a neighbour's, what the empire imposed, and what was put away after the Hatching.
///
/// <para><b>Why a second pass and not seeds.</b> Money follows politics and never leads it here: no
/// realm rises or falls for its coinage. Read off the chronology once it is written, the story draws
/// from streams of its own (<c>history-coinage</c>, and a fork of the world's language) and so can never
/// move a realm, a name or a book of the history it reads. The events it writes are kept in
/// <see cref="WorldCoinage.Events"/>, beside the chronology rather than in it.</para>
///
/// <para><b>The rules, in the order the chronology meets them</b>:</para>
/// <list type="bullet">
/// <item><b>A realm founded</b> keeps the coinage of the realm it came out of (more often while that
/// coinage is the empire's and the empire stands), else takes up one already passing on the world
/// (more often the more coinages there are), else strikes its own. A province or a commandery of the
/// empire, or a realm an empire figure rules, takes the imperial coinage.</item>
/// <item><b>A new ruler</b> may strike a coinage of their own (a reform), or take up the coinage most
/// used around them; while the empire trades with the world, a native realm may take up the
/// empire's.</item>
/// <item><b>The conquest completed</b> imposes the imperial coinage on every realm still standing.</item>
/// <item><b>After the Hatching</b> a realm reckoning in the empire's coinage may, at each new ruler, put
/// it away and go back to a coinage it had before, or strike a new one.</item>
/// <item><b>At the present</b> every standing realm has a coinage, and the world holds between
/// <see cref="WorldCoinage.MinSystems"/> and <see cref="WorldCoinage.MaxSystems"/> of them: too many and
/// the least used are given up for a neighbour's; too few and a realm sharing one strikes its own.</item>
/// </list>
/// </summary>
public sealed class CoinageHistory
{
    private readonly WorldHistory _history;
    private readonly Random _rng;
    private readonly WorldLanguage _names;
    private readonly WorldCoinage _coinage;
    private HashSet<string> _coinNames = new(StringComparer.OrdinalIgnoreCase);
    private HashSet<string> _systemNames = new(StringComparer.OrdinalIgnoreCase);
    private WorldIcons _icons = new();

    private readonly Dictionary<Realm, CoinSystem> _current = new();
    /// <summary>The last coinage of its own a realm reckoned in, for going back to after the empire.</summary>
    private readonly Dictionary<Realm, CoinSystem> _native = new();
    private readonly List<Realm> _alive = new();
    /// <summary>Realms the chronology has dissolved so far (not <c>Realm.Dissolved</c>, which is the end state).</summary>
    private readonly HashSet<Realm> _dead = new();
    private bool _contact, _hatched;
    private int _nextId;

    private CoinageHistory(WorldHistory history, Random rng, WorldLanguage names)
    {
        _history = history;
        _rng = rng;
        _names = names;
        _coinage = new WorldCoinage(history);
    }

    public static WorldCoinage Build(WorldHistory history, Random rng, WorldLanguage names)
    {
        var b = new CoinageHistory(history, rng, names);
        b.Run();
        return b._coinage;
    }

    private CoinSystem Imperial
    {
        get
        {
            if (_coinage.Imperial != null) return _coinage.Imperial;
            var imperial = ImperialCoinage.Create();
            _coinage.Imperial = imperial;
            _coinage.Register(imperial);
            return imperial;
        }
    }

    private void Run()
    {
        foreach (var e in _history.Chronology.Events)
        {
            if (e.Scope != HistoryScope.World) continue;
            if (!_hatched && e.Date.Round >= HistoryCalendar.HatchingRound) _hatched = true;
            switch (e)
            {
                case ImperialEvent { Stage: ImperialStage.Contact }:
                    _contact = true;
                    break;
                case ImperialEvent { Stage: ImperialStage.ConquestCompleted } done:
                    foreach (var r in _alive.ToList())
                        if (_current.GetValueOrDefault(r) != Imperial) Change(r, Imperial, CoinageChange.Imposed, done.Date);
                    break;
                case ImperialEvent { Stage: ImperialStage.Stranding }:
                    _hatched = true;
                    break;
                case FactionFoundedEvent { Faction: Realm founded }:
                    Ensure(founded, e.Date);
                    break;
                case RealmSplitEvent split:
                    Ensure(split.Breakaway, e.Date);
                    break;
                case AccessionEvent { Office: Realm realm } acc:
                    if (!_current.ContainsKey(realm)) Ensure(realm, e.Date);
                    else if (realm.Founder != acc.Figure) NewRuler(realm, acc.Figure, e.Date);
                    break;
                case TerritoryEvent t:
                    Ensure(t.Gainer, e.Date);
                    break;
                case FactionDissolvedEvent { Faction: Realm gone }:
                    _alive.Remove(gone);
                    _dead.Add(gone);
                    break;
            }
        }

        Settle();
    }

    // ── A realm's first coinage ─────────────────────────────────────────────────

    private void Ensure(Realm realm, HistoricDate date)
    {
        if (_current.ContainsKey(realm)) return;
        if (!_alive.Contains(realm) && !_dead.Contains(realm)) _alive.Add(realm);

        if (IsImperialRealm(realm))
        {
            Change(realm, Imperial, CoinageChange.Imposed, date);
            return;
        }

        var parent = realm.Predecessor != null ? _current.GetValueOrDefault(realm.Predecessor) : null;
        if (parent != null)
        {
            double keep = parent.IsImperial ? (_hatched ? 0.55 : 0.85) : 0.6;
            if (_rng.NextDouble() < keep) { Change(realm, parent, CoinageChange.Kept, date); return; }
        }

        int systems = InUse().Count;
        double adopt = systems >= WorldCoinage.MaxSystems - 2 ? 0.9 : systems >= 6 ? 0.65 : systems >= 4 ? 0.45 : systems >= 2 ? 0.25 : 0.05;
        if (systems > 0 && _rng.NextDouble() < adopt)
        {
            Change(realm, PickExisting(realm, allowImperial: _hatched || _contact, date), CoinageChange.Adopted, date);
            return;
        }

        Change(realm, Mint(realm, realm.Ruler ?? realm.Founder, date), CoinageChange.Minted, date);
    }

    private bool IsImperialRealm(Realm realm)
        => !_hatched && (realm.Government is Government.ImperialProvince or Government.Commandery
                         || realm.Founder?.Scope == HistoryScope.Empire);

    // ── A new ruler ─────────────────────────────────────────────────────────────

    private void NewRuler(Realm realm, HistoricFigure ruler, HistoricDate date)
    {
        var now = _current[realm];
        if (realm.Government is Government.ImperialProvince or Government.Commandery && !_hatched) return;

        if (now.IsImperial)
        {
            // Under the empire a native ruler keeps its coin; once it is gone, the coin is put away
            // ruler by ruler, back to an old coinage of the realm's or on to a new one.
            if (!_hatched || _rng.NextDouble() >= 0.22) return;
            if (_native.TryGetValue(realm, out var old) && _rng.NextDouble() < 0.6)
                Change(realm, old, CoinageChange.Restored, date, previous: now);
            else if (InUse().Count < WorldCoinage.MaxSystems)
                Change(realm, Mint(realm, ruler, date, reformOf: now), CoinageChange.Reformed, date, previous: now);
            return;
        }

        if (_contact && !_hatched && _rng.NextDouble() < 0.05)
        {
            Change(realm, Imperial, CoinageChange.Adopted, date);
            return;
        }

        double roll = _rng.NextDouble();
        if (roll < 0.012 && InUse().Count < WorldCoinage.MaxSystems - 2)
            Change(realm, Mint(realm, ruler, date, reformOf: now), CoinageChange.Reformed, date, previous: now);
        else if (roll < 0.03)
        {
            var other = PickExisting(realm, allowImperial: _hatched || _contact, date);
            if (other != now) Change(realm, other, CoinageChange.Adopted, date);
        }
    }

    // ── Changes ─────────────────────────────────────────────────────────────────

    private void Change(Realm realm, CoinSystem system, CoinageChange change, HistoricDate date, CoinSystem? previous = null)
    {
        previous ??= _current.GetValueOrDefault(realm);
        _current[realm] = system;
        if (!system.IsImperial) _native[realm] = system;
        if (!_alive.Contains(realm) && !_dead.Contains(realm)) _alive.Add(realm);
        _coinage.Events.Add(new CoinageEvent(date, realm, system, change, previous));
    }

    private CoinSystem Mint(Realm realm, HistoricFigure? ruler, HistoricDate date, CoinSystem? reformOf = null)
    {
        int capital = realm.CapitalRegion >= 0 ? realm.CapitalRegion : realm.Regions.FirstOrDefault(-1);
        var profile = capital >= 0 ? _history.Geography.Regions[capital] : null;
        string place = capital >= 0 ? _history.RegionNames[capital] : _names.PlaceName();
        var ground = new CoinSystemGenerator.Ground(profile?.IsMountainous ?? false, profile?.IsForested ?? false,
                                                    profile?.Coastal ?? false);

        Fresh();
        var system = CoinSystemGenerator.Generate(_rng, _names, $"c{_nextId++}", realm, place, ruler, ground,
                                                  _coinNames, _icons, _systemNames);
        system.Origin = realm;
        system.Minted = date;
        system.ReformOf = reformOf;
        _coinage.Register(system);
        return system;
    }

    /// <summary>
    /// A coinage already passing on the world, for a realm to take up: a neighbour's first (a realm
    /// trades with those beside it), weighted by how many realms reckon in it.
    /// </summary>
    private CoinSystem PickExisting(Realm realm, bool allowImperial, HistoricDate date)
    {
        var near = new List<CoinSystem>();
        foreach (var other in _alive)
        {
            if (other == realm || !_current.TryGetValue(other, out var s)) continue;
            if (s.IsImperial && !allowImperial) continue;
            bool neighbour = realm.Regions.Any(r => _history.Geography.Regions[r].Neighbours.Any(other.Regions.Contains));
            near.Add(s);
            if (neighbour) { near.Add(s); near.Add(s); }
        }
        if (near.Count == 0)
            return InUse().FirstOrDefault(s => allowImperial || !s.IsImperial) ?? Mint(realm, realm.Ruler, date);
        return near[_rng.Next(near.Count)];
    }

    private List<CoinSystem> InUse()
    {
        var list = new List<CoinSystem>();
        foreach (var r in _alive)
            if (_current.TryGetValue(r, out var s) && !list.Contains(s)) list.Add(s);
        return list;
    }

    // ── The present ─────────────────────────────────────────────────────────────

    private void Settle()
    {
        var present = HistoricDate.At(HistoryCalendar.PresentRound);
        var living = _history.LivingRealms.ToList();
        foreach (var r in living) Ensure(r, present);

        List<CoinSystem> Used() => living.Select(r => _current[r]).Distinct().ToList();
        HistoricDate Recently(Realm r)
        {
            int last = _coinage.Events.Where(e => e.Realm == r).Select(e => e.Date.Round).DefaultIfEmpty(r.Founded.Round).Max();
            int from = Math.Max(last + 1, HistoryCalendar.PresentRound - 30);
            return HistoricDate.At(Math.Min(HistoryCalendar.PresentRound, from + _rng.Next(Math.Max(1, HistoryCalendar.PresentRound - from + 1))));
        }

        // Too many: the least used coinage is given up for the most used one around its realms.
        for (int guard = 0; Used().Count > WorldCoinage.MaxSystems && guard < 64; guard++)
        {
            var used = Used();
            var weakest = used.OrderBy(s => living.Count(r => _current[r] == s))
                              .ThenBy(s => living.Where(r => _current[r] == s).Sum(r => r.Regions.Count))
                              .ThenByDescending(s => _coinage.AllSystems.IndexOf(s)).First();
            foreach (var r in living.Where(r => _current[r] == weakest).ToList())
            {
                var target = NeighbourSystem(r, living, except: weakest)
                          ?? used.Where(s => s != weakest).OrderByDescending(s => living.Count(x => _current[x] == s)).First();
                Change(r, target, CoinageChange.Adopted, Recently(r));
            }
        }

        // Too few: a realm sharing a coinage with others strikes its own.
        for (int guard = 0; Used().Count < WorldCoinage.MinSystems && guard < 64; guard++)
        {
            var shared = Used().Where(s => living.Count(r => _current[r] == s) >= 2)
                               .OrderByDescending(s => living.Count(r => _current[r] == s)).FirstOrDefault();
            if (shared == null) break;
            var realm = living.Where(r => _current[r] == shared).OrderBy(r => r.Regions.Count).ThenBy(r => _history.Realms.IndexOf(r)).First();
            var when = Recently(realm);
            Change(realm, Mint(realm, realm.Ruler, when, reformOf: shared), CoinageChange.Reformed, when, previous: shared);
        }

        foreach (var r in living) _coinage.Set(r, _current[r]);
        _coinage.Current.AddRange(Used());

        // Fewer standing realms than coinages a world must have: older coinages still circulate,
        // the most recently given up first, and failing those one the land had before any realm.
        foreach (var old in _coinage.AllSystems.AsEnumerable().Reverse().ToList())
        {
            if (_coinage.Current.Count >= WorldCoinage.MinSystems) break;
            if (!_coinage.Current.Contains(old)) _coinage.Current.Add(old);
        }
        while (_coinage.Current.Count < WorldCoinage.MinSystems)
        {
            string place = _names.PlaceName();
            var ground = new CoinSystemGenerator.Ground(false, false, false);
            Fresh();
            foreach (var cur in _coinage.Current)
            {
                _systemNames.Add(cur.Name);
                foreach (var c in cur.Coins) { _coinNames.Add(c.Name); _icons.Reserve(c.Glyph, c.Color); }
            }
            var old = CoinSystemGenerator.Generate(_rng, _names, $"c{_nextId++}", null, place, null, ground,
                                                   _coinNames, _icons, _systemNames);
            _coinage.Register(old);
            _coinage.Current.Add(old);
        }

        Distinguish();
        _coinage.Events.Sort((a, b) => a.Date.Round.CompareTo(b.Date.Round));
    }

    /// <summary>
    /// Today's coinages were struck apart from one another as each was minted, but a coinage can come
    /// back into use (the empire's arriving, an old one restored, one still circulating) beside a newer
    /// one that took its names. The purse must tell every coin of today apart, so the later of two
    /// alike is renamed or given another icon here: the empire's first, then the most used.
    /// </summary>
    private void Distinguish()
    {
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var systemNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var icons = new WorldIcons();
        var order = _coinage.Current.OrderByDescending(s => s.IsImperial)
                                    .ThenByDescending(s => _coinage.RealmsUsing(s).Count())
                                    .ThenBy(s => _coinage.AllSystems.IndexOf(s)).ToList();
        foreach (var s in order)
        {
            for (int k = 2; !systemNames.Add(s.Name); k++) s.Name = $"{s.Name.TrimEnd('0','1','2','3','4','5','6','7','8','9',' ')} {k}";
            foreach (var c in s.Coins)
            {
                if (!names.Add(c.Name))
                {
                    string fresh;
                    int guard = 0;
                    do fresh = c.Name.Contains(' ') || guard > 3 ? $"{_names.Word().ToLowerInvariant()}" : $"{c.Material.Word()} {c.Name}";
                    while (!names.Add(fresh) && ++guard < 20);
                    c.Name = fresh;
                    c.Plural = Coin.Pluralise(fresh);
                }
                c.Glyph = icons.Claim(c.Glyph, c.Color, c.Material, CoinGenerator.GlyphsOf(c.Material));
            }
        }
    }

    /// <summary>
    /// Names and icons are kept apart only among the coinages passing at the time: a coinage given up
    /// two thousand rounds ago may have had a salt cake too. Unique against every coinage ever struck,
    /// a world's names ran out within its history and its icons ran out with them.
    /// </summary>
    private void Fresh()
    {
        _coinNames = new(StringComparer.OrdinalIgnoreCase);
        _systemNames = new(StringComparer.OrdinalIgnoreCase);
        _icons = new WorldIcons();
        var passing = InUse();
        if (_coinage.Imperial != null && !passing.Contains(_coinage.Imperial)) passing.Add(_coinage.Imperial);
        foreach (var s in passing)
        {
            _systemNames.Add(s.Name);
            foreach (var c in s.Coins)
            {
                _coinNames.Add(c.Name);
                _icons.Reserve(c.Glyph, c.Color);
            }
        }
    }

    private CoinSystem? NeighbourSystem(Realm realm, List<Realm> living, CoinSystem except)
    {
        var counts = new List<(CoinSystem S, int N)>();
        foreach (var other in living)
        {
            if (other == realm || _current[other] == except) continue;
            bool neighbour = realm.Regions.Any(r => _history.Geography.Regions[r].Neighbours.Any(other.Regions.Contains));
            if (!neighbour) continue;
            int i = counts.FindIndex(c => c.S == _current[other]);
            if (i < 0) counts.Add((_current[other], 1)); else counts[i] = (counts[i].S, counts[i].N + 1);
        }
        return counts.OrderByDescending(c => c.N).Select(c => c.S).FirstOrDefault();
    }
}
