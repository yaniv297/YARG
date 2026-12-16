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
            screen.ShowsBand ? CareerTheme.BandHeaderHeight : CareerTheme.TitleHeaderHeight;

        public static void Build(RectTransform root, CareerScreen screen, CareerMenu host)
        {
            float height = HeightFor(screen);
            Ui.Box(root, "Top", CareerTheme.HeaderTop).rectTransform.Fill();
            string eyebrow = screen.ShowsBand ? "Band Career · " + screen.Eyebrow : screen.Eyebrow;
            string title = screen.ShowsBand ? CareerApp.State.BandName : screen.Title;
            float width = screen.ShowsBand ? 1000f : CareerTheme.Width - 2f * CareerTheme.Margin;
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
            Ui.Text(button, "Label", "Continue", CareerTheme.HeaderFact, Color.white, TextAlignmentOptions.Left)
                .rectTransform.Place(110f, 7f, 136f, 50f);
            Ui.OnClick(button, host.ContinueTime);

            // Money, then the date, right-aligned against it.
            int free = BandCareer.Sim.Money.Available(state);
            var money = Ui.Text(root, "Money", CareerApp.Money(state.Funds), CareerTheme.HeaderFact,
                state.Funds < 0 ? CareerTheme.Red : CareerTheme.Title, TextAlignmentOptions.Right);
            float moneyWidth = Ui.WidthOf(money) + 4f;
            float right = CareerTheme.Width - FactsRight;
            money.rectTransform.Place(right - moneyWidth, free == state.Funds ? 26f : 14f, moneyWidth, 44f);
            float block = moneyWidth;
            if (free != state.Funds)
            {
                var spare = Ui.Text(root, "Free", CareerApp.Money(free) + " free", new TextStyle("Barlow-Medium", 22f), CareerTheme.Muted,
                    TextAlignmentOptions.Right);
                float spareWidth = Ui.WidthOf(spare) + 4f;
                spare.rectTransform.Place(right - spareWidth, 53f, spareWidth, 30f);
                block = Mathf.Max(block, spareWidth);
            }

            Ui.Text(root, "Date", state.Today.ToString(), CareerTheme.HeaderFact, CareerTheme.Title, TextAlignmentOptions.Right)
                .rectTransform.Place(right - block - 50f - 460f, 26f, 460f, 44f);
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
                var label = Ui.Text(box, "Label", tab.ToString(), CareerTheme.Tab, on ? CareerTheme.Bright : CareerTheme.Text,
                    TextAlignmentOptions.Center);
                float width = Ui.WidthOf(label) + 44f;
                box.Place(x, 0f, width, barHeight);
                if (on)
                {
                    var back = Ui.Box(box, "Back", CareerTheme.TabSelected).rectTransform;
                    back.Fill();
                    back.SetAsFirstSibling();
                    Ui.Box(box, "Under", CareerTheme.Cyan).rectTransform.Place(0f, barHeight - 5f, width, 5f);
                }

                label.rectTransform.Fill();
                var target = tab;
                Ui.OnClick(box, () => host.GoTab(target));
                x += width;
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
                Ui.Outline(box, "Edge", today ? CareerTheme.Cyan : CareerTheme.PanelEdge, 6f).rectTransform.Fill();
                string day = date.Calendar.ToString("ddd d", System.Globalization.CultureInfo.InvariantCulture);
                Ui.Text(box, "Date", day, CareerTheme.Day, today ? CareerTheme.Bright : CareerTheme.Text, TextAlignmentOptions.Center)
                    .rectTransform.Place(0f, 9f, DayWidth, 26f);
                bool release = state.Releases.Any(r => r.Date == date), studio = CareerApp.Career.InStudio(state, date);
                string mark = gig ? "GIG" : release ? "OUT" : studio ? "STUDIO" : today ? "TODAY" : null;
                if (mark != null)
                    Ui.Text(box, "Mark", mark, CareerTheme.Day, gig ? CareerTheme.Pink : release ? CareerTheme.Amber : studio ? CareerTheme.Text : CareerTheme.Cyan, TextAlignmentOptions.Center)
                        .rectTransform.Place(0f, 32f, DayWidth, 26f);
            }
        }
    }
}
