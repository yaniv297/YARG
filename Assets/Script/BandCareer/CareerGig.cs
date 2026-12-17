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

        /// <summary>What the last gig came to, until a screen takes it.</summary>
        private static GigResolution _resolution;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            _gigId = null;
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
            if (songs.Distinct().FirstOrDefault(song => !HasSound(song)) is SongEntry broken)
            {
                ToastManager.ToastWarning("\"" + broken.Name.Original + "\" won't play. Its sound file is broken.");
                return false;
            }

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
            }
            catch
            {
                Setlist.Reset();
                throw;
            }

            CareerPlayback.Prepare(first);
            MenuManager.Instance.PushMenu(MenuManager.Menu.DifficultySelect);
            return true;
        }

        private static bool HasSound(SongEntry song)
        {
            try
            {
                using var mixer = song.LoadAudio(1f, 0, false);
                return mixer != null;
            }
            catch (Exception e)
            {
                YargLogger.LogException(e, "Band Career: a song's sound couldn't be loaded");
                return false;
            }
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
                if (scene.buildIndex == (int) SceneIndex.Gameplay) OnSongLoaded(scene);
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
                (failed, results) => Try(() => save.CompleteAttempt(attempt, failed, results.Select(Row))));
        }

        private static AttemptResultRow Row(PlayerResult r) => new AttemptResultRow
        {
            ProfileId = r.ProfileId.ToString(), ProfileName = r.ProfileName, IsBot = r.IsBot, Instrument = r.Instrument,
            Difficulty = r.Difficulty, Percent = r.Percent, FullCombo = r.FullCombo, Score = r.Score,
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
