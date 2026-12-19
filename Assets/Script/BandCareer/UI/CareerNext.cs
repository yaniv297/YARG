using System;
using System.Collections.Generic;
using System.Linq;
using BandCareer.Sim;

namespace BandCareer.Game.UI
{
    /// <summary>Something in the band's diary: a gig, days in the studio or a record coming out.</summary>
    public sealed class Upcoming
    {
        public GameDate Date;
        public string Eyebrow, Title, Line, More;
        /// <summary>"Lilacs comes out on Friday 23 February", for when something else comes first.</summary>
        public string Short;
        /// <summary>The label of the button that opens it.</summary>
        public string ButtonLabel;
        public Action<CareerMenu> Open;
        public Booking Gig;
        /// <summary>For "Lilacs comes out the same day".</summary>
        public string Verb = " is";
    }

    /// <summary>The best thing that's happened to the band lately.</summary>
    public sealed class Highlight
    {
        public GameDate Date;
        public string Title, Line;
        public string ButtonLabel;
        public Action<CareerMenu> Open;
        public Recording Song;
        public Release Album;
        /// <summary>On the same day, the bigger news wins.</summary>
        public int Weight;
    }

    /// <summary>What's next for the band, and what it did last that was worth remembering. Plain facts from the save, for Home.</summary>
    public static class CareerNext
    {
        private static CareerState State => CareerApp.State;

        // ---- Next ----

        /// <summary>Everything in the diary from today on, soonest first. On the same day a gig comes first.</summary>
        public static List<Upcoming> Diary()
        {
            var today = State.Today;
            var list = new List<Upcoming>();
            foreach (var b in State.Bookings.Where(b => b.Status == BookingStatus.Booked && b.Date >= today)) list.Add(Of(b));
            foreach (var s in State.StudioSessions.Where(s => s != null && s.Last >= today)) list.Add(Of(s));
            foreach (var r in State.Releases.Where(r => r.Date >= today)) list.Add(Of(r));
            // Pushes still running: when each one ends is when the band hears how it went.
            foreach (var p in State.Promotions.Where(p => p.Weeks > 0 && p.Start <= today && today < CareerRecords.EndsOn(p))) list.Add(Of(p));
            return list.OrderBy(u => u.Date < today ? today : u.Date).ThenBy(u => u.Gig == null).ToList();
        }

        private static Upcoming Of(Promotion p)
        {
            var end = CareerRecords.EndsOn(p);
            var song = p.ReleaseId.HasValue ? null : CareerRecords.Recording(p.RecordingId);
            string name = song != null ? CareerRecords.Song(song).Title : CareerAlbums.Release(p.ReleaseId.Value)?.Title;
            return new Upcoming
            {
                Date = end, Title = "The push for " + name, Verb = " ends",
                Eyebrow = "In " + CareerApp.Count(end.DaysSince(State.Today), "day") + " · " + CareerApp.LongDate(end),
                Line = CareerRecords.Channel(p.Kind) + ", " + CareerApp.Money(p.Cost) + ". You'll hear how it went then.",
                Short = "the push for " + name + " ends on " + CareerApp.LongDate(end),
                ButtonLabel = song != null ? "SongPage" : "AlbumPage",
                Open = host => host.Go(song != null ? new SongPageScreen(song.Id) : (CareerScreen) new AlbumPageScreen(p.ReleaseId.Value)),
            };
        }

        private static Upcoming Of(Booking gig)
        {
            var venue = CareerText.Where(gig);
            return new Upcoming
            {
                Date = gig.Date, Gig = gig, Title = (gig.ReleaseShowFor.HasValue ? "Release show: " : "") + CareerText.WhereName(gig),
                Eyebrow = CareerText.DaysAway(gig.Date.DaysSince(State.Today)) + " · " + CareerApp.LongDate(gig.Date),
                Line = (CareerApp.Career.GuestSetOf(State, gig) is GuestSet g ? "With " + g.Name + " (" + g.Scene + (g.Opens ? ", on first) · " : ", on after you) · ") : "") + CareerText.Room(venue) + " · " + (CareerText.Bill(CareerApp.Career.BillingOf(State, gig)) is string bill ? bill + ", " + CareerText.SetMinutes(gig) + " minutes · " : CareerText.SetMinutes(gig) + "-minute set · ") + CareerText.Deal(gig.Deal),
                More = CareerText.Audience(venue), Short = CareerText.WhereName(gig) + " is on " + CareerApp.LongDate(gig.Date),
                ButtonLabel = "Setlist", Open = host => host.Go(new SetlistScreen(gig)),
            };
        }

        private static Upcoming Of(BandCareer.Sim.StudioSession session)
        {
            var project = session.ProjectId == null ? null : CareerAlbums.Project(session.ProjectId.Value);
            bool open = project != null && CareerAlbums.InTheWorks(project);
            bool now = session.Covers(State.Today);
            string until = session.Last == State.Today ? "Today's the last day of it." : "Until " + CareerApp.LongDate(session.Last) + ".";
            return new Upcoming
            {
                Date = session.First, Title = now ? "In the studio" : "Into the studio",
                Eyebrow = now ? "Today" : "In " + CareerApp.Count(session.First.DaysSince(State.Today), "day") + " · " + CareerApp.LongDate(session.First),
                Line = project == null ? "Recording a single. " + until : "Recording " + project.DisplayName(false) + ". " + until,
                Short = now ? "The studio's booked until " + CareerApp.LongDate(session.Last) : "The studio's booked from " + CareerApp.LongDate(session.First),
                ButtonLabel = open ? "OpenProject" : "Open",
                Open = host =>
                {
                    if (open) host.Go(new ProjectScreen(project.Id));
                    else host.GoTab(CareerTab.Records);
                },
            };
        }

        private static Upcoming Of(Release release)
        {
            bool album = CareerAlbums.IsAlbum(release);
            string title = CareerMoney.Title(release);
            int days = release.Date.DaysSince(State.Today);
            var other = release.BSide == null ? null : CareerRecords.Recording(release.BSide.Value);
            return new Upcoming
            {
                Date = release.Date, Title = title, Verb = " comes out",
                Eyebrow = (days == 0 ? "Out today" : days == 1 ? "Out tomorrow" : "Out in " + days + " days") + " · " + CareerApp.LongDate(release.Date),
                Line = album ? CareerAlbums.Kind(release.Kind) + " · " + CareerAlbums.Size(release.Tracks.Count, CareerAlbums.Minutes(release))
                    : "Single" + (other == null ? "" : ", with " + CareerRecords.Song(other).Title + " on the B-side"),
                Short = title + (days == 0 ? " is out today" : " comes out on " + CareerApp.LongDate(release.Date)),
                ButtonLabel = album ? "AlbumPage" : "SongPage",
                Open = host =>
                {
                    if (album) host.Go(new AlbumPageScreen(release.Id));
                    else host.Go(new SongPageScreen(release.ASide));
                },
            };
        }

        // ---- Lately ----

        /// <summary>The latest thing worth remembering, or null for a band that's just starting.</summary>
        public static Highlight Latest() => Nights().Concat(Firsts()).Concat(Songs()).Concat(News()).OrderByDescending(h => h.Date).ThenByDescending(h => h.Weight).FirstOrDefault();

        /// <summary>The first gig, sold-out gigs that were a first or the biggest yet, and the biggest crowds.</summary>
        private static IEnumerable<Highlight> Nights()
        {
            int biggest = 0, biggestSoldOut = 0;
            foreach (var gig in State.Gigs)
            {
                var venue = CareerApp.World.City.Venue(gig.VenueId);
                string where = venue?.Name ?? "a gig", title = null;
                int weight = 0;
                if (gig.SoldOut && gig.Capacity > biggestSoldOut)
                {
                    title = biggestSoldOut == 0 ? "First sell-out" : "Biggest sell-out yet";
                    weight = 5;
                }
                else if (gig == State.Gigs[0])
                {
                    title = "The first gig";
                    weight = 3;
                }
                else if (gig.Attendance > biggest)
                {
                    title = "Biggest crowd yet";
                    weight = 3;
                }

                if (gig.SoldOut) biggestSoldOut = Math.Max(biggestSoldOut, gig.Capacity);
                biggest = Math.Max(biggest, gig.Attendance);
                if (title == null) continue;
                yield return new Highlight
                {
                    Date = gig.Date, Weight = weight, Title = title, Line = (gig.SoldOut ? "All " : "") + CareerApp.Count(gig.Attendance, "person", "people") + " at " + where,
                    ButtonLabel = "GigReport", Open = host => LiveScreen.OpenReport(host, gig),
                };
            }
        }

        /// <summary>The day the first single, the first EP and the first album came out.</summary>
        private static IEnumerable<Highlight> Firsts()
        {
            foreach (var first in State.Releases.Where(r => r.Date <= State.Today).OrderBy(r => r.Date).ThenBy(r => r.Id).GroupBy(r => r.Kind).Select(g => g.First()))
            {
                bool album = CareerAlbums.IsAlbum(first);
                var song = album ? null : CareerRecords.Recording(first.ASide);
                yield return new Highlight
                {
                    Date = first.Date, Weight = 4, Title = "The first " + (album ? CareerAlbums.Kind(first.Kind).Replace("Album", "album") : "single"), Line = CareerMoney.Title(first),
                    Album = album ? first : null, Song = song, ButtonLabel = album ? "AlbumPage" : "SongPage",
                    Open = host => host.Go(album ? new AlbumPageScreen(first.Id) : (CareerScreen) new SongPageScreen(song.Id)),
                };
            }
        }

        private static IEnumerable<Highlight> Songs()
        {
            foreach (var r in State.Recordings)
            {
                foreach (var m in r.Moments)
                {
                    string title = null, line = null;
                    int weight = 0;
                    if (m.Kind == RecordingMomentKind.SungBack)
                    {
                        var gig = State.Gigs.FirstOrDefault(g => g.Id == m.GigId);
                        title = "They sang it back";
                        line = CareerRecords.Song(r).Title + (gig == null ? "" : ", at " + CareerApp.World.City.Venue(gig.VenueId)?.Name);
                        weight = 4;
                    }
                    else if (m.Kind == RecordingMomentKind.RadioAdded)
                    {
                        title = "On the radio";
                        line = CareerRecords.Song(r).Title + ", on the " + CareerRecords.Scene(m.SceneId) + " station";
                        weight = 2;
                    }
                    else if (m.Kind == RecordingMomentKind.NewPeak && m.Week == r.PeakWeek && m.Week > 1 && m.Week < r.WeeklyListens.Count)
                    {
                        // Only once it's past: a song that's still climbing has its best week every week.
                        title = "Its best week";
                        line = CareerRecords.Song(r).Title + ", " + CareerText.Number(r.PeakListens) + " listens";
                        weight = 1;
                    }

                    if (title == null) continue;
                    yield return new Highlight
                    {
                        Date = m.Date, Weight = weight, Title = title, Line = line, Song = r, ButtonLabel = "SongPage", Open = host => host.Go(new SongPageScreen(r.Id)),
                    };
                }
            }
        }

        private static string FirstSentence(string text)
        {
            int end = text?.IndexOf(". ", StringComparison.Ordinal) ?? -1;
            return end < 0 ? text : text.Substring(0, end + 1);
        }

        /// <summary>News that only comes once: a record paying for itself, a paper taking the band up.</summary>
        private static IEnumerable<Highlight> News()
        {
            foreach (var message in State.Inbox.Where(m => m.Kind == "money" || m.Kind == "milestone"))
            {
                var album = message.ReleaseId == null ? null : CareerAlbums.Release(message.ReleaseId.Value);
                if (album != null && !CareerAlbums.IsAlbum(album)) album = null;
                var song = message.RecordingId == null ? null : CareerRecords.Recording(message.RecordingId.Value);
                yield return new Highlight
                {
                    Date = message.Date, Weight = 4, Title = message.Title, Album = album, Song = album == null ? song : null,
                    Line = album != null ? album.Title : song != null ? CareerRecords.Song(song).Title : FirstSentence(message.Body),
                    ButtonLabel = album != null ? "AlbumPage" : song != null ? "SongPage" : "Open",
                    Open = host => host.Go(album != null ? new AlbumPageScreen(album.Id) : song != null ? (CareerScreen) new SongPageScreen(song.Id) : new InboxScreen()),
                };
            }
        }
    }
}
