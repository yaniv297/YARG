# T56 Event consequences

**Status:** done (2026-12-15) · **Where:** Mac · **Depends on:** T54 · **Spec:** S4-events "Consequences"

Test first. Named operations that go through existing mechanics: post, digest, history; offer, specialGig, releaseIdea; deliverSpark, holdSpark, dropSpark; cost, fee; turnout, cancelNoFault, moveStudioSession, firstWeekReach, delayReview; meet, warmth, careerStep, start/advance/completeThread; closeVenue (for a while with a reopening date, or for good after a farewell night or the very rare permanent closure), closePublication, endShow. Fans are never given or taken directly.

**Done when:**
- [x] Each consequence has a test of what it changes
- [x] A guard test runs every consequence and finds no recording, mastery point, repertoire song, release, fan history or gig record removed
- [x] `cancelNoFault` leaves no cooldown, costs or buzz loss
- [x] A temporary closure reopens on its date; `closeVenue` never closes for good an iconic venue or the city's last open venue of its size

**Built:** (`Rules/Events/EventConsequences.cs`, `EventSupport.cs`)
- Every consequence is compiled at load with strict arguments (unknown keys, bad ranges, slots the archetype doesn't pick, a hold outside a spark decision: the load fails naming the archetype) and runs on an `EventEffects` (the event, its subjects, trigger and offer, and the state the engine owns). Random draws come from the event's own luck seed.
- Words: `post` (its own message, kind `event`, linked to the event, person, venue, recording and record), `digest` (waits for Monday's "Around the scene", sent only with items), `history { on }`.
- Offers: `offer` (window from `events.windows`; a special gig gets a date, on a free day when the window has one, its conflicts listed, the request filled: a song, an album's tracks, the first setlist ever played), `specialGig` (books the accepted offer as a booking with `Special`), `releaseIdea { idea }` (an open action for the player).
- Sparks: `holdSpark` (a decision told with a spark keeps its contacts as a `HeldSpark`), `deliverSpark` (the same contacts go to the recording's pending exposure, counted next Monday), `dropSpark`.
- Money: `cost`, `fee` (`amount` or `min`/`max`; a fee on an offer's special gig is paid when it's played).
- Setbacks: `turnout { factor, days }` (`Booking.Turnout`, read by `Attendance` for the actual crowd only, never the forecast), `cancelNoFault` (no cooldown, no cost, no buzz), `moveStudioSession { days }` (never onto a booked gig), `firstWeekReach { factor }` (`Release.FirstWeekReach`, applied to the first week's following in `Listening.FollowRates`), `delayReview { weeks }` (`PublicationMemory.Delayed`: the publication decides on the record on that date instead of release week).
- People and threads: `meet` (a person of the role, created from cast.json names and personality ranges; "new:role" subjects become people before anything runs), `warmth { by }`, `careerStep` (never past the ladder's top), `startThread`, `advanceThread`, `completeThread`.
- The world: `closeVenue { kind: temporary | farewell | permanent }` (`VenueClosures`): temporary closures cancel bookings in their stretch with nobody at fault and reopen on their date, and `BookingDates` skips closed days. A farewell closes a historic venue for good from the day after its farewell night. Iconic venues and a city's last open venue of a size never close for good. Plus `closePublication` and `endShow` (made-up media only).
- State: `Booking.Turnout`, `Release.FirstWeekReach`, `PublicationMemory.Delayed`, `EventRecord.Line` and `History`, copied, normalised for old saves and in the save round-trip.
- Data: farewell-night now closes its venue, and S1 "The venue shuts for a while" is in events.json (15 archetypes).

**Tests:** `Events/EventConsequenceTests.cs` (23): each consequence's change, cancelNoFault with no cooldown, costs or buzz loss, a temporary closure reopening on its date, the farewell and never-for-good rules, the delayed review in a real album run, and the guard: every consequence (all 25, checked against the registry) runs on a rich state and no recording, mastery, repertoire song, release, fan count or gig record is removed or changed.

**Choices made:**
- Consequences change only what they name. Fans never move except through gigs, listening and the S3 rules (the guard compares the whole `Fans` table).
- A decision opens its own offer (kind `decision`, window `events.windows.decision`) as it fires; an opportunity must list `offer` among its consequences (the loader checks).
- Accepting a gig offer books it automatically (the `specialGig` operation), so the data doesn't repeat it.
- Release ideas are offers of kind `releaseIdea` that don't count toward `maxOpenOffers` (they're the player's own action).
- Ending a real show is never done in a save: `endShow` ignores real media.
- A closure that isn't allowed (iconic, last of its size, farewell at a non-historic venue) does nothing; it doesn't turn into a temporary one.

**Left:**
- A special gig at a *place* (record shop, church...) can be booked but not played yet: `PlayGig`, cancelling and the words look venues up in the venue directory. T65 makes places playable.
- Let-downs on cancelling an accepted special gig, and the person asking again: T64 and T59.
