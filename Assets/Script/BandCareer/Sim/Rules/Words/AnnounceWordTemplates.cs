using System.Linq;

namespace BandCareer.Sim
{
    /// <summary>
    /// FANS T92: inbox lines for announcements (VOICE.md). Placeholders: {record} (the album's working title) and {years}
    /// (years away, only in the comeback pools).
    /// </summary>
    public static class AnnounceWordTemplates
    {
        public static readonly string[] AlbumTitle =
        {
            "{record} is coming", "New record: {record}", "It's official: {record}", "{record} is on its way", "Announced: {record}",
            "The new one has a name: {record}",
        };

        public static readonly string[] AlbumBody =
        {
            "You've told the world {record} is coming. The fans who care are already counting the days.",
            "{record} is announced. A few people have started guessing the tracklist.",
            "Word's out about {record}. The regulars want to know when they can hear it.",
            "You've put {record} on the calendar. Now you have to finish it.",
            "{record} is official. Somebody already wants the vinyl.",
            "The announcement went out. People who love the old records are paying attention.",
        };

        public static readonly string[] QuietBody =
        {
            "You've announced {record}. A handful of people noticed. It's a start.",
            "{record} is announced. Your mum shared it. So did the drummer's mum.",
            "Not many people were waiting, but the ones who were are pleased about {record}.",
            "{record} is coming. It'll have to do its own talking.",
        };

        public static readonly string[] ComebackTitle =
        {
            "They're back", "After all this time: {record}", "The return", "Back from the wilderness", "Don't call it a comeback",
            "Wish you were here? You are again",
        };

        public static readonly string[] ComebackBody =
        {
            "{years} away and the phone hasn't stopped. People who loved the old records are losing their minds over {record}.",
            "Nobody thought there'd be another one. {record} is the talk of every scene that ever cared about you.",
            "After {years} quiet, {record} is announced, and the old fans came running.",
            "The old records are getting played again, all because of one announcement. {record} has a lot to live up to.",
            "{years} gone and they never stopped caring. {record} is the most anticipated thing you've ever done.",
        };

        public static readonly string[] TourTitle =
        {
            "Shows announced", "Back on the road", "Dates are out", "Gig news", "You're playing again",
        };

        public static readonly string[] TourBody =
        {
            "You've announced some shows. The regulars are already sorting out lifts.",
            "Dates are out. A few people have booked the day off.",
            "New shows announced. Somebody has already asked for the old songs.",
            "You're playing again. The group chat is busy.",
        };

        public static readonly string[] ComebackTourBody =
        {
            "First shows in {years}, and people who thought they'd missed their chance are scrambling for tickets.",
            "{years} off the stage and the demand is silly. People are travelling for this.",
            "Back on stage after {years}. Expect the old songs to be shouted back louder than ever.",
            "The return shows are the hottest tickets you've ever had. {years} is a long time to wait.",
        };
    }

    /// <summary>T92: picks the announcement's words by how much anticipation it found.</summary>
    internal static class AnnounceWords
    {
        /// <summary>Titles that read oddly for a record with no name yet.</summary>
        private static readonly string[] UnnamedOdd = { "New record: {record}", "The new one has a name: {record}" };

        public static (string title, string body) For(World world, CareerState s, Announcement a)
        {
            var rng = Rng.For(s.Seed, "announce-words", a.Id);
            int? away = Anticipation.DaysAway(s);
            string years = away.HasValue ? System.Math.Max(1, (int) System.Math.Round(away.Value / 364.0)).ToString() + (away.Value >= 728 ? " years" : " year") : "a while";
            bool comeback = a.PentUp >= 0.15;
            bool quiet = !comeback && a.Woken < 10 && s.Fans.Values.Sum(f => f.AllDevoted) < 20;
            // A record with no name yet goes by "the new EP" or "the new album"; a line that starts with it gets a capital.
            var project = a.ProjectId.HasValue ? s.Projects.Find(p => p.Id == a.ProjectId) : null;
            string record = !a.ProjectId.HasValue ? "" : project == null ? "the new record" : project.DisplayName(false);
            string Pick(string[] pool) => AlbumWords.Capitalise(pool[rng.Int(0, pool.Length)].Replace("{record}", record).Replace("{years}", years));
            if (a.Kind == AnnouncementKind.Tour)
                return (Pick(AnnounceWordTemplates.TourTitle), Pick(comeback ? AnnounceWordTemplates.ComebackTourBody : AnnounceWordTemplates.TourBody));
            return comeback
                ? (Pick(AnnounceWordTemplates.ComebackTitle), Pick(AnnounceWordTemplates.ComebackBody))
                : (Pick(project != null && !project.HasName() ? AnnounceWordTemplates.AlbumTitle.Where(t => !UnnamedOdd.Contains(t)).ToArray() : AnnounceWordTemplates.AlbumTitle), Pick(quiet ? AnnounceWordTemplates.QuietBody : AnnounceWordTemplates.AlbumBody));
        }
    }
}
