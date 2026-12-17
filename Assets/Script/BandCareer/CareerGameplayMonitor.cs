using System;
using System.Collections.Generic;
using YARG.Gameplay;

namespace BandCareer.Game
{
    /// <summary>
    /// Added to the gameplay scene by <see cref="CareerPlayback"/> for each career song. Reports a fail as
    /// soon as it happens (it stays a fail even if the player turns on No Fail and carries on) and every
    /// player's result when the song ends.
    /// </summary>
    public class CareerGameplayMonitor : GameplayBehaviour
    {
        public Action Failed;
        /// <summary>Whether it was failed along the way, and every player's result.</summary>
        public Action<bool, IReadOnlyList<PlayerResult>> Finished;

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
            Failed?.Invoke();
        }

        private void OnSongFinished(YARG.Gameplay.GameManager manager)
        {
            if (_finished || manager != GameManager)
            {
                return;
            }

            _finished = true;

            var results = new List<PlayerResult>();
            foreach (var player in manager.Players)
            {
                if (!player.IsActive || player.Player.IsReplay)
                {
                    continue;
                }

                var profile = player.Player.Profile;
                results.Add(new PlayerResult
                {
                    ProfileId = profile.Id,
                    ProfileName = profile.Name,
                    IsBot = player.IsBot,
                    Instrument = (int) profile.CurrentInstrument,
                    Difficulty = (int) profile.CurrentDifficulty,
                    Percent = player.BaseStats.Percent,
                    FullCombo = player.IsFc,
                    Score = player.Score,
                    GoldStars = player.BaseStats.Stars >= 6f,
                });
            }

            Finished?.Invoke(_failed, results);
        }
    }
}
