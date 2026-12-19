using System.Collections.Generic;
using System.Linq;
using BandCareer.Sim;
using UnityEngine;
using YARG.Core.Input;
using YARG.Menu.Persistent;

namespace BandCareer.Game.UI
{
    /// <summary>One offer or decision waiting on an answer: what it is, what it would mean, and the answers to it.</summary>
    public sealed class OfferScreen : CareerScreen
    {
        private readonly int _offerId;
        private string _refusal;

        public override string Title => "Your call";
        public override string Eyebrow => CareerApp.State.BandName;

        public OfferScreen(int offerId) => _offerId = offerId;

        /// <summary>The offers and decisions waiting on an answer, soonest deadline first.</summary>
        public static List<Offer> Waiting => CareerApp.Career.OpenOffers(CareerApp.State).Where(o => o.Kind != "releaseIdea").ToList();

        /// <summary>The open offer a message is about, or null.</summary>
        public static Offer About(Message message) =>
            message?.EventId == null ? null : Waiting.FirstOrDefault(o => o.EventId == message.EventId);

        private Offer Offer => Waiting.FirstOrDefault(o => o.Id == _offerId);

        private static EventArchetype Archetype(Offer offer) =>
            CareerApp.World.Events.Archetypes.FirstOrDefault(a => a.Id == offer.Archetype);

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

            var ev = CareerApp.State.EventLog.FirstOrDefault(e => e.Id == offer.EventId);
            stack.Eyebrow("Answer by " + CareerApp.LongDate(offer.Closes), CareerTheme.Pink).Title(Archetype(offer)?.Name ?? "An offer");
            stack.Body(ev?.Line ?? "", CareerTheme.Bright).Names(ev?.Line).Space(16f);

            var venue = offer.Circumstances?.VenueId == null ? null : CareerApp.World.City.Venues.FirstOrDefault(v => v.Id == offer.Circumstances.VenueId);
            if (offer.GigDate is GameDate date && venue != null)
            {
                stack.Fact("When", CareerApp.LongDate(date));
                stack.Fact("Where", venue.Name + ", " + CareerText.Room(venue), CareerTheme.Cyan);
                stack.Fact("Kind", CareerWho.Kind(venue), CareerTheme.Cyan);
                var billing = CareerApp.Career.BillingOf(CareerApp.State, date);
                stack.Fact("Set", (CareerText.Bill(billing) is string bill ? bill + ", " : "") + CareerApp.Career.SlotMinutes(CareerApp.State, venue, date) + " minutes");
                var deal = CareerApp.Career.OfferDeal(CareerApp.State, venue);
                stack.Fact("Deal", CareerText.Deal(deal));
                var clashes = EventOffers.Conflicts(CareerApp.Career, CareerApp.State, date, venue.Id);
                if (clashes.Count > 0) stack.Space(10f).Body("You've got " + string.Join(" and ", clashes) + ".", CareerTheme.Amber);
            }

            if (_refusal != null) stack.Space(10f).Body(_refusal, CareerTheme.Amber);
        }

        public override IEnumerable<CareerButton> Buttons()
        {
            var offer = Offer;
            if (offer == null) yield break;
            var options = offer.Kind == "decision" ? Archetype(offer)?.Options : null;
            if (options != null)
            {
                // Each option is a button with the option's own words on it.
                var actions = new[] { MenuAction.Green, MenuAction.Blue, MenuAction.Orange };
                for (int i = 0; i < options.Count && i < actions.Length; i++)
                {
                    var option = options[i];
                    yield return new CareerButton(actions[i], "Answer_" + option.Id, () => Answer(option.Id, option.Label + "."));
                }

                yield break;
            }

            yield return new CareerButton(MenuAction.Green, offer.GigDate.HasValue ? "TakeGig" : "SayYes", () => Answer(Career.Accept, "You're on."));
            yield return new CareerButton(MenuAction.Orange, "SayNo", () => Answer(Career.Decline, "Turned down."));
        }

        private void Answer(string answer, string toast)
        {
            var result = CareerApp.Save.Run("offer", s => CareerApp.Career.AnswerOffer(s, _offerId, answer)).Value;
            if (!result.Done)
            {
                _refusal = result.Refusal;
                Redraw();
                return;
            }

            ToastManager.ToastInformation(toast);
            Host.Back();
        }
    }
}
