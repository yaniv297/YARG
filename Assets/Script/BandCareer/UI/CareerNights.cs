using System.Collections.Generic;
using System.Linq;
using BandCareer.Sim;

namespace BandCareer.Game.UI
{
    /// <summary>Something about a gig that a band would still talk about years later.</summary>
    public sealed class BigNews
    {
        public string Title, Body;
        /// <summary>The song it's about, or null.</summary>
        public string SongKey;
    }

    /// <summary>Which gigs get more than a report. Only what happened counts, as the save has it; an ordinary night has nothing here.</summary>
    public static class CareerNights
    {
        private const int EarlierGigs = 3, SmallCrowd = 100;

        /// <summary>The news of a night, the biggest first. Empty for most gigs.</summary>
        public static List<BigNews> Of(GigResult gig)
        {
            var news = new List<BigNews>();
            var state = CareerApp.State;
            var record = gig.Record;
            string venue = CareerApp.World.City.Venue(record.VenueId)?.Name ?? "";
            void Add(WordsMessage words, string song = null) => news.Add(new BigNews { Title = words.Title, Body = words.Body, SongKey = song });

            if (gig.FirstSellOut) Add(Words.FirstSellOut(CareerApp.World, state, gig));
            if (gig.SungBackSong != null) Add(LiveReleaseWords.SungBack(state, record.Id, gig.SungBackSong, venue), gig.SungBackSong);
            if (gig.SingAlongStory != null) Add(LiveReleaseWords.SingAlongStory(state, record.Id, gig.SingAlongStory, venue), gig.SingAlongStory.SongKey);
            if (gig.BadGig || gig.CutShort) return news;

            var before = state.Gigs.TakeWhile(g => g.Id != record.Id).ToList();
            if (before.Count < EarlierGigs || record.Attendance < SmallCrowd) return news;
            int filled = before.Where(g => g.SoldOut).Select(g => g.Capacity).DefaultIfEmpty(0).Max(), most = before.Max(g => g.Attendance);
            if (record.SoldOut && filled > 0 && record.Capacity >= 2 * filled)
                news.Add(new BigNews { Title = "The biggest sell-out yet", Body = "All " + CareerText.Number(record.Attendance) + " tickets went. The biggest place the band had filled before held " + CareerText.Number(filled) + "." });
            else if (record.Attendance >= 2 * most)
                news.Add(new BigNews { Title = "The biggest crowd yet", Body = "The most the band had played to before was " + CareerText.Number(most) + "." });

            var last = before.LastOrDefault(g => g.VenueId == record.VenueId);
            if (record.SoldOut && last != null && last.Attendance * 5 < last.Capacity * 2)
                news.Add(new BigNews { Title = "Back at " + venue + ", and it's full", Body = "When the band played here on " + CareerText.DateAndYear(last.Date) + ", " + CareerApp.Count(last.Attendance, "person", "people") + " came." });
            return news;
        }
    }
}
