using System;
using System.Collections.Generic;
using System.Linq;

namespace BandCareer.Sim
{
    /// <summary>The band's identities in one view: what people know it for, what it makes now, and its eras.</summary>
    public sealed class IdentityView
    {
        /// <summary>attribute id -> 0..10: the public identity (empty until people have heard something).</summary>
        public Dictionary<string, double> Public = new Dictionary<string, double>();
        /// <summary>attribute id -> 0..10: the current direction (latest release, project in progress, recent live). Empty with none.</summary>
        public Dictionary<string, double> Direction = new Dictionary<string, double>();
        /// <summary>How far the band now is from what people know it for (root-mean-square, 0..10 scale); null without both.</summary>
        public double? Gap;
        public List<Era> Eras = new List<Era>();
    }

    /// <summary>A record's sound for identity: attribute averages and, for EPs and albums, their variation.</summary>
    internal sealed class Sound
    {
        public Dictionary<string, double> Average = new Dictionary<string, double>();
        public Dictionary<string, double> Variation = new Dictionary<string, double>();
        public bool HasVariation;
    }

    /// <summary>
    /// Identities and eras (specs/S3-albums.md "Identities and eras"), on Mondays after the listening, album and press ticks.
    /// Eras: each release, once out, joins the current era when it sounds like it, or waits as a possible change; once the
    /// changed releases hold and add up to album.eraSustain (albums weigh most), they start a new era in hindsight. A change
    /// that doesn't hold (one acoustic EP between two loud albums) is a temporary departure inside its era. Public identity:
    /// what the people who currently care about the band's records (and its gigs) hear, moving a little each week.
    /// No random draws but the era names' ("era-name").
    /// </summary>
    public static class IdentityWeek
    {
        /// <param name="bd">The designer breakdown, filled when given: each new release's era decision and the public identity's movement.</param>
        public static List<ListeningEvent> Run(World world, CareerState s, Breakdown bd = null)
        {
            var events = new List<ListeningEvent>();
            Eras(world, s, events, bd);
            UpdatePublic(world, s, bd);
            return events;
        }

        // ---- eras ----

        private static void Eras(World world, CareerState s, List<ListeningEvent> events, Breakdown bd)
        {
            var id = s.Identity;
            var t = world.Tuning.Album;
            var seen = new HashSet<int>(id.Eras.SelectMany(e => e.Releases.Concat(e.Departures)).Concat(id.Pending));
            var fresh = s.Releases.Where(r => r.Date <= s.Today && !seen.Contains(r.Id) && Recordings(r).Count > 0)
                .OrderBy(r => r.Date.Day).ThenBy(r => r.Id).ToList();
            var eb = fresh.Count > 0 ? bd?.Add("eras", fresh.Count, "new releases placed") : null;
            foreach (var rel in fresh)
            {
                var sound = IdentityModel.SoundOf(world, s, rel);
                var rb = eb?.Add("release " + rel.Id, 0, rel.Title);
                if (id.Eras.Count == 0)
                {
                    var first = new Era { Id = 1, Start = rel.Date, Releases = { rel.Id } };
                    id.Eras.Add(first);
                    Rename(world, s, first);
                    if (rb != null) rb.Note = (rel.Title ?? "") + ": the first era";
                    continue;
                }

                var era = id.Eras[id.Eras.Count - 1];
                // T49: an era of singles only was the band finding its sound; its first EP or album joins it (with any changes
                // waiting) and from then on the era sounds like its records.
                if (rel.Kind != ReleaseKind.Single && !HasRecord(s, era.Releases))
                {
                    era.Releases.AddRange(id.Pending);
                    id.Pending.Clear();
                    era.Releases.Add(rel.Id);
                    Rename(world, s, era);
                    if (rb != null) rb.Note = (rel.Title ?? "") + ": the first record, joins " + era.Name;
                    continue;
                }

                double toEra = IdentityModel.Distance(t, sound, IdentityModel.SoundOfRecords(world, s, era.Releases));
                if (rb != null)
                {
                    rb.Add("distance to era", toEra, "change past album.eraDistance " + t.EraDistance.ToString("0.0#"));
                    if (id.Pending.Count > 0) rb.Add("distance to waiting changes", IdentityModel.Distance(t, sound, IdentityModel.SoundOfRecords(world, s, id.Pending)));
                }

                // T49: one song strays further than a record's average, so a single gets album.identity.singleSlack more room;
                // and a single never decides the fate of an EP or album change that is waiting.
                bool single = rel.Kind == ReleaseKind.Single;
                double room = t.EraDistance + (single ? t.Identity.SingleSlack : 0);
                bool recordWaiting = HasRecord(s, id.Pending);
                if (single && recordWaiting)
                {
                    double toPending = IdentityModel.Distance(t, sound, IdentityModel.SoundOfRecords(world, s, id.Pending));
                    if (toEra <= room && toEra <= toPending)
                    {
                        era.Releases.Add(rel.Id);
                        if (rb != null) rb.Note = (rel.Title ?? "") + ": joins " + era.Name + "; the change waiting goes on waiting";
                        continue;
                    }

                    if (toPending > room)
                    {
                        era.Departures.Add(rel.Id);
                        if (rb != null) rb.Note = (rel.Title ?? "") + ": a one-off single; the change waiting goes on waiting";
                        continue;
                    }
                }
                else if (toEra <= room)
                {
                    if (rb != null) rb.Note = (rel.Title ?? "") + ": joins " + era.Name + (id.Pending.Count > 0 ? "; the changes waiting were one-offs" : "");
                    // Back to the era's sound: whatever wandered off in between was a temporary departure.
                    era.Departures.AddRange(id.Pending);
                    id.Pending.Clear();
                    era.Releases.Add(rel.Id);
                    Rename(world, s, era);
                    continue;
                }

                // A change. If it doesn't sound like the other changes waiting either, those were one-offs.
                if (id.Pending.Count > 0 && IdentityModel.Distance(t, sound, IdentityModel.SoundOfRecords(world, s, id.Pending)) > room)
                {
                    era.Departures.AddRange(id.Pending);
                    id.Pending.Clear();
                }

                id.Pending.Add(rel.Id);
                double weight = id.Pending.Sum(x => IdentityModel.Weight(t.Identity, s.Releases.First(r => r.Id == x)));
                if (rb != null)
                {
                    rb.Add("changed weight", weight, "a new era at album.eraSustain " + t.EraSustain.ToString("0.0#"));
                    rb.Note = (rel.Title ?? "") + (weight < t.EraSustain ? ": a change; waits to see if it holds" : ": the change has held, a new era");
                }

                if (weight < t.EraSustain) continue;

                // The change has held: a new era, starting with its first record.
                var start = s.Releases.First(r => r.Id == id.Pending[0]).Date;
                era.End = start;
                var next = new Era { Id = era.Id + 1, Start = start, Releases = id.Pending.ToList(), RecognisedOn = s.Today };
                id.Pending.Clear();
                id.Eras.Add(next);
                Rename(world, s, next);
                events.Add(new ListeningEvent { Kind = ListeningEventKind.EraRecognised, ReleaseId = next.Releases[0] });
            }
        }

        /// <summary>An automatic name from the era's defining record (its first album, else EP, else single). Never over the player's.</summary>
        private static void Rename(World world, CareerState s, Era era)
        {
            if (era.Renamed) return;
            var rels = era.Releases.Select(x => s.Releases.FirstOrDefault(r => r.Id == x)).Where(r => r != null).ToList();
            var defining = rels.FirstOrDefault(r => r.Kind == ReleaseKind.Album) ?? rels.FirstOrDefault(r => r.Kind == ReleaseKind.EP) ?? rels.FirstOrDefault();
            if (defining == null) return;
            var pool = AlbumWordTemplates.EraNames;
            var rng = Rng.For(s.Seed, "era-name", era.Id);
            era.Name = pool[rng.Int(0, pool.Length)].Replace("{record}", defining.Title ?? "");
        }

        // ---- public identity ----

        /// <summary>
        /// Moves the public identity album.identityDrift of the way toward what people care about now: each out recording's
        /// sound by its engaged listeners and core, each EP or album by its committed listeners and core, and the recent
        /// live songs by the London fans. A record few people took to barely counts.
        /// </summary>
        private static void UpdatePublic(World world, CareerState s, Breakdown bd)
        {
            var target = IdentityModel.PublicTarget(world, s);
            if (target == null) return;
            var pub = s.Identity.Public;
            var was = bd == null ? null : new Dictionary<string, double>(pub);
            if (pub.Count == 0)
            {
                foreach (var kv in target) pub[kv.Key] = kv.Value;
            }
            else
            {
                double drift = world.Tuning.Album.IdentityDrift;
                foreach (var kv in target)
                    pub[kv.Key] = pub.TryGetValue(kv.Key, out var v) ? v + drift * (kv.Value - v) : kv.Value;
            }

            if (bd == null) return;
            var pb = bd.Add("public identity", 0, was.Count == 0 ? "set for the first time" : "moves album.identityDrift of the way each week");
            pb.Add("moved", was.Count == 0 ? 0 : IdentityModel.Distance(pub, was), "root-mean-square, 0..10");
            pb.Add("still to go", IdentityModel.Distance(target, pub), "to what the people who care hear now");
            var dir = IdentityModel.Direction(world, s);
            if (dir.Count > 0) pb.Add("gap to current direction", IdentityModel.Distance(pub, dir));
        }

        internal static List<int> Recordings(Release r) => IdentityModel.RecordingsOf(r);

        private static bool HasRecord(CareerState s, IEnumerable<int> releaseIds) =>
            releaseIds.Any(x => s.Releases.Any(r => r.Id == x && r.Kind != ReleaseKind.Single));
    }

    internal static class IdentityModel
    {
        internal static List<int> RecordingsOf(Release r)
        {
            if (r.Kind != ReleaseKind.Single) return r.Tracks.ToList();
            var ids = new List<int>();
            if (r.ASide > 0) ids.Add(r.ASide);
            if (r.BSide.HasValue) ids.Add(r.BSide.Value);
            return ids;
        }

        internal static double Weight(IdentityTuning t, Release r) =>
            r.Kind == ReleaseKind.Album ? t.AlbumWeight : r.Kind == ReleaseKind.EP ? t.EpWeight : t.SingleWeight;

        internal static Sound SoundOf(World world, CareerState s, Release rel)
        {
            var ids = RecordingsOf(rel).Where(x => s.Recordings.Any(r => r.Id == x)).ToList();
            var profile = AlbumTracks.ProfileOf(world, s, ids);
            var res = new Sound { HasVariation = rel.Kind != ReleaseKind.Single && ids.Count >= 3 };
            foreach (var a in world.Attributes.Select(x => x.Id))
            {
                res.Average[a] = profile.Has(a) ? profile[a].Average : SongCatalog.Neutral;
                res.Variation[a] = profile.Has(a) ? profile[a].Variation : 0;
            }

            return res;
        }

        /// <summary>The sound of an era or of the changes waiting: its EPs and albums when it has any, else its singles (T49).</summary>
        internal static Sound SoundOfRecords(World world, CareerState s, IReadOnlyCollection<int> releaseIds)
        {
            var records = releaseIds.Where(x => s.Releases.Any(r => r.Id == x && r.Kind != ReleaseKind.Single)).ToList();
            return SoundOf(world, s, records.Count > 0 ? records : releaseIds);
        }

        /// <summary>The sound of several releases together, each weighted by its kind (albums most).</summary>
        internal static Sound SoundOf(World world, CareerState s, IEnumerable<int> releaseIds)
        {
            var t = world.Tuning.Album.Identity;
            var res = new Sound();
            double w = 0, wv = 0;
            var attrs = world.Attributes.Select(x => x.Id).ToList();
            foreach (var a in attrs)
            {
                res.Average[a] = 0;
                res.Variation[a] = 0;
            }

            foreach (var id in releaseIds)
            {
                var rel = s.Releases.FirstOrDefault(r => r.Id == id);
                if (rel == null) continue;
                var one = SoundOf(world, s, rel);
                double rw = Weight(t, rel);
                w += rw;
                foreach (var a in attrs) res.Average[a] += rw * one.Average[a];
                if (!one.HasVariation) continue;
                wv += rw;
                foreach (var a in attrs) res.Variation[a] += rw * one.Variation[a];
            }

            foreach (var a in attrs)
            {
                res.Average[a] = w > 0 ? res.Average[a] / w : SongCatalog.Neutral;
                res.Variation[a] = wv > 0 ? res.Variation[a] / wv : 0;
            }

            res.HasVariation = wv > 0;
            return res;
        }

        /// <summary>Root-mean-square distance of the averages, plus VariationWeight x that of the variation when both have it.</summary>
        internal static double Distance(AlbumTuning t, Sound a, Sound b)
        {
            double d = Distance(a.Average, b.Average);
            if (!a.HasVariation || !b.HasVariation) return d;
            return d + t.Identity.VariationWeight * Distance(a.Variation, b.Variation);
        }

        /// <summary>Root-mean-square difference over the attributes both have (0..10 scale).</summary>
        internal static double Distance(IReadOnlyDictionary<string, double> a, IReadOnlyDictionary<string, double> b)
        {
            double sum = 0;
            int n = 0;
            foreach (var kv in a)
            {
                if (!b.TryGetValue(kv.Key, out var v)) continue;
                sum += (kv.Value - v) * (kv.Value - v);
                n++;
            }

            return n == 0 ? 0 : Math.Sqrt(sum / n);
        }

        /// <summary>Songs played in the band's last LiveGigs gigs, one entry per play.</summary>
        internal static List<string> RecentLive(CareerState s, int gigs) =>
            s.Gigs.OrderByDescending(g => g.Date.Day).ThenByDescending(g => g.Id).Take(Math.Max(0, gigs)).SelectMany(g => g.SongKeys).ToList();

        /// <summary>What people who care about the band hear in it now (null when nobody does yet).</summary>
        internal static Dictionary<string, double> PublicTarget(World world, CareerState s)
        {
            var t = world.Tuning.Album.Identity;
            var attrs = world.Attributes.Select(x => x.Id).ToList();
            var sum = attrs.ToDictionary(a => a, a => 0.0);
            double w = 0;
            void Add(double weight, Func<string, double> value)
            {
                if (weight <= 0) return;
                w += weight;
                foreach (var a in attrs) sum[a] += weight * value(a);
            }

            foreach (var rec in s.Recordings.Where(r => r.IsOut(s.Today)))
            {
                double care = rec.Scenes.Values.Sum(a => a.Engaged + a.Core);
                if (care <= 0) continue;
                var profile = AlbumTracks.Profile(world, s, rec.SongKey);
                Add(care, a => profile[a]);
            }

            foreach (var rel in Listening.OutAlbums(s))
            {
                double care = rel.Album.Scenes.Values.Sum(a => a.Committed + a.Core) * t.AlbumListenerWeight;
                if (care <= 0) continue;
                var sound = SoundOf(world, s, rel);
                Add(care, a => sound.Average[a]);
            }

            var live = RecentLive(s, t.LiveGigs);
            if (live.Count > 0)
            {
                double perPlay = t.LiveWeight * s.Fans.Values.Sum(f => (double) f.Total) / live.Count;
                foreach (var key in live)
                {
                    var profile = AlbumTracks.Profile(world, s, key);
                    Add(perPlay, a => profile[a]);
                }
            }

            if (w < 1) return null;
            return attrs.ToDictionary(a => a, a => sum[a] / w);
        }

        /// <summary>What the band makes now: its latest release, the project in progress and its recent live songs, equally.</summary>
        internal static Dictionary<string, double> Direction(World world, CareerState s)
        {
            var attrs = world.Attributes.Select(x => x.Id).ToList();
            var parts = new List<Func<string, double>>();
            var latest = s.Releases.Where(r => r.Date <= s.Today && RecordingsOf(r).Count > 0).OrderByDescending(r => r.Date.Day).ThenByDescending(r => r.Id).FirstOrDefault();
            if (latest != null)
            {
                var sound = SoundOf(world, s, latest);
                parts.Add(a => sound.Average[a]);
            }

            var project = s.Projects.Where(p => p.StatusOn(s.Today) == ProjectStatus.InDevelopment).OrderByDescending(p => p.Id).FirstOrDefault();
            var ids = project == null ? new List<int>() : project.Tracks.Concat(project.Recordings).Distinct().Where(x => s.Recordings.Any(r => r.Id == x)).ToList();
            if (ids.Count > 0)
            {
                var profile = AlbumTracks.ProfileOf(world, s, ids);
                parts.Add(a => profile.Has(a) ? profile[a].Average : SongCatalog.Neutral);
            }

            var live = RecentLive(s, world.Tuning.Album.Identity.LiveGigs);
            if (live.Count > 0)
            {
                var profiles = live.Select(k => AlbumTracks.Profile(world, s, k)).ToList();
                parts.Add(a => profiles.Average(p => p[a]));
            }

            return parts.Count == 0 ? new Dictionary<string, double>() : attrs.ToDictionary(a => a, a => parts.Average(f => f(a)));
        }

        /// <summary>
        /// Change counts as sustained (devoted fans can lapse too) while the changed releases waiting already weigh half of
        /// album.eraSustain, or within ChangeTuning.SustainedWeeks of a new era.
        /// </summary>
        internal static bool SustainedChange(World world, CareerState s)
        {
            var t = world.Tuning.Album;
            var id = s.Identity;
            double pending = id.Pending.Select(x => s.Releases.FirstOrDefault(r => r.Id == x)).Where(r => r != null).Sum(r => Weight(t.Identity, r));
            if (pending >= t.EraSustain / 2) return true;
            return id.Eras.Count >= 2 && s.Today.DaysSince(id.Eras[id.Eras.Count - 1].Start) <= t.Change.SustainedWeeks * 7;
        }
    }

    public sealed partial class Career
    {
        /// <summary>The band's public identity, current direction and eras.</summary>
        public IdentityView IdentityOf(CareerState state)
        {
            var view = new IdentityView
            {
                Public = new Dictionary<string, double>(state.Identity.Public),
                Direction = IdentityModel.Direction(World, state),
                Eras = state.Identity.Eras.Select(e => e.Copy()).ToList(),
            };
            if (view.Public.Count > 0 && view.Direction.Count > 0) view.Gap = IdentityModel.Distance(view.Public, view.Direction);
            return view;
        }

        /// <summary>The player renames an era. An automatic name never replaces it afterwards.</summary>
        public Outcome<Era> RenameEra(CareerState state, int eraId, string name)
        {
            if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("an era needs a name", nameof(name));
            var next = state.Clone();
            var era = next.Identity.Eras.FirstOrDefault(e => e.Id == eraId) ?? throw new ArgumentException("no such era", nameof(eraId));
            era.Name = name.Trim();
            era.Renamed = true;
            return new Outcome<Era>(next, era);
        }
    }
}
