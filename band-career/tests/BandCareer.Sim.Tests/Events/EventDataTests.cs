using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using BandCareer.Sim;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace BandCareer.Sim.Tests
{
    /// <summary>S4 T54: the events data files, their loader's checks, the tuning sections and the new state (specs/S4-events.md "Data files", "State additions").</summary>
    public class EventDataTests
    {
        private static string Live(string name) => File.ReadAllText(Path.Combine(TestContext.CurrentContext.TestDirectory, "LiveData", name));

        private static World LiveWorld(string realArtists) =>
            WorldLoader.Load(Live("attributes.json"), Live("scenes.json"), Live("cities/london.json"), Live("tuning.json"), null,
                Enumerable.Empty<LibrarySong>(), Live("publications.json"), Live("events.json"), Live("cast.json"), realArtists);

        private static EventsData Load(string json) => EventsLoader.Events(json, EventWorld.Scope());

        private static EventDataException Refused(JObject archetype, JArray media = null) =>
            Assert.Throws<EventDataException>(() => Load(EventWorld.EventsJson(media, archetype)));

        // ---- the live files ----

        [Test]
        public void TheLiveEventFilesLoadAndCoverEverySelectorKindAndConditionGroup()
        {
            var world = LiveWorld(EventWorld.Fixture("real_artists.fixture.json"));
            var ev = world.Events;
            Assert.That(ev.Archetypes.Count, Is.InRange(8, 30), "a starting set, not the 80 (T68-T70)");
            Assert.That(ev.Families.Select(f => f.Id), Is.EquivalentTo(new[]
            {
                "the-radio-champion", "the-overlooked-song", "the-headliner", "the-band-you-knew", "the-promoter", "the-early-critic", "the-curator",
                "the-sync", "the-superfan", "the-first-venue",
            }));
            foreach (SubjectKind kind in Enum.GetValues(typeof(SubjectKind)))
                Assert.That(ev.Archetypes.Any(a => a.HasSubject(kind)), Is.True, "no archetype has a " + kind + " subject");
            var used = ev.Archetypes.SelectMany(a => a.Conditions.Names().Concat(a.Boosters.SelectMany(b => b.When.Names())).Concat(a.Variants.SelectMany(v => v.Conditions.Names())))
                .ToHashSet();
            foreach (var group in new[]
                     {
                         new[] { "yearsActive", "gigsPlayed", "releasedAtLeast", "playedTierAtLeast", "fansAtLeast" },
                         new[] { "songWith", "has", "bSideOutdidASide", "albumAgeYears", "recordingAgeYears" },
                         new[] { "devotedAtLeast", "lapsedFansIn", "eraCount", "sungBackTimes" },
                         new[] { "castMember", "thread", "publicationChampion", "stationPlaying", "venueHistory", "rosterChanged" },
                         new[] { "freeDaysWithin", "bookingWithin", "releaseWithin", "noOpenOfferOf" },
                         new[] { "trigger", "sparkSize" },
                     })
                Assert.That(group.Any(used.Contains), Is.True, "no archetype uses any of " + string.Join(", ", group));
            foreach (EventFormat f in Enum.GetValues(typeof(EventFormat)))
                Assert.That(ev.Archetypes.Any(a => a.Format == f), Is.True, "no " + f);
            Assert.That(ev.Archetypes.Any(a => a.Dilemma), Is.True);
            Assert.That(ev.Archetypes.Any(a => a.Specificity == EventSpecificity.Specific) && ev.Archetypes.Any(a => a.Specificity == EventSpecificity.Broad), Is.True);

            // The media list mixes real and made-up names, every kind both ways.
            foreach (var kind in EventVocabulary.MediaKinds)
            {
                Assert.That(ev.Media.Any(m => m.Kind == kind && m.Real), Is.True, "a real " + kind);
                Assert.That(ev.Media.Any(m => m.Kind == kind && !m.Real), Is.True, "a made-up " + kind);
            }

            Assert.That(world.Cast.Roles.Select(r => r.Id), Is.SupersetOf(new[]
                { "presenter", "promoter", "critic", "curator", "booker", "fellowBand", "superfan", "musicSupervisor", "recordShopOwner" }));
            Assert.That(world.Cast.Roles.Single(r => r.Id == "fellowBand").Band, Is.True);
            Assert.That(world.Cast.Roles.All(r => r.Ladder.Zip(r.Ladder.Skip(1), (x, y) => y.Influence > x.Influence).All(b => b)), Is.True,
                "influence rises with career steps");
            Assert.That(world.RealArtists.Count, Is.EqualTo(14));
        }

        [Test]
        public void LondonMarksTheAstoriaAndTheMarqueeIconicAndListsPlacesThatArentBookable()
        {
            var world = LiveWorld(null);
            var city = world.City;
            foreach (var id in new[] { "london-astoria", "the-marquee" })
            {
                var v = city.Venue(id);
                Assert.That(v.Status, Is.EqualTo("closed, historic"), id + " keeps its status");
                Assert.That(v.Closed, Is.Not.Empty);
                Assert.That(v.Historic, Is.True, id);
                Assert.That(v.Iconic, Is.True, id);
            }

            Assert.That(city.Venues.Where(v => v.Iconic).Select(v => v.Id), Is.EquivalentTo(new[] { "london-astoria", "the-marquee" }));
            Assert.That(city.Venue("koko").Historic, Is.False);

            var kinds = city.Places.Select(p => p.Kind).ToList();
            Assert.That(kinds, Is.SupersetOf(new[] { "record shop", "gallery", "church", "museum", "radio studio", "festival field" }));
            var sceneIds = world.Scenes.Select(s => s.Id).ToHashSet();
            foreach (var p in city.Places)
            {
                Assert.That(p.Capacity, Is.GreaterThan(0), p.Id);
                Assert.That(p.Tier, Is.InRange(1, 5), p.Id);
                Assert.That(p.Scenes.Keys, Is.SubsetOf(sceneIds), p.Id);
                Assert.That(p.Scenes.Values.Sum(), Is.EqualTo(1).Within(1e-9), p.Id);
                Assert.That(city.Venues.Any(v => v.Id == p.Id), Is.False, p.Id + " is a place, not in the venue directory");
                Assert.Throws<KeyNotFoundException>(() => city.Venue(p.Id));
                Assert.That(city.Place(p.Id), Is.SameAs(p));
            }

            // Places are never bookable from the venue directory.
            var c = new Career(world);
            var s = c.CreateBand("Placeless", 1, new GameDate(0), Enumerable.Empty<LibrarySong>());
            Assert.Throws<KeyNotFoundException>(() => c.RequestBooking(s, "rough-trade-east", s.Today.AddDays(30)));
        }

        [Test]
        public void TheGameLoadsWithoutRealArtistsAndThenNoRealArtistEventIsEligible()
        {
            var world = LiveWorld(null);
            Assert.That(world.RealArtists, Is.Empty);
            Assert.That(WorldLoader.Load(Live("attributes.json"), Live("scenes.json"), Live("cities/london.json"), Live("tuning.json"), null,
                Enumerable.Empty<LibrarySong>()).Events.Archetypes, Is.Empty, "a world without events.json has no events");

            // A band with a roster naming artists the (missing) file doesn't have: no artist is ever picked.
            var c = new Career(world);
            var s = c.CreateBand("No Artists", 1, new GameDate(0), Enumerable.Empty<LibrarySong>());
            s.Today = new GameDate(800);
            for (int i = 0; i < 6; i++) s.Gigs.Add(new GigRecord { Id = 100 + i, VenueId = "the-windmill", Date = new GameDate(100 + i) });
            s.Roster["the beatles"] = new RosterArtist { Key = "the beatles", State = ArtistState.Major };
            var support = world.Events.Archetype("support-slot");
            var ctx = new EventContext(world, s);
            Assert.That(support.Conditions.Evaluate(ctx), Is.True, "the band is ready for a support slot");
            var rng = Rng.For(1, "t");
            Assert.That(EventEligibility.Check(ctx, support, ref rng), Is.Null, "no real artists, so no headliner");

            // With the artists loaded, the same band gets one.
            var withArtists = LiveWorld(EventWorld.Fixture("real_artists.fixture.json"));
            var cand = EventEligibility.Check(new EventContext(withArtists, s), withArtists.Events.Archetype("support-slot"), ref rng);
            Assert.That(cand, Is.Not.Null);
            Assert.That(cand.Subjects["headliner"].Id, Is.EqualTo("the beatles"));
        }

        [Test]
        public void TheRealArtistModelMatchesTheImporterField()
        {
            // import_artists.py writes these fields; the C# model reads every one (nothing silently dropped).
            var root = JObject.Parse(EventWorld.Fixture("real_artists.fixture.json"));
            var fields = typeof(RealArtistDef).GetFields(BindingFlags.Public | BindingFlags.Instance).Select(f => f.Name.ToLowerInvariant()).ToHashSet();
            var eraFields = typeof(RealArtistEra).GetFields(BindingFlags.Public | BindingFlags.Instance).Select(f => f.Name.ToLowerInvariant()).ToHashSet();
            foreach (JObject a in root["artists"])
            {
                foreach (var p in a.Properties()) Assert.That(fields, Does.Contain(p.Name.ToLowerInvariant()), "real_artists.json field " + p.Name);
                foreach (var p in ((JObject) a["era"]).Properties()) Assert.That(eraFields, Does.Contain(p.Name.ToLowerInvariant()), "era field " + p.Name);
            }

            foreach (var name in new[] { "key", "name", "aliases", "scene", "tier", "affinities", "branches", "soundleaning", "stature", "credibility", "crossscene", "events", "era", "confidence", "notes", "source" })
                Assert.That(fields, Does.Contain(name));

            var artists = EventsLoader.RealArtists(root.ToString());
            var macca = artists.Single(x => x.Key == "paul mccartney");
            Assert.That(macca.Aliases, Does.Contain("wings"));
            Assert.That(macca.Affinities.Keys, Is.EquivalentTo(new[] { "indie", "rock", "pop", "punk", "metal", "folk", "prog" }));
            Assert.That(macca.Stature, Is.InRange(1, 5));
            var pavement = artists.Single(x => x.Key == "pavement");
            Assert.That(pavement.Era.ActiveFrom, Is.EqualTo(1989));
            Assert.That(pavement.Era.StillActive, Is.True);
            Assert.That(pavement.Era.Breaks.Select(b => (b.Split, b.Return)), Is.EqualTo(new[] { (1999, 2010), (2010, 2022) }));
            Assert.That(pavement.Era.Reunions, Is.EqualTo(new[] { 2010, 2022 }));
            Assert.That(pavement.Overridden, Is.EquivalentTo(new[] { "roles" }));
            Assert.That(artists.Single(x => x.Key == "jimi hendrix").Era.ActiveTo, Is.EqualTo(1970));

            Assert.That(EventsLoader.RealArtists(null), Is.Empty);
            Assert.That(EventsLoader.RealArtists(""), Is.Empty);
            var bad = (JObject) root.DeepClone();
            bad["artists"][0]["events"] = new JArray("recommend", "feud");
            var e = Assert.Throws<EventDataException>(() => EventsLoader.RealArtists(bad.ToString()));
            Assert.That(e.Message, Does.Contain("feud"));
        }

        [Test]
        public void EventTextAvoidsTheBannedPhrasesAndNumbers()
        {
            var world = LiveWorld(null);
            var lines = world.Events.Archetypes.SelectMany(a => a.Variants.SelectMany(v => v.Lines)
                    .Concat(a.Options.Select(o => o.Label)).Concat(new[] { a.Name }))
                .Concat(world.Events.Media.Select(m => m.Name))
                .Concat(world.Cast.Roles.SelectMany(r => r.Ladder.Select(x => x.Name).Concat(new[] { r.Name })))
                .ToList();
            Assert.That(lines.Count, Is.GreaterThan(40));
            var names = world.Events.Media.Select(m => m.Name).ToHashSet();
            foreach (var line in lines)
            {
                Assert.That(BannedWords.Find(line), Is.Null, "banned word in: " + line);
                if (!names.Contains(line)) Assert.That(line, Does.Not.Match(@"\d"), "numbers come in through placeholders: " + line);
            }

            // Placeholders name the archetype's own slots.
            foreach (var a in world.Events.Archetypes)
            foreach (var line in a.Variants.SelectMany(v => v.Lines))
            foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(line, @"\{(\w+)\}"))
                Assert.That(a.Subjects.Select(x => x.Slot), Does.Contain(m.Groups[1].Value), a.Id + ": {" + m.Groups[1].Value + "} isn't one of its slots");
        }

        // ---- the loader's checks ----

        [Test]
        public void TheLoaderRefusesUnknownNamesAndNamesTheArchetype()
        {
            var e = Refused(EventWorld.ArchetypeJson("bad-cond", a => a["conditions"] = JObject.Parse("{ \"all\": [ { \"gigsPlayed\": { \"min\": 1 } }, { \"gigsPlayd\": { \"min\": 1 } } ] }")));
            Assert.That(e.Message, Does.Contain("bad-cond").And.Contain("gigsPlayd"));

            e = Refused(EventWorld.ArchetypeJson("bad-booster", a => a["boosters"] = JArray.Parse("[ { \"when\": { \"luckyDay\": {} }, \"factor\": 2 } ]")));
            Assert.That(e.Message, Does.Contain("bad-booster").And.Contain("luckyDay"));

            e = Refused(EventWorld.ArchetypeJson("bad-selector", a =>
            {
                a["specificity"] = "specific";
                a["subjects"] = JArray.Parse("[ { \"slot\": \"song\", \"selector\": \"favouriteSong\" } ]");
            }));
            Assert.That(e.Message, Does.Contain("bad-selector").And.Contain("favouriteSong"));

            e = Refused(EventWorld.ArchetypeJson("bad-consequence", a => a["consequences"] = JArray.Parse("[ { \"giveFans\": { \"n\": 100 } } ]")));
            Assert.That(e.Message, Does.Contain("bad-consequence").And.Contain("giveFans"));

            e = Refused(EventWorld.ArchetypeJson("bad-option", a =>
            {
                a["format"] = "decision";
                a["options"] = JArray.Parse("[ { \"id\": \"yes\", \"label\": \"Yes\", \"consequences\": [ { \"teleport\": {} } ] }, { \"id\": \"no\", \"label\": \"No\" } ]");
            }));
            Assert.That(e.Message, Does.Contain("bad-option").And.Contain("teleport"));

            e = Refused(EventWorld.ArchetypeJson("bad-in-songwith", a => a["conditions"] = JObject.Parse("{ \"songWith\": { \"selector\": \"bestSong\" } }")));
            Assert.That(e.Message, Does.Contain("bad-in-songwith").And.Contain("bestSong"));

            e = Refused(EventWorld.ArchetypeJson("bad-variant", a => a["variants"] = JArray.Parse("[ { \"id\": \"v\", \"conditions\": { \"fullMoon\": {} }, \"lines\": [ \"x\" ] } ]")));
            Assert.That(e.Message, Does.Contain("bad-variant").And.Contain("fullMoon"));
        }

        [Test]
        public void TheLoaderRefusesBadArgumentsTyposAndMissingFields()
        {
            Assert.That(Refused(EventWorld.ArchetypeJson("typo-arg", a => a["conditions"] = JObject.Parse("{ \"gigsPlayed\": { \"min\": 3, \"mx\": 9 } }"))).Message,
                Does.Contain("typo-arg").And.Contain("mx"));
            Assert.That(Refused(EventWorld.ArchetypeJson("no-min", a => a["conditions"] = JObject.Parse("{ \"gigsPlayed\": { \"minimum\": 3 } }"))).Message,
                Does.Contain("no-min").And.Contain("needs min or max"));
            Assert.That(Refused(EventWorld.ArchetypeJson("typo-field", a => a["cooldown"] = 30)).Message, Does.Contain("typo-field").And.Contain("cooldown"));
            Assert.That(Refused(EventWorld.ArchetypeJson("no-specificity", a => a.Remove("specificity"))).Message, Does.Contain("no-specificity").And.Contain("specificity"));
            Assert.That(Refused(EventWorld.ArchetypeJson("bad-scene", a => a["conditions"] = JObject.Parse("{ \"fansAtLeast\": { \"count\": 3, \"scene\": \"jazz\" } }"))).Message,
                Does.Contain("jazz"));
            Assert.That(Refused(EventWorld.ArchetypeJson("bad-role", a => a["conditions"] = JObject.Parse("{ \"castMember\": { \"role\": \"wizard\" } }"))).Message,
                Does.Contain("wizard"));
            Assert.That(Refused(EventWorld.ArchetypeJson("bad-attr", a =>
            {
                a["specificity"] = "specific";
                a["subjects"] = JArray.Parse("[ { \"slot\": \"song\", \"selector\": \"songMost\", \"args\": { \"attributes\": { \"silliness\": 1 } } } ]");
            })).Message, Does.Contain("silliness"));
            Assert.That(Refused(EventWorld.ArchetypeJson("weak-booster", a => a["boosters"] = JArray.Parse("[ { \"when\": { \"gigsPlayed\": { \"min\": 1 } }, \"factor\": 0.5 } ]"))).Message,
                Does.Contain("weak-booster").And.Contain("only raises"));
            Assert.That(Refused(EventWorld.ArchetypeJson("no-offer", a => a["format"] = "opportunity")).Message, Does.Contain("no-offer").And.Contain("offer"));
            Assert.That(Refused(EventWorld.ArchetypeJson("bad-window", a =>
            {
                a["format"] = "opportunity";
                a["offer"] = JObject.Parse("{ \"kind\": \"moonLanding\" }");
            })).Message, Does.Contain("moonLanding").And.Contain("window"));
            Assert.That(Refused(EventWorld.ArchetypeJson("one-option", a =>
            {
                a["format"] = "decision";
                a["options"] = JArray.Parse("[ { \"id\": \"yes\", \"label\": \"Yes\" } ]");
            })).Message, Does.Contain("one-option").And.Contain("two or more"));
            Assert.That(Refused(EventWorld.ArchetypeJson("news-dilemma", a => a["dilemma"] = true)).Message, Does.Contain("news-dilemma").And.Contain("dilemma"));
            Assert.That(Refused(EventWorld.ArchetypeJson("bad-slot-ref", a =>
            {
                a["specificity"] = "specific";
                a["subjects"] = JArray.Parse("[ { \"slot\": \"artist\", \"selector\": \"artistFor\", \"args\": { \"of\": \"song\" } }, { \"slot\": \"song\", \"selector\": \"anySong\" } ]");
            })).Message, Does.Contain("bad-slot-ref").And.Contain("song"));
            Assert.That(Refused(EventWorld.ArchetypeJson("no-variants", a => a["variants"] = new JArray())).Message, Does.Contain("no-variants").And.Contain("variant"));
            Assert.That(Refused(EventWorld.ArchetypeJson("bad-family", a => a["family"] = "the-cousins")).Message, Does.Contain("the-cousins"));
            Assert.Throws<EventDataException>(() => Load(EventWorld.EventsJson(EventWorld.ArchetypeJson("twice"), EventWorld.ArchetypeJson("twice"))));
        }

        [Test]
        public void EveryFollowUpNamesAnExistingArchetype()
        {
            var ok = Load(EventWorld.EventsJson(
                EventWorld.ArchetypeJson("first", a => a["followUps"] = JArray.Parse("[ { \"archetype\": \"second\", \"minDays\": 30, \"maxDays\": 400 } ]")),
                EventWorld.ArchetypeJson("second")));
            Assert.That(ok.Archetype("first").FollowUps.Single().Archetype, Is.EqualTo("second"));

            var e = Assert.Throws<EventDataException>(() => Load(EventWorld.EventsJson(
                EventWorld.ArchetypeJson("first", a => a["followUps"] = JArray.Parse("[ { \"archetype\": \"nowhere\", \"maxDays\": 400 } ]")))));
            Assert.That(e.Message, Does.Contain("first").And.Contain("nowhere"));

            e = Assert.Throws<EventDataException>(() => Load(EventWorld.EventsJson(EventWorld.ArchetypeJson("first", a =>
                a["variants"] = JArray.Parse("[ { \"id\": \"v\", \"lines\": [ \"x\" ], \"followUps\": [ { \"archetype\": \"elsewhere\", \"maxDays\": 9 } ] } ]")))));
            Assert.That(e.Message, Does.Contain("first").And.Contain("elsewhere"), "a variant's follow-ups are checked too");

            // The live file's follow-ups all exist (the loader would have thrown).
            var live = LiveWorld(null).Events;
            foreach (var a in live.Archetypes)
            foreach (var f in a.FollowUps.Concat(a.Variants.SelectMany(v => v.FollowUps)))
                Assert.That(live.Archetypes.Any(x => x.Id == f.Archetype), Is.True, a.Id + " -> " + f.Archetype);
        }

        [Test]
        public void RealArtistsAndRealMediaOnlyInPositiveOrNeutralArchetypes()
        {
            JArray ArtistSubjects() => JArray.Parse("[ { \"slot\": \"artist\", \"selector\": \"artistAny\" } ]");

            // A real artist: positive and neutral load; negative and dilemmas don't.
            foreach (var tone in new[] { "positive", "neutral" })
                Assert.DoesNotThrow(() => Load(EventWorld.EventsJson(EventWorld.ArchetypeJson("artist-" + tone, a =>
                {
                    a["tone"] = tone;
                    a["subjects"] = ArtistSubjects();
                }))));
            Assert.That(Refused(EventWorld.ArchetypeJson("artist-negative", a =>
            {
                a["tone"] = "negative";
                a["subjects"] = ArtistSubjects();
            })).Message, Does.Contain("artist-negative").And.Contain("real artist"));
            Assert.That(Refused(EventWorld.ArchetypeJson("artist-dilemma", a =>
            {
                a["format"] = "decision";
                a["dilemma"] = true;
                a["options"] = JArray.Parse("[ { \"id\": \"a\", \"label\": \"A\" }, { \"id\": \"b\", \"label\": \"B\" } ]");
                a["subjects"] = ArtistSubjects();
            })).Message, Does.Contain("artist-dilemma"));

            // Real media: named by id or asked for with real: true, only outside complications.
            JArray Media(string args) => JArray.Parse("[ { \"slot\": \"show\", \"selector\": \"media\", \"args\": " + args + " } ]");
            Assert.DoesNotThrow(() => Load(EventWorld.EventsJson(EventWorld.ArchetypeJson("real-ok", a => a["subjects"] = Media("{ \"id\": \"real-show\" }")))));
            Assert.That(Refused(EventWorld.ArchetypeJson("real-negative", a =>
            {
                a["tone"] = "negative";
                a["subjects"] = Media("{ \"id\": \"real-show\" }");
            })).Message, Does.Contain("real-negative").And.Contain("made-up"));
            Assert.That(Refused(EventWorld.ArchetypeJson("real-true-negative", a =>
            {
                a["tone"] = "negative";
                a["subjects"] = Media("{ \"real\": true }");
            })).Message, Does.Contain("real-true-negative").And.Contain("made-up"));
            Assert.That(Refused(EventWorld.ArchetypeJson("real-dilemma", a =>
            {
                a["format"] = "decision";
                a["dilemma"] = true;
                a["options"] = JArray.Parse("[ { \"id\": \"a\", \"label\": \"A\" }, { \"id\": \"b\", \"label\": \"B\" } ]");
                a["subjects"] = Media("{ \"id\": \"real-film\" }");
            })).Message, Does.Contain("real-dilemma").And.Contain("made-up"));
            Assert.DoesNotThrow(() => Load(EventWorld.EventsJson(EventWorld.ArchetypeJson("fake-negative", a =>
            {
                a["tone"] = "negative";
                a["subjects"] = Media("{ \"id\": \"fake-show\" }");
            }))));

            // The live data keeps the rule.
            foreach (var a in LiveWorld(null).Events.Archetypes.Where(EventSelectors.Complication))
                Assert.That(a.HasSubject(SubjectKind.Artist), Is.False, a.Id);
        }

        [Test]
        public void EveryArchetypeIsMarkedBroadOrSpecificAndSpecificOnesNameASongRecordingOrRecord()
        {
            var specific = EventWorld.ArchetypeJson("specific-ok", a =>
            {
                a["specificity"] = "specific";
                a["subjects"] = JArray.Parse("[ { \"slot\": \"song\", \"selector\": \"anySong\" } ]");
            });
            Assert.DoesNotThrow(() => Load(EventWorld.EventsJson(specific)));
            Assert.That(Refused(EventWorld.ArchetypeJson("specific-but-vague", a =>
            {
                a["specificity"] = "specific";
                a["subjects"] = JArray.Parse("[ { \"slot\": \"venue\", \"selector\": \"firstVenue\" } ]");
            })).Message, Does.Contain("specific-but-vague").And.Contain("names no song"));
            Assert.That(Refused(EventWorld.ArchetypeJson("broad-but-names", a =>
            {
                a["subjects"] = JArray.Parse("[ { \"slot\": \"album\", \"selector\": \"album\" } ]");
            })).Message, Does.Contain("broad-but-names").And.Contain("specific"));
            Assert.That(Refused(EventWorld.ArchetypeJson("unmarked", a => a["specificity"] = "medium")).Message, Does.Contain("unmarked").And.Contain("medium"));

            foreach (var a in LiveWorld(null).Events.Archetypes)
            {
                bool names = a.HasSubject(SubjectKind.Song) || a.HasSubject(SubjectKind.Recording) || a.HasSubject(SubjectKind.Album);
                Assert.That(names, Is.EqualTo(a.Specificity == EventSpecificity.Specific), a.Id);
            }
        }

        // ---- tuning ----

        [Test]
        public void TheTuningFileSpellsOutEveryEventsAndUniverseNumber()
        {
            var root = JObject.Parse(Live("tuning.json"));
            foreach (var (section, code) in new (string, object)[] { ("events", new EventsTuning()), ("universe", new UniverseTuning()) })
            {
                var file = (JObject) root[section];
                Assert.That(file, Is.Not.Null, "tuning.json has an " + section + " section");
                void Walk(JObject c, JObject f, string path)
                {
                    foreach (var prop in c.Properties())
                    {
                        var match = f.Properties().FirstOrDefault(x => string.Equals(x.Name, prop.Name, StringComparison.OrdinalIgnoreCase));
                        Assert.That(match, Is.Not.Null, "tuning.json " + section + " is missing " + path + prop.Name);
                        if (prop.Value is JObject inner) Walk(inner, (JObject) match.Value, path + prop.Name + ".");
                    }
                }

                Walk(JObject.FromObject(code), file, "");
            }

            var t = WorldLoader.Tuning(Live("tuning.json"));
            Assert.That(t.Events.Enabled, Is.True, "the live file has events on (world part 1); the code default stays off for tests");
            Assert.That(new Tuning().Events.Enabled, Is.False);
            Assert.That(t.Events.MaxOpenOffers, Is.EqualTo(2));
            Assert.That(t.Events.Windows["lastMinute"], Is.EqualTo(new[] { 1, 2 }));
            Assert.That(t.Events.Windows["anniversary"], Is.EqualTo(new[] { 30, 120 }));
            Assert.That(t.Universe.RosterSize, Is.InRange(150, 300));
            Assert.That(t.Universe.Headliners, Is.InRange(20, 40));
            Assert.That(t.Events.CastMin, Is.EqualTo(15));
            Assert.That(t.Events.CastMax, Is.EqualTo(25));
            // Every offer kind the live archetypes use has a window.
            foreach (var a in LiveWorld(null).Events.Archetypes.Where(a => a.Offer != null))
                Assert.That(t.Events.Windows.ContainsKey(a.Offer.Kind), Is.True, a.Id);
        }

        // ---- state ----

        [Test]
        public void ANewBandHasEmptyEventStateAndAStateWithoutItLoadsEmpty()
        {
            var c = EventWorld.Career();
            var s = TestWorld.NewBand(c);
            Assert.That(s.EventLog, Is.Empty);
            Assert.That(s.Offers, Is.Empty);
            Assert.That(s.Cast, Is.Empty);
            Assert.That(s.Threads, Is.Empty);
            Assert.That(s.Roster, Is.Empty);
            Assert.That(s.HeldSparks, Is.Empty);
            Assert.That(s.VenueClosures, Is.Empty);
            Assert.That(s.ClosedOutlets, Is.Empty);

            // A pre-S4 state (none of the fields) loads with them empty.
            var doc = JObject.Parse(s.ToJson());
            foreach (var f in new[] { "EventLog", "Offers", "Cast", "Threads", "Roster", "HeldSparks", "VenueClosures", "ClosedOutlets" }) doc.Remove(f);
            var old = CareerState.FromJson(doc.ToString());
            Assert.That(old.EventLog, Is.Empty);
            Assert.That(old.Roster, Is.Empty);
            Assert.That(old.ClosedOutlets, Is.Empty);
        }

        [Test]
        public void LondonsLocalSceneJoinsTheCastOnceWithHomeVenuesThatExist()
        {
            var world = LiveWorld(null);
            var locals = world.Cast.LocalsIn("london").ToList();
            Assert.That(locals.Count(l => l.Role == "fellowBand"), Is.InRange(5, 8));
            Assert.That(locals.Count(l => l.Role == "promoter"), Is.EqualTo(3));
            Assert.That(locals.Count(l => l.Role == "presenter"), Is.EqualTo(1));
            Assert.That(locals.Count(l => l.Role == "critic"), Is.EqualTo(1));
            foreach (var l in locals.Where(l => l.Venue != null))
                Assert.That(world.City.Venues.Any(v => v.Id == l.Venue), l.Key + ": no venue " + l.Venue);

            var s = new CareerState { Seed = 7 };
            EventCast.EnsureLocals(world, s);
            EventCast.EnsureLocals(world, s);
            Assert.That(s.Cast.Count, Is.EqualTo(locals.Count), "added once");
            Assert.That(s.Cast.Select(p => p.Key), Is.EquivalentTo(locals.Select(l => l.Key)));
            Assert.That(s.Cast.Where(p => p.Role == "promoter").All(p => p.LinkedKind == "venue" && p.LinkedId != null), Is.True);
        }

        [Test]
        public void TheCopyGuardCoversEveryS4Field()
        {
            // StateCopyTests fills every field of every state class; these are the ones T54 added, named so a missed one is obvious.
            var state = typeof(CareerState);
            foreach (var f in new[] { "EventLog", "Offers", "Cast", "Threads", "Roster", "HeldSparks", "VenueClosures", "ClosedOutlets" })
                Assert.That(state.GetField(f), Is.Not.Null, f);
            Assert.That(typeof(Booking).GetField("Special"), Is.Not.Null);
            foreach (var f in new[] { "EventId", "PersonId", "VenueId", "RecordingId", "ReleaseId" }) Assert.That(typeof(Message).GetField(f), Is.Not.Null, "Message." + f);
            Assert.That(typeof(EventRecord).GetField("Circumstances").FieldType, Is.EqualTo(typeof(EventCircumstances)));
            Assert.That(typeof(Offer).GetField("Circumstances").FieldType, Is.EqualTo(typeof(EventCircumstances)));
            Assert.That(typeof(EventCircumstances).GetField("LuckSeed").FieldType, Is.EqualTo(typeof(ulong)));
            Assert.That(typeof(CastMember).GetField("LetDowns"), Is.Not.Null);
            Assert.That(Enum.GetNames(typeof(OfferStatus)), Is.EquivalentTo(new[] { "Open", "Accepted", "Declined", "Expired", "Cancelled" }));
            Assert.That(typeof(Offer).GetField("NoticeDays"), Is.Not.Null, "a cancellation keeps the notice given");

            var s = new CareerState();
            s.EventLog.Add(new EventRecord
            {
                Id = 1, Archetype = "x", Subjects = { ["song"] = new EventSubject(SubjectKind.Song, "loud") },
                Circumstances = new EventCircumstances { PersonId = 3, VenueId = "v", LuckSeed = 123456789012345UL, Crowd = new CrowdSpec { Size = 80, Scenes = { ["punk"] = 1 } } },
            });
            s.Cast.Add(new CastMember { Id = 3, Role = "promoter", LetDowns = 2, Warmth = 0.4 });
            s.Offers.Add(new Offer { Id = 2, Status = OfferStatus.Cancelled, NoticeDays = 5, Circumstances = new EventCircumstances { LuckSeed = 7 } });
            var copy = s.Clone();
            Assert.That(copy.ToJson(), Is.EqualTo(s.ToJson()));
            copy.EventLog[0].Circumstances.Crowd.Scenes["punk"] = 0;
            copy.EventLog[0].Subjects["song"].Id = "other";
            copy.Cast[0].LetDowns = 9;
            Assert.That(s.EventLog[0].Circumstances.Crowd.Scenes["punk"], Is.EqualTo(1));
            Assert.That(s.EventLog[0].Subjects["song"].Id, Is.EqualTo("loud"));
            Assert.That(s.Cast[0].LetDowns, Is.EqualTo(2));
            Assert.That(CareerState.FromJson(s.ToJson()).EventLog[0].Circumstances.LuckSeed, Is.EqualTo(123456789012345UL));
        }
    }
}
