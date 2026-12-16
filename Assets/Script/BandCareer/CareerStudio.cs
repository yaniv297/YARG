using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BandCareer.Game.UI;
using BandCareer.Sim;
using Newtonsoft.Json;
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
    /// <summary>One visit to the studio: the songs, where each is recorded, and every take so far. Nothing is paid until it's recorded.</summary>
    public sealed class StudioSession
    {
        public readonly string ASide;
        /// <summary>Null for a single without a B-side.</summary>
        public readonly string BSide;
        public readonly Dictionary<string, StudioLevel> Levels = new Dictionary<string, StudioLevel>();
        /// <summary>Songs recorded from the band's usual take, whatever the player has played.</summary>
        public readonly HashSet<string> Usual = new HashSet<string>();
        public readonly List<RawSlotResult> Takes = new List<RawSlotResult>();

        public StudioSession(string aSide, string bSide)
        {
            ASide = aSide;
            BSide = bSide;
            foreach (string key in Songs) Levels[key] = StudioLevel.Basic;
        }

        public IEnumerable<string> Songs => BSide == null ? new[] { ASide } : new[] { ASide, BSide };

        /// <summary>The whole session as the rules see it. Also used to look ahead: the result can simply be thrown away.</summary>
        public Outcome<SessionResult> Record(CareerState state) =>
            CareerApp.Career.RecordSingle(state, ASide, BSide, Takes, Usual, Levels);
    }

    /// <summary>
    /// Playing takes in the studio. The songs run in YARG like any other, and every finished take is also written to a small
    /// file beside the band's save, so a crash in the middle still counts the takes as practice. Once the session is
    /// recorded, or left, the save has the takes and the file goes.
    /// </summary>
    public static class CareerStudio
    {
        private sealed class Pending
        {
            /// <summary>The save's revision during the session. Anything saved since means these takes have been dealt with.</summary>
            public long Revision;
            public List<RawSlotResult> Takes;
        }

        private static StudioSession _playing;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            _playing = null;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        /// <summary>Opens YARG's difficulty screen for these songs of the session. False if it couldn't start.</summary>
        public static bool Play(StudioSession session, IEnumerable<string> songKeys)
        {
            if (MenuManager.NeedsPlayers)
            {
                ToastManager.ToastWarning("Nobody's signed in to play.");
                return false;
            }

            var songs = songKeys.Select(CareerApp.Song).ToList();
            if (songs.Any(s => s == null))
            {
                ToastManager.ToastWarning("One of these songs isn't in the library any more.");
                return false;
            }

            Setlist.Reset();
            foreach (var song in songs) Setlist.Playlist.AddSong(song);
            if (Setlist.ResolveSongs().Count != songs.Count || !Setlist.TryStart(out var first))
            {
                Setlist.Reset();
                ToastManager.ToastWarning("YARG can't play one of these songs.");
                return false;
            }

            _playing = session;
            CareerPlayback.Prepare(first);
            MenuManager.Instance.PushMenu(MenuManager.Menu.DifficultySelect);
            return true;
        }

        /// <summary>The career menu is open again, so nobody is playing a take.</summary>
        public static void End()
        {
            if (_playing == null) return;
            _playing = null;
            Setlist.Reset();
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (_playing == null || scene.buildIndex != (int) SceneIndex.Gameplay) return;
            try
            {
                var state = GlobalVariables.State;
                if (state.IsReplay || state.IsPractice || state.CurrentSong == null) return;
                var session = _playing;
                string key = SongKeys.For(state.CurrentSong);
                if (!session.Songs.Contains(key)) return;
                double speed = state.SongSpeed;
                CareerPlayback.Watch(scene, null, (failed, results) => Keep(session, CareerPlayback.ToTake(key, speed, failed, results)));
            }
            catch (Exception e)
            {
                YargLogger.LogException(e, "Band Career: a take couldn't be followed");
            }
        }

        private static void Keep(StudioSession session, RawSlotResult take)
        {
            session.Takes.Add(take);
            try
            {
                File.WriteAllText(PendingPath, JsonConvert.SerializeObject(new Pending { Revision = CareerApp.Save.Revision, Takes = session.Takes }));
            }
            catch (Exception e)
            {
                YargLogger.LogException(e, "Band Career: a take couldn't be written down");
            }
        }

        // ---- Finishing ----

        /// <summary>Records the single and pays for it, with a release date if there is one. One save.</summary>
        public static SessionResult Finish(StudioSession session, GameDate? release)
        {
            var result = CareerApp.Save.Run("record", s =>
            {
                var recorded = session.Record(s);
                if (recorded.Value.Recordings.Count == 0) throw new InvalidOperationException("the session recorded nothing: " + recorded.Value.Refusal);
                if (release == null) return recorded;
                var ids = recorded.Value.Recordings.Select(r => r.Id).ToList();
                var scheduled = CareerApp.Career.ScheduleSingle(recorded.State, ids[0], ids.Count > 1 ? ids[1] : (int?) null, release.Value);
                return new Outcome<SessionResult>(scheduled.State, recorded.Value);
            }).Value;
            Forget();
            return result;
        }

        /// <summary>Goes home with nothing recorded and nothing paid. The takes count as practice.</summary>
        public static void Leave(StudioSession session)
        {
            if (session.Takes.Count > 0) CareerApp.Save.Run("rehearse", s => CareerApp.Career.RecordRehearsal(s, session.Takes));
            Forget();
        }

        /// <summary>A band has just been opened: takes from a session that the game closed in the middle of are counted as practice, once.</summary>
        public static void Recover()
        {
            try
            {
                if (!File.Exists(PendingPath)) return;
                var pending = JsonConvert.DeserializeObject<Pending>(File.ReadAllText(PendingPath));
                if (pending?.Takes != null && pending.Takes.Count > 0 && pending.Revision == CareerApp.Save.Revision)
                {
                    CareerApp.Save.Run("rehearse", s => CareerApp.Career.RecordRehearsal(s, pending.Takes));
                    ToastManager.ToastInformation("The studio session ended early. The takes counted as practice.");
                }
            }
            catch (Exception e)
            {
                YargLogger.LogException(e, "Band Career: takes from an unfinished session couldn't be read");
            }

            Forget();
        }

        private static string PendingPath => CareerApp.Save.Path + ".takes.json";

        private static void Forget()
        {
            try
            {
                File.Delete(PendingPath);
            }
            catch (Exception e)
            {
                YargLogger.LogException(e, "Band Career: the file with takes couldn't be removed");
            }
        }
    }
}
