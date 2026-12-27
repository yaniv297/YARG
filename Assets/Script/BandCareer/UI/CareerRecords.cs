using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BandCareer.Sim;
using UnityEngine;

namespace BandCareer.Game.UI
{
    /// <summary>Which way a record's weekly listens are going.</summary>
    public enum Trend
    {
        New,
        Up,
        Steady,
        Down,
    }

    /// <summary>Facts about recordings, releases and promotion in the words the screens use.</summary>
    public static class CareerRecords
    {
        private const int NewWeeks = 4, CampaignWeeks = 4, QuietListens = 50, TinyListens = 20;

        private static CareerState State => CareerApp.State;
        private static ReleaseTuning Tuning => CareerApp.World.Tuning.Release;

        public static Recording Recording(int id) => State.Recordings.FirstOrDefault(r => r.Id == id);
        public static Recording RecordingOf(string songKey) => State.Recordings.FirstOrDefault(r => r.SongKey == songKey);
        public static LibrarySong Song(Recording r) => State.Repertoire[r.SongKey].Song;
        public static bool IsOut(Recording r) => r.IsOut(State.Today);

        /// <summary>The single a recording is on, or null. The next one still to come counts before one that's out.</summary>
        public static Release Single(Recording r) =>
            State.Releases.Where(x => x.Kind == ReleaseKind.Single && (x.ASide == r.Id || x.BSide == r.Id)).OrderByDescending(x => x.Date).FirstOrDefault();

        /// <summary>The song on the other side of its single, or null.</summary>
        public static Recording OtherSide(Recording r)
        {
            var single = Single(r);
            int? other = single == null ? null : single.ASide == r.Id ? single.BSide : single.ASide;
            return other == null ? null : Recording(other.Value);
        }

        public static bool IsBSide(Recording r) => Single(r)?.BSide == r.Id;

        // ---- Listens ----

        public static Trend TrendOf(IReadOnlyList<int> weekly)
        {
            int n = weekly.Count;
            if (n < 2) return Trend.New;
            int now = weekly[n - 1], before = weekly[n - 2];
            if (now < TinyListens && before < TinyListens) return Trend.Steady;
            return now >= before * 1.1 ? Trend.Up : now <= before * 0.9 ? Trend.Down : Trend.Steady;
        }

        /// <summary>"3,210 a week, up". Null before its first Monday.</summary>
        public static string Weekly(Recording r) => Weekly(r.WeeklyListens);

        public static string Weekly(IReadOnlyList<int> weekly)
        {
            if (weekly.Count == 0) return null;
            string n = CareerText.Number(weekly[weekly.Count - 1]) + " a week";
            switch (TrendOf(weekly))
            {
                case Trend.Up: return n + ", up";
                case Trend.Down: return n + ", down";
                default: return n;
            }
        }

        /// <summary>"3,210 a week", for a row that shows up or down with an arrow (<see cref="Arrow"/>). Null before its first Monday.</summary>
        public static string WeeklyBare(IReadOnlyList<int> weekly) =>
            weekly.Count == 0 ? null : CareerText.Number(weekly[weekly.Count - 1]) + " a week";

        /// <summary>1 going up, -1 going down, 0 steady or new: for <see cref="ListItem.Trend"/>.</summary>
        public static int Arrow(IReadOnlyList<int> weekly) => TrendOf(weekly) switch { Trend.Up => 1, Trend.Down => -1, _ => 0 };

        public static string ThisWeek(Recording r) => ThisWeek(r.WeeklyListens);

        public static string ThisWeek(IReadOnlyList<int> weekly)
        {
            if (weekly.Count == 0) return "Counted on Monday";
            string n = CareerText.Number(weekly[weekly.Count - 1]);
            switch (TrendOf(weekly))
            {
                case Trend.New: return n + ", its first week";
                case Trend.Up: return n + ", up from " + CareerText.Number(weekly[weekly.Count - 2]);
                case Trend.Down: return n + ", down from " + CareerText.Number(weekly[weekly.Count - 2]);
                default: return n + (weekly[weekly.Count - 1] == weekly[weekly.Count - 2] ? ", the same as last week" : ", about the same as last week");
            }
        }

        public static string AllTold(Recording r) => AllTold(r.TotalListens);
        public static string AllTold(long listens) => listens.ToString("N0", CultureInfo.InvariantCulture);

        public static Color TrendColor(Recording r) => TrendColor(r.WeeklyListens);

        public static Color TrendColor(IReadOnlyList<int> weekly)
        {
            var trend = TrendOf(weekly);
            return trend == Trend.Up ? CareerTheme.Green : trend == Trend.Down ? CareerTheme.Amber : CareerTheme.Text;
        }

        public static string FansWon(Recording r) => FansWon(r.FansWon);

        public static string FansWon(int fans)
        {
            if (fans == 0) return "None yet";
            int home = (int) Math.Round(fans * Tuning.LondonShare);
            return CareerText.Number(fans) + (home >= 5 ? ", about " + CareerText.Number(home) + " in " + CareerApp.World.City.Name : "");
        }

        /// <summary>The Monday of a record's week, from 1.</summary>
        public static GameDate MondayOf(GameDate released, int week) => released.OnOrAfter(DayOfWeek.Monday).AddDays(7 * (week - 1));

        /// <summary>The week something shows up in on a record's chart, from 1.</summary>
        public static int WeekOf(GameDate released, GameDate date) =>
            Math.Max(1, (int) Math.Ceiling(date.DaysSince(MondayOf(released, 1)) / 7.0) + 1);

        /// <summary>The song got as far as being heard at this gig, played or simulated.</summary>
        public static bool WasPlayed(GigRecord gig, string songKey)
        {
            int at = gig.SongKeys.IndexOf(songKey);
            return at >= 0 && (at >= gig.Outcomes.Count || gig.Outcomes[at] != SlotOutcome.NotReached && gig.Outcomes[at] != SlotOutcome.Skipped);
        }

        // ---- Popularity ----

        /// <summary>"Local favourite · 840" (people who care), or "-" for a song nobody knows.</summary>
        public static string Popularity(string songKey)
        {
            double people = CareerApp.Career.PeopleWhoCare(State, songKey);
            int rung = SongLevel.Rung(people);
            return rung < 0 ? "-" : SongLevel.Ladder[rung].Name + " · " + CareerText.Number(SongLevel.Roughly(people));
        }

        /// <summary>The level, how many care, a bar towards the next level and what it is.</summary>
        public static CareerStack Level(CareerStack stack, string songKey)
        {
            double people = CareerApp.Career.PeopleWhoCare(State, songKey);
            int rung = SongLevel.Rung(people);
            if (rung < 0) return stack.Fact("Popularity", "Nobody knows it yet");
            var here = SongLevel.Ladder[rung];
            bool top = rung == SongLevel.Ladder.Length - 1;
            var next = top ? here : SongLevel.Ladder[rung + 1];
            stack.Bar(here.Name, CareerText.Number(SongLevel.Roughly(people)) + " people", top ? 1f : (float) ((people - here.People) / (next.People - here.People)), CareerTheme.Cyan);
            return top ? stack : stack.Small("Next: " + next.Name + ", at " + CareerText.Number(next.People) + " people who care about it.");
        }

        /// <summary>How far a song is from its level to the next, 0 to 1; null for a song nobody knows.</summary>
        public static float? LevelShare(string songKey)
        {
            double people = CareerApp.Career.PeopleWhoCare(State, songKey);
            int rung = SongLevel.Rung(people);
            if (rung < 0) return null;
            if (rung == SongLevel.Ladder.Length - 1) return 1f;
            var here = SongLevel.Ladder[rung];
            var next = SongLevel.Ladder[rung + 1];
            return Mathf.Clamp01((float) ((people - here.People) / (next.People - here.People)));
        }

        /// <summary>The same where there's no column to line up with: a song nobody knows says so.</summary>
        public static string PopularityInWords(string songKey)
        {
            string popularity = Popularity(songKey);
            return popularity == "-" ? "Nobody knows it yet" : popularity;
        }

        // ---- Takes and studios ----

        public static string Take(Recording r) => Take(r.TakePercent, r.TakeFullCombo, r.TakeSimulated);

        public static string Take(double percent, bool fullCombo, bool usual) =>
            (usual ? "The band's usual take, " : "Your own take, ") + CareerText.Percent(percent) + (fullCombo ? ", a full combo" : "");

        /// <summary>How a take sounds, by the same steps the rules judge it.</summary>
        public static string TakeWords(double percent, bool fullCombo) =>
            fullCombo ? "Not a note out of place." : percent >= 0.95 ? "Tight from start to finish." : percent >= 0.9 ? "Solid." :
            percent >= 0.8 ? "A few rough edges." : "Rough.";

        /// <summary>The studio levels, cheapest first.</summary>
        public static readonly StudioLevel[] Studios = { StudioLevel.Home, StudioLevel.Basic, StudioLevel.Professional };

        public static string Studio(StudioLevel level) =>
            level == StudioLevel.Home ? "At home" : level == StudioLevel.Professional ? "Professional studio" : "Basic studio";

        // ---- Dates ----

        /// <summary>"Fri 16 June"</summary>
        public static string OutOn(GameDate date) => CareerApp.ShortDate(date);

        public static string InDays(GameDate date)
        {
            int days = date.DaysSince(State.Today);
            return days == 0 ? "today" : days == 1 ? "tomorrow" : "in " + days + " days";
        }

        // ---- What's going on ----

        public static IEnumerable<Airplay> Airplay(Recording r) => State.Airplay.Where(a => a.RecordingId == r.Id);
        public static IEnumerable<Promotion> Promotions(Recording r) => State.Promotions.Where(p => p.RecordingId == r.Id);

        /// <summary>The weeks a promotion runs.</summary>
        public static int WeeksOf(PromotionKind kind) =>
            kind == PromotionKind.Video ? Tuning.PromotionWeeks : kind == PromotionKind.Radio || kind == PromotionKind.RadioPitch ? Tuning.RadioPitchWeeks : CampaignWeeks;

        public static int WeeksOf(Promotion p) => p.Weeks > 0 ? p.Weeks : WeeksOf(p.Kind);

        public static GameDate EndsOn(Promotion p) => p.Start.AddDays(7 * WeeksOf(p));

        public static bool IsRunning(Promotion p) => p.Start <= State.Today && State.Today < EndsOn(p);

        /// <summary>"week 2 of 4"</summary>
        public static string WeekOfRun(Promotion p) => "week " + (State.Today.DaysSince(p.Start) / 7 + 1) + " of " + WeeksOf(p);

        /// <summary>One word or two on where a record stands, or null. Facts, never a verdict on the song.</summary>
        public static (string text, Color color)? Status(Recording r)
        {
            // Radio and running pushes are icons (Channels), not words.
            if (Channels(r).Count > 0) return null;
            if (State.Today.DaysSince(r.ReleasedOn.Value) < 7 * NewWeeks) return ("New", CareerTheme.Bright);
            return r.LastListens < QuietListens ? ("Quiet", CareerTheme.Muted) : ((string, Color)?) null;
        }

        /// <summary>The icon for a kind of push, by the channel it works through.</summary>
        public static Glyph IconOf(PromotionKind kind) => kind switch
        {
            PromotionKind.Radio or PromotionKind.RadioPitch => Glyph.Radio,
            PromotionKind.Press => Glyph.Press,
            PromotionKind.Video => Glyph.Video,
            _ => Glyph.Promotion,
        };

        /// <summary>What's working for a record that's out, as icons: radio playing it, then each kind of push running.</summary>
        public static List<Glyph> Channels(Recording r)
        {
            var icons = new List<Glyph>();
            if (r.ReleasedOn == null || !IsOut(r)) return icons;
            if (Airplay(r).Any(a => a.OnAir)) icons.Add(Glyph.Radio);
            foreach (var p in Promotions(r).Where(IsRunning))
                if (!icons.Contains(IconOf(p.Kind))) icons.Add(IconOf(p.Kind));
            return icons;
        }

        /// <summary><see cref="GoingOn"/> with each line's icon.</summary>
        public static IEnumerable<(Glyph Glyph, string Text)> GoingOnWithIcons(Recording r)
        {
            foreach (var air in Airplay(r).Where(a => a.OnAir)) yield return (Glyph.Radio, "On the " + Scene(air.SceneId) + " station, week " + air.Weeks);
            foreach (var p in Promotions(r).OrderBy(p => p.Start))
            {
                if (p.Start > State.Today || !IsOut(r)) yield return (IconOf(p.Kind), Channel(p.Kind) + " paid for, " + CareerApp.Money(p.Cost));
                else if (IsRunning(p)) yield return (IconOf(p.Kind), Channel(p.Kind) + ", " + WeekOfRun(p));
            }
        }

        public static string Channel(PromotionKind kind)
        {
            switch (kind)
            {
                case PromotionKind.Local: return "Local push";
                case PromotionKind.Press: return "Music press";
                case PromotionKind.Radio: return "Radio plugger";
                case PromotionKind.National: return "National publicity";
                case PromotionKind.Video: return "Music video";
                case PromotionKind.RadioPitch: return "Radio pitch";
                case PromotionKind.CampaignBig: return "Big campaign";
                default: return "Small campaign";
            }
        }

        /// <summary>"indie &amp; alternative", in the middle of a sentence.</summary>
        public static string Scene(string id) => CareerApp.World.Scene(id).Name.ToLowerInvariant();

        /// <summary>Everything that's working for a recording right now, a line each.</summary>
        public static IEnumerable<string> GoingOn(Recording r)
        {
            foreach (var air in Airplay(r).Where(a => a.OnAir)) yield return "On the " + Scene(air.SceneId) + " station, week " + air.Weeks;
            foreach (var p in Promotions(r).OrderBy(p => p.Start))
            {
                if (p.Start > State.Today || !IsOut(r)) yield return Channel(p.Kind) + " paid for, " + CareerApp.Money(p.Cost);
                else if (IsRunning(p)) yield return Channel(p.Kind) + ", " + WeekOfRun(p);
            }
        }
    }
}
