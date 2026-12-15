using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using BandCareer.Sim;
using Cysharp.Threading.Tasks;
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
    /// Follows a career gig across YARG's scene changes: starts it as a setlist, opens an attempt each time
    /// one of its songs loads, and applies the results once when the game is back in the menu.
    /// </summary>
    public static class CareerSession
    {
        private static CareerDb _db;
        private static int? _activeGigId;
        private static bool _showReportOnMenu;

        public static CareerDb Db => _db ??= CareerDb.Open();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            _activeGigId = null;
            _showReportOnMenu = false;

            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Application.quitting -= Close;
            Application.quitting += Close;
        }

        private static void Close()
        {
            _db?.Dispose();
            _db = null;
        }

        public static bool StartGig(IReadOnlyList<SongEntry> songs)
        {
            if (songs == null || songs.Count == 0)
            {
                return false;
            }

            if (MenuManager.NeedsPlayers)
            {
                ToastManager.ToastWarning("Add a player first.");
                return false;
            }

            // Note: this replaces whatever setlist was queued in quickplay.
            Setlist.Reset();
            foreach (var song in songs)
            {
                Setlist.Playlist.AddSong(song);
            }

            if (!Setlist.TryStart(out var first))
            {
                ToastManager.ToastError("None of these songs could be started.");
                return false;
            }

            _activeGigId = Db.CreateGig(songs.Select(s => new GigSongRow
            {
                SongKey = SongKeys.For(s),
                Artist = s.Artist.Original,
                Title = s.Name.Original,
            }));
            _showReportOnMenu = true;

            // A gig is always a normal play. These outlive the menu they were set in: Practice mode in the music
            // library leaves IsPractice on, which would start the gig as practice and record nothing. Same reset as
            // MusicLibraryMenu does for Quickplay.
            GlobalVariables.State.IsPractice = false;
            GlobalVariables.State.CurrentReplay = null;
            GlobalVariables.State.PlayingWithReplay = false;
            GlobalVariables.State.SetPlaybackSong(first);
            MenuManager.Instance.PushMenu(MenuManager.Menu.DifficultySelect);
            return true;
        }

        /// <summary>
        /// Called when the career menu opens. Any gig still open isn't being played (we're in the menu),
        /// for example after backing out of difficulty select or a crash, so it's closed out now.
        /// </summary>
        public static void FinalizeStaleGigs()
        {
            foreach (var gig in Db.GetUnprocessedGigs())
            {
                FinalizeGig(gig.Id);
            }

            _activeGigId = null;
        }

        public static void MarkFailed(Guid attemptId)
        {
            try
            {
                Db.MarkFailed(attemptId);
            }
            catch (Exception e)
            {
                YargLogger.LogException(e, "Band Career: failed to record a fail");
            }
        }

        public static void CompleteAttempt(Guid attemptId, bool failed, IReadOnlyList<AttemptResultRow> results)
        {
            try
            {
                Db.CompleteAttempt(attemptId, failed, results);
            }
            catch (Exception e)
            {
                YargLogger.LogException(e, "Band Career: failed to record a song result");
            }
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            try
            {
                if (scene.buildIndex == (int) SceneIndex.Gameplay)
                {
                    OnGameplayLoaded(scene);
                }
                else if (scene.buildIndex == (int) SceneIndex.Menu)
                {
                    OnMenuLoaded();
                }
            }
            catch (Exception e)
            {
                YargLogger.LogException(e, "Band Career: scene hook failed");
            }
        }

        private static void OnGameplayLoaded(Scene scene)
        {
            if (_activeGigId is not int gigId)
            {
                return;
            }

            var state = GlobalVariables.State;
            if (state.IsReplay || state.IsPractice || state.CurrentSong == null)
            {
                return;
            }

            // A song that was started but never finished (restart, skip) is closed before the next one opens.
            Db.AbandonOpenAttempts(gigId);

            string key = SongKeys.For(state.CurrentSong);
            if (Db.GetGigSongs(gigId).All(s => s.SongKey != key))
            {
                return;
            }

            var attemptId = Db.StartAttempt(gigId, key, state.SongSpeed);

            // Created while the persistent scene may still be the active one, so move it into gameplay
            // explicitly; it must be destroyed with the song.
            var monitorObject = new GameObject("BandCareerMonitor");
            SceneManager.MoveGameObjectToScene(monitorObject, scene);
            monitorObject.AddComponent<CareerGameplayMonitor>().AttemptId = attemptId;
        }

        private static void OnMenuLoaded()
        {
            if (_activeGigId is not int gigId || Setlist.IsPlaying)
            {
                return;
            }

            _activeGigId = null;
            string report = FinalizeGig(gigId);

            if (report != null && _showReportOnMenu)
            {
                _showReportOnMenu = false;
                ShowReportLater(report).Forget();
            }
        }

        private static async UniTaskVoid ShowReportLater(string report)
        {
            // Let the menu finish starting up before putting a dialog over it.
            await UniTask.DelayFrame(5);
            await UniTask.WaitUntil(() => DialogManager.Instance != null && !DialogManager.Instance.IsDialogShowing);
            DialogManager.Instance.ShowMessage("Gig report", report);
        }

        /// <summary>
        /// Applies a gig's results exactly once. Returns the report, or null if it was already applied.
        /// </summary>
        private static string FinalizeGig(int gigId)
        {
            string report = null;
            Db.RunInTransaction(() =>
            {
                if (!Db.TryClaimGig(gigId))
                {
                    return;
                }

                Db.AbandonOpenAttempts(gigId);
                report = ApplyResults(gigId);
                Db.SaveReport(gigId, report);
            });
            return report;
        }

        private static string ApplyResults(int gigId)
        {
            var attempts = Db.GetAttempts(gigId);
            var report = new StringBuilder();

            foreach (var song in Db.GetGigSongs(gigId))
            {
                var songAttempts = attempts.Where(a => a.SongKey == song.SongKey).ToList();
                var mastery = Db.GetMastery(song.SongKey) ?? new SongMasteryRow
                {
                    SongKey = song.SongKey,
                    Artist = song.Artist,
                    Title = song.Title,
                };

                int gained = 0;
                string outcome = songAttempts.Count == 0 ? "not played" : "abandoned";

                foreach (var attempt in songAttempts.Where(a => a.Status == AttemptStatus.Completed))
                {
                    // Band mastery comes from the best human performance of the song.
                    var best = Db.GetResults(attempt.Id)
                        .OrderByDescending(r => r.FullCombo)
                        .ThenByDescending(r => r.Percent)
                        .FirstOrDefault();
                    if (best == null)
                    {
                        outcome = "no human players";
                        continue;
                    }

                    bool fullSpeed = attempt.SongSpeed >= 1f;
                    int points = fullSpeed
                        ? Mastery.PointsFor(true, attempt.Failed, best.FullCombo, best.Percent)
                        : 0;

                    gained += points;
                    mastery.Performances++;
                    outcome = attempt.Failed
                        ? "failed"
                        : string.Format("{0:0.0}%{1}{2}", best.Percent * 100, best.FullCombo ? " FC" : "",
                            fullSpeed ? "" : " (slowed down, no mastery)");
                }

                bool wasMastered = mastery.MasteredAt.HasValue;
                mastery.Points += gained;
                if (!wasMastered && Mastery.IsMastered(mastery.Points))
                {
                    mastery.MasteredAt = DateTime.Now;
                }

                if (songAttempts.Count > 0)
                {
                    Db.SaveMastery(mastery);
                }

                report.AppendFormat("{0} - {1}: {2}, +{3} mastery ({4}/{5}){6}\n",
                    song.Artist, song.Title, outcome, gained,
                    Math.Min(mastery.Points, Mastery.MasteredAt), Mastery.MasteredAt,
                    mastery.MasteredAt.HasValue ? " MASTERED" : "");
            }

            return report.ToString().TrimEnd();
        }
    }
}
