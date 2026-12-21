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
            var festival = offer.Kind == RoadOfferKinds.Festival ? world.Festival(offer.FestivalId) : null;
            var first = world.City.Find(offer.Dates[0].VenueId);
            stack.Eyebrow("Answer by " + CareerApp.LongDate(offer.Closes), CareerTheme.Pink)
                .Title(festival != null ? "Playing " + festival.Name : support ? "On tour with " + CareerApp.Career.ActName(offer.ArtistKey) : "An invitation from " + world.CityOf(first).Name);
            var message = state.Inbox.FirstOrDefault(m => m.RoadOfferId == offer.Id);
            if (message != null) stack.Body(message.Body, CareerTheme.Bright).Space(12f);

            if (festival != null)
            {
                var d = offer.Dates[0];
                var stage = festival.Stages.FirstOrDefault(s => s.Venue?.Id == d.VenueId);
                stack.Fact("When", CareerApp.LongDate(d.Date));
                stack.Fact("Stage", (stage?.Name ?? first.Name) + " (" + CareerText.Number(first.Capacity) + ")", CareerTheme.Cyan);
                string where = festival.Place ?? festival.Region;
                stack.Fact("Where", festival.Site != null && world.Abroad(festival.Site) ? where + ", " + BandCareer.Sim.World.CountryName(festival.Country) : where);
                if (d.Headline) stack.Fact("Billing", "Top of the bill", CareerTheme.Green);
                stack.Fact("Set", (d.Headline ? BandCareer.Sim.Career.HeadlineMinutes(state) : BandCareer.Sim.Career.FestivalMinutes(stage?.Kind)) + " minutes");
                var papers = world.Papers(first, d.Date);
                stack.Fact("Paid", CareerApp.MoneyThere(d.Fee, festival.Country, d.Date))
                    .Fact("Getting there", CareerApp.Money(d.Travel) + (BandCareer.Sim.World.PapersCost(papers) > 0 ? ", papers included" : ""))
                    .Fact("After costs", CareerText.Profit(d.Fee - d.Travel));
                if (papers != null) stack.Fact("Papers", CareerApp.Papers(papers));
                var last = CareerApp.Career.LastSetAt(state, festival.Id);
                if (last != null)
                    stack.Fact("Last time", (festival.Stage(last.StageId)?.Name ?? "") + ", " + CareerText.Crowd(last.Attendance, last.Capacity));
                stack.Small(d.Headline ? "The whole field is there to see you."
                    : "Festival crowds wander between stages. Most of them won't know you, and the ones who like you go home as fans.");
                if (papers?.Note != null) stack.Small(papers.Note);
            }
            else if (support)
            {
                foreach (var d in offer.Dates)
                {
                    var v = world.City.Find(d.VenueId);
                    stack.Fact(CareerApp.ShortDate(d.Date), world.CityOf(v).Name + ", " + v.Name + " (" + CareerText.Number(v.Capacity) + ")", CareerTheme.Cyan);
                }

                int fee = offer.Dates.Sum(d => d.Fee), travel = offer.Dates.Sum(d => d.Travel);
                stack.Space(10f).Fact("Set", BandCareer.Sim.Career.SupportTourMinutes + " minutes a night, on first");
                bool flying = world.AirLand(world.Where(first));
                stack.Fact("Paid", CareerApp.Money(fee)).Fact(flying ? "Flights, a van and rooms" : "The van and beds", CareerApp.Money(travel)).Fact("After costs", CareerText.Profit(fee - travel));
                if (flying && world.Papers(first, offer.Dates[0].Date) is BorderRule visas) stack.Fact("Papers", CareerApp.Papers(visas));
                stack.Small("Every night is full of their crowd, and most of them have never heard of you. Fans you win live where you played."
                            + (flying ? " You play on their gear, so there's nothing to hire." : ""));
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
            yield return new CareerButton(MenuAction.Green, Offer.Kind == RoadOfferKinds.Invite ? "TakeGig" : "SayYes", Accept);
            yield return new CareerButton(MenuAction.Orange, "SayNo", Decline);
            if (Offer.Kind == RoadOfferKinds.Festival && Offer.FestivalId != null)
            {
                var o = Offer;
                yield return new CareerButton(MenuAction.Yellow, "Lineup", () => Host.Go(new PosterScreen(o.FestivalId, o.Dates[0].Date.Calendar.Year)));
            }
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
