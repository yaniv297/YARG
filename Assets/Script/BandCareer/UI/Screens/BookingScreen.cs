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
        /// <summary>The shorter set the band will ask for, or null for the full slot.</summary>
        private int? _setMinutes;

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
                Key = n.Date.Day.ToString(), Title = CareerApp.LongDate(n.Date), Sub = CareerText.Profit(n.Estimate.Expected),
                Right = CareerText.Crowd(n.Estimate.ExpectedAttendance, _venue.Capacity), Data = n,
                Meter = _venue.Capacity <= 0 ? 0f : Mathf.Clamp01(n.Estimate.ExpectedAttendance / (float) _venue.Capacity), MeterColor = CareerTheme.Cyan,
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
            if (Career.SetLengths(Slot(Selected)).Count > 1) yield return new CareerButton(MenuAction.Blue, "SetLength", NextSetLength);
        }

        public override Breakdown Numbers() => Selected == null ? null : DesignerScreen.Booking(_venue, Selected.Date);

        public override void Move(int step, bool repeat) => _list.Move(step, repeat);
        public override void Tick() => _list?.Tick();

        private int Slot(Night night) => CareerApp.Career.SlotMinutes(CareerApp.State, _venue, night.Date);

        /// <summary>The length the band will ask for on this night: the chosen one if the slot allows it, else the full slot.</summary>
        private int Chosen(Night night)
        {
            int slot = Slot(night);
            return _setMinutes.HasValue && _setMinutes.Value < slot ? _setMinutes.Value : slot;
        }

        /// <summary>Steps through the lengths the slot allows, shortest after the full slot.</summary>
        private void NextSetLength()
        {
            var night = Selected;
            if (night == null) return;
            int slot = Slot(night);
            var lengths = Career.SetLengths(slot);
            int next = lengths[(lengths.IndexOf(Chosen(night)) + 1) % lengths.Count];
            _setMinutes = next < slot ? next : (int?) null;
            ShowDetail();
        }

        private void Ask() => Request(false);
        private void AskWithPromoter() => Request(true);

        private void Request(bool promoterBacked)
        {
            var night = Selected;
            if (night == null) return;
            int before = CareerApp.State.Inbox.Count;
            var answer = CareerApp.Save.Run("book", s => CareerApp.Career.RequestBooking(s, _venue.Id, night.Date, promoterBacked, Chosen(night) < Slot(night) ? Chosen(night) : (int?) null)).Value;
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

            stack.Hero(BandCareer.Game.CareerVenues.Preview(_venue), 250f);
            stack.Over(CareerText.Room(_venue), CareerApp.LongDate(night.Date), CareerTheme.Pink);
            if (_refusal != null && _refusalKey == _selected) stack.Heading("Not yet", CareerTheme.Amber).Quote(_refusal).Space(8f);
            else if (CareerText.Advice(night.Estimate, _venue) is string advice) stack.Body(advice, CareerTheme.Bright).Space(4f);
            int slot = Slot(night), chosen = Chosen(night);
            CareerText.EstimateCard(stack, night.Estimate, _venue, chosen);
            int available = Math.Max(0, BandCareer.Sim.Money.Available(CareerApp.State));
            stack.Facts(
                (Glyph.Deal, CareerText.Deal(night.Estimate.Deal)),
                (Glyph.Time, chosen < slot ? "Of a " + slot + "-minute slot" : null),
                (Glyph.Money, night.Estimate.Affordable ? null : "Only " + CareerApp.Money(available) + " to spend"));
            if (night.Estimate.Promoter != null)
            {
                var promoter = night.Estimate.Promoter;
                stack.Space(6f).Eyebrow("With a promoter", CareerTheme.Eyebrow);
                stack.Facts((Glyph.Deal, CareerText.Deal(promoter.Deal)), (Glyph.Money, CareerText.Signed(promoter.Expected) + " as expected"));
            }
        }
    }
}
