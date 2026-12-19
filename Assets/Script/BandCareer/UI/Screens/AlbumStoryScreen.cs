using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BandCareer.Sim;
using TMPro;
using UnityEngine;
using YARG.Core.Input;

namespace BandCareer.Game.UI
{
    /// <summary>The life of an EP or album: its listens week by week, and everything that's happened to it, in order.</summary>
    public sealed class AlbumStoryScreen : CareerScreen
    {
        private const float CardHeight = 200f, ChartHeight = 380f, Pad = 30f;
        private const int RecentWeeks = 26, MostReviews = 3;

        private readonly int _releaseId;
        private bool _recent;
        private CareerPage _page;

        public override CareerTab Tab => CareerTab.Records;
        public override string Eyebrow => "Records · The story so far";

        public AlbumStoryScreen(int releaseId) => _releaseId = releaseId;

        private Release Release => CareerAlbums.Release(_releaseId);
        private Era Era => CareerApp.State.Identity.Eras.FirstOrDefault(e => e.Releases.Contains(_releaseId) || e.Departures.Contains(_releaseId));

        /// <summary>The ones worth finding on the chart have a number there.</summary>
        private static bool IsMarked(AlbumStoryEventKind kind) =>
            kind == AlbumStoryEventKind.Championed || kind == AlbumStoryEventKind.Peak || kind == AlbumStoryEventKind.SurpriseFavourite
            || kind == AlbumStoryEventKind.LaterSingle || kind == AlbumStoryEventKind.Rediscovered || kind == AlbumStoryEventKind.Reassessed;

        protected override void Build(RectTransform body)
        {
            _page = new CareerPage(body, _page);
            const float width = CareerPage.Width;
            var content = _page.Content;
            var story = CareerApp.Career.AlbumStory(CareerApp.State, _releaseId);

            var card = Ui.Panel(content, "Card").Place(0f, 0f, width, CardHeight);
            const float cover = CardHeight - 40f, x = 20f + cover + 32f;
            CareerBackdrop.Glow(CareerAlbums.Cover(card, 20f, 20f, cover, Release));
            float text = width - x - Pad;
            string order = CareerApp.State.Releases.Count(r => r.Kind == Release.Kind && r.Date < Release.Date) == 0 ? "The band's first " + (Release.Kind == ReleaseKind.EP ? "EP" : "album") : CareerAlbums.Kind(Release.Kind);
            Ui.Text(card, "Kind", order + " · " + CareerAlbums.Size(story.Tracks.Count, story.Minutes) + " · out " + CareerText.DateAndYear(Release.Date), CareerTheme.EyebrowStyle, CareerTheme.Muted)
                .rectTransform.Place(x, 22f, text, 30f);
            Ui.Text(card, "Title", story.Title, CareerTheme.PanelTitle, CareerTheme.Bright).rectTransform.Place(x, 46f, text, 68f);
            Ui.Text(card, "Now", story.SeenNow, CareerTheme.Quote, CareerTheme.Pink).rectTransform.Place(x, 114f, text, 40f);
            Ui.Text(card, "Era", story.EraWords ?? "", CareerTheme.Small, CareerTheme.Text).rectTransform.Place(x, 154f, text, 34f);

            // Events from before it came out have no week on the chart.
            var marks = new List<(int week, int number)>();
            var numbers = new Dictionary<AlbumStoryEvent, int>();
            foreach (var e in story.Events.Where(e => IsMarked(e.Kind) && e.Date >= Release.Date))
            {
                numbers[e] = numbers.Count + 1;
                marks.Add((CareerRecords.WeekOf(Release.Date, e.Date), numbers[e]));
            }

            float y = BuildChart(content, width, CardHeight + CareerTheme.Gap, marks);
            float half = (width - 2f * CareerTheme.Gap) / 2f;
            var left = new CareerStack(content, 4f, y, half);
            var right = new CareerStack(content, half + 2f * CareerTheme.Gap, y, half);
            BuildEvents(content, left, half, story, numbers);
            BuildPromotion(right);
            BuildInbox(right);
            _page.Finish(Mathf.Max(left.Y, right.Y));
        }

        private float BuildChart(RectTransform content, float width, float y, IReadOnlyList<(int week, int number)> marks)
        {
            var panel = Ui.Panel(content, "Chart");
            if (Release.Album == null || Release.Album.WeeklyListens.Count == 0)
            {
                panel.Place(0f, y, width, 110f);
                Ui.Text(panel, "Empty", "The first week's listens are counted on Monday.", CareerTheme.Body, CareerTheme.Text).rectTransform.Place(Pad, 36f, width - 2f * Pad, 40f);
                return y + 110f + CareerTheme.Gap;
            }

            panel.Place(0f, y, width, ChartHeight);
            Ui.Text(panel, "Name", "Listens to the record, a week", CareerTheme.EyebrowStyle, CareerTheme.Muted).rectTransform.Place(Pad, 18f, 700f, 30f);
            Ui.Text(panel, "Range", _recent ? "The last " + RecentWeeks + " weeks" : "Its whole life", CareerTheme.EyebrowStyle, CareerTheme.Muted, TextAlignmentOptions.TopRight)
                .rectTransform.Place(width - 700f - Pad, 18f, 700f, 30f);
            var area = Ui.Rect(panel, "Area").Place(Pad, 46f, width - 2f * Pad, ChartHeight - 56f);
            CareerChart.Full(area, Release, width - 2f * Pad, ChartHeight - 56f, _recent ? RecentWeeks : 0, marks);
            return y + ChartHeight + CareerTheme.Gap;
        }

        private void BuildEvents(RectTransform content, CareerStack stack, float width, AlbumStory story, Dictionary<AlbumStoryEvent, int> numbers)
        {
            const float x = 4f, numberWidth = 40f, date = 170f;
            stack.Eyebrow("What happened", CareerTheme.Pink);
            var summed = new HashSet<GameDate>();
            foreach (var e in story.Events)
            {
                if (e.Kind == AlbumStoryEventKind.Review && story.Reviews.Count(r => r.Date == e.Date) > MostReviews)
                {
                    // The whole press at once: one line here, every review on the record's page.
                    if (!summed.Add(e.Date)) continue;
                    Row(e.Date, Reviews(story.Reviews.Where(r => r.Date == e.Date).ToList()), 0, e);
                    continue;
                }

                var review = e.Kind == AlbumStoryEventKind.Review ? story.Reviews.FirstOrDefault(r => r.PublicationId == e.PublicationId) : null;
                string text = review == null ? e.Text : review.Name + ": “" + review.Line + "”";
                numbers.TryGetValue(e, out int number);
                Row(e.Date, text, number, e);
            }

            stack.Space(18f);

            void Row(GameDate when, string text, int n, AlbumStoryEvent about)
            {
                if (n > 0)
                    Ui.Text(content, "Number", n.ToString(), new TextStyle("Barlow-Bold", 25f), CareerTheme.Amber).rectTransform.Place(x, stack.Y + 1f, numberWidth, 34f);
                Ui.Text(content, "Date", Short(when), CareerTheme.Small, CareerTheme.Muted).rectTransform.Place(x + numberWidth, stack.Y + 2f, date - 10f, 34f);
                var line = Ui.Text(content, "Event", text, CareerTheme.Body, CareerTheme.Text, TextAlignmentOptions.TopLeft, true);
                float textWidth = width - numberWidth - date, height = Ui.HeightOf(line, textWidth) + 2f;
                line.rectTransform.Place(x + numberWidth + date, stack.Y, textWidth, height);
                var (label, open) = LinkOf(about);
                if (label != null) _page.AddLink(x, stack.Y, width, height, label, open);
                stack.Space(height + 9f);
            }
        }

        /// <summary>Where a line of the story leads: the song, the review or the eras it's about.</summary>
        private (string label, System.Action open) LinkOf(AlbumStoryEvent e)
        {
            if (e.PublicationId != null && (e.Kind == AlbumStoryEventKind.Review || e.Kind == AlbumStoryEventKind.Championed || e.Kind == AlbumStoryEventKind.Soured))
                return ("SeeReview", () => Host.Go(new AlbumPageScreen(_releaseId).OnReview(e.PublicationId)));
            if (e.Kind == AlbumStoryEventKind.EraRecognised) return ("SeeEras", () => Host.Go(new ErasScreen()));
            int? song = e.RecordingId ?? (e.SingleId == null ? null : CareerAlbums.Release(e.SingleId.Value)?.ASide);
            return song == null ? ((string, System.Action)) (null, null) : ("SongPage", () => Host.Go(new SongPageScreen(song.Value)));
        }

        /// <summary>"15 reviews: 2 loved it, 8 liked it and 5 were mixed."</summary>
        private static string Reviews(IReadOnlyList<ReviewView> reviews)
        {
            var parts = reviews.GroupBy(r => r.Band).OrderBy(g => g.Key).Select(g => g.Count() + " " + CareerAlbums.VerdictOf(g.Key, g.Count())).ToList();
            return CareerApp.Count(reviews.Count, "review") + ": " + CareerText.List(parts) + ".";
        }

        private void BuildPromotion(CareerStack stack)
        {
            var promotions = CareerAlbums.Promotions(Release).OrderBy(p => p.Start).ToList();
            if (promotions.Count == 0) return;
            stack.Eyebrow("Promotion", CareerTheme.Pink);
            foreach (var p in promotions)
                stack.Fact(CareerRecords.Channel(p.Kind) + ", " + (p.Start > CareerApp.State.Today ? "from " + Short(p.Start) : CareerRecords.IsRunning(p) ? CareerRecords.WeekOfRun(p) : Short(p.Start)), CareerApp.Money(p.Cost));
            stack.Space(18f);
        }

        private void BuildInbox(CareerStack stack)
        {
            var messages = CareerApp.State.Inbox.Where(m => m.ReleaseId == _releaseId).OrderByDescending(m => m.Date).ThenByDescending(m => m.Id).ToList();
            if (messages.Count == 0) return;
            stack.Eyebrow("From the inbox", CareerTheme.Pink);
            foreach (var m in messages) stack.Small(Short(m.Date)).Heading(m.Title).Body(m.Body).Names(m.Title + " " + m.Body).Space(8f);
        }

        private static string Short(GameDate date) =>
            date.Calendar.ToString("d MMM", CultureInfo.InvariantCulture) + (date.Year == CareerApp.State.Today.Year ? "" : ", Year " + date.Year);

        // ---- Buttons ----

        public override IEnumerable<CareerButton> Buttons()
        {
            if (_page?.LinkLabel != null) yield return new CareerButton(MenuAction.Green, _page.LinkLabel, _page.OpenLink);
            if (Release.Album != null && Release.Album.WeeklyListens.Count > RecentWeeks)
                yield return new CareerButton(MenuAction.Orange, _recent ? "WholeLife" : "LastWeeks", ChangeRange);
            if (Era != null) yield return new CareerButton(MenuAction.Yellow, "RenameEra", () => ErasScreen.Rename(Host, Era));
            yield return new CareerButton(MenuAction.Blue, "Promote", () => Host.Go(PromoteScreen.ForRecord(_releaseId)));
        }

        private void ChangeRange()
        {
            _recent = !_recent;
            Redraw();
        }

        public override void Move(int step, bool repeat) => _page.Move(step);
        public override void Tick() => _page?.Tick();
    }
}
