using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace BandCareer.Sim
{
    public enum AlbumStoryEventKind
    {
        AdvanceSingle,
        Released,
        Review,
        Championed,
        Soured,
        /// <summary>Its busiest week, when that came after the release week.</summary>
        Peak,
        SurpriseFavourite,
        LaterSingle,
        /// <summary>A second wave of listeners long after release.</summary>
        Rediscovered,
        /// <summary>A retrospective article (a checkpoint with a story).</summary>
        Reassessed,
        EraRecognised,
    }

    /// <summary>One dated thing that happened to a record, in words.</summary>
    public sealed class AlbumStoryEvent
    {
        public GameDate Date;
        public AlbumStoryEventKind Kind;
        /// <summary>The track it's about (singles, surprise favourite).</summary>
        public int? RecordingId;
        /// <summary>The single it's about (advance and later singles).</summary>
        public int? SingleId;
        public string PublicationId;
        public string Text;
    }

    /// <summary>One track as the album page shows it, in running order.</summary>
    public sealed class AlbumStoryTrack
    {
        public int Number;
        public int RecordingId;
        public string SongKey;
        public string Title;
        public double Minutes;
        /// <summary>Out as a single before the record (advance) or after it (later).</summary>
        public bool AdvanceSingle;
        public bool LaterSingle;
        /// <summary>People who like the track and keep coming back to it (engaged and core), every scene.</summary>
        public int Listeners;
        public double Popularity;
        /// <summary>Popularity in words; null when barely anyone (the screen shows "-").</summary>
        public string PopularityWords;
        /// <summary>Standing among the band's fans in words; null when there's nothing to say.</summary>
        public string StandingWords;
        public int TimesPlayedLive;
    }

    /// <summary>
    /// The album page and its story (specs/S3-albums.md "The album story and page data"): a read model of one EP or album,
    /// built from the save every time. The same data feeds the words and CareerSim. It never ranks or rates a record or a
    /// song: the facts and the words say what happened.
    /// </summary>
    public sealed class AlbumStory
    {
        public int ReleaseId;
        public int? ProjectId;
        public string Title;
        public ReleaseKind Kind;
        public GameDate Date;
        public string Artwork;
        /// <summary>"an EP", "an album", "a double album".</summary>
        public string FormatWords;
        public double Minutes;
        public List<AlbumStoryTrack> Tracks = new List<AlbumStoryTrack>();
        public AlbumSound Sound;
        /// <summary>The era it belongs to (its name, the player's if renamed), or null before any era; Departure when it was a one-off inside it.</summary>
        public string Era;
        public bool Departure;
        public string EraWords;
        /// <summary>Single release ids, oldest first.</summary>
        public List<int> AdvanceSingles = new List<int>();
        public List<int> LaterSingles = new List<int>();
        public List<ReviewView> Reviews = new List<ReviewView>();
        public string AttentionWords;
        /// <summary>Null with no reviews (no acclaim either way).</summary>
        public string AcclaimWords;
        public List<int> WeeklyListens = new List<int>();
        public long TotalListens;
        public int PeakListens;
        public int PeakWeek;
        /// <summary>People: whole-record listeners still with it, its lasting core, everyone who tried it.</summary>
        public int Committed;
        public int Core;
        public int Tried;
        public int FansWon;
        public int? SurpriseFavourite;
        /// <summary>Its tracks the band plays live most, recording ids (up to three, only ones played).</summary>
        public List<int> MostPlayedLive = new List<int>();
        /// <summary>Retrospective articles: checkpoints that found a story.</summary>
        public List<Reassessment> Articles = new List<Reassessment>();
        public string SeenNow;
        /// <summary>What happened to it, oldest first.</summary>
        public List<AlbumStoryEvent> Events = new List<AlbumStoryEvent>();
    }

    internal static class AlbumStoryModel
    {
        internal static AlbumStory Of(Career c, CareerState s, Release rel)
        {
            var world = c.World;
            var t = world.Tuning.Album;
            var w = t.Words;
            var al = rel.Album ?? new AlbumListening();
            var story = new AlbumStory
            {
                ReleaseId = rel.Id, ProjectId = rel.ProjectId, Title = rel.Title, Kind = rel.Kind, Date = rel.Date, Artwork = rel.Artwork,
                WeeklyListens = al.WeeklyListens.ToList(), TotalListens = al.TotalListens, PeakListens = al.PeakListens, PeakWeek = al.PeakWeek,
                FansWon = al.FansWon, SurpriseFavourite = al.SurpriseFavourite,
                Committed = (int) Math.Round(al.Scenes.Values.Sum(a => a.Committed)), Core = (int) Math.Round(al.Scenes.Values.Sum(a => a.Core)),
                Tried = (int) Math.Round(al.Scenes.Values.Sum(a => a.FansHeard + a.PublicHeard)),
            };
            var ev = story.Events;
            var rng = Rng.For(s.Seed, "album-story", rel.Id);
            string Pick(string[] pool) => WordVariety.Pick(pool, ref rng, null);
            var fills = new AlbumNews.Fills { Record = rel.Title, Kind = rel.Kind == ReleaseKind.EP ? "EP" : "album" };
            string Say(string[] pool, Action<AlbumNews.Fills> set = null)
            {
                var f = new AlbumNews.Fills { Record = fills.Record, Kind = fills.Kind };
                set?.Invoke(f);
                return AlbumWords.Capitalise(f.Fill(Pick(pool)));
            }

            // The record: format, length, sound, tracks.
            var recs = rel.Tracks.Select(id => s.Recordings.FirstOrDefault(r => r.Id == id)).ToList();
            story.Minutes = recs.Where(r => r != null).Sum(r => AlbumTracks.Minutes(world, s, r.SongKey));
            story.FormatWords = AlbumNewsWordTemplates.FormatWords[rel.Kind == ReleaseKind.EP ? 0 : story.Minutes > t.Formats.Album.MaxMinutes ? 2 : 1];
            story.Sound = rel.ProjectId.HasValue && s.Projects.Any(p => p.Id == rel.ProjectId.Value) ? c.AlbumSound(s, rel.ProjectId.Value) : null;

            var singles = s.Releases.Where(x => x.Kind == ReleaseKind.Single && x.Date <= s.Today && SidesOf(x).Any(rel.Tracks.Contains))
                .OrderBy(x => x.Date.Day).ThenBy(x => x.Id).ToList();
            foreach (var single in singles)
            {
                bool advance = single.Date < rel.Date;
                (advance ? story.AdvanceSingles : story.LaterSingles).Add(single.Id);
                ev.Add(new AlbumStoryEvent
                {
                    Date = single.Date, Kind = advance ? AlbumStoryEventKind.AdvanceSingle : AlbumStoryEventKind.LaterSingle, RecordingId = single.ASide,
                    SingleId = single.Id, Text = Say(advance ? AlbumNewsWordTemplates.StoryAdvance : AlbumNewsWordTemplates.StoryLater, f => f.Song = c.SongTitle(s, Key(s, single.ASide))),
                });
            }

            for (int i = 0; i < recs.Count; i++)
            {
                var r = recs[i];
                if (r == null) continue;
                var mine = singles.Where(x => SidesOf(x).Contains(r.Id)).ToList();
                var standing = c.Standing(s, r.SongKey);
                story.Tracks.Add(new AlbumStoryTrack
                {
                    Number = i + 1, RecordingId = r.Id, SongKey = r.SongKey, Title = c.SongTitle(s, r.SongKey), Minutes = AlbumTracks.Minutes(world, s, r.SongKey),
                    AdvanceSingle = mine.Any(x => x.Date < rel.Date), LaterSingle = mine.Any(x => x.Date >= rel.Date),
                    Listeners = (int) Math.Round(r.Scenes.Values.Sum(a => a.Engaged + a.Core)), Popularity = r.Popularity,
                    PopularityWords = Words.PopularityWords(world, r.Popularity), StandingWords = standing == SongStanding.None ? null : Words.StandingWords(standing),
                    TimesPlayedLive = s.Reputation.TryGetValue(r.SongKey, out var rep) ? rep.TimesPlayedLive + rep.TimesSimulated : 0,
                });
            }

            story.MostPlayedLive = story.Tracks.Where(x => x.TimesPlayedLive > 0).OrderByDescending(x => x.TimesPlayedLive).ThenBy(x => x.Number)
                .Take(3).Select(x => x.RecordingId).ToList();

            if (rel.Date <= s.Today) ev.Add(new AlbumStoryEvent { Date = rel.Date, Kind = AlbumStoryEventKind.Released, Text = Say(AlbumNewsWordTemplates.StoryReleased) });

            // The press: reviews, champions and souring, in the order they came.
            var press = PressWeek.Summary(world, s, rel);
            story.Reviews = press.Reviews;
            story.AttentionWords = AttentionWords(w, press.Attention);
            story.AcclaimWords = AcclaimWords(t, press);
            foreach (var r in press.Reviews)
            {
                ev.Add(new AlbumStoryEvent
                {
                    Date = r.Date, Kind = AlbumStoryEventKind.Review, PublicationId = r.PublicationId,
                    Text = Say(r.Late ? AlbumNewsWordTemplates.StoryLateReview : AlbumNewsWordTemplates.StoryReview, f => f.Pub = r.Name),
                });
                if (!s.Press.TryGetValue(r.PublicationId, out var mem)) continue;
                if (mem.ChampionSince == r.Date)
                    ev.Add(new AlbumStoryEvent { Date = r.Date, Kind = AlbumStoryEventKind.Championed, PublicationId = r.PublicationId, Text = Say(AlbumNewsWordTemplates.StoryChampion, f => f.Pub = r.Name) });
                if (mem.SouredOn == r.Date)
                    ev.Add(new AlbumStoryEvent { Date = r.Date, Kind = AlbumStoryEventKind.Soured, PublicationId = r.PublicationId, Text = Say(AlbumNewsWordTemplates.StorySoured, f => f.Pub = r.Name) });
            }

            // Its listeners over time: the busiest week if it came later, a surprise favourite, a second wave.
            var first = rel.Date.OnOrAfter(DayOfWeek.Monday);
            GameDate Week(int week) => first.AddDays(7 * (week - 1));
            if (al.PeakWeek > 1)
                ev.Add(new AlbumStoryEvent
                {
                    Date = Week(al.PeakWeek), Kind = AlbumStoryEventKind.Peak,
                    Text = Say(AlbumNewsWordTemplates.StoryPeak, f => f.N = al.PeakListens.ToString("N0", CultureInfo.InvariantCulture)),
                });
            if (al.SurpriseFavourite.HasValue && al.SurpriseOn.HasValue)
                ev.Add(new AlbumStoryEvent
                {
                    Date = al.SurpriseOn.Value, Kind = AlbumStoryEventKind.SurpriseFavourite, RecordingId = al.SurpriseFavourite,
                    Text = Say(AlbumNewsWordTemplates.StorySurprise, f => f.Song = c.SongTitle(s, Key(s, al.SurpriseFavourite.Value))),
                });
            int again = Rediscovered(w, al);
            if (again > 0) ev.Add(new AlbumStoryEvent { Date = Week(again), Kind = AlbumStoryEventKind.Rediscovered, Text = Say(AlbumNewsWordTemplates.StoryRediscovered) });

            // How it's seen years on: the articles, and how it's seen now.
            foreach (var r in rel.Standing?.Reassessments.Where(x => x.Story != ReassessmentStory.None) ?? Enumerable.Empty<Reassessment>())
            {
                story.Articles.Add(r.Copy());
                string pub = world.Publications?.FirstOrDefault(p => p.Id == r.PublicationId)?.Name ?? r.PublicationId ?? "";
                ev.Add(new AlbumStoryEvent
                {
                    Date = r.Date, Kind = AlbumStoryEventKind.Reassessed, PublicationId = r.PublicationId,
                    Text = Say(AlbumNewsWordTemplates.StoryReassessed[(int) r.Story - 1], f =>
                    {
                        f.Pub = pub;
                        f.Years = AlbumWords.Number(r.Years);
                    }),
                });
            }

            story.SeenNow = SeenNow(t, rel);

            // Its place in the band's history.
            var eras = s.Identity?.Eras ?? new List<Era>();
            var era = eras.FirstOrDefault(e => e.Releases.Contains(rel.Id) || e.Departures.Contains(rel.Id));
            if (era != null)
            {
                story.Era = era.Name;
                story.Departure = era.Departures.Contains(rel.Id);
                story.EraWords = new AlbumNews.Fills { Era = era.Name }.Fill(story.Departure ? AlbumNewsWordTemplates.EraDeparture[0] : AlbumNewsWordTemplates.EraPart[0]);
                story.EraWords = AlbumWords.Capitalise(story.EraWords);
                if (era.RecognisedOn.HasValue && era.Releases.Contains(rel.Id) && rel.Date <= era.RecognisedOn.Value)
                    ev.Add(new AlbumStoryEvent
                    {
                        Date = era.RecognisedOn.Value, Kind = AlbumStoryEventKind.EraRecognised,
                        Text = Say(era.Releases[0] == rel.Id ? AlbumNewsWordTemplates.StoryEraStart : AlbumNewsWordTemplates.StoryEraJoined, f => f.Era = era.Name),
                    });
            }

            story.Events = ev.Select((e, i) => (e, i)).OrderBy(x => x.e.Date.Day).ThenBy(x => x.i).Select(x => x.e).ToList();
            return story;
        }

        private static IEnumerable<int> SidesOf(Release single)
        {
            if (single.ASide > 0) yield return single.ASide;
            if (single.BSide.HasValue) yield return single.BSide.Value;
        }

        private static string Key(CareerState s, int recordingId) => s.Recordings.FirstOrDefault(r => r.Id == recordingId)?.SongKey ?? "";

        internal static string AttentionWords(AlbumWordsTuning w, int count)
        {
            var words = AlbumNewsWordTemplates.AttentionWords;
            int i = count <= 0 ? 0 : count < w.AttentionFew ? 1 : count < w.AttentionWide ? 2 : count < w.AttentionEverywhere ? 3 : 4;
            return words[Math.Min(i, words.Length - 1)];
        }

        internal static string AcclaimWords(AlbumTuning t, PressSummary press)
        {
            if (press.Acclaim == null || press.Reviews.Count == 0) return null;
            if (press.Reviews.Count >= 2 && press.Reviews.Max(r => r.Verdict) - press.Reviews.Min(r => r.Verdict) >= t.Words.SplitSpread)
                return AlbumNewsWordTemplates.AcclaimSplit[0];
            return AlbumNewsWordTemplates.AcclaimWords[(int) PressWeek.Band(t.Press, press.Acclaim.Value)];
        }

        /// <summary>How the record is seen now, against how it was received (a record nobody reviewed counts as reassess.noReception).</summary>
        internal static string SeenNow(AlbumTuning t, Release rel)
        {
            var words = AlbumNewsWordTemplates.SeenNow;
            var st = rel.Standing;
            if (st?.Retrospective == null) return words[0];
            if (st.Reassessments.Any(x => x.Story == ReassessmentStory.Defining)) return words[4];
            double from = st.Reception ?? t.Reassess.NoReception;
            double moved = st.Retrospective.Value - from;
            return moved >= t.Words.SeenMoved ? words[1] : moved <= -t.Words.SeenMoved ? words[2] : words[3];
        }

        /// <summary>The week (from 1) a second wave of listeners began, long after release; 0 if none.</summary>
        internal static int Rediscovered(AlbumWordsTuning w, AlbumListening al)
        {
            var wl = al.WeeklyListens;
            int window = Math.Max(1, w.RediscoverWindow);
            for (int i = Math.Max(window, w.RediscoverAfterWeeks); i < wl.Count; i++)
            {
                int low = wl.Skip(i - window).Take(window).Min();
                if (wl[i] >= w.RediscoverRise * Math.Max(1, low) && wl[i] >= w.RediscoverPeakShare * al.PeakListens) return i + 1;
            }

            return 0;
        }
    }

    public sealed partial class Career
    {
        /// <summary>An EP's or album's page and story: tracks, sound, era, singles, press, listeners over time, how it's seen now, dated events.</summary>
        public AlbumStory AlbumStory(CareerState state, int releaseId) => AlbumStoryModel.Of(this, state, AlbumRelease(state, releaseId));

        /// <summary>
        /// The band's artistic reputation in words ("a cult name among punk writers", "widely respected"). Never a number.
        /// </summary>
        public string ReputationWords(CareerState state)
        {
            var w = Tuning.Album.Words;
            var rep = ArtisticReputationModel.Of(World, state);
            var words = AlbumNewsWordTemplates.ReputationWords;
            if (rep.Value >= w.ReputationWide) return words[3];
            if (rep.Value >= w.ReputationRespected) return words[2];
            var best = rep.Scenes.OrderByDescending(kv => kv.Value).ThenBy(kv => kv.Key, StringComparer.Ordinal).FirstOrDefault();
            if (best.Key != null && best.Value >= w.ReputationSome)
            {
                var name = World.Scenes.FirstOrDefault(x => x.Id == best.Key)?.Name ?? best.Key;
                if (name.Length > 1 && char.IsUpper(name[0]) && char.IsLower(name[1])) name = char.ToLowerInvariant(name[0]) + name.Substring(1);
                return words[1].Replace("{scene}", name);
            }

            return words[0];
        }

        /// <summary>
        /// When the band has moved far from what people know it for (public identity against current direction past
        /// album.words.knownForOldGap), a line saying so, naming the era people still think of. Null otherwise.
        /// </summary>
        public string IdentityWords(CareerState state)
        {
            var view = IdentityOf(state);
            if (view.Gap == null || view.Gap.Value < Tuning.Album.Words.KnownForOldGap) return null;
            var rng = Rng.For(state.Seed, "identity-words", state.Today.Day / 28);
            var eras = state.Identity.Eras;
            Era nearest = null;
            double best = double.MaxValue;
            foreach (var era in eras)
            {
                var sound = IdentityModel.SoundOfRecords(World, state, era.Releases).Average;
                double d = IdentityModel.Distance(view.Public, sound);
                if (d < best)
                {
                    best = d;
                    nearest = era;
                }
            }

            // Known for an era the band has left behind, or for something else inside the same one.
            var direction = IdentityModel.Distance(view.Direction, nearest == null ? view.Public : IdentityModel.SoundOfRecords(World, state, nearest.Releases).Average);
            if (nearest != null && direction >= Tuning.Album.Words.KnownForOldGap)
                return AlbumWords.Capitalise(WordVariety.Pick(AlbumNewsWordTemplates.KnownForOld, ref rng, null).Replace("{era}", nearest.Name));
            return WordVariety.Pick(AlbumNewsWordTemplates.KnownForOther, ref rng, null);
        }
    }
}
