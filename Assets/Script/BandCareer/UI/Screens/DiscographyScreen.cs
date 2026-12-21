using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BandCareer.Sim;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using YARG.Core.Input;

namespace BandCareer.Game.UI
{
    /// <summary>Everything the band has put out, as a shelf of covers from the first to the latest, with the years under it.</summary>
    public sealed class DiscographyScreen : CareerScreen
    {
        private const float Width = CareerTheme.Width - 2f * CareerTheme.Margin;
        private const float Floor = 440f, AlbumSize = 400f, SingleSize = 310f, SideScale = 0.68f, FirstStep = 392f, NextStep = 312f;
        private const float RailY = 786f, RailInset = 30f;
        private const int Around = 4;

        private sealed class Sleeve
        {
            public RectTransform Root;
            public Image Shade;
        }

        private readonly Dictionary<int, Sleeve> _sleeves = new Dictionary<int, Sleeve>();
        private List<Release> _records = new List<Release>();
        private bool _albumsOnly;
        private int? _selected;
        private const float HeldStep = 0.14f;

        private float _movedAt;
        private int _index;
        private float _at;
        private RectTransform _shelf, _words, _rail;
        private CareerMedia _media;

        public override string Title => _albumsOnly ? "EPs and albums" : "Everything the band has put out";
        public override string Eyebrow => "Records · " + CareerApp.State.BandName;

        private Release Selected => _index >= 0 && _index < _records.Count ? _records[_index] : null;

        /// <summary>What's out, oldest first.</summary>
        public static IEnumerable<Release> Out() =>
            CareerApp.State.Releases.Where(r => r.Date <= CareerApp.State.Today).OrderBy(r => r.Date).ThenBy(r => r.Id);

        protected override void Build(RectTransform body)
        {
            _media = new CareerMedia();
            _sleeves.Clear();
            _records = Out().Where(r => !_albumsOnly || CareerAlbums.IsAlbum(r)).ToList();
            _index = _selected == null ? _records.Count - 1 : _records.FindIndex(r => r.Id == _selected);
            if (_index < 0) _index = _records.Count - 1;
            _at = _index;

            _rail = Ui.Rect(body, "Rail").Place(0f, RailY, Width, 60f);
            _words = Ui.Rect(body, "Words").Place(0f, Floor, Width, RailY - Floor);
            _shelf = Ui.Rect(body, "Shelf").Place(0f, 0f, Width, Floor);
            Arrange();
            ShowWords();
        }

        public override void Detach()
        {
            _media?.Dispose();
            _media = null;
            _sleeves.Clear();
            base.Detach();
        }

        // ---- Buttons ----

        public override IEnumerable<CareerButton> Buttons()
        {
            if (Selected == null) yield break;
            yield return new CareerButton(MenuAction.Green, CareerAlbums.IsAlbum(Selected) ? "AlbumPage" : "SongPage", Open);
            bool mixed = Out().Any(CareerAlbums.IsAlbum) && Out().Any(r => !CareerAlbums.IsAlbum(r));
            if (mixed) yield return new CareerButton(MenuAction.Blue, _albumsOnly ? "SinglesToo" : "AlbumsOnly", Switch);
            yield return new CareerButton(MenuAction.Orange, _media?.Playing != null ? "StopPreview" : "Preview", () => _media.Toggle(CareerApp.Song(BestKnown(Selected)?.SongKey)));
            yield return new CareerButton(MenuAction.Left, "OlderNewer", () => Move(-1, Host.Repeating));
            yield return new CareerButton(MenuAction.Right, "OlderNewer", () => Move(1, Host.Repeating));
        }

        public override void Move(int step, bool repeat)
        {
            // Held down, it goes past slowly enough to see the covers.
            if (repeat && Time.unscaledTime < _movedAt + HeldStep) return;
            _movedAt = Time.unscaledTime;
            int next = _index + step;
            if (next < 0 || next >= _records.Count)
            {
                if (repeat || _records.Count < 2) return;
                next = next < 0 ? _records.Count - 1 : 0;
            }

            Select(next);
        }

        private void Select(int index)
        {
            if (index == _index) return;
            _index = index;
            // Going round the end starts close by, so the whole shelf doesn't fly past.
            if (Mathf.Abs(_index - _at) > Around) _at = _index - Mathf.Sign(_index - _at) * Around;
            _media.Stop();
            ShowWords();
        }

        private void Switch()
        {
            // A single makes way for the record that came out closest to it.
            var from = Selected;
            _albumsOnly = !_albumsOnly;
            if (_albumsOnly && !CareerAlbums.IsAlbum(from))
                _selected = Out().Where(CareerAlbums.IsAlbum).OrderBy(r => Mathf.Abs(r.Date.DaysSince(from.Date))).First().Id;
            Redraw();
        }

        private void Open()
        {
            if (Selected == null) return;
            if (CareerAlbums.IsAlbum(Selected)) Host.Go(new AlbumPageScreen(Selected.Id));
            else Host.Go(new SongPageScreen(Selected.ASide));
        }

        // ---- The shelf ----

        public override void Tick()
        {
            if (_shelf == null || Mathf.Approximately(_at, _index)) return;
            _at = Mathf.Abs(_index - _at) < 0.002f ? _index : Mathf.Lerp(_at, _index, 1f - Mathf.Exp(-12f * Time.unscaledDeltaTime));
            Arrange();
        }

        private void Arrange()
        {
            foreach (int gone in _sleeves.Keys.Where(i => Mathf.Abs(i - _at) > Around + 0.5f).ToList())
            {
                Object.Destroy(_sleeves[gone].Root.gameObject);
                _sleeves.Remove(gone);
            }

            for (int i = Mathf.Max(0, Mathf.CeilToInt(_at - Around)); i < _records.Count && i <= _at + Around; i++)
            {
                if (!_sleeves.TryGetValue(i, out var sleeve)) _sleeves[i] = sleeve = NewSleeve(i);
                float from = i - _at, far = Mathf.Abs(from), near = Mathf.Min(far, 1f);
                float x = Mathf.Sign(from) * (near * FirstStep + Mathf.Max(0f, far - 1f) * NextStep);
                sleeve.Root.anchoredPosition = new Vector2(x, 0f);
                sleeve.Root.localScale = Vector3.one * Mathf.Lerp(1f, SideScale, near);
                // The ones further off stand in the dark.
                var shade = CareerTheme.Background;
                shade.a = Mathf.Clamp01(0.4f * near + 0.2f * Mathf.Max(0f, far - 1f));
                sleeve.Shade.color = shade;
            }
        }

        private Sleeve NewSleeve(int index)
        {
            var release = _records[index];
            float size = CareerAlbums.IsAlbum(release) ? AlbumSize : SingleSize;
            var root = Ui.Rect(_shelf, "Sleeve");
            root.anchorMin = root.anchorMax = root.pivot = new Vector2(0.5f, 0f);
            root.sizeDelta = new Vector2(size, size);
            CareerAlbums.Cover(root, 0f, 0f, size, release);
            var shade = Ui.Box(root, "Shade", Color.clear);
            shade.rectTransform.Fill();
            Ui.OnClick(root, () =>
            {
                if (index == _index) Open();
                else Select(index);
            });
            return new Sleeve { Root = root, Shade = shade };
        }

        // ---- What it is ----

        private void ShowWords()
        {
            _selected = Selected?.Id;
            Ui.Clear(_words);
            Ui.Clear(_rail);
            var r = Selected;
            if (r == null)
            {
                Line("Nothing's out yet", CareerTheme.PanelTitle, CareerTheme.Pink, 0f, 68f);
                return;
            }

            bool album = CareerAlbums.IsAlbum(r);
            Line(CareerAlbums.Kind(r.Kind) + " · " + CareerText.DateAndYear(r.Date), CareerTheme.EyebrowStyle, CareerTheme.Muted, 24f, 30f);
            Line(r.Title, CareerTheme.PanelTitle, CareerTheme.Bright, 50f, 68f);
            string under = album ? CareerAlbums.Size(r.Tracks.Count, CareerAlbums.Minutes(r))
                : r.BSide == null ? null : "with " + CareerRecords.Song(CareerRecords.Recording(r.BSide.Value)).Title + " on the B-side";
            string era = CareerApp.State.Identity.Eras.FirstOrDefault(e => e.Releases.Contains(r.Id) || e.Departures.Contains(r.Id))?.Name;
            Line(string.Join(" · ", new[] { under, string.IsNullOrEmpty(era) ? null : "Era: " + era }.Where(s => !string.IsNullOrEmpty(s))), CareerTheme.Body, CareerTheme.Text, 118f, 36f);
            if (album) Line(CareerAlbums.Sound(CareerAlbums.ProjectOf(r)), CareerTheme.Quote, CareerTheme.Title, 158f, 40f);

            var facts = Facts(r).ToList();
            const float each = 400f;
            float x = (Width - each * facts.Count) / 2f, y = album ? 222f : 190f;
            foreach (var (label, value) in facts)
            {
                Ui.Text(_words, "Value", value, CareerTheme.Heading, CareerTheme.Bright, TextAlignmentOptions.Top).rectTransform.Place(x, y, each - 20f, 42f);
                Ui.Text(_words, "Label", label, CareerTheme.Small, CareerTheme.Muted, TextAlignmentOptions.Top).rectTransform.Place(x, y + 40f, each - 20f, 34f);
                x += each;
            }

            DrawRail();
        }

        private void Line(string text, TextStyle style, Color color, float y, float height)
        {
            if (!string.IsNullOrEmpty(text)) Ui.Text(_words, "Line", text, style, color, TextAlignmentOptions.Top).rectTransform.Place(100f, y, Width - 200f, height);
        }

        private static IEnumerable<(string label, string value)> Facts(Release r)
        {
            bool album = CareerAlbums.IsAlbum(r);
            var sides = album ? new List<Recording>() : Songs(r).ToList();
            var weeks = album ? r.Album.WeeklyListens : sides[0].WeeklyListens;
            yield return ("listens all told", CareerRecords.AllTold(album ? r.Album.TotalListens : sides.Sum(s => s.TotalListens)));
            if (weeks.Count > 0) yield return ("in its best week", CareerText.Number(weeks.Max()));
            yield return ("fans won", CareerText.Number(album ? r.Album.FansWon : sides.Sum(s => s.FansWon)));
            if (!album)
            {
                yield return ("popularity now", CareerRecords.PopularityInWords(sides[0].SongKey));
                yield break;
            }

            var reviews = CareerApp.Career.AlbumStory(CareerApp.State, r.Id).Reviews;
            if (reviews.Count == 0) yield break;
            yield return ("of the papers liked it", CareerAlbums.Liked(reviews) + " of " + reviews.Count);
        }

        private static IEnumerable<Recording> Songs(Release r)
        {
            var ids = CareerAlbums.IsAlbum(r) ? r.Tracks : r.BSide == null ? new List<int> { r.ASide } : new List<int> { r.ASide, r.BSide.Value };
            return ids.Select(CareerRecords.Recording).Where(x => x != null);
        }

        /// <summary>The song that plays for it: a single's A-side, or what people know best on a longer record.</summary>
        private static Recording BestKnown(Release r) =>
            CareerAlbums.IsAlbum(r) ? Songs(r).OrderByDescending(x => CareerApp.Career.Popularity(CareerApp.State, x.SongKey)).FirstOrDefault() : CareerRecords.Recording(r.ASide);

        // ---- The years ----

        private void DrawRail()
        {
            // From the start of the year the first one came out to the end of this one.
            int first = _records[0].Date.Year, last = CareerApp.State.Today.Year;
            float At(GameDate date) =>
                RailInset + (Width - 2f * RailInset) * (date.Year - first + (date.Calendar.DayOfYear - 1) / 366f) / (last - first + 1);
            Ui.Box(_rail, "Line", CareerTheme.PanelEdge, 1.5f).rectTransform.Place(RailInset, 12f, Width - 2f * RailInset, 3f);

            int every = 1 + (last - first) / 15;
            float year = (Width - 2f * RailInset) / (last - first + 1);
            for (int y = first; y <= last; y++)
            {
                Ui.Box(_rail, "Year", CareerTheme.PanelEdge).rectTransform.Place(RailInset + (y - first) * year, 4f, 3f, 19f);
                if ((y - first) % every == 0)
                    Ui.Text(_rail, "YearName", "Year " + y.ToString(CultureInfo.InvariantCulture), CareerTheme.Small, CareerTheme.Muted)
                        .rectTransform.Place(RailInset + (y - first) * year, 27f, Mathf.Max(110f, year), 32f);
            }

            // The career's milestones over the line, gold, and festivals in the live colour; close ones don't pile up.
            float lastMark = -100f;
            var marks = CareerApp.State.Achievements.Earned.Select(a => (a.Date, Glyph.Milestone))
                .Concat(CareerApp.State.Inbox.Where(m => m.Kind == "milestone").Select(m => (m.Date, Glyph.Milestone)))
                .Concat(CareerApp.State.FestivalHistory.Select(f => (f.Date, Glyph.Festival)))
                .Where(m => m.Date.Year >= first && m.Date.Year <= last).OrderBy(m => m.Date.DaysSince(CareerApp.State.Today));
            foreach (var (date, glyph) in marks)
            {
                float x = At(date);
                if (x - lastMark < 18f) continue;
                CareerIcons.Draw(_rail, glyph, x - 11f, -26f, 22f);
                lastMark = x;
            }

            for (int i = 0; i < _records.Count; i++)
                if (i != _index) Mark(At(_records[i].Date), CareerAlbums.IsAlbum(_records[i]) ? 15f : 9f, CareerAlbums.IsAlbum(_records[i]) ? CareerTheme.Muted : CareerTheme.Line);
            Mark(At(Selected.Date), 25f, CareerTheme.SelectedEdge);
        }

        private void Mark(float x, float size, Color color) =>
            Ui.Box(_rail, "Mark", color, Mathf.Floor(size / 2f)).rectTransform.Place(x - size / 2f, 13.5f - size / 2f, size, size);
    }
}
