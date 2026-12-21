using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace BandCareer.Sim
{
    /// <summary>One album message for the inbox.</summary>
    public sealed class AlbumMessage
    {
        /// <summary>"album" (the record's own news), "press" (later reviews, articles), "milestone" (the first champion),
        /// "fans-lapsed", "fans-returned".</summary>
        public string Kind;
        public string Title;
        public string Body;
        public int? ReleaseId;
        public int? RecordingId;
    }

    /// <summary>
    /// Album news (specs/S3-albums.md "Words and inbox"), on Mondays after every tick. A release-week report per record (with
    /// that week's reviews in it), then a message only when something happened: later reviews bundled one message a week per
    /// record, the first publication to champion the band (a milestone; later champions and souring are lines in the reviews),
    /// a surprise favourite, listeners first rising past a set point or settling below the highest one, an advance single
    /// catching on before its record, a new era, a retrospective article, and fans drifting over a new sound or coming back
    /// (once per release each). Weekly numbers live on the album page. Wording steers away from the band's recent album news.
    /// </summary>
    internal static class AlbumNews
    {
        private static readonly string[] Kinds = { "album", "press", "milestone", "fans-lapsed", "fans-returned" };

        /// <summary>The peak popularity of every advance single's A-side, before the Monday's ticks (to see which caught on).</summary>
        internal static Dictionary<int, double> Snapshot(CareerState s)
        {
            var res = new Dictionary<int, double>();
            foreach (var (rec, _) in AdvanceSingles(s)) res[rec.Id] = rec.PeakPopularity;
            return res;
        }

        /// <summary>Advance singles out now whose record isn't: (A-side, project).</summary>
        private static IEnumerable<(Recording rec, AlbumProject project)> AdvanceSingles(CareerState s)
        {
            foreach (var p in s.Projects)
            {
                if (p.ReleaseDate.HasValue && p.ReleaseDate.Value <= s.Today) continue;
                foreach (var id in p.AdvanceSingles)
                {
                    var single = s.Releases.FirstOrDefault(r => r.Id == id);
                    if (single == null || single.Date > s.Today) continue;
                    var rec = s.Recordings.FirstOrDefault(r => r.Id == single.ASide);
                    if (rec != null) yield return (rec, p);
                }
            }
        }

        /// <summary>
        /// The week's derived album events: advance singles that caught on (against <paramref name="before"/>) and records
        /// first rising past a set point of weekly listens or settling below the highest one they reached.
        /// </summary>
        internal static List<ListeningEvent> Events(World world, CareerState s, Dictionary<int, double> before)
        {
            var t = world.Tuning.Album.Words;
            var events = new List<ListeningEvent>();
            foreach (var (rec, p) in AdvanceSingles(s))
            {
                double was = before != null && before.TryGetValue(rec.Id, out var b) ? b : 0;
                if (was < t.AdvancePopularity && rec.PeakPopularity >= t.AdvancePopularity)
                    events.Add(new ListeningEvent { Kind = ListeningEventKind.AdvanceSingleCaughtOn, RecordingId = rec.Id, ReleaseId = p.ReleaseId });
            }

            var points = (t.SetPoints ?? new int[0]).Where(x => x > 0).OrderBy(x => x).ToList();
            if (points.Count == 0) return events;
            foreach (var rel in Listening.OutAlbums(s))
            {
                var wl = rel.Album.WeeklyListens;
                if (wl.Count < 2) continue; // the release week has its own report
                int last = wl[wl.Count - 1];
                int earlier = wl.Take(wl.Count - 1).Max();
                int rose = points.Where(x => x > earlier && x <= last).DefaultIfEmpty(0).Max();
                if (rose > 0) events.Add(new ListeningEvent { Kind = ListeningEventKind.AlbumListenersRose, ReleaseId = rel.Id, Listens = rose });

                // Settling below the highest point it reached, the first time, after holding above it for a while.
                int top = points.Where(x => x <= rel.Album.PeakListens).DefaultIfEmpty(0).Max();
                if (top <= 0 || last >= top || wl[wl.Count - 2] < top) continue;
                int firstAbove = wl.FindIndex(x => x >= top);
                bool heldThrough = wl.Skip(firstAbove).Take(wl.Count - 1 - firstAbove).All(x => x >= top);
                if (heldThrough && wl.Count - 1 - firstAbove >= t.SetPointHoldWeeks)
                    events.Add(new ListeningEvent { Kind = ListeningEventKind.AlbumListenersFell, ReleaseId = rel.Id, Listens = top });
            }

            return events;
        }

        /// <summary>The week's album messages, from all of the Monday's events.</summary>
        internal static List<AlbumMessage> For(World world, CareerState s, IReadOnlyList<ListeningEvent> events)
        {
            var res = new List<AlbumMessage>();
            if (events.Count == 0) return res;
            var w = new Writer(world, s);
            var released = events.Where(e => e.Kind == ListeningEventKind.AlbumReleased && e.ReleaseId.HasValue).Select(e => e.ReleaseId.Value).Distinct().ToList();

            // The first publication ever to champion the band is a milestone; the others are lines with the reviews.
            var champions = events.Where(e => e.Kind == ListeningEventKind.Championed && e.PublicationId != null).ToList();
            ListeningEvent milestone = null;
            if (champions.Count > 0 && s.Press.Values.Count(m => m.ChampionSince.HasValue) == champions.Select(e => e.PublicationId).Distinct().Count())
                milestone = champions[0];

            foreach (var id in released)
            {
                var rel = s.Releases.FirstOrDefault(r => r.Id == id);
                if (rel != null) res.Add(w.Report(rel, events, milestone));
            }

            // Later reviews, one message a week per record.
            foreach (var g in events.Where(e => (e.Kind == ListeningEventKind.Reviewed || e.Kind == ListeningEventKind.Soured
                                                 || (e.Kind == ListeningEventKind.Championed && e != milestone)) && e.ReleaseId.HasValue)
                         .GroupBy(e => e.ReleaseId.Value))
            {
                if (released.Contains(g.Key)) continue;
                var rel = s.Releases.FirstOrDefault(r => r.Id == g.Key);
                var m = rel == null ? null : w.Reviews(rel, g.ToList());
                if (m != null) res.Add(m);
            }

            if (milestone != null) res.Add(w.Champion(milestone));

            foreach (var e in events)
            {
                AlbumMessage m = null;
                switch (e.Kind)
                {
                    case ListeningEventKind.SurpriseFavourite: m = w.Surprise(e); break;
                    case ListeningEventKind.AlbumListenersRose: m = w.Rising(e); break;
                    case ListeningEventKind.AlbumListenersFell: m = w.Falling(e); break;
                    case ListeningEventKind.AdvanceSingleCaughtOn: m = w.Advance(e); break;
                    case ListeningEventKind.EraRecognised: m = w.Era(e); break;
                    case ListeningEventKind.Reassessed: m = w.Article(e); break;
                }

                if (m != null) res.Add(m);
            }

            var fans = w.Fans(events, ListeningEventKind.FansLapsed, "fans-lapsed", world.Tuning.Album.Words.LapsedMin,
                AlbumNewsWordTemplates.DriftingTitle, AlbumNewsWordTemplates.DriftingBody);
            if (fans != null) res.Add(fans);
            fans = w.Fans(events, ListeningEventKind.FansReturned, "fans-returned", world.Tuning.Album.Words.ReturnedMin,
                AlbumNewsWordTemplates.ReturnedTitle, AlbumNewsWordTemplates.ReturnedBody);
            if (fans != null) res.Add(fans);
            return res;
        }

        /// <summary>Fills album templates for one Monday, steering away from the band's recent album news.</summary>
        private sealed class Writer
        {
            private readonly World _world;
            private readonly CareerState _s;
            private readonly List<string> _recent;

            public Writer(World world, CareerState s)
            {
                _world = world;
                _s = s;
                _recent = WordVariety.Recent(s, m => Kinds.Contains(m.Kind), WordVariety.OtherMemory);
            }

            private string Say(string[] pool, string what, int id, Fills f)
            {
                var rng = Rng.For(_s.Seed, "album-words", what, id, _s.Today.Day);
                string line = f.Fill(WordVariety.Pick(pool, ref rng, _recent));
                _recent.Insert(0, line);
                return line;
            }

            private string Song(int recordingId)
            {
                var rec = _s.Recordings.FirstOrDefault(r => r.Id == recordingId);
                if (rec == null) return "";
                return _s.Repertoire.TryGetValue(rec.SongKey, out var e) ? e.Song.Title : _world.Songs.Song(rec.SongKey)?.Title ?? rec.SongKey;
            }

            private string Pub(string id) => _world.Publications?.FirstOrDefault(p => p.Id == id)?.Name ?? id ?? "";

            private static string Kind(Release rel) => rel.Kind == ReleaseKind.EP ? "EP" : rel.Kind == ReleaseKind.Album ? "album" : "single";

            private string Title(Release rel) => rel.Kind == ReleaseKind.Single && string.IsNullOrEmpty(rel.Title) ? Song(rel.ASide) : rel.Title ?? "";

            private static string N(double n) => ((long) Math.Round(n)).ToString("N0", CultureInfo.InvariantCulture);

            public AlbumMessage Report(Release rel, IReadOnlyList<ListeningEvent> events, ListeningEvent milestone)
            {
                var t = _world.Tuning.Album.Words;
                var al = rel.Album;
                var f = new Fills { Record = Title(rel), Kind = Kind(rel) };
                double committed = al.Scenes.Values.Sum(a => a.LastNewCommitted), samplers = al.Scenes.Values.Sum(a => a.LastNewSamplers);
                double tried = committed + samplers;
                f.N = N(tried);
                double share = tried > 0 ? committed / tried : 0;
                int band = tried < t.TriedMin ? 3 : share >= t.CommitMany ? 0 : share >= t.CommitSome ? 1 : 2;
                var lines = new List<string> { Say(AlbumNewsWordTemplates.ReleasedTried[band], "tried", rel.Id, f) };

                // How the opener held the samplers (the strongest order effect).
                if (band < 3 && rel.Tracks.Count >= 2 && samplers > 0)
                {
                    double heard = 0, kept = 0;
                    foreach (var kv in al.Scenes)
                    {
                        var parts = AlbumAppealModel.Of(_world, _s, rel, kv.Key);
                        var reach = AlbumWeek.Continuation(_world, parts.TrackAppeal);
                        heard += kv.Value.LastNewSamplers;
                        kept += kv.Value.LastNewSamplers * reach[1];
                    }

                    double hold = heard > 0 ? kept / heard : 0;
                    var opener = new Fills { Record = f.Record, Song = Song(rel.Tracks[0]) };
                    if (hold >= t.OpenerStrong) lines.Add(Say(AlbumNewsWordTemplates.OpenerStrong, "opener", rel.Id, opener));
                    else if (hold <= t.OpenerWeak) lines.Add(Say(AlbumNewsWordTemplates.OpenerWeak, "opener", rel.Id, opener));
                }

                // An advance single that had caught on did the groundwork.
                var advance = rel.Tracks.Select(id => _s.Recordings.FirstOrDefault(r => r.Id == id))
                    .Where(r => r != null && r.AppearsOn.Any(x => _s.Releases.Any(y => y.Id == x && y.Kind == ReleaseKind.Single && y.Date < rel.Date)))
                    .OrderByDescending(r => r.PeakPopularity).ThenBy(r => r.Id).FirstOrDefault();
                if (advance != null && advance.PeakPopularity >= t.AdvancePopularity)
                    lines.Add(Say(AlbumNewsWordTemplates.AdvanceHelped, "advance", rel.Id, new Fills { Song = Song(advance.Id) }));

                // The difficult follow-up: after a loved record, fewer of the people trying this one take to it.
                var prev = ChangeModel.Previous(_s, rel);
                if (prev != null && band < 3)
                {
                    double loved = ChangeModel.Loved(prev);
                    if (loved >= t.FollowUpLoved && share < loved * t.FollowUpDrop)
                        lines.Add(Say(AlbumNewsWordTemplates.FollowUp, "followup", rel.Id, new Fills { Prev = Title(prev), Record = f.Record }));
                }

                // The week's reviews.
                var reviews = ReviewsOn(rel);
                if (reviews.Count == 0) lines.Add(Say(AlbumNewsWordTemplates.ReviewsNone, "noreviews", rel.Id, f));
                else
                {
                    lines.Add(reviews.Count == 1
                        ? Say(AlbumNewsWordTemplates.ReviewsIntroOne, "reviews", rel.Id, f)
                        : Say(AlbumNewsWordTemplates.ReviewsIntroMany, "reviews", rel.Id, new Fills { N = AlbumWords.Number(reviews.Count) }));
                    lines.AddRange(Quoted(rel, reviews));
                }

                lines.AddRange(PressLines(rel, events, milestone));
                return new AlbumMessage
                {
                    Kind = "album", ReleaseId = rel.Id, Title = AlbumWords.Capitalise(Say(AlbumNewsWordTemplates.ReleasedTitle, "released", rel.Id, f)),
                    Body = Join(lines),
                };
            }

            /// <summary>Champions (other than the milestone) and souring this week, as lines.</summary>
            private IEnumerable<string> PressLines(Release rel, IEnumerable<ListeningEvent> events, ListeningEvent milestone)
            {
                foreach (var e in events.Where(e => e.ReleaseId == rel.Id && e != milestone))
                {
                    if (e.Kind == ListeningEventKind.Championed) yield return Say(AlbumNewsWordTemplates.ChampionLine, "champion-line", rel.Id, new Fills { Pub = Pub(e.PublicationId) });
                    if (e.Kind == ListeningEventKind.Soured) yield return Say(AlbumNewsWordTemplates.SouredLine, "soured", rel.Id, new Fills { Pub = Pub(e.PublicationId) });
                }
            }

            /// <summary>Reviews of the record written today.</summary>
            private List<(string pub, PressReview review)> ReviewsOn(Release rel) =>
                _s.Press.SelectMany(kv => kv.Value.Reviews.Where(r => r.ReleaseId == rel.Id && r.Date == _s.Today).Select(r => (kv.Key, r)))
                    .OrderBy(x => x.Key, StringComparer.Ordinal).ToList();

            /// <summary>The most a message quotes; the rest are on the record's page.</summary>
            internal const int MostQuoted = 2;

            /// <summary>The warmest review and, if it differs, the coolest; then how many more there are.</summary>
            private IEnumerable<string> Quoted(Release rel, List<(string pub, PressReview review)> reviews)
            {
                if (reviews.Count <= MostQuoted) return reviews.Select(Quote).ToList();
                var best = reviews.OrderByDescending(r => r.review.Verdict).First();
                var worst = reviews.OrderBy(r => r.review.Verdict).First();
                var picked = new List<(string pub, PressReview review)> { best };
                picked.Add(worst.review.Verdict < best.review.Verdict - 0.2
                    ? worst
                    : reviews.Where(r => r.pub != best.pub).OrderByDescending(r => r.review.Verdict).First());
                var lines = picked.Select(Quote).ToList();
                lines.Add(Say(AlbumNewsWordTemplates.ReviewsMore, "reviews-more", rel.Id, new Fills { N = AlbumWords.Number(reviews.Count - picked.Count) }));
                return lines;
            }

            private string Quote((string pub, PressReview review) x) => Pub(x.pub) + ": \"" + x.review.Line + "\"";

            public AlbumMessage Reviews(Release rel, List<ListeningEvent> events)
            {
                var reviews = ReviewsOn(rel);
                var lines = new List<string>();
                if (reviews.Count > 0)
                {
                    if (reviews.Any(r => r.review.Late)) lines.Add(Say(AlbumNewsWordTemplates.ReviewsLateIntro, "late", rel.Id, new Fills()));
                    lines.AddRange(Quoted(rel, reviews));
                }

                lines.AddRange(PressLines(rel, events, null));
                if (lines.Count == 0) return null;
                var f = new Fills { Record = Title(rel), Pub = reviews.Count > 0 ? Pub(reviews[0].pub) : "", N = AlbumWords.Number(reviews.Count) };
                string title = reviews.Count == 1
                    ? Say(AlbumNewsWordTemplates.ReviewsTitleOne, "reviews-title", rel.Id, f)
                    : Say(AlbumNewsWordTemplates.ReviewsTitleMany, "reviews-title", rel.Id, f);
                return new AlbumMessage { Kind = "press", ReleaseId = rel.Id, Title = AlbumWords.Capitalise(title), Body = Join(lines) };
            }

            public AlbumMessage Champion(ListeningEvent e)
            {
                var rel = _s.Releases.FirstOrDefault(r => r.Id == e.ReleaseId);
                var f = new Fills { Pub = Pub(e.PublicationId), Record = rel == null ? "" : Title(rel) };
                return new AlbumMessage
                {
                    Kind = "milestone", ReleaseId = e.ReleaseId, Title = AlbumWords.Capitalise(Say(AlbumNewsWordTemplates.ChampionTitle, "champion", 0, f)),
                    Body = Say(AlbumNewsWordTemplates.ChampionBody, "champion-body", 0, f),
                };
            }

            public AlbumMessage Surprise(ListeningEvent e)
            {
                var rel = _s.Releases.FirstOrDefault(r => r.Id == e.ReleaseId);
                if (rel == null) return null;
                var single = rel.Tracks.Select(id => _s.Recordings.FirstOrDefault(r => r.Id == id))
                    .Where(r => r != null && r.AppearsOn.Any(x => _s.Releases.Any(y => y.Id == x && y.Kind == ReleaseKind.Single && y.Date <= _s.Today)))
                    .OrderByDescending(r => r.Scenes.Values.Sum(a => a.Engaged + a.Core)).ThenBy(r => r.Id).FirstOrDefault();
                var f = new Fills
                {
                    Song = Song(e.RecordingId), Record = Title(rel), Single = single == null ? "the singles" : Song(single.Id),
                    Nth = AlbumWords.Ordinal(rel.Tracks.IndexOf(e.RecordingId) + 1),
                };
                return new AlbumMessage
                {
                    Kind = "album", ReleaseId = rel.Id, RecordingId = e.RecordingId,
                    Title = AlbumWords.Capitalise(Say(AlbumNewsWordTemplates.SurpriseTitle, "surprise", rel.Id, f)),
                    Body = Say(AlbumNewsWordTemplates.SurpriseBody, "surprise-body", rel.Id, f),
                };
            }

            public AlbumMessage Rising(ListeningEvent e)
            {
                var rel = _s.Releases.FirstOrDefault(r => r.Id == e.ReleaseId);
                if (rel == null) return null;
                var f = new Fills { Record = Title(rel), N = N(e.Listens) };
                return new AlbumMessage
                {
                    Kind = "album", ReleaseId = rel.Id, Title = AlbumWords.Capitalise(Say(AlbumNewsWordTemplates.RisingTitle, "rising", rel.Id, f)),
                    Body = Say(AlbumNewsWordTemplates.RisingBody, "rising-body", rel.Id, f),
                };
            }

            public AlbumMessage Falling(ListeningEvent e)
            {
                var rel = _s.Releases.FirstOrDefault(r => r.Id == e.ReleaseId);
                if (rel == null) return null;
                var f = new Fills { Record = Title(rel), N = N(e.Listens), Peak = N(rel.Album.PeakListens) };
                return new AlbumMessage
                {
                    Kind = "album", ReleaseId = rel.Id, Title = AlbumWords.Capitalise(Say(AlbumNewsWordTemplates.FallingTitle, "falling", rel.Id, f)),
                    Body = Say(AlbumNewsWordTemplates.FallingBody, "falling-body", rel.Id, f),
                };
            }

            public AlbumMessage Advance(ListeningEvent e)
            {
                var project = _s.Projects.FirstOrDefault(p => p.AdvanceSingles.Any(id => _s.Releases.Any(r => r.Id == id && r.ASide == e.RecordingId)));
                if (project == null) return null;
                var f = new Fills { Song = Song(e.RecordingId), Record = project.DisplayName(false), Kind = project.Format == ReleaseKind.EP ? "EP" : "album" };
                return new AlbumMessage
                {
                    Kind = "album", ReleaseId = project.ReleaseId, RecordingId = e.RecordingId,
                    Title = AlbumWords.Capitalise(Say(AlbumNewsWordTemplates.AdvanceTitle, "advance", e.RecordingId, f)),
                    Body = Say(AlbumNewsWordTemplates.AdvanceBody, "advance-body", e.RecordingId, f),
                };
            }

            public AlbumMessage Era(ListeningEvent e)
            {
                var eras = _s.Identity.Eras;
                int i = eras.FindIndex(x => x.Releases.Contains(e.ReleaseId ?? -1));
                if (i <= 0) return null;
                var rel = _s.Releases.FirstOrDefault(r => r.Id == e.ReleaseId);
                var f = new Fills { Era = eras[i].Name, OldEra = eras[i - 1].Name, Record = rel == null ? "" : Title(rel) };
                return new AlbumMessage
                {
                    Kind = "album", ReleaseId = e.ReleaseId, Title = AlbumWords.Capitalise(Say(AlbumNewsWordTemplates.EraTitle, "era", eras[i].Id, f)),
                    Body = AlbumWords.Capitalise(Say(AlbumNewsWordTemplates.EraBody, "era-body", eras[i].Id, f)),
                };
            }

            public AlbumMessage Article(ListeningEvent e)
            {
                var rel = _s.Releases.FirstOrDefault(r => r.Id == e.ReleaseId);
                var r = rel?.Standing?.Reassessments.LastOrDefault(x => x.Story != ReassessmentStory.None);
                if (r == null) return null;
                var f = new Fills { Pub = Pub(r.PublicationId), Record = Title(rel), Years = AlbumWords.Number(r.Years) };
                return new AlbumMessage
                {
                    Kind = "press", ReleaseId = rel.Id, Title = AlbumWords.Capitalise(Say(AlbumNewsWordTemplates.ArticleTitle, "article", rel.Id, f)),
                    Body = AlbumWords.Capitalise(Say(AlbumNewsWordTemplates.ArticleBody[(int) r.Story - 1], "article-body", rel.Id, f)),
                };
            }

            /// <summary>Fans drifting (or coming back) this week, all scenes together: once per release, past a minimum.</summary>
            public AlbumMessage Fans(IReadOnlyList<ListeningEvent> events, ListeningEventKind kind, string msgKind, int min, string[] titles, string[] bodies)
            {
                var byScene = events.Where(e => e.Kind == kind && e.SceneId != null).GroupBy(e => e.SceneId)
                    .Select(g => (scene: g.Key, n: g.Sum(e => e.Listens))).OrderByDescending(x => x.n).ThenBy(x => x.scene, StringComparer.Ordinal).ToList();
                int total = byScene.Sum(x => x.n);
                if (total < Math.Max(1, min)) return null;
                var latest = _s.Releases.Where(r => r.Date <= _s.Today).OrderByDescending(r => r.Date.Day).ThenByDescending(r => r.Id).FirstOrDefault();
                if (latest == null) return null;
                if (_s.Inbox.Any(m => m.Kind == msgKind && m.Date >= latest.Date)) return null;
                var f = new Fills { Scene = SceneName(byScene[0].scene), N = N(total), Record = Title(latest) };
                return new AlbumMessage
                {
                    Kind = msgKind, ReleaseId = latest.Kind == ReleaseKind.Single ? (int?) null : latest.Id,
                    RecordingId = latest.Kind == ReleaseKind.Single ? latest.ASide : (int?) null,
                    Title = AlbumWords.Capitalise(Say(titles, msgKind, latest.Id, f)), Body = AlbumWords.Capitalise(Say(bodies, msgKind + "-body", latest.Id, f)),
                };
            }

            private string SceneName(string id)
            {
                var name = _world.Scenes.FirstOrDefault(x => x.Id == id)?.Name ?? id;
                return name.Length > 1 && char.IsUpper(name[0]) && char.IsLower(name[1]) ? char.ToLowerInvariant(name[0]) + name.Substring(1) : name;
            }

            private static string Join(List<string> lines) => string.Join("\n", lines.Where(l => !string.IsNullOrEmpty(l)).Select(AlbumWords.Capitalise));
        }

        /// <summary>The placeholders an album news line can use.</summary>
        internal sealed class Fills
        {
            public string Record, Kind, Song, Single, Nth, N, Peak, Pub, Scene, Era, OldEra, Prev, Years;

            public string Fill(string template) =>
                template.Replace("{record}", Record ?? "").Replace("{kind}", Kind ?? "").Replace("{song}", Song ?? "").Replace("{single}", Single ?? "")
                    .Replace("{nth}", Nth ?? "").Replace("{n}", N ?? "").Replace("{peak}", Peak ?? "").Replace("{pub}", Pub ?? "")
                    .Replace("{scene}", Scene ?? "").Replace("{era}", Era ?? "").Replace("{oldera}", OldEra ?? "").Replace("{prev}", Prev ?? "")
                    .Replace("{years}", Years ?? "");
        }
    }
}
