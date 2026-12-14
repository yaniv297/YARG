using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BandCareer.Save;
using BandCareer.Sim;
using BandCareer.Sim.Tests;
using NUnit.Framework;

namespace BandCareer.Save.Tests
{
    /// <summary>A temp folder of band saves on real SQLite files (sqlite-net, as in the game), with fault injection.</summary>
    public abstract class SaveTestBase
    {
        protected string Folder;
        protected Career Career;
        private DateTime _now;

        [SetUp]
        public void SetUpFolder()
        {
            Folder = Path.Combine(Path.GetTempPath(), "bandcareer-save-tests", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Folder);
            Career = TestWorld.Career();
            _now = new DateTime(2026, 12, 15, 12, 0, 0, DateTimeKind.Utc);
        }

        [TearDown]
        public void TearDownFolder()
        {
            try
            {
                Directory.Delete(Folder, true);
            }
            catch (IOException)
            {
            }
        }

        /// <summary>A real-world clock that moves a second per reading, so saves are ordered.</summary>
        protected DateTime Clock() => _now = _now.AddSeconds(1);

        protected BandLibrary Library(Func<string, ISaveDb> open = null) =>
            new BandLibrary(Folder, open ?? (p => new SqliteNetSaveDb(p)), Clock);

        /// <summary>Opens a band file again, as a fresh game session would.</summary>
        protected BandSave Reopen(string path) => Library().Open(path, Career);

        protected static string Json(CareerState s) => s.ToJson();

        protected static RawSlotResult Take(string key, double percent = 0.93, bool fc = false) =>
            new RawSlotResult { SongKey = key, BestHumanPercent = percent, BestHumanFullCombo = fc };

        protected static AttemptResultRow Player(double percent, bool fc = false, bool bot = false, string name = "Yaniv") =>
            new AttemptResultRow { ProfileId = name, ProfileName = name, IsBot = bot, Instrument = 0, Difficulty = 3, Percent = percent, FullCombo = fc, Score = (long) (percent * 100000) };

        /// <summary>A band with every song rehearsed and some fans, so venues say yes.</summary>
        protected CareerState Band(ulong seed = 42, string name = "Test Band")
        {
            var c = Career;
            var s = c.CreateBand(name, seed, new GameDate(0), new[] { TestWorld.Loud, TestWorld.Quiet, TestWorld.Hook, TestWorld.Twisty, TestWorld.Middle });
            s = c.RecordRehearsal(s, s.Repertoire.Keys.Select(k => Take(k, 1.0, true))).State;
            s.Funds = 50000;
            s.Fans["punk"] = new SceneFans { Casual = 3000, Devoted = 300 };
            s.Fans["pop"] = new SceneFans { Casual = 800 };
            return s;
        }

        /// <summary>Books a gig and continues to its day, through the save (every step committed).</summary>
        protected Booking BookAndGoToGigDay(BandSave save)
        {
            foreach (var venue in new[] { "punk-pub", "mixed-club", "pop-bar", "folk-room", "big-hall" })
            {
                var dates = Career.BookingDates(save.State, venue);
                if (dates.Count == 0) continue;
                var answer = save.Run("book " + venue, s => Career.RequestBooking(s, venue, dates.First()));
                if (!answer.Value.Accepted) continue;
                for (int i = 0; i < 60 && Career.GigToday(save.State) == null; i++) save.Run("continue", s => Career.Continue(s));
                var gig = Career.GigToday(save.State);
                Assert.That(gig, Is.Not.Null);
                return gig;
            }

            Assert.Fail("no venue accepted the test band");
            return null;
        }

        protected static GigPlan Plan(Booking booking, params string[] songs)
        {
            var plan = new GigPlan { BookingId = booking.Id };
            plan.Slots.AddRange(songs.Select(k => new SlotPlan { SongKey = k, Mode = SlotMode.Play }));
            return plan;
        }

        /// <summary>Plays one song of the gig to its end.</summary>
        protected static long Play(BandSave save, long gigId, string song, double percent = 0.95, bool fc = false, bool realFail = false, double speed = 1.0)
        {
            var attempt = save.StartAttempt(gigId, song, speed);
            Assert.That(attempt, Is.Not.Null, song + " should be a PLAY slot");
            Assert.That(save.CompleteAttempt(attempt.Value, realFail, new[] { Player(percent, fc) }), Is.True);
            return attempt.Value;
        }

        /// <summary>A rich state: three gigs, a released single with promotions, weeks of listening.</summary>
        protected CareerState RichState(ulong seed = 7)
        {
            var c = Career;
            var s = Band(seed);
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
            for (int i = 0; i < 10 * 7; i++) s = c.Continue(s).State;
            return s;
        }

        protected static byte[] Bytes(string path) => File.ReadAllBytes(path);
    }

    /// <summary>Wraps a connection and fails one chosen statement: by throwing, or by "killing" the process (closing the connection mid-transaction, no rollback).</summary>
    public sealed class FaultyDb : ISaveDb
    {
        private readonly ISaveDb _inner;
        private readonly Func<string, bool> _failWhen;
        private readonly bool _kill;
        private bool _dead;

        public bool Fired { get; private set; }

        public FaultyDb(ISaveDb inner, Func<string, bool> failWhen, bool kill)
        {
            _inner = inner;
            _failWhen = failWhen;
            _kill = kill;
        }

        /// <summary>Arms the fault once; it fires on the first matching statement.</summary>
        public bool Armed { get; set; }

        public int Execute(string sql, params object[] args)
        {
            Check(sql);
            return _inner.Execute(sql, args);
        }

        public List<T> Query<T>(string sql, params object[] args) where T : new()
        {
            Check(sql);
            return _inner.Query<T>(sql, args);
        }

        public T Scalar<T>(string sql, params object[] args)
        {
            Check(sql);
            return _inner.Scalar<T>(sql, args);
        }

        public void BeginTransaction()
        {
            Alive();
            _inner.BeginTransaction();
        }

        public void Commit()
        {
            Alive();
            _inner.Commit();
        }

        public void Rollback()
        {
            Alive();
            _inner.Rollback();
        }

        public void Dispose()
        {
            if (!_dead) _inner.Dispose();
            _dead = true;
        }

        private void Check(string sql)
        {
            Alive();
            if (!Armed || Fired || !_failWhen(sql)) return;
            Fired = true;
            if (_kill)
            {
                _inner.Dispose(); // the process died: the open transaction is never committed or rolled back
                _dead = true;
                throw new IOException("killed mid-write");
            }

            throw new IOException("disk error mid-write");
        }

        private void Alive()
        {
            if (_dead) throw new ObjectDisposedException("connection (process killed)");
        }
    }
}
