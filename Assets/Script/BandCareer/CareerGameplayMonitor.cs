using System;
using System.Collections.Generic;
using YARG.Gameplay;

namespace BandCareer.Game
{
    /// <summary>
    /// Added to the gameplay scene by <see cref="CareerSession"/> for each career song. Records a fail as
    /// soon as it happens (it stays recorded even if the player turns on No Fail and carries on) and the
    /// per-player results when the song ends.
    /// </summary>
    public class CareerGameplayMonitor : GameplayBehaviour
    {
        public Guid AttemptId;

        private bool _failed;
        private bool _finished;
        private bool _listeningForFail;

        protected override bool DisableUntilSongStarts => false;

        protected override void GameplayAwake()
        {
            YARG.Gameplay.GameManager.SongFinished += OnSongFinished;
        }

        protected override void OnSongStarted()
        {
            GameManager.EngineManager.OnSongFailed += OnSongFailed;
            _listeningForFail = true;
        }

        protected override void GameplayDestroy()
        {
            YARG.Gameplay.GameManager.SongFinished -= OnSongFinished;
            if (_listeningForFail && GameManager.EngineManager != null)
            {
                GameManager.EngineManager.OnSongFailed -= OnSongFailed;
            }
        }

        private void OnSongFailed()
        {
            if (_failed)
            {
                return;
            }

            _failed = true;
            CareerSession.MarkFailed(AttemptId);
        }

        private void OnSongFinished(YARG.Gameplay.GameManager manager)
        {
            if (_finished || manager != GameManager)
            {
                return;
            }

            _finished = true;

            var results = new List<AttemptResultRow>();
            foreach (var player in manager.Players)
            {
                if (player.IsBot || !player.IsActive || player.Player.IsReplay)
                {
                    continue;
                }

                var profile = player.Player.Profile;
                results.Add(new AttemptResultRow
                {
                    ProfileId = profile.Id,
                    ProfileName = profile.Name,
                    Instrument = (int) profile.CurrentInstrument,
                    Difficulty = (int) profile.CurrentDifficulty,
                    Percent = player.BaseStats.Percent,
                    FullCombo = player.IsFc,
                    Score = player.Score,
                });
            }

            CareerSession.CompleteAttempt(AttemptId, _failed, results);
        }
    }
}
