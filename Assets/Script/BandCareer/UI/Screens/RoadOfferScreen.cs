using System.Collections.Generic;
using System.Linq;
using BandCareer.Sim;
using UnityEngine;
using YARG.Core.Input;
using YARG.Menu.Persistent;

namespace BandCareer.Game.UI
{
    /// <summary>An offer from the road: a promoter's invitation to another city, or a support slot on a bigger act's tour.</summary>
    public sealed class RoadOfferScreen : CareerScreen
    {
        private readonly int _offerId;
        private string _refusal;

        public override string Title => "Your call";
        public override string Eyebrow => CareerApp.State.BandName;

        public RoadOfferScreen(int offerId) => _offerId = offerId;

        /// <summary>The road offers waiting for an answer, soonest to close first.</summary>
        public static List<RoadOffer> Waiting => CareerApp.Career.OpenRoadOffers(CareerApp.State);

        /// <summary>The open road offer a message is about, or null.</summary>
        public static RoadOffer About(Message message) =>
            message?.RoadOfferId == null ? null : Waiting.FirstOrDefault(o => o.Id == message.RoadOfferId);

        private RoadOffer Offer => Waiting.FirstOrDefault(o => o.Id == _offerId);

        protected override void Build(RectTransform body)
        {
            var panel = Ui.Panel(body, "Panel");
            panel.Place(0f, 0f, 1100f, 640f);
            var stack = new CareerStack(panel, CareerTheme.PanelPadding, 36f, 1100f - 2f * CareerTheme.PanelPadding);
            var offer = Offer;
            if (offer == null)
            {
                stack.Title("That one's gone");
                return;
            }

            var world = CareerApp.World;
            var state = CareerApp.State;
            bool support = offer.Kind == RoadOfferKinds.Support;
            var first = world.City.Find(offer.Dates[0].VenueId);
            stack.Eyebrow("Answer by " + CareerApp.LongDate(offer.Closes), CareerTheme.Pink)
                .Title(support ? "On tour with " + CareerApp.Career.ActName(offer.ArtistKey) : "An invitation from " + world.CityOf(first).Name);
            var message = state.Inbox.FirstOrDefault(m => m.RoadOfferId == offer.Id);
            if (message != null) stack.Body(message.Body, CareerTheme.Bright).Space(12f);

            if (support)
            {
                foreach (var d in offer.Dates)
                {
                    var v = world.City.Find(d.VenueId);
                    stack.Fact(CareerApp.ShortDate(d.Date), world.CityOf(v).Name + ", " + v.Name + " (" + CareerText.Number(v.Capacity) + ")", CareerTheme.Cyan);
                }

                int fee = offer.Dates.Sum(d => d.Fee), travel = offer.Dates.Sum(d => d.Travel);
                stack.Space(10f).Fact("Set", BandCareer.Sim.Career.SupportTourMinutes + " minutes a night, on first");
                stack.Fact("Paid", CareerApp.Money(fee)).Fact("The van and beds", CareerApp.Money(travel)).Fact("After costs", CareerText.Profit(fee - travel));
                stack.Small("Every night is full of their crowd, and most of them have never heard of you. Fans you win live where you played.");
            }
            else
            {
                var d = offer.Dates[0];
                stack.Fact("When", CareerApp.LongDate(d.Date));
                stack.Fact("Where", first.Name + ", " + CareerText.Room(first), CareerTheme.Cyan);
                var crowd = Attendance.Compute(world, state, first, d.Date, true);
                stack.Fact("Expected crowd", CareerText.Crowd(crowd.Attendance, first.Capacity));
                stack.Fact("Deal", CareerText.Deal(CareerApp.Career.OfferDeal(state, first)) + ", the van paid for");
            }

            if (_refusal != null) stack.Space(10f).Body(_refusal, CareerTheme.Amber);
        }

        public override IEnumerable<CareerButton> Buttons()
        {
            if (Offer == null) yield break;
            yield return new CareerButton(MenuAction.Green, Offer.Kind == RoadOfferKinds.Support ? "SayYes" : "TakeGig", Accept);
            yield return new CareerButton(MenuAction.Orange, "SayNo", Decline);
        }

        private void Accept()
        {
            var result = CareerApp.Save.Run("road", s => CareerApp.Career.AcceptRoadOffer(s, _offerId)).Value;
            if (!result.Accepted)
            {
                _refusal = result.Problem;
                Redraw();
                return;
            }

            ToastManager.ToastInformation("You're on.");
            Host.Back();
        }

        private void Decline()
        {
            CareerApp.Save.Run("road", s => CareerApp.Career.DeclineRoadOffer(s, _offerId));
            ToastManager.ToastInformation("Turned down.");
            Host.Back();
        }
    }
}
