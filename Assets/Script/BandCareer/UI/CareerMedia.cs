using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using YARG.Audio;
using YARG.Core.Logging;
using YARG.Core.Song;
using YARG.Helpers.Extensions;
using YARG.Settings;

namespace BandCareer.Game.UI
{
    /// <summary>
    /// The sound and picture of a library song on a career screen: its preview and its album art. A screen makes one when
    /// it's shown and disposes it when it's left.
    /// </summary>
    public sealed class CareerMedia : IDisposable
    {
        private const double Delay = 0.1, Fade = 1.0;
        /// <summary>How much of each song is heard when a record plays through, in seconds.</summary>
        private const float Listen = 20f;

        private readonly PreviewPlayer _player = new PreviewPlayer();
        private readonly CancellationTokenSource _left = new CancellationTokenSource();
        private Texture2D _art;
        private SongEntry _artOf;
        private RawImage _artTarget;
        private bool _glow;
        private float _since;

        /// <summary>The song that's playing, or null.</summary>
        public SongEntry Playing { get; private set; }

        public void Toggle(SongEntry song)
        {
            if (song == null || song == Playing)
            {
                Stop();
                return;
            }

            float volume = SettingsManager.Settings.PreviewVolume.Value;
            Playing = song;
            _since = Time.unscaledTime;
            _player.StartPreview(song, volume, 1f, Delay, Fade, SettingsManager.Settings.CensorMatureContent.Value).Forget(Report);
        }

        /// <summary>
        /// Plays a record through: once a song has had its time, the list steps to the next one and that plays. Called every
        /// frame; "order" is the songs' rows and keys in running order, and any other row just plays.
        /// </summary>
        public void PlayOn(CareerList list, IReadOnlyList<(string row, string song)> order)
        {
            if (Playing == null || Time.unscaledTime < _since + Listen) return;
            int at = 0;
            while (at < order.Count && order[at].row != list.Selected?.Key) at++;
            if (at >= order.Count) return;
            Stop();
            // A song that has since left the library is passed over.
            do at++; while (at < order.Count && CareerApp.Song(order[at].song) == null);
            if (at >= order.Count) return;
            list.Select(order[at].row);
            Toggle(CareerApp.Song(order[at].song));
        }

        public void Stop()
        {
            if (Playing == null) return;
            Playing = null;
            _player.StopPreview().Forget(Report);
        }

        /// <summary>Loads a song's album art into an image. The last picture is kept, so redrawing doesn't flicker. Its colours glow on the panel it's in, unless it isn't in one.</summary>
        public void ShowArt(SongEntry song, RawImage target, bool glow = true)
        {
            _artTarget = target;
            _glow = glow;
            target.uvRect = new Rect(0f, 1f, 1f, -1f); // YARG loads album art upside down
            target.enabled = false;
            if (song == null) return;
            if (song == _artOf && _art != null)
            {
                Show(target, _art);
                return;
            }

            LoadArt(song).Forget(Report);
        }

        private async UniTask LoadArt(SongEntry song)
        {
            _artOf = song;
            using var image = await UniTask.RunOnThreadPool(song.LoadAlbumData);
            if (image == null || _left.IsCancellationRequested || _artOf != song) return;
            var texture = image.LoadTexture(false);
            if (_art != null) UnityEngine.Object.Destroy(_art);
            _art = texture;
            if (_artTarget == null || texture == null) return;
            Show(_artTarget, texture);
        }

        private void Show(RawImage target, Texture2D art)
        {
            target.texture = art;
            target.enabled = true;
            if (_glow) CareerBackdrop.Glow(target);
        }

        public void Dispose()
        {
            _left.Cancel();
            Playing = null;
            _player.Dispose();
            if (_art != null) UnityEngine.Object.Destroy(_art);
            _art = null;
        }

        private static void Report(Exception e) => YargLogger.LogException(e, "Band Career: couldn't play or show a song");
    }
}
