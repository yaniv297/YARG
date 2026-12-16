using System;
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

        private readonly PreviewPlayer _player = new PreviewPlayer();
        private readonly CancellationTokenSource _left = new CancellationTokenSource();
        private Texture2D _art;
        private SongEntry _artOf;
        private RawImage _artTarget;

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
            _player.StartPreview(song, volume, 1f, Delay, Fade, SettingsManager.Settings.CensorMatureContent.Value).Forget(Report);
        }

        public void Stop()
        {
            if (Playing == null) return;
            Playing = null;
            _player.StopPreview().Forget(Report);
        }

        /// <summary>Loads a song's album art into an image. The last picture is kept, so redrawing doesn't flicker.</summary>
        public void ShowArt(SongEntry song, RawImage target)
        {
            _artTarget = target;
            target.uvRect = new Rect(0f, 1f, 1f, -1f); // YARG loads album art upside down
            target.enabled = false;
            if (song == null) return;
            if (song == _artOf && _art != null)
            {
                target.texture = _art;
                target.enabled = true;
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
            _artTarget.texture = texture;
            _artTarget.enabled = true;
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
