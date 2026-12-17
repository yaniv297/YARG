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

        private readonly CareerState _before;
        private readonly ContinueResult _result;
        private readonly BigStory _story;
        private float _startedAt = -1f;
        private int _shown = -1;

        public override string Title => _result.DaysAdvanced == 1 ? "A day goes by" : _result.DaysAdvanced + " days go by";
        public override string Eyebrow => CareerApp.State.BandName;

        public TimePassedScreen(CareerState before, ContinueResult result)
        {
            _before = before;
            _result = result;
            _story = CareerBigNews.Since(before);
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

            if (Done) BuildNews(Ui.Panel(body, "News").Column(0f, width, BoxHeight + 40f), width);
        }

        private void BuildNews(RectTransform panel, float width)
        {
            var state = CareerApp.State;
            var stack = new CareerStack(panel, 42f, 32f, width - 84f);
            var gig = state.Bookings.FirstOrDefault(b => b.Id == _result.BookingId);
            if (gig != null) stack.Eyebrow("Tonight", CareerTheme.Pink).Title(CareerText.WhereName(gig));
            else stack.Eyebrow(CareerApp.LongDate(state.Today), CareerTheme.Pink).Title(News.Count > 0 ? "What happened" : "Nothing much happened");

            foreach (var m in News.Take(4)) stack.Heading(m.Title);
            if (News.Count > 4) stack.Small("and " + (News.Count - 4) + " more in the inbox");
            stack.Space(10f);

            int money = state.Funds - _before.Funds, fans = CareerFans.Total(state) - CareerFans.Total(_before);
            stack.Fact("Money", money == 0 ? CareerApp.Money(state.Funds) + ", no change" : CareerApp.Money(state.Funds) + ", " + CareerMoney.Signed(money),
                money > 0 ? CareerTheme.Green : (Color?) null);
            stack.Fact("Fans", CareerFans.Count(CareerFans.Total(state)) + (fans == 0 ? "" : fans > 0 ? ", " + fans + " more" : ", " + -fans + " fewer"),
                fans > 0 ? CareerTheme.Green : (Color?) null);
            int listens = state.Recordings.Where(CareerRecords.IsOut).Sum(r => r.LastListens);
            if (listens > 0) stack.Fact("Listens this week", CareerText.Number(listens));
            if (!state.Bookings.Any(b => b.Status == BookingStatus.Booked && b.Date >= state.Today)) stack.Fact("Gigs", "None booked");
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
            if (News.Count > 0) yield return new CareerButton(MenuAction.Yellow, "ReadInbox", () => Host.Replace(new InboxScreen()));
            if (_result.Reason == StopReason.WeekPassed) yield return new CareerButton(MenuAction.Start, "AnotherWeek", Host.ContinueTime);
        }

        public override void Back() => Leave();

        private void Leave()
        {
            if (_story != null) Host.Replace(new BigNewsScreen(_story));
            else Host.Back();
        }

        public override void Tick()
        {
            if (_startedAt == -1f) return;
            int day = Mathf.Min(_result.DaysAdvanced, Mathf.FloorToInt((Time.unscaledTime - _startedAt) / DayTime));
            if (day == _shown) return;
            _shown = day;
            Redraw();
        }
    }
}
