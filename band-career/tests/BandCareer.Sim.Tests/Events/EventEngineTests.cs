using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BandCareer.Sim;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using static BandCareer.Sim.Tests.EventWorld;

namespace BandCareer.Sim.Tests
{
    /// <summary>
    /// S4 T57: the event engine with events.enabled on (specs/S4-events.md "The engine", "Frequency bands, activity and scarcity",
    /// "Sparks get stories"): hooks in Continue and PlayGig, bands and activity, cooldowns, one-time, open offers, seeded and
    /// reload-proof, and sparks that are the same with events on and off.
    /// </summary>
    public class EventEngineTests
    {
        private static GameDate Day(int d) => new GameDate(d);

        /// <summary>Detail events about every other day at full activity, at least a day apart.</summary>
        private static void Often(Tuning t)
        {
            t.Events.Bands.Detail.MeanDays = 2;
            t.Events.Bands.Detail.MinGapDays = 1;
        }

        private static JObject Daily(string id, Action<JObject> change = null) =>
            Arch(id, "[ { \"digest\": {} } ]", "[ { \"slot\": \"song\", \"selector\": \"anySong\" } ]", a =>
            {
                a["band"] = "detail";
                a["source"] = "world";
                a["variants"] = JArray.Parse("[ { \"id\": \"v\", \"lines\": [ \"Someone hummed {song} in a queue.\" ] } ]");
                change?.Invoke(a);
            });

        /// <summary>Gigs on record every 5 days from 60 days ago to two years on: activity stays at 1 as the days pass.</summary>
        private static CareerState Busy(Career c, ulong seed = 42)
        {
            var s = Band(c);
            s.Seed = seed;
            for (int d = s.Today.Day - 60; d < s.Today.Day + 800; d += 5) Gig(s, "punk-pub", Day(d), "loud");
            return s;
        }

        private static CareerState Until(Career c, CareerState s, int day, Func<CareerState, CareerState> each = null)
        {
            while (s.Today.Day < day)
            {
                s = c.Continue(s).State;
                if (each != null) s = each(s);
            }

            return s;
        }

        private static string Log(CareerState s) => JArray.FromObject(s.EventLog).ToString(Newtonsoft.Json.Formatting.None);

        // ---- seeded, reload-proof ----

        [Test]
        public void TheSameSaveAndChoicesGiveTheSameEventsAndADifferentSeedDifferentOnes()
        {
            var c = On(EventsJson(Daily("hum"), Daily("whistle")), Often);
            var a = Until(c, Busy(c), 1200);
            var b = Until(c, Busy(c), 1200);
            Assert.That(a.EventLog.Count, Is.GreaterThan(10));
            Assert.That(Log(b), Is.EqualTo(Log(a)));
            Assert.That(b.ToJson(), Is.EqualTo(a.ToJson()));
            var other = Until(c, Busy(c, 7), 1200);
            Assert.That(Log(other), Is.Not.EqualTo(Log(a)));
        }

        [Test]
        public void ReloadingASaveAndReplayingGivesTheSameEventsWithTheSameCircumstances()
        {
            var c = On(EventsJson(Daily("hum"), Daily("whistle"), SupportOffer()), Often);
            var s = Until(c, Busy(c), 1100);
            Assume.That(s.EventLog, Is.Not.Empty);
            var reloaded = CareerState.FromJson(s.ToJson());
            var straight = Until(c, s, 1250);
            var replayed = Until(c, reloaded, 1250);
            Assert.That(replayed.ToJson(), Is.EqualTo(straight.ToJson()));
            foreach (var e in s.EventLog)
            {
                var again = replayed.EventLog.Single(x => x.Id == e.Id);
                Assert.That(JObject.FromObject(again.Circumstances).ToString(), Is.EqualTo(JObject.FromObject(e.Circumstances).ToString()), "drawn once and saved");
            }

            Assert.That(straight.EventLog.Select(e => e.Circumstances.LuckSeed).Distinct().Count(), Is.EqualTo(straight.EventLog.Count), "each event its own luck");
        }

        // ---- bands and activity ----

        [Test]
        public void ADormantBandGetsAlmostNothingAndABusyOneMore()
        {
            var c = On(EventsJson(Daily("hum"), Daily("whistle")));
            var dormant = Until(c, Band(c), 1365);
            var busy = Until(c, Busy(c), 1365);
            Assert.That(EventEngine.Activity(c.World, Band(c)), Is.EqualTo(0));
            Assert.That(dormant.EventLog.Count, Is.LessThanOrEqualTo(1), "a band doing nothing hears almost nothing");
            Assert.That(busy.EventLog.Count, Is.GreaterThanOrEqualTo(8), "about one detail event every meanDays (21) at full activity");
            Assert.That(busy.EventLog.Count, Is.LessThanOrEqualTo(30));

            // Half the activity, about half the events.
            var some = Band(c);
            for (int d = some.Today.Day - 60; d < some.Today.Day + 800; d += 28) Gig(some, "punk-pub", Day(d), "loud");
            double activity = EventEngine.Activity(c.World, some);
            Assert.That(activity, Is.InRange(0.25, 0.75));
            some = Until(c, some, 1365);
            Assert.That(some.EventLog.Count, Is.LessThan(busy.EventLog.Count));
        }

        [Test]
        public void EventsOfABandAreNeverCloserThanItsMinimumGap()
        {
            var c = On(EventsJson(Daily("hum"), Daily("whistle")), t =>
            {
                t.Events.Bands.Detail.MeanDays = 1;
                t.Events.Bands.Detail.MinGapDays = 10;
            });
            var s = Until(c, Busy(c), 1400);
            var days = s.EventLog.Select(e => e.Date.Day).ToList();
            Assert.That(days.Count, Is.GreaterThan(20));
            for (int i = 1; i < days.Count; i++) Assert.That(days[i] - days[i - 1], Is.GreaterThanOrEqualTo(10));
        }

        // ---- scarcity ----

        [Test]
        public void ACooldownBlocksTheSameArchetypeWithADifferentSubject()
        {
            var c = On(EventsJson(Daily("hum", a => a["cooldownDays"] = 30)), t =>
            {
                t.Events.Bands.Detail.MeanDays = 1;
                t.Events.Bands.Detail.MinGapDays = 1;
            });
            var s = Until(c, Busy(c), 1400);
            var fired = s.EventLog.Where(e => e.Archetype == "hum").ToList();
            Assert.That(fired.Count, Is.GreaterThan(8));
            for (int i = 1; i < fired.Count; i++) Assert.That(fired[i].Date.Day - fired[i - 1].Date.Day, Is.GreaterThanOrEqualTo(30));
            Assert.That(fired.Select(e => e.Subjects["song"].Id).Distinct().Count(), Is.GreaterThan(1), "a different song is still the same archetype");
        }

        [Test]
        public void AOneTimeArchetypeNeverRepeats()
        {
            var c = On(EventsJson(Daily("once", a => a["oneTime"] = true), Daily("hum")), t =>
            {
                t.Events.Bands.Detail.MeanDays = 1;
                t.Events.Bands.Detail.MinGapDays = 1;
            });
            var s = Until(c, Busy(c), 1400);
            Assert.That(s.EventLog.Count(e => e.Archetype == "once"), Is.EqualTo(1));
            Assert.That(s.EventLog.Count(e => e.Archetype == "hum"), Is.GreaterThan(20));
        }

        private static JObject SupportOffer() => Arch("support", "[ { \"offer\": {} } ]", "[" + VenueSlot + "]", a =>
        {
            a["band"] = "detail";
            a["format"] = "opportunity";
            a["offer"] = JObject.Parse("{ \"kind\": \"lastMinute\", \"venue\": \"venue\" }");
        });

        [Test]
        public void AtMostTwoOffersAreOpenAtOnceAndUnansweredOnesExpire()
        {
            var c = On(EventsJson(SupportOffer(), Arch("idea", "[ { \"offer\": {} } ]", "[" + PersonSlot + "]", a =>
            {
                a["band"] = "detail";
                a["format"] = "opportunity";
                a["offer"] = JObject.Parse("{ \"kind\": \"interview\", \"person\": \"person\" }");
            })), t =>
            {
                t.Events.Bands.Detail.MeanDays = 1;
                t.Events.Bands.Detail.MinGapDays = 1;
            });
            int most = 0;
            var s = Until(c, Busy(c), 1300, x =>
            {
                most = Math.Max(most, EventOffers.OpenCount(x));
                return x;
            });
            Assert.That(most, Is.EqualTo(2));
            Assert.That(s.Offers.Count(o => o.Status == OfferStatus.Expired), Is.GreaterThan(3), "ignoring is declining");
            Assert.That(s.Offers.Where(o => o.Status == OfferStatus.Expired).All(o => s.EventLog.Single(e => e.Id == o.EventId).Answer == "expired"), Is.True);
            Assert.That(s.Cast.Count, Is.GreaterThan(0), "the interviews' people were met");
        }

        // ---- the hooks ----

        private static Career AlbumOn(params JObject[] archetypes)
        {
            var t = new Tuning();
            t.Events.Enabled = true;
            var plain = AlbumWorld.Build(t);
            var cast = LiveCast();
            var events = EventsLoader.Events(EventsJson(archetypes), EventsLoader.ScopeFor(plain.Scenes, plain.Attributes, t, cast));
            return new Career(new World(plain.Attributes, plain.Scenes, plain.City, t, plain.Songs, plain.Publications, events, cast));
        }

        [Test]
        public void GigEventsFireAfterTheGigAndWeekEventsOnMondays()
        {
            var c = AlbumOn(
                Arch("taped", "[ { \"digest\": {} } ]", "[]", a =>
                {
                    a["source"] = "simulation";
                    a["conditions"] = JObject.Parse("{ \"trigger\": { \"kind\": \"gig\" } }");
                }),
                Arch("weekly", "[ { \"digest\": {} } ]", "[]", a => a["source"] = "simulation"));
            var keys = new[] { "k1", "k2", "k3", "k4" };
            var s = AlbumWorld.Band(c, keys);
            var booked = c.RequestBooking(s, "punk-pub", c.BookingDates(s, "punk-pub").First());
            Assume.That(booked.Value.Accepted, Is.True);
            s = booked.State;
            while (c.GigToday(s) == null) s = c.Continue(s).State;
            Assert.That(s.EventLog.Where(e => e.Archetype == "weekly").All(e => e.Date.IsMonday), Is.True);
            Assert.That(s.EventLog.Any(e => e.Archetype == "taped"), Is.False);

            var plan = new GigPlan { BookingId = c.GigToday(s).Id };
            plan.Slots.AddRange(keys.Select(k => new SlotPlan { SongKey = k, Mode = SlotMode.Play }));
            var gig = c.PlayGig(s, plan, keys.Select(k => AlbumWorld.Take(k)).ToArray(), false);
            var taped = gig.State.EventLog.Single(e => e.Archetype == "taped");
            Assert.That(taped.Date, Is.EqualTo(s.Today));
            Assert.That(gig.Value.Breakdown.Find("events"), Is.Not.Null);

            var later = Until(c, gig.State, gig.State.Today.Day + 30);
            Assert.That(later.EventLog.Count(e => e.Archetype == "weekly"), Is.GreaterThanOrEqualTo(4));
            Assert.That(later.EventLog.Where(e => e.Archetype == "weekly").All(e => e.Date.IsMonday), Is.True);
            Assert.That(later.Inbox.Count(m => m.Kind == "digest"), Is.GreaterThanOrEqualTo(4), "every Monday with items");
        }

        [Test]
        public void ExplainShowsEachDaysActivityChanceAndDraw()
        {
            var c = On(EventsJson(Daily("hum")), Often);
            var r = c.Continue(Busy(c), explain: true);
            var days = r.Value.Breakdowns.Where(b => b.Label == "Events").ToList();
            Assert.That(days.Count, Is.EqualTo(r.Value.DaysAdvanced));
            var detail = days[0].Find("detail");
            Assert.That(days[0].Find("activity").Value, Is.EqualTo(1));
            Assert.That(detail.Find("chance").Value, Is.EqualTo(0.5));
            Assert.That(detail.Find("roll"), Is.Not.Null);
        }

        // ---- sparks: the same with events on and off ----

        private static JObject Story() => Arch("story", "[ { \"deliverSpark\": {} }, { \"post\": {} } ]", "[ { \"slot\": \"recording\", \"selector\": \"triggerRecording\" } ]", a =>
        {
            a["source"] = "simulation";
            a["conditions"] = JObject.Parse("{ \"trigger\": { \"kind\": \"spark\" } }");
            a["variants"] = JArray.Parse("[ { \"id\": \"v\", \"lines\": [ \"A late-night show played {recording}.\" ] } ]");
        });

        private static JObject Edit() => Arch("edit", "[ { \"holdSpark\": {} } ]", "[ { \"slot\": \"recording\", \"selector\": \"triggerRecording\" } ]", a =>
        {
            a["source"] = "simulation";
            a["format"] = "decision";
            a["tone"] = "neutral";
            a["conditions"] = JObject.Parse("{ \"trigger\": { \"kind\": \"spark\" } }");
            a["options"] = JArray.Parse("[ { \"id\": \"yes\", \"label\": \"Yes\", \"consequences\": [ { \"deliverSpark\": {} } ] }, { \"id\": \"no\", \"label\": \"No\", \"consequences\": [ { \"dropSpark\": {} } ] } ]");
        });

        private static Career Sparky(bool on, params JObject[] archetypes)
        {
            var t = new Tuning();
            t.Events.Enabled = on;
            t.Release.SparkBase = 50;
            return new Career(Build(EventsJson(archetypes), t));
        }

        private static CareerState Released(Career c)
        {
            var s = Band(c);
            s.Fans["punk"] = new SceneFans { Casual = 800, Devoted = 100 };
            s.Fans["pop"] = new SceneFans { Casual = 300 };
            Record(s, "loud", Day(900), Day(950));
            Record(s, "hook", Day(900), Day(980));
            Record(s, "quiet", Day(900), Day(990));
            return s;
        }

        private static List<string> Sparks(CareerState s) => s.Recordings
            .SelectMany(r => r.Moments.Where(m => m.Kind == RecordingMomentKind.Spark).Select(m => m.Date.Day + ":" + r.Id + ":" + m.SceneId))
            .OrderBy(x => x, StringComparer.Ordinal).ToList();

        /// <summary>A new single on day 1100, after events have fired: its id (and so its seeded spark stream) must not depend on them.</summary>
        private static CareerState Later(CareerState s)
        {
            if (s.Today.Day >= 1100 && s.Recordings.All(r => r.SongKey != "twisty")) Record(s, "twisty", s.Today, s.Today.AddDays(1));
            return s;
        }

        [Test]
        public void SparksAreTheSameWithEventsOnAndOff()
        {
            var off = Until(Sparky(false, Story()), Released(Sparky(false, Story())), 1365, Later);
            var c = Sparky(true, Story());
            var on = Until(c, Released(c), 1365, Later);
            Assert.That(on.Recordings.Select(r => r.Id), Is.EqualTo(off.Recordings.Select(r => r.Id)), "events never take ids from the band's own counter");
            Assert.That(on.NextId, Is.EqualTo(off.NextId));
            Assert.That(on.Inbox.Where(m => m.Id < CareerState.FirstEventId).Select(m => m.Id), Is.SubsetOf(off.Inbox.Select(m => m.Id)));
            Assert.That(on.Inbox.Where(m => m.Kind == "event").All(m => m.Id >= CareerState.FirstEventId), Is.True);
            Assert.That(Sparks(off).Count, Is.GreaterThan(5));
            Assert.That(Sparks(on), Is.EqualTo(Sparks(off)), "recording, scene and week");
            foreach (var r in off.Recordings)
            {
                var same = on.Recordings.Single(x => x.Id == r.Id);
                Assert.That(same.WeeklyListens, Is.EqualTo(r.WeeklyListens), "the same contacts, so the same listening");
                Assert.That(same.Scenes.Keys, Is.EquivalentTo(r.Scenes.Keys));
            }

            Assert.That(on.Fans.ToDictionary(kv => kv.Key, kv => kv.Value.Everywhere), Is.EqualTo(off.Fans.ToDictionary(kv => kv.Key, kv => kv.Value.Everywhere)));
            Assert.That(on.EventLog.Count(e => e.Archetype == "story"), Is.EqualTo(Sparks(on).Count), "each spark got its story");
            Assert.That(on.Inbox.Count(m => m.Kind == "event"), Is.EqualTo(Sparks(on).Count));
            Assert.That(off.Inbox.Count(m => m.Kind == "release"), Is.GreaterThan(on.Inbox.Count(m => m.Kind == "release")), "a told spark doesn't also get the S2 spark words");
        }

        [Test]
        public void ADeclinedHeldSparkIsTheOnlyDifference()
        {
            var cOff = Sparky(false, Edit());
            var off = Until(cOff, Released(cOff), 1365);
            var c = Sparky(true, Edit());
            var on = Until(c, Released(c), 1365, x =>
            {
                foreach (var o in c.OpenOffers(x)) x = c.AnswerOffer(x, o.Id, "no").State;
                return x;
            });

            var first = Sparks(off).First();
            Assert.That(Sparks(on).First(), Is.EqualTo(first), "the spark itself is the same: recording, scene, week");
            var parts = first.Split(':');
            int day = int.Parse(parts[0]), rec = int.Parse(parts[1]);
            var held = on.EventLog.First(e => e.Archetype == "edit");
            Assert.That(held.Date.Day, Is.EqualTo(day));
            Assert.That(held.Answer, Is.EqualTo("no"));
            Assert.That(on.HeldSparks, Is.Empty);

            // Up to that week everything is the same; that week the declined spark's contacts are missing.
            int week = on.Recordings.Single(r => r.Id == rec).Moments.First(m => m.Kind == RecordingMomentKind.Spark).Week - 1;
            var onListens = on.Recordings.Single(r => r.Id == rec).WeeklyListens;
            var offListens = off.Recordings.Single(r => r.Id == rec).WeeklyListens;
            Assert.That(onListens.Take(week), Is.EqualTo(offListens.Take(week)));
            Assert.That(onListens[week], Is.LessThan(offListens[week]), "nobody new heard it through the declined spark");
        }

        // ---- the live data ----

        [Test]
        public void ACareerOnTheLiveDataRunsWithEventsOn()
        {
            string dir = TestContext.CurrentContext.TestDirectory;
            string Read(string name) => File.ReadAllText(Directory.GetFiles(dir, name, SearchOption.AllDirectories).First());
            var library = AlbumLiveTests.LiveLibrary;
            var tuning = Read("tuning.json").Replace("\"enabled\": false", "\"enabled\": true");
            var world = WorldLoader.Load(Read("attributes.json"), Read("scenes.json"), Read("london.json"), tuning, Read("song_attributes.json"), library,
                Read("publications.json"), Read("events.json"), Read("cast.json"), Fixture("real_artists.fixture.json"));
            Assert.That(world.Tuning.Events.Enabled, Is.True);
            var c = new Career(world);
            var songs = library.Where(l => world.Songs.Profile(l) != null).Take(12).ToList();
            var s = c.CreateBand("Live Events", 11, new GameDate(0), songs);
            s = c.RecordRehearsal(s, songs.Select(x => AlbumWorld.Take(x.Key, 1.0, true))).State;
            s.Funds = 50000;
            foreach (var key in new[] { "pavement", "television", "patti smith" }) Roster(s, key, ArtistState.Established);
            var venues = world.City.Venues.Where(v => v.Tier <= 2 && v.Status == null).Select(v => v.Id).Take(4).ToList();
            int gigs = 0;
            for (int round = 0; round < 12; round++)
            {
                foreach (var v in venues)
                {
                    var dates = c.BookingDates(s, v);
                    if (dates.Count == 0) continue;
                    var o = c.RequestBooking(s, v, dates[0]);
                    s = o.State;
                    if (!o.Value.Accepted) continue;
                    for (int i = 0; i < 40 && c.GigToday(s) == null; i++) s = c.Continue(s).State;
                    var today = c.GigToday(s);
                    if (today == null) continue;
                    var set = songs.Skip(gigs % 8).Take(4).Select(x => x.Key).ToList();
                    var plan = new GigPlan { BookingId = today.Id };
                    plan.Slots.AddRange(set.Select(k => new SlotPlan { SongKey = k, Mode = SlotMode.Play }));
                    s = c.PlayGig(s, plan, set.Select(k => AlbumWorld.Take(k)).ToArray(), false).State;
                    gigs++;
                }

                if (round == 2)
                {
                    var rec = c.RecordSingle(s, songs[0].Key, songs[1].Key);
                    s = rec.State;
                    s = c.ScheduleSingle(s, rec.Value.Recordings[0].Id, rec.Value.Recordings[1].Id, c.EarliestRelease(s, rec.Value.Recordings[0].Id, rec.Value.Recordings[1].Id)).State;
                }
            }

            Assert.That(gigs, Is.GreaterThan(10));
            Assert.That(s.EventLog, Is.Not.Empty, "events happen on the live data");
            Assert.That(s.EventLog.Select(e => e.Archetype).Distinct(), Is.SubsetOf(world.Events.Archetypes.Select(a => a.Id)));
            Assert.That(s.EventLog.All(e => !string.IsNullOrEmpty(e.Line) && !e.Line.Contains("{")), Is.True, "every line is filled");
            Assert.That(CareerState.FromJson(s.ToJson()).ToJson(), Is.EqualTo(s.ToJson()));
        }
    }
}
