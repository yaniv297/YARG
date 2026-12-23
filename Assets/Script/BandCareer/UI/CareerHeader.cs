using System;
using System.Linq;
using BandCareer.Sim;
using TMPro;
using UnityEngine;

namespace BandCareer.Game.UI
{
    /// <summary>The top of every career screen: a plain title, or the band with its date, money, sections and week ahead.</summary>
    public static class CareerHeader
    {
        private const float FactsRight = 370f;
        private const float DayWidth = 99f, DayStep = 105f, DayHeight = 66f;

        public static float HeightFor(CareerScreen screen) =>
            screen.OwnsTop ? 0f : screen.ShowsBand ? CareerTheme.BandHeaderHeight : CareerTheme.TitleHeaderHeight;

        public static void Build(RectTransform root, CareerScreen screen, CareerMenu host)
        {
            float height = HeightFor(screen);
            Ui.Box(root, "Top", CareerTheme.HeaderTop).rectTransform.Fill();
            string eyebrow = screen.ShowsBand ? "Band Career · " + screen.Eyebrow : screen.Eyebrow;
            string title = screen.ShowsBand ? CareerApp.State.BandName : screen.Title;
            float width = screen.ShowsBand ? 780f : CareerTheme.Width - 2f * CareerTheme.Margin;
            Ui.Text(root, "Eyebrow", eyebrow, CareerTheme.EyebrowStyle, CareerTheme.Eyebrow)
                .rectTransform.Place(CareerTheme.Margin, 14f, width, 28f);
            Ui.Text(root, "Title", title, CareerTheme.ScreenTitle, CareerTheme.Title)
                .rectTransform.Place(CareerTheme.Margin, 38f, width, 58f);

            if (screen.ShowsBand)
            {
                BuildFacts(root, host);
                var bar = Ui.Box(root, "TabBar", CareerTheme.HeaderBar).rectTransform;
                bar.Across(0f, 0f, CareerTheme.TabBarTop, height - CareerTheme.TabBarTop);
                BuildTabs(bar, screen, host);
                BuildWeek(bar, CareerApp.State);
            }

            var line = Ui.Box(root, "Line", CareerTheme.Line).rectTransform;
            line.Across(0f, 0f, height - CareerTheme.HeaderLine, CareerTheme.HeaderLine);
        }

        private static void BuildFacts(RectTransform root, CareerMenu host)
        {
            var state = CareerApp.State;

            // Continue, at the right edge.
            var button = Ui.Highlight(root, "Continue", 10f);
            button.Place(CareerTheme.Width - CareerTheme.Margin - 270f, 18f, 270f, 60f);
            Ui.Box(button, "Key", Color.white, 5f).rectTransform.Place(22f, 19f, 74f, 27f);
            Ui.Text(button, "KeyText", "START", new TextStyle("Barlow-Bold", 18f, 4f), Color.black, TextAlignmentOptions.Center)
                .rectTransform.Place(22f, 18f, 76f, 28f);
            string to = ContinuesTo(state);
            Ui.Text(button, "Label", "Continue", to == null ? CareerTheme.HeaderFact : new TextStyle("Barlow-Bold", 27f), Color.white, TextAlignmentOptions.Left)
                .rectTransform.Place(110f, to == null ? 7f : 2f, 150f, to == null ? 50f : 34f);
            if (to != null) Ui.Text(button, "To", to, new TextStyle("Barlow-Medium", 19f), CareerTheme.OnSelected, TextAlignmentOptions.Left).rectTransform.Place(110f, 32f, 156f, 24f);
            Ui.OnClick(button, host.ContinueTime);

            // Money, then the date, right-aligned against it.
            // Money already promised is money spent: one number, what's left.
            int funds = BandCareer.Sim.Money.Available(state);
            var money = Ui.Text(root, "Money", CareerApp.Money(funds), CareerTheme.HeaderFact,
                funds < 0 ? CareerTheme.Red : CareerTheme.Title, TextAlignmentOptions.Right);
            float moneyWidth = Ui.WidthOf(money) + 4f;
            float right = CareerTheme.Width - FactsRight;
            money.rectTransform.Place(right - moneyWidth, 26f, moneyWidth, 44f);
            float block = moneyWidth;

            var fans = Ui.Text(root, "Fans", CareerFans.Count(CareerFans.Total(state)), CareerTheme.HeaderFact, CareerTheme.Title, TextAlignmentOptions.Right);
            float fansWidth = Ui.WidthOf(fans) + 4f;
            // Under the fans, what that makes the band.
            var status = Ui.Text(root, "Status", BandCareer.Sim.BandStatus.Ladder[BandCareer.Sim.BandStatus.Rung(BandCareer.Sim.BandStatus.Fans(state))].Name,
                new TextStyle("Barlow-Medium", 22f), CareerTheme.Muted, TextAlignmentOptions.Right);
            float statusWidth = Ui.WidthOf(status) + 4f;
            fans.rectTransform.Place(right - block - 44f - fansWidth, 14f, fansWidth, 44f);
            status.rectTransform.Place(right - block - 44f - statusWidth, 53f, statusWidth, 30f);
            block += 44f + Mathf.Max(fansWidth, statusWidth);

            Ui.Text(root, "Date", state.Today.ToString(), CareerTheme.HeaderFact, CareerTheme.Title, TextAlignmentOptions.Right)
                .rectTransform.Place(right - block - 44f - 460f, 26f, 460f, 44f);
        }

        private static CareerState _asked;
        private static string _to;

        /// <summary>Where Continue would stop: "to Fri 9 February". Null on the day of a gig, when it doesn't move.</summary>
        private static string ContinuesTo(CareerState state)
        {
            if (ReferenceEquals(_asked, state)) return _to;
            _asked = state;
            var ahead = CareerApp.Career.Continue(state);
            _to = ahead.Value.DaysAdvanced == 0 ? null : "to " + ahead.State.Today.Calendar.ToString("ddd d MMM", System.Globalization.CultureInfo.InvariantCulture);
            return _to;
        }

        private static void BuildTabs(RectTransform bar, CareerScreen screen, CareerMenu host)
        {
            float barHeight = CareerTheme.BandHeaderHeight - CareerTheme.TabBarTop - CareerTheme.HeaderLine;
            Arrow(bar, "Previous", 54f, barHeight, 180f);
            float x = 82f;
            foreach (CareerTab tab in Enum.GetValues(typeof(CareerTab)))
            {
                if (tab == CareerTab.None) continue;
                bool on = tab == screen.Tab;
                var box = Ui.Rect(bar, "Tab" + tab);
                int unread = tab == CareerTab.Home ? CareerFans.Unread(CareerApp.State) : 0;
                var label = Ui.Text(box, "Label", tab.ToString(), CareerTheme.Tab, on ? CareerTheme.Bright : CareerTheme.Text,
                    TextAlignmentOptions.Center);
                float width = Ui.WidthOf(label) + 40f;
                float badge = 0f;
                if (unread > 0)
                {
                    // Messages nobody has read yet, next to Home, where the inbox is.
                    var pill = Ui.Box(box, "Unread", CareerTheme.Amber, 12f).rectTransform;
                    var number = Ui.Text(pill, "Number", unread > 99 ? "99" : unread.ToString(), new TextStyle("Barlow-Bold", 20f), CareerTheme.Background, TextAlignmentOptions.Center);
                    float pillWidth = Mathf.Max(28f, Ui.WidthOf(number) + 16f);
                    pill.Place(width - 12f, (barHeight - 26f) / 2f, pillWidth, 26f);
                    number.rectTransform.Fill();
                    badge = pillWidth + 4f;
                }

                box.Place(x, 0f, width + badge, barHeight);
                if (on)
                {
                    var back = Ui.Box(box, "Back", CareerTheme.TabSelected).rectTransform;
                    back.Fill();
                    back.SetAsFirstSibling();
                    Ui.Box(box, "Under", CareerTheme.Now).rectTransform.Place(0f, barHeight - 5f, width + badge, 5f);
                }

                label.rectTransform.Place(0f, 0f, width, barHeight);
                var target = tab;
                Ui.OnClick(box, () => host.GoTab(target));
                x += width + badge;
            }

            Arrow(bar, "Next", x + 12f, barHeight, 0f);
        }

        private static void Arrow(RectTransform bar, string name, float x, float barHeight, float angle)
        {
            var arrow = Ui.Rect(bar, name).gameObject.AddComponent<CareerArrow>();
            arrow.color = CareerTheme.Muted;
            arrow.raycastTarget = false;
            var rect = arrow.rectTransform;
            rect.Place(x, (barHeight - 18f) / 2f, 16f, 18f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(x + 8f, -barHeight / 2f);
            rect.localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        /// <summary>Today and the six days after it, which is as far as Continue can go.</summary>
        private static void BuildWeek(RectTransform bar, CareerState state)
        {
            float x = CareerTheme.Width - CareerTheme.Margin - DayStep * 6f - DayWidth;
            for (int i = 0; i < 7; i++)
            {
                var date = state.Today.AddDays(i);
                bool today = i == 0;
                bool gig = state.Bookings.Any(b => b.Status == BookingStatus.Booked && b.Date == date);
                var box = Ui.Box(bar, "Day", today ? CareerTheme.TabSelected : CareerTheme.Panel, 6f).rectTransform;
                box.Place(x + DayStep * i, 10f, DayWidth, DayHeight);
                Ui.Outline(box, "Edge", today ? CareerTheme.Now : CareerTheme.PanelEdge, 6f).rectTransform.Fill();
                string day = date.Calendar.ToString("ddd d", System.Globalization.CultureInfo.InvariantCulture);
                Ui.Text(box, "Date", day, CareerTheme.Day, today ? CareerTheme.Bright : CareerTheme.Text, TextAlignmentOptions.Center)
                    .rectTransform.Place(0f, 9f, DayWidth, 26f);
                bool release = state.Releases.Any(r => r.Date == date), studio = CareerApp.Career.InStudio(state, date);
                string mark = gig ? "GIG" : release ? "OUT" : studio ? "STUDIO" : today ? "TODAY" : null;
                if (mark != null)
                    Ui.Text(box, "Mark", mark, CareerTheme.Day, gig ? CareerTheme.Pink : release ? CareerTheme.Amber : studio ? CareerTheme.Text : CareerTheme.Now, TextAlignmentOptions.Center)
                        .rectTransform.Place(0f, 32f, DayWidth, 26f);
            }
        }
    }
}
