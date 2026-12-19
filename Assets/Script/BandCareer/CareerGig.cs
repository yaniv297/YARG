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
    /// Follows tonight's gig across YARG's scene changes. The gig night screen goes through the set song by song; each
    /// PLAY song goes out on its own as a one-song YARG setlist, each time one loads an attempt is written to the save,
    /// and back in the menu the night carries on. When the set is over (or a song is quit) the whole gig is worked out
    /// once, from the save, exactly as before.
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

        /// <summary>Tonight's set as the gig night screen tells it, or null when no gig is on.</summary>
        public static CareerGigNight Night { get; private set; }

        /// <summary>The PLAY song sent to YARG has loaded (so backing out of the difficulty screen isn't a quit).</summary>
        private static bool _songLoaded;

        /// <summary>The PLAY song sent to YARG was played to the end: how it went, for the gig night screen.</summary>
        private static RawSlotResult _nightTake;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            _gigId = null;
            Look = null;
            _resolution = null;
            Night = null;
            _songLoaded = false;
            _nightTake = null;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        /// <summary>Writes the gig to the save and opens the gig night screen, which goes through the set. False if it couldn't start.</summary>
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
            bool playable = Setlist.ResolveSongs().Count == songs.Count;
            Setlist.Reset();
            if (!playable)
            {
                ToastManager.ToastWarning("YARG can't play one of these songs.");
                return false;
            }

            // What every simulated song will come to, told against the state before the gig, exactly as the gig counts it.
            var before = CareerApp.State;
            var night = new CareerGigNight(before, plan.BookingId, CareerApp.Career.GigNight(before, plan));

            _gigId = CareerApp.Save.StartGig(plan);
            _bookingId = plan.BookingId;
            Night = night;
            _songLoaded = false;
            _nightTake = null;

            var booking = CareerApp.State.Bookings.FirstOrDefault(b => b.Id == plan.BookingId);
            Look = booking?.Special != null && booking.VenueId == null ? "Venue/Festival" : "Venue/Church";
            CareerVenues.Choose(booking); // a generated local venue that fits the booking, tried before Look
            CareerMenu.Instance?.Go(new GigNightScreen());
            return true;
        }

        /// <summary>
        /// The gig night has stopped on one of the band's own songs: it goes out to YARG as a one-song setlist, through the
        /// difficulty screen. False (with a toast) if it can't.
        /// </summary>
        public static bool PlayTurn()
        {
            var night = Night;
            if (_gigId == null || night == null || night.Phase != NightPhase.Turn) return false;
            if (MenuManager.NeedsPlayers)
            {
                ToastManager.ToastWarning("Nobody's signed in to play.");
                return false;
            }

            var song = CareerApp.Song(night.Current.SongKey);
            if (song == null)
            {
                ToastManager.ToastWarning("This song isn't in the library any more.");
                return false;
            }

            Setlist.Reset();
            Setlist.Playlist.AddSong(song);
            if (!Setlist.TryStart(out var first))
            {
                Setlist.Reset();
                ToastManager.ToastWarning("YARG can't play this song.");
                return false;
            }

            _songLoaded = false;
            _nightTake = null;
            night.StartPlaying();
            CareerPlayback.Prepare(first);
            MenuManager.Instance.PushMenu(MenuManager.Menu.DifficultySelect);
            return true;
        }

        /// <summary>The crowd wanted more, and this is it: the song joins the saved set and the night carries on.</summary>
        public static void Encore(string songKey, SlotMode mode)
        {
            var night = Night;
            if (!(_gigId is long gigId) || night == null || night.Phase != NightPhase.Encore) return;
            if (!night.Before.Repertoire.TryGetValue(songKey, out var entry)) return;
            CareerApp.Save.AddSlot(gigId, new SlotPlan { SongKey = songKey, Mode = mode });
            night.AddEncore(new GigNightSong
            {
                Position = night.Songs.Count + 1,
                SongKey = songKey,
                Title = entry.Song.Title,
                Mode = mode,
                Tonight = mode == SlotMode.Sim ? CareerApp.Career.HowItWillGoDown(night.Before, night.BookingId, songKey, true) : null,
            });
        }

        /// <summary>The gig night is over (the set has finished, or the band stops early): the gig is worked out now.</summary>
        public static void EndNight()
        {
            // An encore picked and then not played was never part of the set.
            if (_gigId is long gigId && Night?.EncoreSong is GigNightSong encore && Night.Current == encore && Night.Phase == NightPhase.Turn)
                CareerApp.Save.RemoveSlot(gigId, encore.SongKey);
            Night?.End();
            Finish();
        }

        /// <summary>
        /// Works out the gig that was being played. Called whenever the game is back in the menu, however it got there;
        /// the save processes a gig only once, so calling it again does nothing. While the gig night is still going it
        /// only follows the night: a song played to the end goes back to the night with its reaction, and backing out of
        /// the difficulty screen goes back to the song's turn. A song quit halfway ends the gig there, cut short, as it
        /// always has. A gig where no song was started is dropped and can be started again.
        /// </summary>
        public static void Finish()
        {
            if (!(_gigId is long gigId)) return;
            var night = Night;
            if (night != null && night.Phase != NightPhase.Over)
            {
                // Between songs the gig stays open.
                if (night.Phase != NightPhase.Playing) return;
                if (!_songLoaded)
                {
                    Setlist.Reset();
                    night.BackToTurn();
                    return;
                }

                if (_nightTake is RawSlotResult take)
                {
                    _nightTake = null;
                    _songLoaded = false;
                    Setlist.Reset();
                    SongTonight tonight = null;
                    try
                    {
                        tonight = CareerApp.Career.HowItWentDown(night.Before, night.BookingId, take, night.At == night.Songs.Count - 1);
                    }
                    catch (Exception e)
                    {
                        YargLogger.LogException(e, "Band Career: a song's reaction couldn't be told");
                    }

                    night.Played(tonight);
                    return;
                }
            }

            _gigId = null;
            Night = null;
            _songLoaded = false;
            _nightTake = null;
            Look = null;
            Setlist.Reset();
            try
            {
                var resolution = CareerApp.Save?.ResolveGig(CareerApp.Career, gigId, night != null && night.Phase == NightPhase.Over);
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
            _songLoaded = true;
            _nightTake = null;
            CareerPlayback.Watch(scene,
                () => Try(() => save.MarkFailed(attempt)),
                (failed, results) => Try(() =>
                {
                    _lastTake = CareerPlayback.ToTake(SongKeys.For(state.CurrentSong), state.SongSpeed, failed, results);
                    _nightTake = _lastTake;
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
            // The YARG setlist holds just this song; where it sits in the whole set comes from the gig night.
            var set = Night?.Songs;
            int position = set?.FindIndex(s => s.SongKey == key) ?? -1;
            int count = position >= 0 ? set.Count : songs.Count;
            if (position < 0) position = at;
            var info = new CareerScoreStrip.Info
            {
                Eyebrow = "Song " + (position + 1) + " of " + count + (booking == null ? "" : " · " + CareerText.WhereName(booking)),
                Title = songs[at].Name.Original,
                Next = position + 1 < count
                    ? "Next: " + (set != null ? set[position + 1].Title : songs[position + 1].Name.Original)
                    : "That was the last one. Time for the verdict.",
            };

            if (take != null && take.SongKey == key)
            {
                info.AnyHuman = take.AnyHuman;
                info.Mastery = RepertoireRules.Projected(state, take, CareerApp.World.Tuning, true);
                var tonight = CareerApp.Career.HowItWentDown(state, _bookingId, take, position + 1 == count);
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
