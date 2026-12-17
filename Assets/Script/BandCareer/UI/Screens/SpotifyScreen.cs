using System;
using System.Collections.Generic;
using System.Linq;
using BandCareer.Sim;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using YARG.Core.Input;

namespace BandCareer.Game.UI
{
    /// <summary>
    /// The band's page on Spotify: the band as the people listening see it. It has that page's own dark look inside the
    /// game's frame. Popular songs on the left, the latest records on the right, and Left and Right go between them.
    /// </summary>
    public sealed class SpotifyScreen : CareerScreen
    {
        private const float Width = CareerTheme.Width - 2f * CareerTheme.Margin, Pad = 44f, BannerHeight = 212f;
        private const float SongsWidth = 1056f, RecordsX = Pad + SongsWidth + 56f, RecordsWidth = Width - RecordsX - Pad, Top = BannerHeight + 18f;
        private const float RowHeight = 92f, RowStep = 97f, CardGap = 20f, CardStep = 264f;
        private const int Songs = 5, Across = 3, Records = 6, Weeks = 4;

        private static readonly Color Page = new Color32(0x12, 0x12, 0x12, 0xFF), Chosen = new Color32(0x3A, 0x3A, 0x3A, 0xFF),
            Grey = new Color32(0xC4, 0xC4, 0xC4, 0xFF), Green = new Color32(0x1E, 0xD7, 0x60, 0xFF);

        private static readonly TextStyle Section = new TextStyle("Barlow-Bold", 38f);

        private List<Recording> _songs = new List<Recording>();
        private List<Release> _records = new List<Release>();
        private bool _onRecords;
        private int _song, _record;
        private RectTransform _page;
        private CareerMedia _media;

        public override string Title => "Spotify";
        public override string Eyebrow => CareerApp.State.BandName + " · Year " + CareerApp.State.Today.Year;

        private Recording Song => !_onRecords && _song < _songs.Count ? _songs[_song] : null;
        private Release Record => _onRecords && _record < _records.Count ? _records[_record] : null;

        protected override void Build(RectTransform body)
        {
            _media = new CareerMedia();
            var state = CareerApp.State;
            _songs = state.Recordings.Where(CareerRecords.IsOut).OrderByDescending(r => CareerApp.Career.Popularity(state, r.SongKey))
                .ThenByDescending(r => Recent(r.WeeklyListens)).ThenBy(r => r.Id).Take(Songs).ToList();
            // What's coming is on the page too, with its date, like any record people can save in advance.
            _records = state.Releases.OrderByDescending(r => r.Date).ThenByDescending(r => r.Id).Take(Records).ToList();

            _page = Ui.Box(body, "Page", Page, CareerTheme.PanelRadius).rectTransform.Fill(0f, 0f, 0f, 14f);
            Draw();
        }

        public override void Detach()
        {
            _media?.Dispose();
            _media = null;
            base.Detach();
        }

        private static long Recent(IReadOnlyList<int> weekly) => weekly.Skip(Math.Max(0, weekly.Count - Weeks)).Sum(w => (long) w);

        // ---- Buttons ----

        public override IEnumerable<CareerButton> Buttons()
        {
            if (Song != null) yield return new CareerButton(MenuAction.Green, "SongPage", Open);
            else if (Record != null && Record.Date <= CareerApp.State.Today) yield return new CareerButton(MenuAction.Green, CareerAlbums.IsAlbum(Record) ? "AlbumPage" : "SongPage", Open);
            if (DiscographyScreen.Out().Count() > Records) yield return new CareerButton(MenuAction.Yellow, "Discography", () => Host.Go(new DiscographyScreen()));
            if (Heard != null) yield return new CareerButton(MenuAction.Orange, _media?.Playing != null ? "StopPreview" : "Preview", Hear);
            if (_songs.Count == 0 || _records.Count == 0) yield break;
            yield return new CareerButton(MenuAction.Left, "SongsRecords", () => Step(-1));
            yield return new CareerButton(MenuAction.Right, "SongsRecords", () => Step(1));
        }

        /// <summary>The song the preview button plays: the chosen one, or the best known on the chosen record.</summary>
        private Recording Heard
        {
            get
            {
                if (Song != null) return Song;
                if (Record == null || Record.Date > CareerApp.State.Today) return null;
                return CareerAlbums.IsAlbum(Record)
                    ? Record.Tracks.Select(CareerRecords.Recording).Where(x => x != null).OrderByDescending(x => CareerApp.Career.Popularity(CareerApp.State, x.SongKey)).FirstOrDefault()
                    : CareerRecords.Recording(Record.ASide);
            }
        }

        private void Hear()
        {
            _media.Toggle(CareerApp.Song(Heard.SongKey));
            Draw();
        }

        private void Open()
        {
            if (Song != null) Host.Go(new SongPageScreen(Song.Id));
            else if (Record == null || Record.Date > CareerApp.State.Today) return;
            else if (CareerAlbums.IsAlbum(Record)) Host.Go(new AlbumPageScreen(Record.Id));
            else Host.Go(new SongPageScreen(Record.ASide));
        }

        public override void Move(int step, bool repeat)
        {
            if (!_onRecords) Choose(false, Wrap(_song + step, _songs.Count, repeat, _song));
            else if (_record + step * Across >= 0 && _record + step * Across < _records.Count) Choose(true, _record + step * Across);
        }

        private static int Wrap(int next, int count, bool repeat, int now) =>
            count == 0 || repeat && (next < 0 || next >= count) ? now : (next + count) % count;

        private void Step(int step)
        {
            if (!_onRecords)
            {
                if (step > 0) Choose(true, Mathf.Min(_records.Count - 1, _song >= 3 ? Across : 0));
            }
            else if (_record % Across + step < 0) Choose(false, Mathf.Min(_songs.Count - 1, _record >= Across ? 3 : 0));
            else if (_record % Across + step < Across && _record + step < _records.Count) Choose(true, _record + step);
        }

        private void Choose(bool records, int index)
        {
            if (records == _onRecords && index == (records ? _record : _song)) return;
            _onRecords = records;
            if (records) _record = index;
            else _song = index;
            _media.Stop();
            Draw();
        }

        // ---- Drawing ----

        private void Draw()
        {
            Ui.Clear(_page);
            DrawBanner();
            if (_songs.Count == 0)
            {
                Ui.Text(_page, "Empty", "There's nothing to listen to yet", Section, Color.white).rectTransform.Place(Pad, Top, Width - 2f * Pad, 52f);
                if (_records.Count == 0) return;
            }
            else
            {
                Ui.Text(_page, "Popular", "Popular", Section, Color.white).rectTransform.Place(Pad, Top, SongsWidth, 52f);
                for (int i = 0; i < _songs.Count; i++) DrawSong(i, Top + 58f + i * RowStep);
            }

            Ui.Text(_page, "Records", "Discography", Section, Color.white).rectTransform.Place(RecordsX, Top, RecordsWidth, 52f);
            float size = (RecordsWidth - (Across - 1) * CardGap) / Across;
            for (int i = 0; i < _records.Count; i++) DrawRecord(i, RecordsX + i % Across * (size + CardGap), Top + 58f + i / Across * CardStep, size);
        }

        private void DrawBanner()
        {
            var state = CareerApp.State;
            var latest = DiscographyScreen.Out().Reverse().OrderByDescending(CareerAlbums.IsAlbum).FirstOrDefault();
            // Rounded like the page at the top and square below, where the page carries on.
            var banner = Ui.Box(_page, "Banner", Color.white, CareerTheme.PanelRadius).rectTransform;
            banner.Place(0f, 0f, Width, BannerHeight);
            banner.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            Ui.Box(banner, "Back", new Color32(0x3B, 0x3F, 0x4C, 0xFF)).rectTransform.Fill();
            float right = Width - Pad;
            if (latest != null)
            {
                const float size = 168f;
                var cover = CareerAlbums.Cover(banner, Width - Pad - size, (BannerHeight - size) / 2f, size, latest);
                var light = Ui.Rect(banner, "Light").gameObject.AddComponent<RawImage>();
                light.raycastTarget = false;
                light.texture = CareerBackdrop.Soft(cover.texture);
                light.uvRect = cover.uvRect;
                light.color = new Color(1f, 1f, 1f, 0.55f);
                light.rectTransform.Fill();
                cover.transform.SetAsLastSibling();
                right -= size + 40f;
            }

            Ui.Text(banner, "Artist", "Artist", CareerTheme.Body, Color.white).rectTransform.Place(Pad, 16f, 400f, 36f);
            var name = Ui.Text(banner, "Name", state.BandName, new TextStyle("Barlow-Bold", 100f), Color.white, TextAlignmentOptions.Left);
            name.enableAutoSizing = true;
            name.fontSizeMin = 48f;
            name.fontSizeMax = 100f;
            name.rectTransform.Place(Pad, 44f, right - Pad, 112f);
            int listeners = CareerApp.Career.MonthlyListeners(state);
            string line = _songs.Count == 0 ? "No music on here yet" : _songs.All(r => r.WeeklyListens.Count == 0) ? "New here. Plays are counted on Monday"
                : CareerRecords.AllTold(listeners) + " monthly listener" + (listeners == 1 ? "" : "s");
            Ui.Text(banner, "Listeners", line, CareerTheme.Heading, Color.white).rectTransform.Place(Pad, 156f, right - Pad, 42f);
        }

        private void DrawSong(int index, float y)
        {
            var r = _songs[index];
            var song = CareerRecords.Song(r);
            bool on = !_onRecords && index == _song;
            bool playing = _media?.Playing != null && on;
            var row = Ui.Box(_page, "Song", on ? Chosen : Color.clear, 8f).rectTransform;
            row.Place(Pad - 16f, y, SongsWidth + 16f, RowHeight);
            if (on) Ui.Box(row, "Edge", Green, 3f).rectTransform.Place(0f, 14f, 6f, RowHeight - 28f);
            Ui.Text(row, "Number", (index + 1).ToString(), CareerTheme.Body, Grey, TextAlignmentOptions.Right).rectTransform.Place(12f, 26f, 36f, 40f);
            var sleeve = On(r);
            if (sleeve != null) CareerAlbums.Cover(row, 72f, 9f, 74f, sleeve);
            Ui.Text(row, "Title", song.Title, CareerTheme.RowTitle, playing ? Green : Color.white, TextAlignmentOptions.Left).rectTransform.Place(172f, 24f, SongsWidth - 172f - 330f, 44f);
            // Plays of the records it's on count here, as they do on the real page. Everywhere else a song has only its own.
            long plays = CareerApp.Career.SongPlays(CareerApp.State, r.Id);
            Ui.Text(row, "Plays", plays == 0 ? "New" : CareerRecords.AllTold(plays), CareerTheme.Body, Grey, TextAlignmentOptions.Right).rectTransform.Place(SongsWidth - 320f, 26f, 190f, 40f);
            Ui.Text(row, "Length", CareerApp.Length(song.LengthSeconds), CareerTheme.Body, Grey, TextAlignmentOptions.Right).rectTransform.Place(SongsWidth - 110f, 26f, 90f, 40f);
            Ui.OnClick(row, () =>
            {
                if (on) Open();
                else Choose(false, index);
            });
        }

        /// <summary>The record whose cover goes with a song: the latest EP or album it's on, or its single.</summary>
        private static Release On(Recording r)
        {
            var on = r.AppearsOn.Select(id => CareerApp.State.Releases.FirstOrDefault(x => x.Id == id)).Where(x => x != null && x.Date <= CareerApp.State.Today).ToList();
            return on.LastOrDefault(CareerAlbums.IsAlbum) ?? on.FirstOrDefault();
        }

        private void DrawRecord(int index, float x, float y, float size)
        {
            var r = _records[index];
            bool on = _onRecords && index == _record;
            const float inset = 10f;
            var card = Ui.Box(_page, "Record", on ? Chosen : Color.clear, 8f).rectTransform;
            card.Place(x - inset, y - inset, size + 2f * inset, CardStep - 4f);
            if (on) Ui.Box(card, "Edge", Green, 3f).rectTransform.Place(14f, 0f, size + 2f * inset - 28f, 5f);
            float cover = Mathf.Min(size, CardStep - 72f);
            CareerAlbums.Cover(card, inset, inset, cover, r);
            Ui.Text(card, "Title", r.Title, new TextStyle("Barlow-SemiBold", 25f), Color.white).rectTransform.Place(inset, inset + cover + 3f, size, 32f);
            string when = r.Date > CareerApp.State.Today ? "Out " + r.Date.Calendar.ToString("d MMM", System.Globalization.CultureInfo.InvariantCulture) : "Year " + r.Date.Year;
            Ui.Text(card, "Kind", when + " · " + CareerAlbums.Kind(r.Kind), new TextStyle("Barlow-Medium", 22f), Grey).rectTransform.Place(inset, inset + cover + 31f, size, 30f);
            Ui.OnClick(card, () =>
            {
                if (on) Open();
                else Choose(true, index);
            });
        }
    }
}
