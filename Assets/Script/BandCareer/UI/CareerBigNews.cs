using System;
using System.Collections.Generic;
using System.Linq;
using BandCareer.Sim;

namespace BandCareer.Game.UI
{
    /// <summary>Something a band would still talk about years later.</summary>
    public sealed class BigNews
    {
        public string Title, Body;
        /// <summary>The song or the record it's about, or null.</summary>
        public string SongKey;
        public Release Album;
        /// <summary>What it's about, as an icon over the title.</summary>
        public Glyph Icon = Glyph.Milestone;
        /// <summary>A record award to show when there's no cover or song: a gold disc.</summary>
        public bool Award;
    }

    /// <summary>Big news as it's shown: where and when, the news itself, biggest first, and a number if there's one to it.</summary>
    public sealed class BigStory
    {
        public string Where, When;
        public List<BigNews> News;
        public int? Number;
        public string Counted;
        /// <summary>Green's label and what it opens, or null to go back to what's underneath.</summary>
        public string ButtonLabel;
        public Func<CareerScreen> Opens;
    }

    /// <summary>
    /// Which gigs and weeks get more than a report or a message. Only what happened counts, as the save has it; an ordinary
    /// night or week has nothing here.
    /// </summary>
    public static class CareerBigNews
    {
        private const int EarlierGigs = 3, SmallCrowd = 100, ManyPapers = 5;

        // ---- Gigs ----

        /// <summary>A gig to remember, or null for most of them.</summary>
        public static BigStory Of(GigResult gig)
        {
            var news = Night(gig);
            if (news.Count == 0) return null;
            var record = gig.Record;
            return new BigStory
            {
                Where = CareerApp.World.City.Venue(record.VenueId)?.Name ?? "", When = CareerApp.LongDate(record.Date) + ", Year " + record.Date.Year, News = news,
                Number = record.Attendance, Counted = record.SoldOut ? "people, and not a ticket left" : record.Attendance == 1 ? "person came" : "people came",
                ButtonLabel = "GigReport",
            };
        }

        private static List<BigNews> Night(GigResult gig)
        {
            var news = new List<BigNews>();
            var state = CareerApp.State;
            var record = gig.Record;
            string venue = CareerApp.World.City.Venue(record.VenueId)?.Name ?? "";
            void Add(WordsMessage words, Glyph icon, string song = null) => news.Add(new BigNews { Title = words.Title, Body = words.Body, SongKey = song, Icon = icon });

            if (gig.FirstSellOut) Add(Words.FirstSellOut(CareerApp.World, state, gig), Glyph.Ticket);
            if (gig.SungBackSong != null) Add(LiveReleaseWords.SungBack(state, record.Id, gig.SungBackSong, venue), Glyph.Fans, gig.SungBackSong);
            if (gig.SingAlongStory != null) Add(LiveReleaseWords.SingAlongStory(state, record.Id, gig.SingAlongStory, venue), Glyph.Fans, gig.SingAlongStory.SongKey);
            if (gig.BadGig || gig.CutShort) return news;

            var before = state.Gigs.TakeWhile(g => g.Id != record.Id).ToList();
            if (before.Count < EarlierGigs || record.Attendance < SmallCrowd) return news;
            int filled = before.Where(g => g.SoldOut).Select(g => g.Capacity).DefaultIfEmpty(0).Max(), most = before.Max(g => g.Attendance);
            if (record.SoldOut && filled > 0 && record.Capacity >= 2 * filled)
                news.Add(new BigNews { Title = "The biggest sell-out yet", Body = "All " + CareerText.Number(record.Attendance) + " tickets went. The biggest place the band had filled before held " + CareerText.Number(filled) + ".", Icon = Glyph.Ticket });
            else if (record.Attendance >= 2 * most)
                news.Add(new BigNews { Title = "The biggest crowd yet", Body = "The most the band had played to before was " + CareerText.Number(most) + ".", Icon = Glyph.Fans });

            var last = before.LastOrDefault(g => g.VenueId == record.VenueId);
            if (record.SoldOut && last != null && last.Attendance * 5 < last.Capacity * 2)
                news.Add(new BigNews { Title = "Back at " + venue + ", and it's full", Body = "When the band played here on " + CareerText.DateAndYear(last.Date) + ", " + CareerApp.Count(last.Attendance, "person", "people") + " came.", Icon = Glyph.Gig });
            return news;
        }

        // ---- Weeks ----

        /// <summary>What happened since this earlier state that only happens once in a career, or once in a while. Null for an ordinary week.</summary>
        public static BigStory Since(CareerState before)
        {
            var state = CareerApp.State;
            var news = new List<BigNews>();
            BigStory story = null;

            // A record most of the papers liked, in the week they wrote about it.
            foreach (var album in state.Releases.Where(r => CareerAlbums.IsAlbum(r) && r.Date <= state.Today && state.Today.DaysSince(r.Date) < 28))
            {
                var reviews = CareerApp.Career.AlbumStory(state, album.Id).Reviews;
                int liked = CareerAlbums.Liked(reviews);
                if (reviews.Count < ManyPapers || liked * 4 < reviews.Count * 3 || reviews.Any(r => r.Date <= before.Today)) continue;
                var best = reviews.OrderBy(r => r.Band).First();
                news.Add(new BigNews { Title = "The papers liked " + album.Title, Body = "“" + best.Line + "” " + best.Name, Album = album, Icon = Glyph.Press });
                story = new BigStory { Number = liked, Counted = "of the " + reviews.Count + " papers that wrote about it liked it" };
            }

            var known = new HashSet<int>(before.Inbox.Select(m => m.Id));
            var messages = state.Inbox.Where(m => !known.Contains(m.Id)).ToList();
            foreach (var message in messages.Where(m => m.Kind == "milestone" && m.GigId == null).Concat(messages.Where(m => m.Kind == "money")))
            {
                var album = message.ReleaseId == null ? null : CareerAlbums.Release(message.ReleaseId.Value);
                var song = message.RecordingId == null ? null : CareerRecords.Recording(message.RecordingId.Value);
                bool money = message.Kind == "money";
                news.Add(new BigNews
                {
                    Title = message.Title, Body = message.Body, Album = album != null && CareerAlbums.IsAlbum(album) ? album : null, SongKey = song?.SongKey,
                    Icon = money ? Glyph.Money : Glyph.Milestone, Award = !money,
                });
            }

            if (!before.Recordings.Any(WasOnRadio) && state.Recordings.FirstOrDefault(WasOnRadio) is Recording first)
            {
                var air = first.Moments.First(m => m.Kind == RecordingMomentKind.RadioAdded);
                news.Add(new BigNews { Title = "On the radio for the first time", Body = CareerRecords.Song(first).Title + ", on the " + CareerRecords.Scene(air.SceneId) + " station.", SongKey = first.SongKey, Icon = Glyph.Radio });
            }

            if (news.Count == 0) return null;
            story ??= new BigStory();
            story.News = news;
            story.Where = state.BandName;
            story.When = CareerApp.LongDate(state.Today) + ", Year " + state.Today.Year;
            var main = news[0];
            if (main.Album != null) (story.ButtonLabel, story.Opens) = ("AlbumPage", () => new AlbumPageScreen(main.Album.Id));
            else if (main.SongKey != null) (story.ButtonLabel, story.Opens) = ("SongPage", () => new SongPageScreen(CareerRecords.RecordingOf(main.SongKey).Id));
            return story;
        }

        private static bool WasOnRadio(Recording r) => r.Moments.Any(m => m.Kind == RecordingMomentKind.RadioAdded);
    }
}
