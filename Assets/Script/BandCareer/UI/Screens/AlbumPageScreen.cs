using System.Collections.Generic;
using System.Linq;
using BandCareer.Sim;
using TMPro;
using UnityEngine;
using YARG.Core.Input;

namespace BandCareer.Game.UI
{
    /// <summary>An EP or album: its cover and its sound, how it's going, its songs and what the papers said.</summary>
    public sealed class AlbumPageScreen : CareerScreen
    {
        private const float CardHeight = 252f;
        private const int SmallChartWeeks = 26;
        private const string RecordKey = "record";

        private readonly int _releaseId;
        private string _selected;
        private AlbumStory _story;
        private CareerList _list;
        private RectTransform _detail;
        private CareerMedia _media;

        public override CareerTab Tab => CareerTab.Records;
        public override string Eyebrow => "Records · " + CareerAlbums.Kind(Release.Kind);

        public AlbumPageScreen(int releaseId) => _releaseId = releaseId;
        public int ReleaseId => _releaseId;

        /// <summary>Opens on one paper's review.</summary>
        public AlbumPageScreen OnReview(string publicationId)
        {
            _selected = ReviewKey(publicationId);
            return this;
        }

        private static string ReviewKey(string publicationId) => "review:" + publicationId;

        private Release Release => CareerAlbums.Release(_releaseId);
        private bool IsOut => Release.Date <= CareerApp.State.Today;
        private AlbumStoryTrack Track => _list?.Selected?.Data as AlbumStoryTrack;
        private ReviewView Review => _list?.Selected?.Data as ReviewView;

        protected override void Build(RectTransform body)
        {
            _media = new CareerMedia();
            _story = CareerApp.Career.AlbumStory(CareerApp.State, _releaseId);
            BuildCard(body, CareerTheme.Width - 2f * CareerTheme.Margin);
            const float top = CardHeight + CareerTheme.Gap;
            _list = new CareerList(Ui.Rect(body, "List").Column(0f, CareerTheme.ListWidth, top));
            _detail = Ui.Rect(Ui.Panel(body, "Detail").Fill(CareerTheme.DetailX, top), "Content").Fill();

            var items = new List<ListItem>
            {
                new ListItem { Key = RecordKey, Title = "The record", Right = IsOut ? CareerRecords.Weekly(_story.WeeklyListens) : CareerRecords.InDays(Release.Date) },
                ListItem.Heading("Songs · " + _story.Tracks.Count, IsOut ? "Popularity" : null),
            };
            // 12-29: the bar is each song's size against the record's biggest, not progress to its next level (a song
            // just short of "Caught on" showed a fuller bar than one three times its size).
            double biggest = IsOut ? _story.Tracks.Select(t => CareerApp.Career.PeopleWhoCare(CareerApp.State, t.SongKey)).DefaultIfEmpty(0).Max() : 0;
            foreach (var t in _story.Tracks)
            {
                bool favourite = _story.SurpriseFavourite == t.RecordingId;
                items.Add(new ListItem
                {
                    Key = "track:" + t.RecordingId, Data = t, Title = CareerAlbums.Numbered(t.Number, t.Title), Right = IsOut ? CareerRecords.Popularity(t.SongKey) : CareerApp.Length(t.Minutes * 60),
                    Tag = favourite ? "People's pick" : SingleTag(t), TagColor = favourite ? CareerTheme.Gold : CareerTheme.RecordsColor,
                    // The record's shape: which songs carried it.
                    Meter = IsOut ? (biggest > 0 ? (float) (CareerApp.Career.PeopleWhoCare(CareerApp.State, t.SongKey) / biggest) : 0f) : (float?) null, MeterColor = CareerTheme.Cyan,
                });
            }

            if (_story.Reviews.Count > 0) items.Add(ListItem.Heading("Reviews · " + _story.Reviews.Count, CareerAlbums.Liked(_story.Reviews) + " liked it"));
            foreach (var r in _story.Reviews)
            {
                var (text, color) = CareerAlbums.Verdict(r.Band);
                items.Add(new ListItem { Key = ReviewKey(r.PublicationId), Data = r, Title = r.Name, Sub = r.Line, Tag = text, TagColor = color, Icon = Glyph.Press });
            }

            _list.SetItems(items, _selected);
            _list.SelectionChanged += ShowDetail;
            _list.Confirmed += Open;
            ShowDetail();
        }

        public override void Detach()
        {
            _media?.Dispose();
            _media = null;
            base.Detach();
        }

        private void BuildCard(RectTransform body, float width)
        {
            var card = Ui.Panel(body, "Card").Place(0f, 0f, width, CardHeight);
            const float cover = CardHeight - 40f, x = 20f + cover + 32f, factsWidth = 660f;
            CareerBackdrop.Glow(CareerAlbums.Cover(card, 20f, 20f, cover, Release));
            float text = width - x - factsWidth - 70f;
            string when = (IsOut ? "out " : "comes out ") + CareerText.DateAndYear(Release.Date);
            Ui.Text(card, "Kind", CareerAlbums.Kind(Release.Kind) + " · " + CareerAlbums.Size(_story.Tracks.Count, _story.Minutes) + " · " + when, CareerTheme.EyebrowStyle, CareerTheme.Muted)
                .rectTransform.Place(x, 20f, text, 30f);
            Ui.Text(card, "Title", _story.Title, CareerTheme.PanelTitle, CareerTheme.Bright).rectTransform.Place(x, 44f, text, 68f);
            if (_story.Sound != null)
                Ui.Text(card, "Sound", _story.Sound.Text, new TextStyle(CareerTheme.Quote.Font, 26f), CareerTheme.Title, TextAlignmentOptions.TopLeft, true).rectTransform.Place(x, 112f, text, 70f);
            bool heard = IsOut && _story.WeeklyListens.Count > 0;
            string place = string.Join(" ", new[] { _story.EraWords, heard ? _story.AttentionWords : null, _story.AcclaimWords }.Where(s => !string.IsNullOrEmpty(s)));
            Ui.Text(card, "Place", place, CareerTheme.Small, CareerTheme.Text, TextAlignmentOptions.TopLeft, true).rectTransform.Place(x, 182f, text, 62f);

            var facts = new CareerStack(card, width - factsWidth - 30f, 24f, factsWidth);
            if (!IsOut)
            {
                facts.Fact("Comes out", CareerRecords.InDays(Release.Date));
                return;
            }

            facts.Space(20f);
            RecordsScreen.Listens(facts, _story.WeeklyListens, _story.TotalListens, _story.FansWon);
            facts.Small("Listens to the record itself. Its songs count their own.");
        }

        private static string Capital(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);

        private static string SingleTag(AlbumStoryTrack t)
        {
            var r = CareerRecords.Recording(t.RecordingId);
            return CareerRecords.Single(r) == null ? null : CareerRecords.IsBSide(r) ? "B-side" : "Single";
        }

        // ---- Buttons ----

        public override IEnumerable<CareerButton> Buttons()
        {
            if (Track != null) yield return new CareerButton(MenuAction.Green, "SongPage", Open);
            else if (CareerApp.Career.CanHaveReleaseShow(CareerApp.State, _releaseId))
                yield return new CareerButton(MenuAction.Green, "ReleaseShow", () => Host.Go(new ReleaseShowScreen(_releaseId)));
            if (IsOut) yield return new CareerButton(MenuAction.Yellow, "AlbumStory", OpenStory);
            yield return new CareerButton(MenuAction.Blue, "Promote", () => Host.Go(PromoteScreen.ForRecord(_releaseId)));
            if (Track != null)
                yield return new CareerButton(MenuAction.Orange, _media?.Playing != null ? "StopPreview" : "Preview", () => _media.Toggle(CareerApp.Song(Track.SongKey)));
            else if (Release.ProjectId != null)
                yield return new CareerButton(MenuAction.Orange, "ChangeCover", () => Host.Go(new CoverScreen(Release.ProjectId.Value)));
        }

        public override void Move(int step, bool repeat) => _list.Move(step, repeat);
        public override void Tick()
        {
            _list?.Tick();
            if (_media?.Playing != null) _media.PlayOn(_list, _story.Tracks.Select(t => ("track:" + t.RecordingId, t.SongKey)).ToList());
        }

        private void OpenStory() => Host.Go(new AlbumStoryScreen(_releaseId));

        private void Open()
        {
            if (Track != null) Host.Visit(new SongPageScreen(Track.RecordingId), s => s.RecordingId == Track.RecordingId);
        }

        // ---- Detail ----

        private void ShowDetail()
        {
            _selected = _list.Selected?.Key;
            _media.Stop();
            Ui.Clear(_detail);
            var stack = new CareerStack(_detail, CareerTheme.PanelPadding, 30f, CareerTheme.DetailTextWidth);
            if (Track != null) ShowTrack(stack, Track);
            else if (Review != null) ShowReview(stack, Review);
            else if (IsOut) ShowRecord(stack);
            else ShowComing(stack);
        }

        private void ShowTrack(CareerStack stack, AlbumStoryTrack t)
        {
            var r = CareerRecords.Recording(t.RecordingId);
            SongCard.Draw(_detail, stack, _media, CareerRecords.Song(r), "Track " + t.Number, CareerTheme.Muted);
            if (_story.SurpriseFavourite == t.RecordingId) stack.Quote("Nobody saw it coming, and it's the one people play most.");
            if (CareerRecords.IsOut(r))
            {
                int arrow = CareerRecords.Arrow(r.WeeklyListens);
                stack.Figures(
                    (arrow < 0 ? Glyph.Down : arrow > 0 ? Glyph.Up : Glyph.Sound, r.WeeklyListens.Count == 0 ? "None" : CareerText.Number(r.WeeklyListens[r.WeeklyListens.Count - 1]), "Listens this week", CareerRecords.TrendColor(r)),
                    (Glyph.Record, CareerRecords.AllTold(r), "All told", CareerTheme.Bright),
                    (Glyph.Heart, CareerText.Number(t.Listeners), "Keep playing it", CareerTheme.FansColor));
                CareerRecords.Level(stack, t.SongKey);
            }

            var single = CareerRecords.Single(r);
            stack.Facts(
                (Glyph.Heart, CareerRecords.IsOut(r) && _story.SurpriseFavourite != t.RecordingId ? Capital(t.StandingWords) : null),
                (Glyph.Studio, CareerRecords.IsOut(r) ? null : "The take: " + CareerRecords.Take(r)),
                (Glyph.Gig, t.TimesPlayedLive == 0 ? "Not played live yet" : "Played live " + CareerText.Times(t.TimesPlayedLive).ToLowerInvariant()),
                (Glyph.Record, single == null ? null : (CareerRecords.IsBSide(r) ? "B-side, " : "Single, ") + (single.Date <= CareerApp.State.Today ? "out " : "comes out ") + CareerText.DateAndYear(single.Date)));
        }

        private void ShowReview(CareerStack stack, ReviewView r)
        {
            var (text, color) = CareerAlbums.Verdict(r.Band);
            stack.Eyebrow(char.ToUpperInvariant(r.Kind[0]) + r.Kind.Substring(1) + " · " + CareerText.DateAndYear(r.Date)).Title(r.Name).Heading(text, color).Space(6f);
            stack.Quote("“" + r.Line + "”");
            if (r.Late) stack.Small("They came to it late.");
            if (!CareerApp.State.Press.TryGetValue(r.PublicationId, out var memory)) return;
            stack.Space(8f);
            if (memory.Champion && memory.ChampionSince != null) stack.Fact("Behind the band since", CareerText.DateAndYear(memory.ChampionSince.Value));
            var others = memory.Reviews.Where(x => x.ReleaseId != _releaseId).Select(x => CareerAlbums.Release(x.ReleaseId)?.Title).Where(t => t != null).ToList();
            if (others.Count > 0) stack.Fact("Also reviewed", CareerText.List(others));
        }

        private void ShowRecord(CareerStack stack)
        {
            if (_story.WeeklyListens.Count > 0)
            {
                const float height = 96f;
                CareerChart.Small(_detail, _story.WeeklyListens, CareerTheme.PanelPadding, stack.Y, CareerTheme.DetailTextWidth, height, SmallChartWeeks);
                stack.Space(height + 10f).Small("Listens a week, the last " + SmallChartWeeks + " weeks").Space(8f);
                // Who tried it against who stayed: two lengths.
                int stayed = _story.Committed + _story.Core;
                if (_story.Tried > 0) stack.Bar("Tried it", CareerText.Number(_story.Tried), _story.Tried > 0 ? 1f : 0f, CareerTheme.Cyan);
                if (_story.Tried > 0) stack.Bar("Still playing it right through", CareerText.Number(stayed), _story.Tried <= 0 ? 0f : stayed / (float) _story.Tried, CareerTheme.FansColor);
            }

            // Spent against earned, on one scale.
            var money = CareerApp.Career.ReleaseMoney(CareerApp.State, _releaseId);
            float most = Mathf.Max(1, money.Cost, money.Earned);
            if (money.Cost > 0 || money.Earned > 0) stack.Bar("Spent on it", CareerApp.Money(money.Cost), money.Cost / most, CareerTheme.Red);
            if (money.Cost > 0 || money.Earned > 0) stack.Bar("Earned so far", CareerApp.Money(money.Earned), money.Earned / most, money.Earned >= money.Cost ? CareerTheme.Green : CareerTheme.MoneyColor);
            var live = _story.MostPlayedLive.Select(id => _story.Tracks.First(t => t.RecordingId == id).Title).ToList();
            stack.Facts(new[] { (Glyph.Gig, live.Count > 0 ? "Played live most: " + CareerText.List(live) : null) }
                .Concat(CareerAlbums.Promotions(Release).Where(CareerRecords.IsRunning).Select(p => (CareerRecords.IconOf(p.Kind), CareerRecords.Channel(p.Kind) + ", " + CareerRecords.WeekOfRun(p)))).ToArray());
            stack.Space(4f).Quote(_story.SeenNow);
        }

        private void ShowComing(CareerStack stack)
        {
            stack.Fact("Spent on it", CareerApp.Money(CareerApp.Career.ReleaseMoney(CareerApp.State, _releaseId).Cost));
            foreach (var r in Release.Tracks.Select(CareerRecords.Recording))
                if (CareerRecords.Single(r) is Release single && !CareerRecords.IsBSide(r))
                    stack.Fact("Single: " + single.Title, (single.Date <= CareerApp.State.Today ? "out " : "comes out ") + CareerText.DateAndYear(single.Date));
            foreach (var p in CareerAlbums.Promotions(Release)) stack.Fact(CareerRecords.Channel(p.Kind) + ", paid for", CareerApp.Money(p.Cost));
            stack.Space(8f).Small("The songs, the order and the date are settled.");
        }
    }
}
