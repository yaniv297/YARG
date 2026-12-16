using System;
using System.Collections.Generic;
using System.Linq;
using BandCareer.Sim;
using UnityEngine;
using YARG.Core.Input;

namespace BandCareer.Game.UI
{
    /// <summary>Asking one venue for a date: its free dates, what each could bring, and the answer.</summary>
    public sealed class BookingScreen : CareerScreen
    {
        private sealed class Night
        {
            public GameDate Date;
            public GigEstimate Estimate;
        }

        private readonly VenueDef _venue;
        private readonly Action<Booking, string> _booked;
        private string _selected;
        /// <summary>The venue's "not yet" and the date it was about.</summary>
        private string _refusal, _refusalKey;
        private CareerList _list;
        private RectTransform _detail;

        public override string Title => _venue.Name;
        public override string Eyebrow => "Live · Ask for a date";

        /// <param name="booked">Called with the new booking and the venue's answer, after this screen has closed.</param>
        public BookingScreen(VenueDef venue, Action<Booking, string> booked)
        {
            _venue = venue;
            _booked = booked;
        }

        private Night Selected => _list?.Selected?.Data as Night;

        protected override void Build(RectTransform body)
        {
            _list = new CareerList(Ui.Rect(body, "List").Column(0f, CareerTheme.ListWidth));
            _detail = Ui.DetailPanel(body);
            var career = CareerApp.Career;
            var state = CareerApp.State;
            var nights = career.BookingDates(state, _venue.Id).Select(d => new Night { Date = d, Estimate = career.EstimateGig(state, _venue.Id, d) }).ToList();
            var items = new List<ListItem>();
            if (nights.Count > 0) items.Add(ListItem.Heading("Free dates · " + nights.Count, "Expected crowd"));
            items.AddRange(nights.Select(n => new ListItem
            {
                Key = n.Date.Day.ToString(), Title = CareerApp.LongDate(n.Date), Right = CareerText.Crowd(n.Estimate.ExpectedAttendance, _venue.Capacity), Data = n,
            }));
            _list.SetItems(items, _selected);
            _list.SelectionChanged += ShowDetail;
            _list.Confirmed += Ask;
            ShowDetail();
        }

        public override IEnumerable<CareerButton> Buttons()
        {
            if (Selected == null) yield break;
            yield return new CareerButton(MenuAction.Green, "AskForDate", Ask);
            if (Selected.Estimate.Promoter != null) yield return new CareerButton(MenuAction.Yellow, "AskPromoter", AskWithPromoter);
        }

        public override Breakdown Numbers() => Selected == null ? null : DesignerScreen.Booking(_venue, Selected.Date);

        public override void Move(int step, bool repeat) => _list.Move(step, repeat);
        public override void Tick() => _list?.Tick();

        private void Ask() => Request(false);
        private void AskWithPromoter() => Request(true);

        private void Request(bool promoterBacked)
        {
            var night = Selected;
            if (night == null) return;
            int before = CareerApp.State.Inbox.Count;
            var answer = CareerApp.Save.Run("book", s => CareerApp.Career.RequestBooking(s, _venue.Id, night.Date, promoterBacked)).Value;
            var state = CareerApp.State;
            string words = state.Inbox.Count > before
                ? state.Inbox.OrderByDescending(m => m.Id).First(m => m.Kind == "booking").Body
                : Words.RefusalReason(CareerApp.World, state, _venue, night.Date, answer.Reason);
            if (answer.Accepted)
            {
                Host.Back();
                _booked(answer.Booking, words);
                return;
            }

            _refusal = words;
            _refusalKey = _selected;
            Redraw();
        }

        private void ShowDetail()
        {
            _selected = _list.Selected?.Key;
            Ui.Clear(_detail);
            var stack = new CareerStack(_detail, CareerTheme.PanelPadding, 36f, CareerTheme.DetailTextWidth);
            var night = Selected;
            if (night == null)
            {
                stack.Title("No free dates").Body(_venue.Name + " has nothing free that the band could play.");
                return;
            }

            stack.Eyebrow(CareerText.Room(_venue)).Title(CareerApp.LongDate(night.Date));
            if (_refusal != null && _refusalKey == _selected) stack.Heading("Not yet", CareerTheme.Amber).Quote(_refusal).Space(8f);
            CareerText.Estimate(stack, night.Estimate, _venue);
            stack.Fact("Money available", CareerApp.Money(Math.Max(0, BandCareer.Sim.Money.Available(CareerApp.State))),
                night.Estimate.Affordable ? (Color?) null : CareerTheme.Amber);
            if (night.Estimate.Promoter != null)
            {
                stack.Space(16f).Heading("With a promoter");
                stack.Fact("Deal", CareerText.Deal(night.Estimate.Promoter.Deal));
                stack.Fact("If it goes as expected", CareerText.Profit(night.Estimate.Promoter.Expected));
                stack.Fact("If it sells out", CareerText.Profit(night.Estimate.Promoter.SoldOut));
            }
        }
    }
}
