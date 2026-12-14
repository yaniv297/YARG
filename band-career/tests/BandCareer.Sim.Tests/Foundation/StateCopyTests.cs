using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BandCareer.Sim;
using Newtonsoft.Json;
using NUnit.Framework;

namespace BandCareer.Sim.Tests
{
    /// <summary>
    /// CareerState.Clone() is a hand-written deep copy (State/CareerState.Copy.cs). It must equal a JSON round trip
    /// and share nothing mutable with the original. The reflection tests catch a new state field the copy forgot.
    /// </summary>
    public class StateCopyTests
    {
        // ---- a real state: gigs, a released single with promotions, airplay and reputation ----

        private static RawSlotResult Take(string key, double percent = 0.93, bool fc = false) =>
            new RawSlotResult { SongKey = key, BestHumanPercent = percent, BestHumanFullCombo = fc };

        private static CareerState RichState(Career c, ulong seed)
        {
            var s = TestWorld.NewBand(c, seed, TestWorld.Loud, TestWorld.Quiet, TestWorld.Hook, TestWorld.Twisty, TestWorld.Middle);
            s = c.RecordRehearsal(s, s.Repertoire.Keys.Select(k => Take(k, 1.0, true))).State;
            s.Funds = 50000;
            s.Fans["punk"] = new SceneFans { Casual = 3000, Devoted = 300 };
            s.Fans["pop"] = new SceneFans { Casual = 800 };

            foreach (var venue in new[] { "punk-pub", "mixed-club", "punk-pub" })
            {
                var o = c.RequestBooking(s, venue, c.BookingDates(s, venue).First());
                s = o.State;
                if (!o.Value.Accepted) continue;
                for (int i = 0; i < 60 && c.GigToday(s) == null; i++) s = c.Continue(s).State;
                var plan = new GigPlan { BookingId = c.GigToday(s).Id };
                var played = new[] { Take("loud", 0.95), Take("hook", 0.9), Take("twisty", 1.0, true) };
                plan.Slots.AddRange(played.Select(r => new SlotPlan { SongKey = r.SongKey, Mode = SlotMode.Play }));
                s = c.PlayGig(s, plan, played, false).State;
            }

            var rec = c.RecordSingle(s, "loud", "hook");
            s = rec.State;
            var a = rec.Value.Recordings[0];
            var b = rec.Value.Recordings[1];
            s = c.ScheduleSingle(s, a.Id, b.Id, s.Today.AddDays(c.Tuning.Release.MinDaysToRelease)).State;
            s = c.Promote(s, a.Id, PromotionKind.RadioPitch).State;
            s = c.Promote(s, a.Id, PromotionKind.CampaignBig).State;
            s = c.Promote(s, a.Id, PromotionKind.Video).State;
            for (int i = 0; i < 14 * 7; i++) s = c.Continue(s).State;
            return s;
        }

        private static CareerState RichStateWithAirplay()
        {
            var c = TestWorld.Career();
            for (ulong seed = 1; seed <= 30; seed++)
            {
                var s = RichState(c, seed);
                if (s.Airplay.Count > 0) return s;
            }

            Assert.Fail("no seed in 1..30 got airplay; the rich test state needs a different recipe");
            return null;
        }

        [Test]
        public void CloneOfARealCareerEqualsAJsonRoundTrip()
        {
            var s = RichStateWithAirplay();
            Assert.That(s.Gigs, Is.Not.Empty);
            Assert.That(s.Releases, Is.Not.Empty);
            Assert.That(s.Promotions.Count, Is.EqualTo(3));
            Assert.That(s.Reputation, Is.Not.Empty);
            Assert.That(s.Recordings.Any(r => r.Scenes.Count > 0 && r.WeeklyListens.Count > 0), Is.True);
            Assert.That(s.Venues, Is.Not.Empty);
            Assert.That(s.Inbox, Is.Not.Empty);

            string json = s.ToJson();
            Assert.That(s.Clone().ToJson(), Is.EqualTo(CareerState.FromJson(json).ToJson()));
            Assert.That(s.Clone().ToJson(), Is.EqualTo(json));
            AssertDeepCopy(s, s.Clone(), "state");
        }

        [Test]
        public void ChangingACloneNeverChangesTheOriginal()
        {
            var s = RichStateWithAirplay();
            string before = s.ToJson();

            var c = s.Clone();
            c.Fans["punk"].Casual += 1000;
            c.Fans["folk"] = new SceneFans { Devoted = 5 };
            c.Repertoire["loud"].Recent.Add(new ManualResult { Percent = 0.1 });
            c.Repertoire["loud"].Song.Title = "changed";
            c.Bookings[0].Status = BookingStatus.Cancelled;
            c.Venues.Values.First().Reached["punk"] = -1;
            c.Reputation["loud"].Scenes.Values.First().Known = -1;
            c.Inbox[0].Read = !c.Inbox[0].Read;
            c.Gigs[0].SongKeys.Add("x");
            c.Gigs[0].Outcomes.Clear();
            c.Recordings[0].Scenes.Values.First().Core = -1;
            c.Recordings[0].WeeklyListens[0] = -1;
            c.Releases[0].Reported = !c.Releases[0].Reported;
            c.Promotions[0].Cost = -1;
            c.Airplay[0].Weeks = -1;
            Assert.That(s.ToJson(), Is.EqualTo(before));

            // And every value and collection everywhere in the clone, generically.
            c = s.Clone();
            Scramble(c);
            Assert.That(c.ToJson(), Is.Not.EqualTo(before));
            Assert.That(s.ToJson(), Is.EqualTo(before));
        }

        // ---- the guard: every field of every state class, set to a non-default value ----

        [Test]
        public void EveryFieldOfEveryStateClassIsCopied()
        {
            int n = 0;
            var full = (CareerState) Fill(typeof(CareerState), ref n, "state");
            AssertNothingDefault(full, "state");

            var clone = full.Clone();
            AssertDeepCopy(full, clone, "state");
            Assert.That(clone.ToJson(), Is.EqualTo(CareerState.FromJson(full.ToJson()).ToJson()));
        }

        [Test]
        public void AnEmptyStateClonesToo()
        {
            var s = new CareerState();
            Assert.That(s.Clone().ToJson(), Is.EqualTo(s.ToJson()));
            s.Fans = null;
            s.Inbox = null;
            Assert.That(s.Clone().ToJson(), Is.EqualTo(CareerState.FromJson(s.ToJson()).ToJson()));
        }

        // ---- reflection helpers ----

        /// <summary>What JSON saves: public fields and public read/write properties, minus [JsonIgnore].</summary>
        private static IEnumerable<(string name, Type type, Func<object, object> get, Action<object, object> set)> Members(Type t)
        {
            foreach (var f in t.GetFields(BindingFlags.Public | BindingFlags.Instance))
                if (f.GetCustomAttribute<JsonIgnoreAttribute>() == null && !f.IsInitOnly)
                    yield return (f.Name, f.FieldType, f.GetValue, f.SetValue);
            foreach (var p in t.GetProperties(BindingFlags.Public | BindingFlags.Instance))
                if (p.GetCustomAttribute<JsonIgnoreAttribute>() == null && p.CanRead && p.CanWrite && p.GetSetMethod() != null && p.GetIndexParameters().Length == 0)
                    yield return (p.Name, p.PropertyType, p.GetValue, p.SetValue);
        }

        private static bool IsLeaf(Type t)
        {
            t = Nullable.GetUnderlyingType(t) ?? t;
            return t.IsPrimitive || t.IsEnum || t == typeof(string) || t == typeof(decimal) || t == typeof(GameDate);
        }

        private static bool IsList(Type t) => t.IsGenericType && t.GetGenericTypeDefinition() == typeof(List<>);
        private static bool IsDict(Type t) => t.IsGenericType && t.GetGenericTypeDefinition() == typeof(Dictionary<,>);

        /// <summary>A distinct non-default value of type t; collections get two entries; classes get every member filled.</summary>
        private static object Fill(Type t, ref int n, string path)
        {
            n++;
            var u = Nullable.GetUnderlyingType(t) ?? t;
            if (u == typeof(int)) return n;
            if (u == typeof(long)) return (long) n * 1000000007L;
            if (u == typeof(ulong)) return (ulong) n + 9000000000000000000UL;
            if (u == typeof(double)) return n + 0.123456789;
            if (u == typeof(float)) return n + 0.5f;
            if (u == typeof(bool)) return true;
            if (u == typeof(string)) return "s" + n;
            if (u == typeof(GameDate)) return new GameDate(n);
            if (u.IsEnum) return Enum.ToObject(u, n);
            if (IsList(t))
            {
                var list = (IList) Activator.CreateInstance(t);
                for (int i = 0; i < 2; i++) list.Add(Fill(t.GetGenericArguments()[0], ref n, path + "[" + i + "]"));
                return list;
            }

            if (IsDict(t))
            {
                var dict = (IDictionary) Activator.CreateInstance(t);
                for (int i = 0; i < 2; i++)
                {
                    var key = Fill(t.GetGenericArguments()[0], ref n, path + ".key");
                    dict[key] = Fill(t.GetGenericArguments()[1], ref n, path + "[" + key + "]");
                }

                return dict;
            }

            if (t.IsClass && t.GetConstructor(Type.EmptyTypes) != null)
            {
                var o = Activator.CreateInstance(t);
                foreach (var m in Members(t)) m.set(o, Fill(m.type, ref n, path + "." + m.name));
                return o;
            }

            throw new NotSupportedException(path + ": the copy guard can't fill a " + t + "; teach StateCopyTests.Fill about it");
        }

        /// <summary>Checks the filler itself: nothing in the test state may be left at its default.</summary>
        private static void AssertNothingDefault(object o, string path)
        {
            Assert.That(o, Is.Not.Null, path + " is null");
            var t = o.GetType();
            if (IsLeaf(t))
            {
                var u = Nullable.GetUnderlyingType(t) ?? t;
                if (u.IsValueType) Assert.That(o, Is.Not.EqualTo(Activator.CreateInstance(u)), path + " is default");
                return;
            }

            if (o is IDictionary d)
            {
                Assert.That(d.Count, Is.GreaterThan(0), path + " is empty");
                foreach (DictionaryEntry e in d) AssertNothingDefault(e.Value, path + "[" + e.Key + "]");
                return;
            }

            if (o is IList l)
            {
                Assert.That(l.Count, Is.GreaterThan(0), path + " is empty");
                for (int i = 0; i < l.Count; i++) AssertNothingDefault(l[i], path + "[" + i + "]");
                return;
            }

            foreach (var m in Members(t)) AssertNothingDefault(m.get(o), path + "." + m.name);
        }

        /// <summary>Same values everywhere, same dictionary order, and no shared mutable object.</summary>
        private static void AssertDeepCopy(object a, object b, string path)
        {
            if (a == null)
            {
                Assert.That(b, Is.Null, path + " should be null in the clone");
                return;
            }

            Assert.That(b, Is.Not.Null, path + " was not copied (null in the clone): add it to the Copy() of its class (State/*.cs)");
            var t = a.GetType();
            Assert.That(b.GetType(), Is.EqualTo(t), path + " has another type in the clone");
            if (IsLeaf(t))
            {
                Assert.That(b, Is.EqualTo(a), path + " differs in the clone: add it to the Copy() of its class (State/*.cs)");
                return;
            }

            Assert.That(ReferenceEquals(a, b), Is.False, path + " is shared between the original and the clone: deep-copy it in Copy()");
            if (a is IDictionary da)
            {
                var db = (IDictionary) b;
                Assert.That(db.Count, Is.EqualTo(da.Count), path + " has another count in the clone");
                var ka = da.Keys.Cast<object>().ToList();
                var kb = db.Keys.Cast<object>().ToList();
                Assert.That(kb, Is.EqualTo(ka), path + " keys differ (or their order) in the clone");
                foreach (var k in ka) AssertDeepCopy(da[k], db[k], path + "[" + k + "]");
                return;
            }

            if (a is IList la)
            {
                var lb = (IList) b;
                Assert.That(lb.Count, Is.EqualTo(la.Count), path + " has another count in the clone");
                for (int i = 0; i < la.Count; i++) AssertDeepCopy(la[i], lb[i], path + "[" + i + "]");
                return;
            }

            foreach (var m in Members(t)) AssertDeepCopy(m.get(a), m.get(b), path + "." + m.name);
        }

        /// <summary>Changes every value and empties every collection, deepest first.</summary>
        private static void Scramble(object o)
        {
            if (o == null) return;
            if (o is IDictionary d)
            {
                foreach (var k in d.Keys.Cast<object>().ToList())
                {
                    var v = d[k];
                    if (v != null && IsLeaf(v.GetType())) d[k] = Changed(v.GetType(), v);
                    else Scramble(v);
                }

                d.Clear();
                return;
            }

            if (o is IList l)
            {
                for (int i = 0; i < l.Count; i++)
                {
                    var v = l[i];
                    if (v != null && IsLeaf(v.GetType())) l[i] = Changed(v.GetType(), v);
                    else Scramble(v);
                }

                l.Clear();
                return;
            }

            foreach (var m in Members(o.GetType()))
            {
                var v = m.get(o);
                if (IsLeaf(m.type)) m.set(o, Changed(m.type, v));
                else Scramble(v);
            }
        }

        private static object Changed(Type t, object v)
        {
            var u = Nullable.GetUnderlyingType(t) ?? t;
            if (u == typeof(int)) return (v == null ? 0 : (int) v) + 7;
            if (u == typeof(long)) return (v == null ? 0L : (long) v) + 7;
            if (u == typeof(ulong)) return (v == null ? 0UL : (ulong) v) + 7;
            if (u == typeof(double)) return (v == null ? 0.0 : (double) v) + 0.5;
            if (u == typeof(float)) return (v == null ? 0f : (float) v) + 0.5f;
            if (u == typeof(bool)) return v == null || !(bool) v;
            if (u == typeof(string)) return (string) v + "~";
            if (u == typeof(GameDate)) return (v == null ? new GameDate(0) : (GameDate) v).AddDays(3);
            if (u.IsEnum) return Enum.ToObject(u, Convert.ToInt32(v ?? 0) + 1);
            return v;
        }
    }
}
