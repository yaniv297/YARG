using System;
using System.Collections.Generic;
using System.Linq;
using BandCareer.Game.UI;
using BandCareer.Sim;
using UnityEngine;
using UnityEngine.SceneManagement;
using YARG;
using YARG.Core.Logging;
using YARG.Core.Song;
using YARG.Menu;
using YARG.Menu.Persistent;

namespace BandCareer.Game
{
    /// <summary>
    /// Playing a song outside a gig: the song runs in YARG like any other, and each time it's finished the result goes
    /// into the band's save straight away. Leaving it half way records nothing. No in-game time passes.
    /// </summary>
    public static class CareerRehearsal
    {
        public sealed class Take
        {
            public string SongKey;
            public bool Finished;
            public double Percent;
            public bool FullCombo;
            public RehearsalLine Line;
        }

        private static string _songKey;

        /// <summary>The last finished take since the rehearsal started, for the Repertoire screen to show once.</summary>
        public static Take Last { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            _songKey = null;
            Last = null;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        public static bool Start(string songKey)
        {
            var song = CareerApp.Song(songKey);
            if (song == null)
            {
                ToastManager.ToastWarning("That song isn't in the library any more.");
                return false;
            }

            if (MenuManager.NeedsPlayers)
            {
                ToastManager.ToastWarning("Nobody's signed in to play.");
                return false;
            }

            Last = null;
            _songKey = songKey;
            CareerPlayback.Prepare(song);
            MenuManager.Instance.PushMenu(MenuManager.Menu.DifficultySelect);
            return true;
        }

        /// <summary>The career menu is open again, so nothing is being rehearsed.</summary>
        public static void End() => _songKey = null;

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (_songKey == null || scene.buildIndex != (int) SceneIndex.Gameplay) return;
            try
            {
                var state = GlobalVariables.State;
                if (state.IsReplay || state.IsPractice || state.CurrentSong == null || SongKeys.For(state.CurrentSong) != _songKey) return;
                string key = _songKey;
                double speed = state.SongSpeed;
                CareerPlayback.Watch(scene, null, (failed, results) => Record(key, speed, failed, results));
            }
            catch (Exception e)
            {
                YargLogger.LogException(e, "Band Career: a rehearsal couldn't be followed");
            }
        }

        private static void Record(string key, double speed, bool failed, IReadOnlyList<PlayerResult> results)
        {
            try
            {
                var best = results.Where(r => !r.IsBot).OrderByDescending(r => r.FullCombo).ThenByDescending(r => r.Percent).FirstOrDefault();
                var raw = new RawSlotResult
                {
                    SongKey = key, RealFail = failed, Speed = speed, AnyHuman = best != null,
                    BestHumanPercent = best?.Percent ?? 0, BestHumanFullCombo = best?.FullCombo ?? false,
                };
                var summary = CareerApp.Save.Run("rehearse", s => CareerApp.Career.RecordRehearsal(s, new[] { raw })).Value;
                Last = new Take { SongKey = key, Finished = true, Percent = raw.BestHumanPercent, FullCombo = raw.BestHumanFullCombo, Line = summary.Songs[0] };
            }
            catch (Exception e)
            {
                YargLogger.LogException(e, "Band Career: a rehearsal couldn't be saved");
            }
        }
    }
}
