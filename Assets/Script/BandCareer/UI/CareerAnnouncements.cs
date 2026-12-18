using System.Collections.Generic;
using System.Linq;
using BandCareer.Sim;

namespace BandCareer.Game.UI
{
    /// <summary>What the band has told people is coming.</summary>
    public static class CareerAnnouncements
    {
        private const string MessageKind = "announcement";

        private static CareerState State => CareerApp.State;

        private static bool IsOpen(Announcement a) => !a.Expired && a.FulfilledOn == null;

        /// <summary>Announced, and people are still waiting for it.</summary>
        public static IEnumerable<Announcement> Open => State.Announcements.Where(IsOpen).OrderByDescending(a => a.Date).ThenByDescending(a => a.Id);

        public static Announcement Of(AlbumProject p) => State.Announcements.LastOrDefault(a => a.ProjectId == p.Id && IsOpen(a));
        public static Announcement Shows => State.Announcements.LastOrDefault(a => a.Kind == AnnouncementKind.Tour && IsOpen(a));

        public static string Name(Announcement a) => a.Kind == AnnouncementKind.Tour ? "Some shows" : CareerAlbums.Project(a.ProjectId.Value)?.DisplayName();

        /// <summary>The news it made. Every announcement posts one message, in order.</summary>
        public static Message News(Announcement a)
        {
            int at = State.Announcements.OrderBy(x => x.Id).ToList().IndexOf(a);
            return State.Inbox.Where(m => m.Kind == MessageKind).OrderBy(m => m.Id).ElementAtOrDefault(at);
        }
    }
}
