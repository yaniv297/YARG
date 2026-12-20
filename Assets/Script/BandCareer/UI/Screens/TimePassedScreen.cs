using System.Collections.Generic;
using System.Linq;
using BandCareer.Sim;
using UnityEngine;
using YARG.Core.Input;

namespace BandCareer.Game.UI
{
    /// <summary>The days that have just gone by, one after the other, and then what happened on them. Time has already moved; this shows it.</summary>
    public sealed class TimePassedScreen : CareerScreen
    {
        private const float DayTime = 0.22f, BoxWidth = 212f, BoxHeight = 190f, Gap = 14f;
        private const float ListensWidth = 820f, RowHeight = 40f;
        private const int RowsPerColumn = 9;

        private readonly CareerState _before;
        private readonly ContinueResult _result;
        private readonly BigStory _story;
        private readonly Nudge _nudge;
        private float _startedAt = -1f;
        /// <summary>How long the days and their numbers stay up before what came in opens by itself.</summary>
        private const float PopAfter = 3f;
        private float _doneAt = -1f;
        private bool _popped;
        private int _shown = -1;

        public override string Title => _result.DaysAdvanced == 1 ? "A day goes by" : _result.DaysAdvanced + " days go by";
        public override string Eyebrow => CareerApp.State.BandName;

        public TimePassedScreen(CareerState before, ContinueResult result)
        {
            _before = before;
            _result = result;
            _story = CareerBigNews.Since(before);
            // Not on the night of a gig: the gig is the thing to do.
            // Nor when somebody's waiting on an answer: that's the thing to do.
            _nudge = result.BookingId == null && OfferScreen.Waiting.Count == 0 && RoadOfferScreen.Waiting.Count == 0 ? CareerNudges.Pick() : null;
        }

        private bool Done => _shown >= _result.DaysAdvanced;

        protected override void Build(RectTransform body)
        {
            if (_startedAt < 0f) _startedAt = Time.unscaledTime;
            float width = CareerTheme.Width - 2f * CareerTheme.Margin;
            int days = _result.DaysAdvanced + 1;
            float x = (width - days * BoxWidth - (days - 1) * Gap) / 2f;
            for (int i = 0; i < days; i++)
            {
                var date = _before.Today.AddDays(i);
                bool now = i == Mathf.Max(0, _shown), past = i < _shown;
                var box = Ui.Box(body, "Day", now ? CareerTheme.Selected : CareerTheme.Panel, 12f).rectTransform;
                box.Place(x + i * (BoxWidth + Gap), 10f, BoxWidth, BoxHeight);
                Ui.Outline(box, "Edge", now ? CareerTheme.SelectedEdge : CareerTheme.PanelEdge, 12f).rectTransform.Fill();
                var ink = now ? CareerTheme.Bright : past ? CareerTheme.Muted : CareerTheme.Text;
                var calendar = date.Calendar;
                var culture = System.Globalization.CultureInfo.InvariantCulture;
                Ui.Text(box, "Weekday", calendar.ToString("dddd", culture), CareerTheme.Small, ink, TMPro.TextAlignmentOptions.Center).rectTransform.Place(0f, 18f, BoxWidth, 34f);
                Ui.Text(box, "Number", calendar.Day.ToString(culture), new TextStyle("Barlow-Bold", 72f), ink, TMPro.TextAlignmentOptions.Center).rectTransform.Place(0f, 44f, BoxWidth, 104f);
                Ui.Text(box, "Month", calendar.ToString("MMMM", culture), CareerTheme.Small, ink, TMPro.TextAlignmentOptions.Center).rectTransform.Place(0f, 140f, BoxWidth, 34f);
            }

            if (!Done) return;
            var songs = Listens();
            float newsWidth = songs.Count > 0 ? width - ListensWidth - Gap : width;
            BuildNews(Ui.Panel(body, "News").Column(0f, newsWidth, BoxHeight + 40f), newsWidth);
            if (songs.Count > 0) BuildListens(Ui.Panel(body, "Listens").Column(newsWidth + Gap, ListensWidth, BoxHeight + 40f), songs);
        }

        private void BuildNews(RectTransform panel, float width)
        {
            var state = CareerApp.State;
            var stack = new CareerStack(panel, 42f, 32f, width - 84f);
            var gig = state.Bookings.FirstOrDefault(b => b.Id == _result.BookingId);
            if (gig != null) stack.Eyebrow("Tonight", CareerTheme.Pink).Title(CareerText.WhereName(gig));
            else stack.Eyebrow(CareerApp.LongDate(state.Today), CareerTheme.Pink).Title(News.Count > 0 ? "What happened" : "Nothing much happened");

            int room = _nudge == null ? 4 : 2; // the idea takes two headlines' room
            foreach (var m in News.Take(room)) stack.Heading(m.Title).Names(m.Title);
            if (News.Count > room) stack.Small("and " + (News.Count - room) + " more in the inbox");
            stack.Space(10f);

            int money = state.Funds - _before.Funds, fans = CareerFans.Total(state) - CareerFans.Total(_before);
            Big(panel, 42f, stack.Y, "Money", CareerApp.Money(state.Funds), money == 0 ? null : CareerMoney.Signed(money), money > 0);
            Big(panel, 42f + (width - 84f) / 2f, stack.Y, "Fans", CareerFans.Count(CareerFans.Total(state)), fans == 0 ? null : (fans > 0 ? "+" : "") + fans, fans > 0);
            stack.Space(130f);
            if (!state.Bookings.Any(b => b.Status == BookingStatus.Booked && b.Date >= state.Today)) stack.Fact("Gigs", "None booked");

            if (_nudge == null) return;
            stack.Space(14f).Eyebrow("An idea", CareerTheme.Pink).Body(_nudge.Text, CareerTheme.Bright);
            CareerNudges.Said(_nudge);
        }

        private static void Big(RectTransform panel, float x, float y, string label, string value, string change, bool up)
        {
            Ui.Text(panel, "Label", label, CareerTheme.EyebrowStyle, CareerTheme.Muted).rectTransform.Place(x, y, 300f, 28f);
            var text = Ui.Text(panel, "Value", value, new TextStyle("Barlow-Bold", 64f), CareerTheme.Title);
            float width = Ui.WidthOf(text) + 8f;
            text.rectTransform.Place(x, y + 28f, width, 78f);
            if (change != null)
                Ui.Text(panel, "Change", change, CareerTheme.Heading, up ? CareerTheme.Green : CareerTheme.Amber).rectTransform.Place(x + width + 12f, y + 62f, 200f, 40f);
        }

        /// <summary>Every song that's out and its plays in the last weekly count, on its own and as part of a record; most played first.</summary>
        private static List<(string Title, long Plays)> Listens()
        {
            var state = CareerApp.State;
            return state.Recordings.Where(CareerRecords.IsOut).GroupBy(r => r.SongKey)
                .Select(g => (Title: CareerRecords.Song(g.First()).Title, Plays: g.Sum(r => CareerApp.Career.SongPlays(state, r.Id, 1))))
                .OrderByDescending(s => s.Plays).ThenBy(s => s.Title).ToList();
        }

        /// <summary>The total, then a line a song, in two columns when one won't hold them.</summary>
        private void BuildListens(RectTransform panel, List<(string Title, long Plays)> songs)
        {
            // Listens are counted on Mondays: without one in these days the numbers are still the week before's.
            bool counted = Enumerable.Range(1, _result.DaysAdvanced).Any(i => _before.Today.AddDays(i).Calendar.DayOfWeek == System.DayOfWeek.Monday);
            float width = ListensWidth - 84f;
            var stack = new CareerStack(panel, 42f, 32f, width);
            stack.Eyebrow(counted ? "Listens this week" : "Listens last week", CareerTheme.Pink).Title(CareerText.Number((int) songs.Sum(s => s.Plays)));

            bool two = songs.Count > RowsPerColumn;
            float columnWidth = two ? (width - 40f) / 2f : width;
            int room = two ? RowsPerColumn * 2 : RowsPerColumn;
            int shown = songs.Count > room ? room - 1 : songs.Count; // the last place says how many more there are
            for (int i = 0; i < shown; i++)
            {
                float x = 42f + i / RowsPerColumn * (columnWidth + 40f), y = stack.Y + i % RowsPerColumn * RowHeight;
                var title = Ui.Text(panel, "Song", songs[i].Title, CareerTheme.Body, CareerTheme.Text);
                title.overflowMode = TMPro.TextOverflowModes.Ellipsis;
                title.rectTransform.Place(x, y, columnWidth - 110f, 36f);
                Ui.Text(panel, "Plays", CareerText.Number((int) songs[i].Plays), CareerTheme.Body, CareerTheme.Bright, TMPro.TextAlignmentOptions.TopRight)
                    .rectTransform.Place(x + columnWidth - 100f, y, 100f, 36f);
            }

            if (shown < songs.Count)
                Ui.Text(panel, "More", "and " + (songs.Count - shown) + " more songs", CareerTheme.Small, CareerTheme.Muted)
                    .rectTransform.Place(42f + columnWidth + 40f, stack.Y + (RowsPerColumn - 1) * RowHeight, columnWidth, 36f);
        }

        /// <summary>The messages that came in on those days, newest first.</summary>
        private List<Message> News => CareerApp.State.Inbox.Where(m => m != null && _before.Inbox.All(o => o == null || o.Id != m.Id)).Reverse().ToList();

        /// <summary>A record that came out on one of those days, for the button that promotes it.</summary>
        private Release Out => CareerApp.State.Releases.FirstOrDefault(r => r.Date > _before.Today && r.Date <= CareerApp.State.Today);

        public override IEnumerable<CareerButton> Buttons()
        {
            if (!Done)
            {
                yield return new CareerButton(MenuAction.Green, "SkipAhead", () => { _startedAt = -1000f; });
                yield break;
            }

            yield return new CareerButton(MenuAction.Green, "CarryOn", Leave);
            if (Out is Release r)
                yield return new CareerButton(MenuAction.Blue, "Promote", () => Host.Replace(CareerAlbums.IsAlbum(r) ? PromoteScreen.ForRecord(r.Id) : new PromoteScreen(r.ASide)));
            if (OfferScreen.Waiting.FirstOrDefault() is Offer waiting)
                yield return new CareerButton(MenuAction.Orange, "AnswerOffer", () => { Host.Back(); Host.Go(new OfferScreen(waiting.Id)); });
            else if (RoadOfferScreen.Waiting.FirstOrDefault() is RoadOffer road)
                yield return new CareerButton(MenuAction.Orange, "AnswerOffer", () => { Host.Back(); Host.Go(new RoadOfferScreen(road.Id)); });
            else if (_nudge != null) yield return new CareerButton(MenuAction.Orange, _nudge.ButtonKey, () => { Host.Back(); _nudge.Open(Host); });
            if (News.Count > 0) yield return new CareerButton(MenuAction.Yellow, "ReadInbox", () => Host.Replace(new InboxScreen()));
            if (_result.Reason == StopReason.WeekPassed) yield return new CareerButton(MenuAction.Start, "AnotherWeek", Host.ContinueTime);
        }

        public override void Back() => Leave();

        private void Leave()
        {
            // A new record comes first: it's the occasion.
            if (ReleaseDayScreen.After(_before, CareerApp.State) is int record) Host.Replace(new ReleaseDayScreen(record));
            else if (_story != null) Host.Replace(new BigNewsScreen(_story));
            // What needs an answer comes up by itself; otherwise the inbox, when anything came in.
            else if (OfferScreen.Waiting.FirstOrDefault() is Offer waiting) Host.Replace(new OfferScreen(waiting.Id));
            else if (RoadOfferScreen.Waiting.FirstOrDefault() is RoadOffer road) Host.Replace(new RoadOfferScreen(road.Id));
            else if (News.Count > 0) Host.Replace(new InboxScreen());
            else Host.Back();
        }

        public override void Tick()
        {
            if (_startedAt == -1f) return;
            int day = Mathf.Min(_result.DaysAdvanced, Mathf.FloorToInt((Time.unscaledTime - _startedAt) / DayTime));
            if (day == _shown)
            {
                if (!Done || _popped || (News.Count == 0 && OfferScreen.Waiting.Count == 0)) return;
                if (_doneAt < 0f) _doneAt = Time.unscaledTime;
                else if (Time.unscaledTime - _doneAt >= PopAfter)
                {
                    _popped = true;
                    Leave();
                }

                return;
            }

            _shown = day;
            Redraw();
        }
    }
}
