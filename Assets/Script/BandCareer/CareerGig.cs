using System;
using System.Collections.Generic;
using System.Linq;
using BandCareer.Game.UI;
using BandCareer.Save;
using BandCareer.Sim;
using UnityEngine;
using UnityEngine.SceneManagement;
using YARG;
using YARG.Core.Logging;
using YARG.Core.Song;
using YARG.Menu;
using YARG.Menu.Persistent;
using YARG.Playlists;

namespace BandCareer.Game
{
    /// <summary>
    /// Follows tonight's gig across YARG's scene changes: the PLAY songs go out as a YARG setlist, each time one loads
    /// an attempt is written to the save, and back in the menu the whole gig is worked out once.
    /// </summary>
    public static class CareerGig
    {
        private static long? _gigId;
        private static int _bookingId;

        /// <summary>
        /// The YARG venue the gig being played is shown in, or null when no gig is on. Every song of a gig gets the same one: a
        /// festival's is YARG's festival, and everywhere else its smallest, the church, until venues have their own looks (T37).
        /// </summary>
        public static string Look { get; private set; }

        /// <summary>What the last gig came to, until a screen takes it.</summary>
        private static GigResolution _resolution;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            _gigId = null;
            Look = null;
            _resolution = null;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        /// <summary>Writes the gig to the save and opens YARG's difficulty screen for its PLAY songs. False if it couldn't start.</summary>
        public static bool Start(GigPlan plan)
        {
            if (MenuManager.NeedsPlayers)
            {
                ToastManager.ToastWarning("Nobody's signed in to play.");
                return false;
            }

            var songs = new List<SongEntry>();
            foreach (var slot in plan.Slots.Where(s => s.Mode == SlotMode.Play))
            {
                var song = CareerApp.Song(slot.SongKey);
                if (song == null)
                {
                    ToastManager.ToastWarning("One of these songs isn't in the library any more.");
                    return false;
                }

                songs.Add(song);
            }

            // YARG goes back to the menu when a song's sound can't be loaded, and that would cut the gig short.
            if (!CareerPlayback.HaveSound(songs)) return false;

            Finish();
            Setlist.Reset();
            foreach (var song in songs) Setlist.Playlist.AddSong(song);
            // A song the library hides (content rating) would silently be left out, and its slot never played.
            if (Setlist.ResolveSongs().Count != songs.Count || !Setlist.TryStart(out var first))
            {
                Setlist.Reset();
                ToastManager.ToastWarning("YARG can't play one of these songs.");
                return false;
            }

            try
            {
                _gigId = CareerApp.Save.StartGig(plan);
                _bookingId = plan.BookingId;
            }
            catch
            {
                Setlist.Reset();
                throw;
            }

            var booking = CareerApp.State.Bookings.FirstOrDefault(b => b.Id == plan.BookingId);
            Look = booking?.Special != null && booking.VenueId == null ? "Venue/Festival" : "Venue/Church";
            CareerPlayback.Prepare(first);
            MenuManager.Instance.PushMenu(MenuManager.Menu.DifficultySelect);
            return true;
        }

        /// <summary>
        /// Works out the gig that was being played. Called whenever the game is back in the menu, however it got there;
        /// the save processes a gig only once, so calling it again does nothing. A gig where no song was started (backing
        /// out of the difficulty screen) is dropped and can be started again.
        /// </summary>
        public static void Finish()
        {
            if (!(_gigId is long gigId)) return;
            _gigId = null;
            Look = null;
            Setlist.Reset();
            try
            {
                var resolution = CareerApp.Save?.ResolveGig(CareerApp.Career, gigId);
                if (resolution == null) return;
                if (resolution.Status == GigStatus.Resolved) _resolution = resolution;
                else if (resolution.Status == GigStatus.Void)
                {
                    YargLogger.LogFormatError("Band Career: the gig couldn't be worked out: {0}", resolution.Error);
                    ToastManager.ToastError("The gig couldn't be worked out. It can be played again.");
                }
            }
            catch (Exception e)
            {
                YargLogger.LogException(e, "Band Career: a gig couldn't be worked out");
                ToastManager.ToastError("The gig couldn't be saved. It's worked out the next time the band is opened.");
            }
        }

        /// <summary>The gig that has just been played, once.</summary>
        public static GigResolution Take()
        {
            var taken = _resolution;
            _resolution = null;
            return taken;
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            try
            {
                CareerScoreStrip.Hide();
                if (scene.buildIndex == (int) SceneIndex.Gameplay) OnSongLoaded(scene);
                else if (scene.buildIndex == (int) SceneIndex.Score) OnScore();
                else if (scene.buildIndex == (int) SceneIndex.Menu) Finish();
            }
            catch (Exception e)
            {
                YargLogger.LogException(e, "Band Career: a gig couldn't be followed");
            }
        }

        private static void OnSongLoaded(Scene scene)
        {
            if (!(_gigId is long gigId)) return;
            var state = GlobalVariables.State;
            if (state.IsReplay || state.IsPractice || state.CurrentSong == null) return;

            // A song that was started and never finished (a restart, a skip) is closed here, before the next one opens.
            var save = CareerApp.Save;
            if (!(save.StartAttempt(gigId, SongKeys.For(state.CurrentSong), state.SongSpeed) is long attempt)) return;
            CareerPlayback.Watch(scene,
                () => Try(() => save.MarkFailed(attempt)),
                (failed, results) => Try(() =>
                {
                    _lastTake = CareerPlayback.ToTake(SongKeys.For(state.CurrentSong), state.SongSpeed, failed, results);
                    save.CompleteAttempt(attempt, failed, results.Select(Row));
                }));
        }

        /// <summary>How the song that has just ended went, as the rules will count it, for the score screen.</summary>
        private static RawSlotResult _lastTake;

        private static void OnScore()
        {
            if (_gigId == null || !Setlist.IsPlaying)
            {
                CareerRehearsal.OnScore();
                return;
            }

            var take = _lastTake;
            _lastTake = null;
            var songs = Setlist.ResolveSongs();
            int at = Setlist.Index;
            string key = SongKeys.For(songs[at]);
            var state = CareerApp.State;
            var booking = state.Bookings.FirstOrDefault(b => b.Id == _bookingId);
            var info = new CareerScoreStrip.Info
            {
                Eyebrow = "Song " + (at + 1) + " of " + songs.Count + (booking == null ? "" : " · " + CareerText.WhereName(booking)),
                Title = songs[at].Name.Original,
                Next = at + 1 < songs.Count ? "Next: " + songs[at + 1].Name.Original : "That was the last one. Time for the verdict.",
            };

            if (take != null && take.SongKey == key)
            {
                info.AnyHuman = take.AnyHuman;
                info.Mastery = RepertoireRules.Projected(state, take, CareerApp.World.Tuning, true);
                var tonight = CareerApp.Career.HowItWentDown(state, _bookingId, take);
                info.Crowd = tonight != null ? info.Title + " " + tonight.Words + "." : null;
            }

            CareerScoreStrip.Show(info);
        }

        private static AttemptResultRow Row(PlayerResult r) => new AttemptResultRow
        {
            ProfileId = r.ProfileId.ToString(), ProfileName = r.ProfileName, IsBot = r.IsBot, Instrument = r.Instrument,
            Difficulty = r.Difficulty, Percent = r.Percent, FullCombo = r.FullCombo, Score = r.Score, GoldStars = r.GoldStars,
        };

        /// <summary>These run inside YARG's gameplay code, where an exception would stop the song from ending.</summary>
        private static void Try(Action write)
        {
            try
            {
                write();
            }
            catch (Exception e)
            {
                YargLogger.LogException(e, "Band Career: a song's result couldn't be saved");
            }
        }
    }
}
