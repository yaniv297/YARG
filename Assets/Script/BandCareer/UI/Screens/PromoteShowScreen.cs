using System.Collections.Generic;
using System.Linq;
using BandCareer.Sim;
using UnityEngine;
using YARG.Core.Input;
using YARG.Menu.Persistent;

namespace BandCareer.Game.UI
{
    /// <summary>Paying to tell more people about a booked gig: how much, and the crowd to expect for it.</summary>
    public sealed class PromoteShowScreen : CareerScreen
    {
        private static readonly int[] Budgets = { 25, 50, 100, 150, 250, 400, 600, 1000, 1500, 2500, 5000, 10000, 25000, 50000 };

        private readonly int _bookingId;
        private string _selected;
        private CareerList _list;
        private RectTransform _detail;

        public override string Title => "Promote the gig";
        public override string Eyebrow => CareerText.WhereName(Booking) + ", " + CareerApp.LongDate(Booking.Date);

        public PromoteShowScreen(Booking booking) => _bookingId = booking.Id;

        private Booking Booking => CareerApp.State.Bookings.First(b => b.Id == _bookingId);
        private int? Pounds => _list?.Selected?.Data as int?;
        private static int Free => Money.Available(CareerApp.State);

        protected override void Build(RectTransform body)
        {
            _list = new CareerList(Ui.Rect(body, "List").Column(0f, CareerTheme.ListWidth));
            _detail = Ui.DetailPanel(body);
            int holds = CareerText.Where(Booking).Capacity;
            var items = new List<ListItem> { ListItem.Heading("How much", "Expected crowd") };
            foreach (int pounds in Budgets)
            {
                int crowd = Crowd(pounds);
                bool can = pounds <= Free;
                items.Add(new ListItem
                {
                    Key = pounds.ToString(), Data = (int?) pounds, Title = CareerApp.Money(pounds), Right = CareerText.CrowdOf(crowd, holds),
                    TitleColor = can ? (Color?) null : CareerTheme.Muted, RightColor = can ? CareerTheme.Bright : CareerTheme.Muted,
                });
                // Past a full house, or the first one the band can't afford, more rows say nothing new.
                if (crowd >= holds || !can) break;
            }

            _list.SetItems(items, _selected);
            _list.SelectionChanged += ShowDetail;
            _list.Confirmed += Pay;
            ShowDetail();
        }

        private int Crowd(int pounds) => CareerApp.Career.ShowPromoForecast(CareerApp.State, _bookingId, pounds).Attendance;

        public override IEnumerable<CareerButton> Buttons()
        {
            if (Pounds <= Free) yield return new CareerButton(MenuAction.Green, "PayPromotion", Pay);
        }

        public override void Move(int step, bool repeat) => _list.Move(step, repeat);
        public override void Tick() => _list?.Tick();

        private void Pay()
        {
            if (!(Pounds is int pounds) || pounds > Free) return;
            CareerApp.Save.Commit("promote show", CareerApp.Career.PromoteShow(CareerApp.State, _bookingId, pounds));
            ToastManager.ToastSuccess(CareerApp.Money(pounds) + " spent on promoting " + CareerText.WhereName(Booking) + ".");
            Host.Back();
        }

        private void ShowDetail()
        {
            _selected = _list.Selected?.Key;
            Ui.Clear(_detail);
            if (!(Pounds is int pounds)) return;
            var gig = Booking;
            var stack = new CareerStack(_detail, CareerTheme.PanelPadding, 36f, CareerTheme.DetailTextWidth);
            stack.Eyebrow(CareerText.WhereName(gig)).Title(CareerApp.Money(pounds) + " of promotion");
            stack.Quote("Posters, adverts and a few favours. It reaches people who've never heard of the band, and whether they like it is down to the set.");
            if (pounds > Free) stack.Body("The band has " + CareerApp.Money(Free) + " to spend.", CareerTheme.Amber);
            int holds = CareerText.Where(gig).Capacity;
            if (Crowd(0) >= holds) stack.Body("It's expected to sell out without it.", CareerTheme.Amber);
            stack.Space(8f);
            stack.Fact("Expected crowd now", CareerText.CrowdOf(Crowd(0), holds));
            stack.Fact("With this", CareerText.CrowdOf(Crowd(pounds), holds), CareerTheme.Bright);
            if (gig.PromoSpend > 0) stack.Fact("Spent on it already", CareerApp.Money(gig.PromoSpend));
            if (pounds <= Free)
            {
                stack.Fact("Left to spend", CareerApp.Money(Free - pounds));
                var paid = CareerApp.Career.PromoteShow(CareerApp.State, _bookingId, pounds);
                int expected = CareerApp.Career.EstimateGig(paid, gig.VenueId, gig.Date).Expected;
                stack.Space(8f).Fact("The night, after paying for this", CareerText.Profit(expected - pounds - gig.PromoSpend));
            }

            stack.Space(8f).Small("The money doesn't come back if the gig's called off.");
        }
    }
}
