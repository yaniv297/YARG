using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;

namespace BandCareer.Sim
{
    /// <summary>
    /// T175: the facts achievements are judged on, read off the save. A fact the game doesn't keep yet is left out, so
    /// whatever needs it is never earned (Missing lists them). Reading facts changes nothing but the achievement state.
    /// </summary>
    public static class AchievementFacts
    {
        /// <summary>Every fact achievements.json may name.</summary>
        public static readonly HashSet<string> Known = new HashSet<string>
        {
            "albums_released", "best_reaction_gig", "best_review_score", "best_single_chart_position", "best_week_listens", "biggest_crowd",
            "biggest_venue_capacity", "campaign_lost_money", "chart_best_position", "christmas_number_one", "cities_played", "comeback_after_break",
            "countries_played", "critical_flop_rediscovered", "encores", "eps_released", "fans_abroad", "fans_devoted", "fans_lost_after_change",
            "fans_total", "festival_headline", "festival_sets", "festival_stage_best", "first_gig_abroad", "first_non_friend_fan", "five_star_reviews",
            "full_combo_gigs", "full_combo_hated_gigs", "funds", "funds_lowest", "gigs_in_home_city", "gigs_in_usa", "gigs_played",
            "home_recordings_only", "local_bands_shared_bills", "longest_break_years", "one_person_crowd_gigs", "profitable_gigs",
            "promotion_spent_total", "proven_live_cities", "real_act_said_no", "real_act_said_yes", "record_reassessed_up", "reinventions",
            "repeat_setlist_streak_best", "reviews_received", "singles_released", "sold_out_gigs", "songs_mastered", "songs_played_live",
            "studio_pro_sessions", "support_tours_with_real_acts", "total_listens", "tour_money_best", "tour_money_worst", "tour_production_full",
            "tours_completed", "weeks_at_number_one", "worst_campaign_net", "worst_reaction_gig", "worst_review_score", "years_active",
        };

        /// <summary>Facts the game doesn't keep yet. Achievements that need one wait for it.</summary>
        public static readonly HashSet<string> Missing = new HashSet<string> { "encores", "fans_lost_after_change" };

        /// <summary>A live act is proven in a city from this standing.</summary>
        public const double ProvenStanding = 0.6;
        /// <summary>A record campaign is judged this long after the record came out.</summary>
        public const int CampaignJudgedDays = 182;

        private static readonly ConditionalWeakTable<World, ConcurrentDictionary<string, (string city, string country)>> Places =
            new ConditionalWeakTable<World, ConcurrentDictionary<string, (string, string)>>();

        private static (string city, string country) Place(World w, string venueId)
        {
            var map = Places.GetValue(w, _ => new ConcurrentDictionary<string, (string, string)>());
            return map.GetOrAdd(venueId ?? "", id =>
            {
                var v = w.City.Find(id);
                if (v == null) return (null, null);
                return (w.Where(v)?.Id, w.CountryOf(v));
            });
        }

        public static Dictionary<string, double> Of(Career c, CareerState s)
        {
            var w = c.World;
            var a = s.Achievements ??= new AchievementState();
            var f = new Dictionary<string, double>();
            var words = w.Tuning.Words;
            string home = w.City.Id, homeCountry = w.City.Country ?? "GB";

            // ---- gigs ----
            var gigs = s.Gigs;
            f["gigs_played"] = gigs.Count;
            int sold = 0, loved = 0, hated = 0, one = 0, profit = 0, fc = 0, fcHated = 0, inHome = 0, abroad = 0, us = 0, biggest = 0, cap = 0;
            var cities = new HashSet<string>();
            var countries = new HashSet<string>();
            int streak = 0, bestStreak = 0;
            List<string> lastSet = null;
            foreach (var g in gigs)
            {
                if (g.SoldOut) sold++;
                if (g.Reaction >= words.ReactionStorm) loved++;
                bool lost = g.Reaction < words.ReactionPoor;
                if (lost) hated++;
                if (g.Attendance == 1) one++;
                if (g.Fee + g.Merch - g.Costs > 0) profit++;
                if (g.FullCombo)
                {
                    fc++;
                    if (lost) fcHated++;
                }

                biggest = Math.Max(biggest, g.Attendance);
                cap = Math.Max(cap, g.Capacity);
                var (city, country) = Place(w, g.VenueId);
                if (city != null) cities.Add(city);
                if (country != null) countries.Add(country);
                if (city == home) inHome++;
                if (country != null && country != homeCountry) abroad++;
                if (country == "US") us++;

                streak = lastSet != null && lastSet.SequenceEqual(g.SongKeys) ? streak + 1 : 1;
                bestStreak = Math.Max(bestStreak, streak);
                lastSet = g.SongKeys;
            }

            f["sold_out_gigs"] = sold;
            f["best_reaction_gig"] = loved;
            f["worst_reaction_gig"] = hated;
            f["one_person_crowd_gigs"] = one;
            f["profitable_gigs"] = profit;
            f["full_combo_gigs"] = fc;
            f["full_combo_hated_gigs"] = fcHated;
            f["biggest_crowd"] = biggest;
            f["biggest_venue_capacity"] = cap;
            f["cities_played"] = cities.Count;
            f["countries_played"] = countries.Count;
            f["gigs_in_home_city"] = inHome;
            f["first_gig_abroad"] = abroad;
            f["gigs_in_usa"] = us;
            f["repeat_setlist_streak_best"] = bestStreak;

            var played = s.Bookings.Where(b => b.Status == BookingStatus.Played).ToList();
            f["local_bands_shared_bills"] = played.Where(b => !string.IsNullOrEmpty(b.Guest)).Select(b => b.Guest).Distinct().Count();
            f["festival_headline"] = played.Count(b => b.Festival != null && b.Headline);
            f["festival_sets"] = s.FestivalHistory.Count;
            int bestStage = 0;
            foreach (var h in s.FestivalHistory)
            {
                var kind = w.Festival(h.FestivalId)?.Stage(h.StageId)?.Kind;
                int rank = FestivalStageDef.Rank(kind);
                bestStage = Math.Max(bestStage, rank == 0 ? 3 : rank >= 5 ? 1 : 2);
            }

            if (bestStage > 0) f["festival_stage_best"] = bestStage;
            f["proven_live_cities"] = s.LiveStanding.Count(kv => kv.Value >= ProvenStanding);

            // ---- tours ----
            var bookings = s.Bookings.ToDictionary(b => b.Id);
            bool Supporting(Tour t) => t.BookingIds.Any(id => bookings.TryGetValue(id, out var b) && b.Supporting != null);
            var started = s.Tours.Where(t => t.First <= s.Today).ToList();
            f["tours_completed"] = started.Count(t => t.Summed && !Supporting(t));
            f["support_tours_with_real_acts"] = started.Count(t => Supporting(t));
            f["tour_production_full"] = started.Count(t => t.Production == TourProduction.Full);
            foreach (var t in s.Tours.Where(t => t.Summed && !a.ToursCounted.Contains(t.Id)))
            {
                a.ToursCounted.Add(t.Id);
                if (Supporting(t)) continue;
                int money = c.TourSummary(s, t.Id).Money;
                Keep(a, "tour_money_best", money, Math.Max);
                Keep(a, "tour_money_worst", money, Math.Min);
            }

            f["real_act_said_yes"] = s.ActAsks.Count(x => x.Answered && x.Yes);
            f["real_act_said_no"] = s.ActAsks.Count(x => x.Answered && !x.Yes);

            // ---- records ----
            var out_ = s.Releases.Where(r => r.Date <= s.Today).ToList();
            f["singles_released"] = out_.Count(r => r.Kind == ReleaseKind.Single);
            f["eps_released"] = out_.Count(r => r.Kind == ReleaseKind.EP);
            f["albums_released"] = out_.Count(r => r.Kind == ReleaseKind.Album);
            var reviews = s.Press.Values.SelectMany(p => p.Reviews).ToList();
            f["reviews_received"] = reviews.Count;
            // Out of ten as the player reads it: rave 10, warm 8, mixed 6, cool 4, pan 2. Five stars is a rave.
            var press = w.Tuning.Album.Press;
            var scores = reviews.Select(r => 10 - 2 * (int) PressWeek.Band(press, r.Verdict)).ToList();
            f["five_star_reviews"] = scores.Count(x => x == 10);
            if (scores.Count > 0)
            {
                f["best_review_score"] = scores.Max();
                f["worst_review_score"] = scores.Min();
            }

            var standings = out_.Where(r => r.Standing != null).Select(r => r.Standing).ToList();
            f["record_reassessed_up"] = standings.Sum(x => x.Reassessments.Count(r => r.Story == ReassessmentStory.Rose));
            f["critical_flop_rediscovered"] = standings.Any(x => x.Reception <= 0.4 && x.Reassessments.Any(r => r.Years >= 3 && r.After >= 0.8)) ? 1 : 0;
            f["total_listens"] = s.Recordings.Sum(r => r.TotalListens);
            var released = s.Recordings.Where(r => r.IsOut(s.Today)).ToList();
            f["home_recordings_only"] = released.Count > 0 && released.All(r => r.Studio == StudioLevel.Home) ? 1 : 0;
            f["studio_pro_sessions"] = s.Recordings.Where(r => r.Studio == StudioLevel.Professional).Select(r => r.RecordedOn.Day).Distinct().Count();

            var judged = out_.Where(r => s.Today.DaysSince(r.Date) >= CampaignJudgedDays).Select(r => Milestones.Of(s, r)).Where(m => m.Promotion > 0).ToList();
            f["campaign_lost_money"] = judged.Count(m => m.Net < 0);
            if (judged.Count > 0) f["worst_campaign_net"] = judged.Min(m => m.Net);

            // ---- fans ----
            int fans = BandStatus.Fans(s);
            f["fans_total"] = fans;
            f["first_non_friend_fan"] = fans > 0 ? 1 : 0;
            f["fans_devoted"] = s.Fans.Values.Sum(x => x.AllDevoted);
            double away = 0;
            foreach (var kv in s.FansAway)
            {
                var city = w.AllCities.FirstOrDefault(x => x.Id == kv.Key);
                if (city != null && (city.Country ?? homeCountry) != homeCountry) away += kv.Value.Values.Sum();
            }

            f["fans_abroad"] = Math.Floor(away);

            // ---- money ----
            f["funds"] = s.Funds;
            for (; a.LedgerSeen < s.Ledger.Count; a.LedgerSeen++)
            {
                a.LedgerBalance += s.Ledger[a.LedgerSeen].Amount;
                Keep(a, "funds_lowest", a.LedgerBalance, Math.Min);
            }

            Keep(a, "funds_lowest", s.Funds, Math.Min);
            f["promotion_spent_total"] = -s.Ledger.Where(e => e.Kind == LedgerKinds.Promotion).Sum(e => (long) e.Amount);

            // ---- craft ----
            f["songs_mastered"] = s.Repertoire.Values.Count(e => RepertoireRules.IsMastered(e, w.Tuning));
            f["songs_played_live"] = s.Reputation.Values.Count(r => r.TimesPlayedLive > 0);

            // ---- the shape of a career ----
            f["years_active"] = Math.Floor(s.Today.DaysSince(s.StartedOn) / 365.25);
            f["reinventions"] = Math.Max(0, s.Identity.Eras.Count - 1);
            var busy = gigs.Select(g => g.Date.Day).Concat(out_.Select(r => r.Date.Day)).OrderBy(d => d).ToList();
            int longest = 0, comebacks = 0;
            for (int i = 1; i < busy.Count; i++)
            {
                int gap = busy[i] - busy[i - 1];
                longest = Math.Max(longest, gap);
                if (gap >= 365) comebacks++;
            }

            if (busy.Count > 0) longest = Math.Max(longest, s.Today.Day - busy[busy.Count - 1]);
            f["longest_break_years"] = Math.Floor(longest / 365.25);
            f["comeback_after_break"] = comebacks;

            foreach (var kv in a.Kept) f[kv.Key] = kv.Value;
            return f;
        }

        internal static void Keep(AchievementState a, string fact, double v, Func<double, double, double> pick) =>
            a.Kept[fact] = a.Kept.TryGetValue(fact, out var was) ? pick(was, v) : v;
    }

    /// <summary>T175: on Mondays and after each gig, earn whatever now holds. Never takes an id or a random draw, so careers play exactly as before.</summary>
    internal static class Achievements
    {
        public static void Check(Career c, CareerState s, bool monday)
        {
            var all = c.World.Achievements;
            if (all == null || all.Count == 0) return;
            var a = s.Achievements ??= new AchievementState();
            if (monday) Week(c, s, a);
            if (a.Earned.Count == all.Count) return;
            var facts = AchievementFacts.Of(c, s);
            foreach (var def in all)
                if (a.Earned.All(e => e.Id != def.Id) && def.Trigger.Holds(facts))
                    a.Earned.Add(new EarnedAchievement { Id = def.Id, Date = s.Today });
        }

        /// <summary>The week's listens and the band's place on the national chart (only with real artists on it).</summary>
        private static void Week(Career c, CareerState s, AchievementState a)
        {
            long week = s.Recordings.Sum(r => (long) r.LastListens);
            AchievementFacts.Keep(a, "best_week_listens", week, Math.Max);
            if (c.World.RealArtists == null || c.World.RealArtists.Count == 0 || week == 0) return;
            var chart = c.NationalChart(s);
            var mine = chart.FirstOrDefault(e => e.RecordingId.HasValue);
            if (mine == null) return;
            AchievementFacts.Keep(a, "chart_best_position", mine.Place, Math.Min);
            var singles = new HashSet<int>(s.Releases.Where(r => r.Kind == ReleaseKind.Single).Select(r => r.Id));
            var single = chart.FirstOrDefault(e => e.RecordingId.HasValue
                && s.Recordings.FirstOrDefault(r => r.Id == e.RecordingId.Value)?.FirstReleaseId is int id && singles.Contains(id));
            if (single != null) AchievementFacts.Keep(a, "best_single_chart_position", single.Place, Math.Min);
            if (mine.Place != 1) return;
            AchievementFacts.Keep(a, "weeks_at_number_one", (a.Kept.TryGetValue("weeks_at_number_one", out var n) ? n : 0) + 1, Math.Max);
            var day = s.Today.Calendar;
            if (day.Month == 12 && day.Day >= 19 && day.Day <= 25)
                AchievementFacts.Keep(a, "christmas_number_one", (a.Kept.TryGetValue("christmas_number_one", out var x) ? x : 0) + 1, Math.Max);
        }
    }
}
