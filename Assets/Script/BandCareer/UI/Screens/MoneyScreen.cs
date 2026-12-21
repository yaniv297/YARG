using System;
using System.Collections.Generic;
using System.Linq;
using BandCareer.Sim;
using UnityEngine;
using YARG.Core.Input;

namespace BandCareer.Game.UI
{
    /// <summary>The band's money month by month: where it came from, where it went, and what's set aside for gigs to come.</summary>
    public sealed class MoneyScreen : CareerScreen
    {
        private string _selected;
        private CareerList _list;
        private RectTransform _detail;

        public override CareerTab Tab => CareerTab.Management;
        public override string Eyebrow => "Management · Money";

        private MoneyMonth Month => _list?.Selected?.Data as MoneyMonth;
        private Commitment Aside => _list?.Selected?.Data as Commitment;
        private Booking AsideFor => Aside?.BookingId == null ? null : CareerApp.State.Bookings.FirstOrDefault(b => b.Id == Aside.BookingId);

        private static string Key(MoneyMonth m) => m.Year + "-" + m.Month;

        protected override void Build(RectTransform body)
        {
            _list = new CareerList(Ui.Rect(body, "List").Column(0f, CareerTheme.ListWidth));
            _detail = Ui.DetailPanel(body);
            var months = CareerApp.Career.MoneyHistory(CareerApp.State);
            _months = months.ToList();
            months.Reverse();
            var items = new List<ListItem>();
            var aside = CareerApp.State.Commitments.Where(c => c.Amount > 0).ToList();
            if (aside.Count > 0)
            {
                items.Add(ListItem.Heading("Paid in advance", CareerApp.Money(aside.Sum(c => c.Amount))));
                foreach (var c in aside)
                {
                    var gig = CareerApp.State.Bookings.FirstOrDefault(b => b.Id == c.BookingId);
                    items.Add(new ListItem
                    {
                        Key = "aside" + c.Id, Data = c, Title = gig == null ? CareerMoney.Kind(c.Kind) : CareerText.WhereName(gig),
                        Sub = gig == null ? null : CareerApp.LongDate(gig.Date), Right = CareerApp.Money(c.Amount),
                    });
                }
            }

            foreach (var year in months.GroupBy(CareerMoney.Year))
            {
                items.Add(ListItem.Heading("Year " + year.Key, CareerMoney.UpOrDown(year.Sum(CareerMoney.Made))));
                items.AddRange(year.Select(m => new ListItem
                {
                    Key = Key(m), Data = m, Title = CareerMoney.Name(m) + (CareerMoney.IsNow(m) ? " so far" : ""),
                    Sub = "In " + CareerApp.Money(m.In.Sum(k => k.Value)) + " · Out " + CareerApp.Money(m.Out.Sum(k => k.Value)),
                    Right = CareerMoney.Signed(CareerMoney.Made(m)), RightColor = CareerMoney.Made(m) > 0 ? CareerTheme.Green : (Color?) null,
                }));
            }

            _list.SetItems(items, _selected ?? (months.Count > 0 ? Key(months[0]) : null));
            _list.SelectionChanged += ShowDetail;
            _list.Confirmed += Open;
            ShowDetail();
        }

        public override IEnumerable<CareerButton> Buttons()
        {
            if (Month != null) yield return new CareerButton(MenuAction.Green, "EveryPayment", Open);
            else if (AsideFor != null) yield return new CareerButton(MenuAction.Green, "Setlist", Open);
        }

        public override void Move(int step, bool repeat) => _list.Move(step, repeat);
        public override void Tick() => _list?.Tick();

        private void Open()
        {
            if (Month != null) Host.Go(new PaymentsScreen(Month));
            else if (AsideFor is Booking gig) Host.Go(new SetlistScreen(gig));
        }

        private void ShowDetail()
        {
            _selected = _list.Selected?.Key;
            Ui.Clear(_detail);
            var stack = new CareerStack(_detail, CareerTheme.PanelPadding, 36f, CareerTheme.DetailTextWidth);
            if (Month is MoneyMonth m) ShowMonth(stack, m, _months);
            else if (Aside is Commitment c) ShowAside(stack, c);
            else stack.Title("No money yet");
        }

        private List<MoneyMonth> _months = new List<MoneyMonth>();

        private void ShowMonth(CareerStack stack, MoneyMonth m, List<MoneyMonth> months)
        {
            bool now = CareerMoney.IsNow(m);
            stack.Eyebrow(CareerMoney.Name(m) + ", Year " + CareerMoney.Year(m) + (now ? ", so far" : ""), CareerTheme.Muted).Title(CareerMoney.UpOrDown(CareerMoney.Made(m)));
            int savings = CareerMoney.Savings(m);
            stack.Small(savings > 0 ? "The band started with " + CareerApp.Money(savings) + (now ? " and has " : " and had ") + CareerApp.Money(m.Closing) + (now ? " now." : " at the end of the month.")
                : "From " + CareerApp.Money(m.Opening) + " to " + CareerApp.Money(m.Closing) + ".").Space(14f);
            // The year up to this month: green what came in, pale what went out.
            int at = months.IndexOf(m);
            if (at >= 0)
            {
                int from = Mathf.Max(0, at - 11);
                float used = CareerMoney.Months(_detail, CareerTheme.PanelPadding, stack.Y, CareerTheme.DetailTextWidth, months.GetRange(from, at - from + 1), m);
                stack.Space(used + 18f);
            }

            // What came in beside what went out.
            const float between = 48f;
            float half = (CareerTheme.DetailTextWidth - between) / 2f, right = CareerTheme.PanelPadding + half + between;
            var came = new CareerStack(_detail, CareerTheme.PanelPadding, stack.Y, half);
            var went = new CareerStack(_detail, right, stack.Y, half);
            Side(came, CareerTheme.PanelPadding, half, "Came in", m.In, CareerTheme.Green);
            Side(went, right, half, "Went out", m.Out, CareerTheme.Bright);
            stack.Space(Mathf.Max(came.Y, went.Y) - stack.Y);
            if (!now) return;
            int records = BandCareer.Sim.Money.CatalogueIncome(CareerApp.State);
            if (records > 0) stack.Space(4f).Fact("Records, last 12 months", CareerApp.Money(records));
        }

        private void Side(CareerStack stack, float x, float width, string title, List<KeyValuePair<string, int>> kinds, Color color)
        {
            stack.Eyebrow(title, CareerTheme.Pink);
            if (kinds.Count == 0) stack.Body("Nothing");
            if (kinds.Count > 1)
            {
                CareerMoney.Split(_detail, x, stack.Y, width, kinds);
                stack.Space(24f);
            }

            foreach (var k in kinds)
            {
                // Each kind's colour in the margin, as in the bar over them.
                if (kinds.Count > 1) Ui.Box(_detail, "Key", CareerMoney.ColorOf(k.Key), 3f).rectTransform.Place(x - 20f, stack.Y + 9f, 7f, 22f);
                stack.Fact(CareerMoney.Kind(k.Key), CareerApp.Money(k.Value));
            }
            if (kinds.Count > 1) stack.Fact("Altogether", CareerApp.Money(kinds.Sum(k => k.Value)), color);
            stack.Space(8f);
        }

        private void ShowAside(CareerStack stack, Commitment c)
        {
            var gig = AsideFor;
            stack.Eyebrow("Paid in advance", CareerTheme.Pink).Title(gig == null ? CareerMoney.Kind(c.Kind) : CareerText.WhereName(gig));
            if (gig != null) stack.Fact("The gig", CareerApp.LongDate(gig.Date));
            stack.Fact("Paid in advance", CareerApp.Money(c.Amount), CareerTheme.Bright);
            stack.Fact("Since", CareerText.DateAndYear(c.Date)).Space(6f);
            stack.Small("It's for what the night costs. It's still the band's money until then, and it can't go on anything else.");
        }
    }
}
