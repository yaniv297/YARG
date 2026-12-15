# T57 Event engine: hooks, bands, activity and scarcity

**Status:** done (2026-12-15) · **Where:** Mac · **Depends on:** T55, T56 · **Spec:** S4-events "The engine", "Frequency bands, activity and scarcity", "Designer breakdown"

Test first. Hooks in `Continue` (daily; Monday after `Listening.Week`) and `PlayGig` (after the gig). Frequency bands (detail, meaningful, major, extraordinary) with a daily chance scaled by activity and a minimum gap per band; simulation-driven events fire when the Sim reports them; weighted, seeded picks with their own `Rng.For(seed, "event", ...)` streams; per-save cooldown by archetype, one-time, rare, at most 2 open offers; each event's circumstances (who, where, the crowd, a luck seed) drawn once at creation and saved, so a reload never rerolls them; the designer breakdown for each pass.

**Done when:**
- [x] Same save and choices give the same events; a different seed gives different ones
- [x] Reloading a save and replaying gives an event the same circumstances; only a different performance changes the result
- [x] With `events.enabled` false every S1-S3 test result is unchanged
- [x] A dormant band gets almost nothing, a busy one more; a cooldown blocks the same archetype with a different subject; a one-time archetype never repeats

**Built:** (`Rules/Events/EventEngine.cs`, `Career.Events.cs`, hooks in `Career.Calendar.cs`, `Career.Gig.cs`, `Listening.cs`)
- Hooks, only with `events.enabled`:
  - every day in `Continue`: offers past their window expire (as a decline, dropping a held spark), then each frequency band rolls `activity / meanDays` on its own stream, with `minGapDays`, over conditional and world archetypes;
  - every Monday after the week: simulation-driven events for each station add, review and reassessment, then one for the week, then the digest;
  - after every gig in `PlayGig`;
  - inside `Listening.Week` for each spark (a `SparkTeller` hook): the spark (recording, scene, size, week) is already decided; its story can deliver it (the default) or hold it. The size word comes from the spark's own size draw as a quantile (`events.sparkMagnitudes`). A told spark doesn't also get the S2 spark words.
- Which triggers an archetype answers comes from its conditions (`trigger`, `sparkSize`); a simulation archetype without one answers the week.
- Activity (0-1): gigs, studio sessions, offers taken and releases with listeners (`activityListens`) in the last `activityWeeks`, over `activityFull` (new tuning, both places).
- Scarcity: per-archetype cooldown (any subject), one-time, at most `maxOpenOffers` open offers.
- Picks: eligible archetypes (T55) weighted with boosters, seeded. Streams are `Rng.For(seed, "event", "band" | "subjects" | "pick" | "luck", ...)`.
- Fired events get a luck seed and their circumstances (person, artist, venue, place) once, saved with the event and its offer, and all later draws (bills, windows, closures, new people) come from that seed.
- `Career.AnswerOffer(state, offerId, "accept" | "decline" | optionId)` and `Career.OpenOffers`: accept books a special gig (refused in plain words when the day has a gig or studio days), decline changes only the log, a decision's option runs its consequences. Enough for the engine and the spark rule; T64 builds the full lifecycle on it.
- Designer view: `Continue(explain: true)` adds an "Events" breakdown per day (activity and its parts, each band's gap, chance and roll, eligible archetypes with weights, boosters and subjects, blocked ones with the reason, the pick); Mondays and gigs get an "events" part.
- GigSim: `--set Events.Enabled=true` now works (bool fields), for runs with events on.

**Tests:** `Events/EventEngineTests.cs` (12) and `Events/EventsOffTests.cs` (+1):
- same save and choices give the same events and state; another seed differs;
- reload and replay is identical, circumstances included;
- a dormant band gets nothing, half the activity fewer events, a busy band about one per `meanDays`;
- minimum gap; a cooldown across different subjects; one-time; never more than two open offers, and ignored offers expire;
- gig events after `PlayGig`, week events only on Mondays, a digest each Monday with items; the explain view;
- sparks the same with events on and off (recording, scene, week, every recording's weekly listens and the fans) with a single released mid-run to catch id shifts, and a declined held spark as the only difference;
- a CareerSim-like run with events on, using archetypes that only talk, gives exactly the events-off career;
- a career on the live data files runs with events on.

Totals: Sim 470 (434 before T56), Save 38. GigSim's events-off output is byte-identical.

**Choices made:**
- **Ids:** everything the engine makes (events, offers, people, threads, their messages, special gig bookings) takes ids from its own counter, `NextEventId`, starting at 1,000,000,000. Before this, switching events on shifted later recording ids, and the spark stream is keyed by recording id. A told spark still uses up the id its S2 words would have taken. Both are pinned by the tests above.
- **Same sparks:** with the same seed, events on and off give the same sparks, except where a declined (or expired) held spark changes later listening. A spark's chance reads the recording's recent listens, so after a declined spark later sparks can differ. The test checks everything up to that spark and that the declined spark's contacts are the only thing missing.
- **Minimum gap:** a band's gap counts every event of that band, simulation-driven ones included; simulation events themselves ignore the gap and the daily chance.
- **Answers:** declining and expiry change nothing but the log. Answering lives in `Career.AnswerOffer`, because the spark rule needs decisions answered.
- **Not in T57:** Continue's stop for an offer that would expire before its next normal stop is left to T64 (its ticket has it). Thread dormancy and follow-up boosters are T60's.

**Left:**
- **T64:** Continue's stop for expiring offers, let-downs, cancelling accepted special gigs, refusal words.
- **T60:** dormancy, waking and follow-ups.
- **T66:** importance deciding own message or digest; the archetype's name is still the message title.
- **T71:** the unseen-rare boost.
- **Spark breakdowns:** there is no designer breakdown for spark stories yet (the hook has no breakdown).
- **CareerSim:** with events on, CareerSim careers shift because the player never answers anything (every shorter-edit spark is dropped), and bad weather and closures do their work. T72/T73 give the player an offer policy and measure it.
