using System;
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
    /// <summary>The life of one recording: its listens week by week, what happened on the way, radio, promotion and gigs.</summary>
    public sealed class SongPageScreen : CareerScreen
    {
        private const float CardHeight = 176f, ChartHeight = 400f, ScrollStep = 150f, Pad = 30f;
        private const int RecentWeeks = 26, LastGigs = 5;

        /// <summary>Something that happened to the song. The ones worth finding on the chart have a number.</summary>
        private sealed class Event
        {
            public int Week;
            public bool Marked;
            public int Number;
            public string Text;
        }

        private readonly int _recordingId;
        private bool _recent;
        private float _scroll, _height;
        private RectTransform _view, _content, _bar;
        private CareerMedia _media;

        public override CareerTab Tab => CareerTab.Records;
        public override string Eyebrow => "Records · Song page";

        public SongPageScreen(int recordingId) => _recordingId = recordingId;

        private Recording Recording => CareerRecords.Recording(_recordingId);

        private static bool CanChangeDate(Recording r)
        {
            var single = CareerRecords.Single(r);
            return single != null && single.Date > CareerApp.State.Today && !CareerApp.Career.ReleaseLocked(CareerApp.State, single.Id);
        }

        protected override void Build(RectTransform body)
        {
            _media = new CareerMedia();
            _view = Ui.Rect(body, "View").Fill();
            _view.gameObject.AddComponent<RectMask2D>();
            _view.gameObject.AddComponent<Image>().color = Color.clear;
            _view.gameObject.AddComponent<CareerScroll>().Scrolled = lines => Scroll(-lines * ScrollStep);
            _content = Ui.Rect(_view, "Content");
            _bar = Ui.Box(_view, "ScrollBar", CareerTheme.PanelEdge, 3f).rectTransform;

            var r = Recording;
            bool isOut = CareerRecords.IsOut(r);
            float width = CareerTheme.Width - 2f * CareerTheme.Margin - 20f;
            BuildCard(r, width);
            float y = CardHeight + CareerTheme.Gap;
            var events = isOut ? Events(r) : new List<Event>();
            if (isOut) y = BuildChart(r, width, y, events);

            float half = (width - 2f * CareerTheme.Gap) / 2f;
            var left = new CareerStack(_content, 4f, y, half);
            var right = new CareerStack(_content, half + 2f * CareerTheme.Gap, y, half);
            BuildEvents(left, half, events);
            BuildRadio(left, r);
            BuildPromotion(left, r);
            BuildLive(right, r);
            BuildInbox(right, r);

            _height = Mathf.Max(left.Y, right.Y) + 10f;
            _content.Place(0f, 0f, width, _height);
            Scroll(0f);
        }

        public override void Detach()
        {
            _media?.Dispose();
            _media = null;
            base.Detach();
        }

        // ---- The top ----

        private void BuildCard(Recording r, float width)
        {
            var card = Ui.Panel(_content, "Card").Place(0f, 0f, width, CardHeight);
            const float art = CardHeight - 48f, x = 24f + art + 28f, factsWidth = 620f;
            Ui.Box(card, "ArtFrame", CareerTheme.PanelEdge, 8f).rectTransform.Place(24f, 24f, art, art);
            var image = Ui.Rect(card, "Art").gameObject.AddComponent<RawImage>();
            image.raycastTarget = false;
            image.rectTransform.Place(24f, 24f, art, art);
            _media.ShowArt(CareerApp.Song(r.SongKey), image);

            bool isOut = CareerRecords.IsOut(r);
            float textWidth = width - x - factsWidth - 60f;
            var other = CareerRecords.OtherSide(r);
            string kind = CareerRecords.Single(r) == null ? "Recording" : CareerRecords.IsBSide(r) ? "B-side of " + CareerRecords.Song(other).Title : "Single";
            string when = r.ReleasedOn == null ? "no date yet" : (isOut ? "out " : "comes out ") + CareerApp.ShortDate(r.ReleasedOn.Value) + ", Year " + r.ReleasedOn.Value.Year;
            Ui.Text(card, "Kind", kind + " · " + when, CareerTheme.EyebrowStyle, CareerTheme.Muted).rectTransform.Place(x, 22f, textWidth, 30f);
            Ui.Text(card, "Title", CareerRecords.Song(r).Title, CareerTheme.PanelTitle, CareerTheme.Bright).rectTransform.Place(x, 46f, textWidth, 72f);
            string fans = Words.StandingWords(CareerApp.Career.Standing(CareerApp.State, r.SongKey));
            string popularity = CareerRecords.Popularity(r.SongKey);
            popularity = popularity == "-" ? "Nobody knows it yet" : "Popularity: " + popularity;
            Ui.Text(card, "Popularity", popularity + (fans == null ? "" : ". Among the fans: " + fans), CareerTheme.Body, CareerTheme.Pink)
                .rectTransform.Place(x, 116f, textWidth, 36f);

            var facts = new CareerStack(card, width - factsWidth - 30f, 22f, factsWidth);
            if (isOut)
            {
                facts.Fact("This week", CareerRecords.ThisWeek(r), CareerRecords.TrendColor(r));
                facts.Fact("All told", CareerRecords.AllTold(r));
                facts.Fact("Fans won", CareerRecords.FansWon(r));
                return;
            }

            if (r.ReleasedOn != null) facts.Fact("Comes out", CareerRecords.InDays(r.ReleasedOn.Value));
            facts.Fact("Recorded", CareerApp.ShortDate(r.RecordedOn) + ", " + CareerRecords.Studio(r.Studio).ToLowerInvariant());
            facts.Fact("The take", CareerRecords.Take(r));
        }

        private float BuildChart(Recording r, float width, float y, List<Event> events)
        {
            var panel = Ui.Panel(_content, "Chart");
            if (r.WeeklyListens.Count == 0)
            {
                panel.Place(0f, y, width, 110f);
                Ui.Text(panel, "Empty", "The first week's listens are counted on Monday.", CareerTheme.Body, CareerTheme.Text).rectTransform.Place(Pad, 36f, width - 2f * Pad, 40f);
                return y + 110f + CareerTheme.Gap;
            }

            panel.Place(0f, y, width, ChartHeight);
            Ui.Text(panel, "Name", "Weekly listens", CareerTheme.EyebrowStyle, CareerTheme.Muted).rectTransform.Place(Pad, 18f, 500f, 30f);
            string range = _recent ? "The last " + RecentWeeks + " weeks" : "Its whole life";
            Ui.Text(panel, "Range", range, CareerTheme.EyebrowStyle, CareerTheme.Muted, TextAlignmentOptions.TopRight).rectTransform.Place(width - 700f - Pad, 18f, 700f, 30f);
            var area = Ui.Rect(panel, "Area").Place(Pad, 46f, width - 2f * Pad, ChartHeight - 56f);
            CareerChart.Full(area, r, width - 2f * Pad, ChartHeight - 56f, _recent ? RecentWeeks : 0, events.Where(e => e.Marked).Select(e => (e.Week, e.Number)).ToList());
            return y + ChartHeight + CareerTheme.Gap;
        }

        // ---- Along the way ----

        private static List<Event> Events(Recording r)
        {
            var events = new List<Event>();
            void Add(int week, bool marked, string text) => events.Add(new Event { Week = week, Marked = marked, Text = text });
            foreach (var m in r.Moments)
            {
                var gig = m.GigId == null ? null : CareerApp.State.Gigs.FirstOrDefault(g => g.Id == m.GigId);
                string venue = gig == null ? null : CareerApp.World.City.Venue(gig.VenueId)?.Name;
                string at = venue == null ? "" : ": " + venue;
                switch (m.Kind)
                {
                    case RecordingMomentKind.Spark:
                        Add(m.Week, true, "Word got round the " + CareerRecords.Scene(m.SceneId) + " scene");
                        break;
                    case RecordingMomentKind.RadioAdded:
                        bool asked = CareerRecords.Airplay(r).FirstOrDefault(a => a.SceneId == m.SceneId)?.Pitched ?? true;
                        Add(m.Week, false, "On the " + CareerRecords.Scene(m.SceneId) + " station" + (asked ? "" : ", and nobody asked them to"));
                        break;
                    case RecordingMomentKind.RadioDropped:
                        Add(m.Week, false, "Off the " + CareerRecords.Scene(m.SceneId) + " station");
                        break;
                    case RecordingMomentKind.FirstLivePlay:
                        Add(m.Week, true, "First played live since it came out" + at);
                        break;
                    case RecordingMomentKind.SungBack:
                        Add(m.Week, true, "The first crowd to sing it back" + at);
                        break;
                    case RecordingMomentKind.NewPeak when m.Week != r.PeakWeek:
                        Add(m.Week, false, "Its best week up to then");
                        break;
                }
            }

            // A song that's still climbing has its best week every week, so the peak only counts once it's past.
            if (r.PeakWeek > 0 && r.PeakWeek < r.WeeklyListens.Count) Add(r.PeakWeek, true, "Its best week: " + CareerText.Number(r.PeakListens) + " listens");

            events = events.OrderBy(e => e.Week).ToList();
            int number = 0;
            foreach (var e in events.Where(e => e.Marked)) e.Number = ++number;
            return events;
        }

        private void BuildEvents(CareerStack stack, float width, List<Event> events)
        {
            if (events.Count == 0) return;
            const float x = 4f, numbers = 40f, weeks = 120f;
            stack.Eyebrow("Along the way", CareerTheme.Pink);
            foreach (var e in events)
            {
                if (e.Marked) Ui.Text(_content, "Number", e.Number.ToString(), new TextStyle("Barlow-Bold", 25f), CareerTheme.Amber).rectTransform.Place(x, stack.Y + 1f, numbers, 34f);
                Ui.Text(_content, "Week", "Week " + e.Week, CareerTheme.Body, CareerTheme.Muted).rectTransform.Place(x + numbers, stack.Y, weeks, 36f);
                var line = Ui.Text(_content, "Event", e.Text, CareerTheme.Body, CareerTheme.Text, TextAlignmentOptions.TopLeft, true);
                float textWidth = width - numbers - weeks, height = Ui.HeightOf(line, textWidth) + 2f;
                line.rectTransform.Place(x + numbers + weeks, stack.Y, textWidth, height);
                stack.Space(height + 9f);
            }

            stack.Space(18f);
        }

        // ---- The rest ----

        private static void BuildRadio(CareerStack stack, Recording r)
        {
            var airplay = CareerRecords.Airplay(r).OrderBy(a => a.AddedOn).ToList();
            if (airplay.Count == 0) return;
            stack.Eyebrow("Radio", CareerTheme.Pink);
            foreach (var air in airplay)
            {
                string how = air.OnAir ? "on now, week " + air.Weeks : CareerApp.Count(air.Weeks, "week") + ", until " + Short(air.DroppedOn.Value);
                stack.Fact(CareerApp.World.Scene(air.SceneId).Name + " station", how, air.OnAir ? CareerTheme.Green : (Color?) null);
            }

            stack.Space(18f);
        }

        private static void BuildPromotion(CareerStack stack, Recording r)
        {
            var promotions = CareerRecords.Promotions(r).OrderBy(p => p.Start).ToList();
            if (promotions.Count == 0) return;
            stack.Eyebrow("Promotion", CareerTheme.Pink);
            foreach (var p in promotions)
            {
                string when = r.ReleasedOn == null ? "waiting for a date" : p.Start > CareerApp.State.Today ? "from " + Short(p.Start)
                    : CareerRecords.IsRunning(p) ? CareerRecords.WeekOfRun(p) : Short(p.Start);
                stack.Fact(CareerRecords.Channel(p.Kind) + ", " + when, CareerApp.Money(p.Cost));
            }

            if (promotions.Count > 1) stack.Fact("Spent on it", CareerApp.Money(promotions.Sum(p => p.Cost)), CareerTheme.Bright);
            stack.Space(18f);
        }

        private static void BuildLive(CareerStack stack, Recording r)
        {
            var state = CareerApp.State;
            stack.Eyebrow("Live", CareerTheme.Pink);
            state.Reputation.TryGetValue(r.SongKey, out var reputation);
            int real = reputation?.TimesPlayedLive ?? 0, simulated = reputation?.TimesSimulated ?? 0;
            if (real + simulated == 0)
            {
                stack.Body("Nobody's heard it live yet.").Space(18f);
                return;
            }

            stack.Quote(Words.SongDescription(CareerApp.World, state, r.SongKey));
            stack.Fact("Played live", CareerText.Times(real + simulated) + (simulated == 0 ? "" : ", " + simulated + " simulated"));
            if (reputation.PeakCrowd > 0) stack.Fact("Biggest crowd", CareerText.Number(reputation.PeakCrowd));
            if (reputation.TimesSungBack > 0) stack.Fact("Sung back", CareerText.Times(reputation.TimesSungBack));
            foreach (var gig in state.Gigs.Where(g => CareerRecords.WasPlayed(g, r.SongKey)).Reverse().Take(LastGigs))
                stack.Fact(CareerApp.World.City.Venue(gig.VenueId)?.Name ?? "A gig", Short(gig.Date));
            stack.Space(18f);
        }

        private static void BuildInbox(CareerStack stack, Recording r)
        {
            var messages = CareerApp.State.Inbox.Where(m => m.RecordingId == r.Id).OrderByDescending(m => m.Date).ThenByDescending(m => m.Id).ToList();
            if (messages.Count == 0) return;
            stack.Eyebrow("From the inbox", CareerTheme.Pink);
            foreach (var m in messages) stack.Small(Short(m.Date)).Heading(m.Title).Body(m.Body).Space(8f);
        }

        private static string Short(GameDate date)
        {
            string day = date.Calendar.ToString("d MMM", CultureInfo.InvariantCulture);
            return date.Year == CareerApp.State.Today.Year ? day : day + ", Year " + date.Year;
        }

        // ---- Buttons and scrolling ----

        public override IEnumerable<CareerButton> Buttons()
        {
            var r = Recording;
            if (CareerRecords.OtherSide(r) is Recording other) yield return new CareerButton(MenuAction.Green, "OtherSide", () => Host.Replace(new SongPageScreen(other.Id)));
            if (r.ReleasedOn == null) yield return new CareerButton(MenuAction.Yellow, "ChooseDate", () => Host.Go(ReleaseDateScreen.ForRecording(r.Id)));
            else if (CanChangeDate(r)) yield return new CareerButton(MenuAction.Yellow, "ChangeDate", () => Host.Go(ReleaseDateScreen.ToMove(CareerRecords.Single(r))));
            else if (r.WeeklyListens.Count > RecentWeeks) yield return new CareerButton(MenuAction.Yellow, _recent ? "WholeLife" : "LastWeeks", ChangeRange);
            if (r.ReleasedOn != null) yield return new CareerButton(MenuAction.Blue, "Promote", () => Host.Go(new PromoteScreen(r.Id)));
            yield return new CareerButton(MenuAction.Orange, _media?.Playing != null ? "StopPreview" : "Preview", () => _media.Toggle(CareerApp.Song(r.SongKey)));
        }

        private void ChangeRange()
        {
            _recent = !_recent;
            Redraw();
        }

        public override void Move(int step, bool repeat) => Scroll(step * ScrollStep);

        /// <summary>The view's height is only final once the canvas has been laid out.</summary>
        public override void Tick()
        {
            if (_view != null) Scroll(0f);
        }

        private void Scroll(float amount)
        {
            float height = _view.rect.height, most = Mathf.Max(0f, _height - height);
            if (height > 0f) _scroll = Mathf.Clamp(_scroll + amount, 0f, most);
            _content.anchoredPosition = new Vector2(0f, _scroll);
            bool scrolls = most > 1f && height > 0f;
            _bar.gameObject.SetActive(scrolls);
            if (!scrolls) return;
            float size = Mathf.Max(40f, height * height / _height);
            _bar.Place(_view.rect.width - 8f, (height - size) * _scroll / most, 6f, size);
        }
    }
}
