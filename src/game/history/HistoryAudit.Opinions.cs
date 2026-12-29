using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Cathedral.Game.History;

// What the books of a country hold of history: that every kind of event is told somewhere, each with
// every stance, so every kind of historical mind can be met; that no two minds of history of one world
// share a name; and that a region that knows anything usually knows things that hang together, which is
// what a mind of history goes looking for.
public static partial class HistoryAudit
{
    private sealed class OpinionTally
    {
        private readonly Dictionary<(EventKind, Stance), int> _told = new();
        private readonly Dictionary<EventKind, int> _neutral = new();
        private readonly Dictionary<EventKind, int> _happened = new();
        private readonly List<int> _perRegion = new();
        private int _regions, _knowing, _disputed, _events, _lonely, _opinions;

        public void Add(List<string> faults, string where, WorldHistory h)
        {
            foreach (var r in h.Books.SelectMany(b => b.References).Where(r => r.Event != null && r.Stance == Stance.Neutral))
                _neutral[Opinions.KindOf(r.Event!)] = _neutral.GetValueOrDefault(Opinions.KindOf(r.Event!)) + 1;

            foreach (var e in h.Chronology.Events.Where(e => Iconography.IsSubject(e)))
                _happened[Opinions.KindOf(e)] = _happened.GetValueOrDefault(Opinions.KindOf(e)) + 1;

            for (int region = 0; region < h.Geography.Regions.Count; region++)
            {
                _regions++;
                var here = Opinions.InRegion(h, region);
                if (here.Count == 0) continue;
                _knowing++;
                _perRegion.Add(here.Count);
                foreach (var o in here) _told[(o.Kind, o.Stance)] = _told.GetValueOrDefault((o.Kind, o.Stance)) + 1;
                var byEvent = here.GroupBy(o => o.Event).ToList();
                _events += byEvent.Count;
                _disputed += byEvent.Count(g => g.Count() > 1);
                _opinions += here.Count;
                _lonely += here.Count(o => !here.Any(x => x != o && HistoryGraph.AreRelated(o.Event, x.Event)));
            }

            var names = new Dictionary<(EventKind, string), HistoricEvent>();
            foreach (var e in h.Empire.Chronology.Events.Concat(h.Chronology.Events).Where(e => Iconography.IsSubject(e)))
            {
                var key = (Opinions.KindOf(e), Opinions.ObjectOf(e, h));
                if (string.IsNullOrWhiteSpace(key.Item2)) faults.Add($"{where}: nothing to name a mind of «{e.Describe()}» after");
                if (!names.TryAdd(key, e)) faults.Add($"{where}: two events are both the {key.Item1} of {key.Item2} ({e.Describe()})");
            }
        }

        public void Report(StringBuilder sb, List<string> faults)
        {
            sb.AppendLine("OPINIONS");
            sb.AppendLine("--------");
            sb.AppendLine($"  {_knowing} of {_regions} regions hold an opinion of history, {(_perRegion.Count == 0 ? 0 : _perRegion.Average()):0.0} each where any; "
                        + $"{_disputed} of {_events} events are taken more than one way in one region; "
                        + $"{_lonely} of {_opinions} opinions are related to no other of their region.");
            sb.AppendLine("  event             happened  neutral*   " + string.Join("  ", Opinions.Stances.Select(s => $"{s,6}")) + "      (* times told by the worlds' own books)");
            foreach (EventKind kind in Enum.GetValues<EventKind>())
            {
                var row = Opinions.Stances.Select(s => _told.GetValueOrDefault((kind, s))).ToList();
                sb.AppendLine($"  {kind,-16}  {_happened.GetValueOrDefault(kind),8}  {_neutral.GetValueOrDefault(kind),8}   " + string.Join("  ", row.Select(n => $"{n,6}")));
                for (int i = 0; i < row.Count; i++)
                    if (row[i] == 0) faults.Add($"no book of any sampled world takes a {kind} with {Opinions.Stances[i]}: that mind of history can never be met");
            }
            sb.AppendLine();
        }
    }
}
