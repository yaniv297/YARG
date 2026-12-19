using System;
using System.Collections.Generic;
using System.Linq;

namespace BandCareer.Sim
{
    /// <summary>The answer to an offer or decision: what happened, or a plain refusal naming the clash.</summary>
    public sealed class OfferAnswer
    {
        public Offer Offer;
        public bool Done;
        /// <summary>Why it couldn't be accepted, in plain words (a gig that day, studio days). Null when it went through.</summary>
        public string Refusal;
        /// <summary>The special gig booked when an offer with a date was accepted.</summary>
        public int? BookingId;
    }

    public sealed partial class Career
    {
        public const string Accept = "accept";
        public const string Decline = "decline";

        /// <summary>Offers and decisions waiting on an answer, soonest deadline first.</summary>
        public List<Offer> OpenOffers(CareerState state) =>
            state.Offers.Where(o => o != null && o.IsOpen).OrderBy(o => o.Closes.Day).ThenBy(o => o.Id).ToList();

        /// <summary>The deal a normal gig offer at this venue would be booked on if it were accepted today.</summary>
        public VenueDeal OfferDeal(CareerState state, VenueDef venue) => Deals.Promoted(World, state, venue) ?? Deals.For(World, state, venue);

        /// <summary>
        /// Answers an open offer: "accept" or "decline" for an opportunity (accepting a special gig books it on its date, refused with
        /// a plain message when the day has a gig or studio days), or one of a decision's option ids (its consequences run). Declining
        /// changes nothing but the log, and drops a spark held for it. T64 adds the full lifecycle (cancelling, let-downs, Continue's stop).
        /// </summary>
        public Outcome<OfferAnswer> AnswerOffer(CareerState state, int offerId, string answer)
        {
            var next = state.Clone();
            var offer = next.Offers.FirstOrDefault(o => o.Id == offerId) ?? throw new ArgumentException("no offer " + offerId, nameof(offerId));
            var result = new OfferAnswer { Offer = offer };
            if (!offer.IsOpen)
            {
                result.Refusal = "That offer isn't open any more.";
                return new Outcome<OfferAnswer>(state.Clone(), result);
            }

            var ev = next.EventLog.FirstOrDefault(e => e.Id == offer.EventId);
            var arch = ev == null ? null : World.Events.Archetypes.FirstOrDefault(a => a.Id == ev.Archetype);
            var fx = ev == null || arch == null ? null : new EventEffects(this, next, ev, arch, null, offer) { Answer = answer };

            if (offer.Kind == "decision" && arch != null && arch.Format == EventFormat.Decision)
            {
                var option = arch.Options.FirstOrDefault(o => o.Id == answer) ?? throw new ArgumentException("no option '" + answer + "' on " + arch.Id, nameof(answer));
                Answered(next, offer, ev, option.Id, OfferStatus.Accepted);
                EventConsequences.Run(option.Consequences, fx);
                next.HeldSparks.RemoveAll(h => h.OfferId == offer.Id);
                result.Done = true;
                return new Outcome<OfferAnswer>(next, result);
            }

            if (answer == Decline)
            {
                Answered(next, offer, ev, "declined", OfferStatus.Declined);
                next.HeldSparks.RemoveAll(h => h.OfferId == offer.Id);
                result.Done = true;
                return new Outcome<OfferAnswer>(next, result);
            }

            if (answer != Accept) throw new ArgumentException("answer is accept or decline", nameof(answer));
            if (offer.GigDate.HasValue)
            {
                var day = offer.GigDate.Value;
                if (next.Bookings.Any(b => b.Status == BookingStatus.Booked && b.Date == day))
                {
                    result.Refusal = "You already have a gig on " + day.Spoken(state.Today) + ". Free the day first.";
                    return new Outcome<OfferAnswer>(state.Clone(), result);
                }

                if (InStudio(next, day))
                {
                    result.Refusal = "You're in the studio on " + day.Spoken(state.Today) + ".";
                    return new Outcome<OfferAnswer>(state.Clone(), result);
                }

                var where = offer.Circumstances?.VenueId;
                if (where != null && VenueClosures.ClosedOn(next, where, day))
                {
                    result.Refusal = "The venue is closed on " + day.Spoken(state.Today) + ".";
                    return new Outcome<OfferAnswer>(state.Clone(), result);
                }
            }

            Answered(next, offer, ev, "accepted", OfferStatus.Accepted);
            if (fx != null) result.BookingId = EventOffers.Book(fx)?.Id;
            result.Done = true;
            return new Outcome<OfferAnswer>(next, result);
        }

        private static void Answered(CareerState s, Offer offer, EventRecord ev, string answer, OfferStatus status)
        {
            offer.Status = status;
            offer.AnsweredOn = s.Today;
            if (ev != null && ev.OfferId == offer.Id)
            {
                ev.Answer = answer;
                ev.AnsweredOn = s.Today;
            }
        }
    }
}
