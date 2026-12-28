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

        private static Func<Texture> Picture(string path) => path == null ? null : () => CareerPictures.Load(path);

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
                        Art = gig == null ? null : Picture(BandCareer.Game.CareerVenues.Preview(gig)), ArtWide = true,
                        Icon = gig == null ? Glyph.Money : (Glyph?) null,
                    });
                }
            }

            foreach (var year in months.GroupBy(CareerMoney.Year))
            {
                items.Add(ListItem.Heading("Year " + year.Key, CareerMoney.UpOrDown(year.Sum(CareerMoney.Made))));
                items.AddRange(year.Select(m => new ListItem
                {
                    Key = Key(m), Data = m, Title = CareerMoney.Name(m) + (CareerMoney.IsNow(m) ? " so far" : ""),
                    Sub = "In " + CareerApp.Money(m.In.Sum(k => k.Value) - CareerMoney.Savings(m)) + " · Out " + CareerApp.Money(m.Out.Sum(k => k.Value)),
                    Right = CareerMoney.Signed(CareerMoney.Made(m)), RightColor = CareerMoney.Made(m) > 0 ? CareerTheme.Green : (Color?) null,
                    Trend = Math.Sign(CareerMoney.Made(m)),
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
            int made = CareerMoney.Made(m), savings = CareerMoney.Savings(m);
            int came = m.In.Where(k => k.Key != LedgerKinds.Start).Sum(k => k.Value), went = m.Out.Sum(k => k.Value);
            stack.Eyebrow(CareerMoney.Name(m) + ", Year " + CareerMoney.Year(m) + (now ? ", so far" : ""), CareerTheme.Muted).Title(CareerMoney.UpOrDown(made));
            stack.Figures(
                (Glyph.Up, CareerApp.Money(came), "came in", CareerTheme.Green),
                (Glyph.Down, CareerApp.Money(went), "went out", CareerTheme.Red),
                (Glyph.Money, CareerApp.Money(m.Closing), now ? "the band has now" : "at the month's end", CareerTheme.Bright));
            if (savings > 0) stack.Small("The band started with " + CareerApp.Money(savings) + " of savings.").Space(4f);

            // The year up to this month: green what came in, red what went out.
            int at = months.IndexOf(m);
            if (at >= 0)
            {
                int from = Mathf.Max(0, at - 11);
                float used = CareerMoney.Months(_detail, CareerTheme.PanelPadding, stack.Y, CareerTheme.DetailTextWidth, months.GetRange(from, at - from + 1), m, 100f);
                stack.Space(used + 22f);
            }

            // What came in over what went out, on one scale, split by kind in the kind colours.
            var ins = m.In.Where(k => k.Key != LedgerKinds.Start && k.Value > 0).ToList();
            var outs = m.Out.Where(k => k.Value > 0).ToList();
            int most = Mathf.Max(1, Mathf.Max(came, went));
            Flow(stack, "In", ins, most);
            Flow(stack, "Out", outs, most);

            if (!now) return;
            int records = BandCareer.Sim.Money.CatalogueIncome(CareerApp.State);
            stack.Space(4f).Facts((Glyph.Record, records > 0 ? CareerApp.Money(records) + " from records in the last 12 months" : null));
            var aside = CareerApp.State.Commitments.Where(c => c.Amount > 0).ToList();
            if (aside.Count == 0) return;
            stack.Space(4f).Eyebrow("Paid in advance · " + CareerApp.Money(aside.Sum(c => c.Amount)), CareerTheme.Eyebrow);
            stack.Pills(aside.Select(c =>
            {
                var gig = CareerApp.State.Bookings.FirstOrDefault(b => b.Id == c.BookingId);
                string what = gig == null ? CareerMoney.Kind(c.Kind) : CareerText.WhereName(gig) + " · " + gig.Date.Calendar.ToString("d MMM", System.Globalization.CultureInfo.InvariantCulture);
                return (what + " · " + CareerApp.Money(c.Amount), CareerTheme.LiveColor, false);
            }));
        }

        /// <summary>One side of the month: a label, a bar as long as its total against the bigger side, and each kind under it.</summary>
        private void Flow(CareerStack stack, string label, List<KeyValuePair<string, int>> kinds, int most)
        {
            const float labelWidth = 74f, barHeight = 26f;
            float x = CareerTheme.PanelPadding, width = CareerTheme.DetailTextWidth - labelWidth;
            Ui.Text(_detail, "Label", label.ToUpperInvariant(), CareerTheme.EyebrowStyle, CareerTheme.Eyebrow).rectTransform.Place(x, stack.Y - 1f, labelWidth, barHeight + 2f);
            int total = kinds.Sum(k => k.Value);
            if (total == 0)
            {
                Ui.Text(_detail, "Nothing", "Nothing", CareerTheme.Small, CareerTheme.Muted).rectTransform.Place(x + labelWidth, stack.Y - 2f, width, 32f);
                stack.Space(barHeight + 20f);
                return;
            }

            var track = CareerTheme.PanelEdge;
            Ui.Box(_detail, "Track", track, 5f).rectTransform.Place(x + labelWidth, stack.Y, width, barHeight);
            float at = x + labelWidth, full = width * total / most;
            foreach (var k in kinds)
            {
                float w = full * k.Value / total;
                if (w >= 3f) Ui.Box(_detail, "Part", CareerMoney.ColorOf(k.Key), 4f).rectTransform.Place(at, stack.Y, w - 3f, barHeight);
                at += w;
            }

            stack.Space(barHeight + 8f);

            // Each kind with its colour, its name and its pounds, along a line (or two).
            float lx = x + labelWidth, ly = stack.Y;
            foreach (var k in kinds)
            {
                var text = Ui.Text(_detail, "Kind", CareerMoney.Kind(k.Key) + "  " + CareerApp.Money(k.Value), CareerTheme.Small, CareerTheme.Text);
                float w = Ui.WidthOf(text) + 22f;
                if (lx + w > x + CareerTheme.DetailTextWidth && lx > x + labelWidth)
                {
                    lx = x + labelWidth;
                    ly += 32f;
                }

                Ui.Box(_detail, "Key", CareerMoney.ColorOf(k.Key), 3f).rectTransform.Place(lx, ly + 8f, 12f, 16f);
                text.rectTransform.Place(lx + 20f, ly, w, 32f);
                lx += w + 26f;
            }

            stack.Space(ly - stack.Y + 32f + 18f);
        }

        private void ShowAside(CareerStack stack, Commitment c)
        {
            var gig = AsideFor;
            if (gig == null)
            {
                stack.Eyebrow("Paid in advance", CareerTheme.Pink).Title(CareerMoney.Kind(c.Kind));
            }
            else
            {
                stack.Hero(BandCareer.Game.CareerVenues.Preview(gig), 250f);
                int away = gig.Date.DaysSince(CareerApp.State.Today);
                stack.Over(CareerApp.LongDate(gig.Date) + (away >= 0 ? " · " + CareerText.DaysAway(away) : ""), CareerText.WhereName(gig), CareerTheme.Cyan, CareerTheme.Pink);
            }

            stack.Figures((Glyph.Money, CareerApp.Money(c.Amount), "paid in advance", CareerTheme.Bright), (Glyph.Date, c.Date.Calendar.ToString("d MMM", System.Globalization.CultureInfo.InvariantCulture), "paid on", CareerTheme.Bright));
            stack.Small("It's for what the night costs. It's still the band's money until then, and it can't go on anything else.");
        }
    }
}
