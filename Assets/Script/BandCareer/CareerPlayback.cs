using System;
using System.Collections.Generic;
using System.Linq;
using BandCareer.Sim;
using UnityEngine;
using UnityEngine.SceneManagement;
using YARG;
using YARG.Core.Song;

namespace BandCareer.Game
{
    /// <summary>One player's result in a song.</summary>
    public sealed class PlayerResult
    {
        public Guid ProfileId;
        public string ProfileName;
        public bool IsBot;
        public int Instrument;
        public int Difficulty;
        /// <summary>0..1</summary>
        public double Percent;
        public bool FullCombo;
        public int Score;
    }

    /// <summary>Handing a song to YARG as a normal play, and listening to how it goes.</summary>
    public static class CareerPlayback
    {
        /// <summary>
        /// Makes the next song a normal play. These settings outlive the menu they were set in: Practice in the music
        /// library leaves IsPractice on, which would start the song as practice and record nothing. The same reset as
        /// MusicLibraryMenu does for Quickplay.
        /// </summary>
        public static void Prepare(SongEntry song)
        {
            GlobalVariables.State.IsPractice = false;
            GlobalVariables.State.CurrentReplay = null;
            GlobalVariables.State.PlayingWithReplay = false;
            GlobalVariables.State.SetPlaybackSong(song);
        }

        /// <summary>Follows the song in a gameplay scene that has just loaded. It's gone with the scene.</summary>
        public static void Watch(Scene scene, Action failed, Action<bool, IReadOnlyList<PlayerResult>> finished)
        {
            // Created while the persistent scene may still be the active one, so it's moved into gameplay
            // explicitly; it must be destroyed with the song.
            var go = new GameObject("BandCareerMonitor");
            SceneManager.MoveGameObjectToScene(go, scene);
            var monitor = go.AddComponent<CareerGameplayMonitor>();
            monitor.Failed = failed;
            monitor.Finished = finished;
        }

        /// <summary>A finished song as the rules count it: the best of the people who played.</summary>
        public static RawSlotResult ToTake(string songKey, double speed, bool failed, IReadOnlyList<PlayerResult> results)
        {
            var best = results.Where(r => !r.IsBot).OrderByDescending(r => r.FullCombo).ThenByDescending(r => r.Percent).FirstOrDefault();
            return new RawSlotResult
            {
                SongKey = songKey, RealFail = failed, Speed = speed, AnyHuman = best != null,
                BestHumanPercent = best?.Percent ?? 0, BestHumanFullCombo = best?.FullCombo ?? false,
            };
        }
    }
}
