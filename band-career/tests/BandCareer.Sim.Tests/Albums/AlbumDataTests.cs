using System.Collections.Generic;
using System.IO;
using System.Linq;
using BandCareer.Sim;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace BandCareer.Sim.Tests
{
    /// <summary>S3 T38 (rest): publications.json, the scene fields for albums and the new save state (specs/S3-albums.md "Data model").</summary>
    public class AlbumDataTests
    {
        private static string Live(string name) => File.ReadAllText(Path.Combine(TestContext.CurrentContext.TestDirectory, "LiveData", name));

        private static World LiveWorld() =>
            WorldLoader.Load(Live("attributes.json"), Live("scenes.json"), Live("cities/london.json"), Live("tuning.json"), null,
                Enumerable.Empty<LibrarySong>(), Live("publications.json"));

        [Test]
        public void PublicationsOwnReviewLinesUseKnownBandsAndPlaceholdersAndNoBannedWords()
        {
            var bands = System.Enum.GetNames(typeof(VerdictBand)).Select(b => b.ToLowerInvariant()).ToHashSet();
            foreach (var pub in LiveWorld().Publications)
            foreach (var kv in pub.Lines ?? new Dictionary<string, string[]>())
            {
                Assert.That(bands, Does.Contain(kv.Key), pub.Id + ": unknown verdict band " + kv.Key);
                foreach (var line in kv.Value)
                {
                    Assert.That(BannedWords.Find(line), Is.Null, pub.Id + ": banned word in: " + line);
                    Assert.That(line, Does.Not.Match(@"\d"), pub.Id + ": numbers only through placeholders: " + line);
                    foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(line, @"\{(\w+)\}"))
                        Assert.That(new[] { "record", "song", "band" }, Does.Contain(m.Groups[1].Value), pub.Id + ": unknown placeholder in: " + line);
                }
            }
        }

        [Test]
        public void PublicationsLoadWithFifteenToTwentyOfManyKindsAndEveryScenesReachedByAtLeastTwo()
        {
            var world = LiveWorld();
            var pubs = world.Publications;
            var scenes = world.Scenes.Select(s => s.Id).ToHashSet();
            var attributes = world.Attributes.Select(a => a.Id).ToHashSet();

            Assert.That(pubs.Count, Is.InRange(15, 20));
            Assert.That(pubs.Select(p => p.Id).Distinct().Count(), Is.EqualTo(pubs.Count), "ids are unique");
            Assert.That(pubs.Select(p => p.Name).Distinct().Count(), Is.EqualTo(pubs.Count), "names are unique");
            Assert.That(pubs.Select(p => p.Kind).Distinct().Count(), Is.GreaterThanOrEqualTo(12), "many kinds, not one generic press");
            foreach (var p in pubs)
            {
                Assert.That(p.Name, Is.Not.Empty, p.Id);
                Assert.That(p.Reach.Keys, Is.SubsetOf(scenes), p.Id + " reaches a scene that doesn't exist");
                Assert.That(p.Reach.Values, Has.All.InRange(0.0, 1.0), p.Id);
                Assert.That(p.Taste.Scenes.Keys, Is.SubsetOf(scenes), p.Id);
                Assert.That(p.Taste.Leanings.Keys, Is.SubsetOf(attributes), p.Id + " leans on an unknown attribute");
                Assert.That(p.Taste.Leanings.Values, Has.All.InRange(-1.0, 1.0), p.Id);
                Assert.That(p.AttentionThreshold, Is.InRange(0.0, 1.0), p.Id);
                Assert.That(p.Temperament.Generosity, Is.InRange(-1.0, 1.0), p.Id);
                foreach (var v in new[] { p.Temperament.Contrarianism, p.Temperament.Loyalty, p.Temperament.Fashion })
                    Assert.That(v, Is.InRange(0.0, 1.0), p.Id);
                Assert.That(new[] { "plain", "fan", "critic" }, Does.Contain(p.Style), p.Id);
                Assert.That(p.Standing, Is.InRange(0.0, 1.0), p.Id);
                Assert.That(p.Retrospective, Is.InRange(0.0, 1.0), p.Id);
            }

            // T44: some opinions count for more among writers, and someone looks back at old records.
            Assert.That(pubs.Max(p => p.Standing) - pubs.Min(p => p.Standing), Is.GreaterThan(0.3));
            Assert.That(pubs.Max(p => p.Retrospective), Is.GreaterThanOrEqualTo(0.8), "a classic albums magazine");

            foreach (var sc in scenes)
            {
                Assert.That(pubs.Count(p => p.Reach.TryGetValue(sc, out var r) && r > 0), Is.GreaterThanOrEqualTo(2), sc + " is reached by at least two");
                // Every scene has publications that can love its best records: their ears are mostly that scene's.
                Assert.That(pubs.Count(p => p.TasteScenes().TryGetValue(sc, out var w) && w >= 0.5), Is.GreaterThanOrEqualTo(2),
                    sc + " has at least two publications that listen mainly with its ears");
            }

            // Zines notice small bands; mainstream titles need the band to matter already.
            Assert.That(pubs.Min(p => p.AttentionThreshold), Is.LessThan(0.1));
            Assert.That(pubs.Max(p => p.AttentionThreshold), Is.GreaterThan(0.5));
        }

        [Test]
        public void TheTuningFileSpellsOutEveryAlbumNumber()
        {
            // The mirror test can't see a missing field (the loader keeps the code default), so check the keys too.
            var file = (JObject) JObject.Parse(Live("tuning.json"))["album"];
            var code = JObject.FromObject(new AlbumTuning());
            void Walk(JObject c, JObject f, string path)
            {
                foreach (var prop in c.Properties())
                {
                    var match = f.Properties().FirstOrDefault(x => string.Equals(x.Name, prop.Name, System.StringComparison.OrdinalIgnoreCase));
                    Assert.That(match, Is.Not.Null, "tuning.json album is missing " + path + prop.Name);
                    if (prop.Value is JObject inner) Walk(inner, (JObject) match.Value, path + prop.Name + ".");
                }
            }

            Walk(code, file, "");
        }

        [Test]
        public void ScenesHaveOneToleranceOfChangeFieldAndAlbumShapeLeanings()
        {
            var raw = JObject.Parse(Live("scenes.json"));
            foreach (var s in raw["scenes"])
            {
                Assert.That(s["changeTolerance"], Is.Not.Null, (string) s["id"]);
                Assert.That(s["stylisticTolerance"], Is.Null, "one field, not two: " + (string) s["id"]);
            }

            var world = LiveWorld();
            Assert.That(world.Scenes.All(s => s.ChangeTolerance > 0), Is.True);
            Assert.That(world.Scene("punk").AlbumShape.Length, Is.LessThan(0), "punk likes short and direct");
            Assert.That(world.Scene("prog").AlbumShape.Development, Is.GreaterThan(0), "prog likes long development");
            Assert.That(world.Scene("indie").Branches.Any(b => b.AlbumShape != null && b.AlbumShape.Variation < 0), Is.True,
                "an indie branch (shoegaze) likes sustained sameness");
            Assert.That(world.Scene("pop").AlbumShape, Is.Null, "no leaning unless the data says so");
            foreach (var s in world.Scenes.Where(x => x.AlbumShape != null))
                foreach (var v in new[] { s.AlbumShape.Variation, s.AlbumShape.Development, s.AlbumShape.Length })
                    Assert.That(v, Is.InRange(-1.0, 1.0), s.Id);
        }

        [Test]
        public void TheNewSaveStateIsSparse()
        {
            var c = TestWorld.Career();
            var s = TestWorld.NewBand(c, 42);
            var json = s.ToJson();
            Assert.That(json, Does.Contain("\"Press\":{}"), "publication memory only once a publication has looked at a record");
            Assert.That(json, Does.Contain("\"Identity\":{\"Public\":{},\"Eras\":[],\"Pending\":[]}"));

            s.Fans["punk"] = new SceneFans { Casual = 10, Lapsed = 4, ElsewhereLapsed = 2 };
            Assert.That(s.Fans["punk"].Everywhere, Is.EqualTo(10), "lapsed fans aren't fans");
            var back = CareerState.FromJson(s.ToJson());
            Assert.That(back.Fans["punk"].Lapsed, Is.EqualTo(4));
            Assert.That(back.Fans["punk"].ElsewhereLapsed, Is.EqualTo(2));
        }

        [Test]
        public void ASinglesReleaseHasNoAlbumListeningOrStanding()
        {
            var c = AlbumWorld.Career();
            var s = AlbumWorld.Band(c, "m1");
            var rec = c.RecordSingle(s, "m1");
            var rel = c.ScheduleSingle(rec.State, rec.Value.Recordings[0].Id, null, c.EarliestRelease(rec.State, rec.Value.Recordings[0].Id));
            Assert.That(rel.Value.Album, Is.Null);
            Assert.That(rel.Value.Standing, Is.Null);
        }
    }
}
