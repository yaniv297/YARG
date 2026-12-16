# T107 Tours and the route planner (Sim)

**Status:** todo · **Where:** Mac · **Depends on:** T106 · **Spec:** S5-the-road "The route planner (Sim side)"

`Career.PlanTrip(state, draft)`: reachability per leg, each gig's booking answer and forecast, conflicts (bookings, studio days, other trips, permit planning), the return trip added, the money estimate, suggestions (next cities by distance, draw and listeners; fill a gap; a sensible order). No state change. `Career.ConfirmTrip` books every date or none. Trip names (default, renamable). Festival dates and support itineraries are fixed legs the planner works around. No tour-type menu.

**Done when:**
- [ ] The planner returns answers, conflicts, the return trip and an estimate without changing the state
- [ ] Confirming books every date or none; a refused Stockholm date leaves nothing booked
- [ ] Suggestions rank nearby cities with a following above distant unknown ones
- [ ] 12-16: a tour says what it promotes (new record, single, anniversary, catalogue, comeback) and its objective (fill the shows, new markets, promote the record); the suggested promotion split follows the objective and can be edited per city
- [ ] 12-16: one production level per tour (in the van, with a crew, full production): it carries bigger shows and ticket prices, never raises demand by itself, never saves a bad set
- [ ] 12-16: up to half the nights of a tour of four or more dates can be simulated in full with mastered, live-tested songs and no penalty; opening, closing, live debuts, the first show in a new country and a real step up in venue size are always played, marked in the plan with the playing time
- [ ] 12-16: dates can be added to a confirmed tour where venue, demand, travel and money allow; dropping one costs a fee and goodwill in that city, less with more notice
- [ ] 12-16: a tour after years off the stage is a comeback; constant touring without records is not
- [ ] 12-16: a summer tour mixes festival dates and the band's own shows: confirmed slots are fixed legs, festivals on the route are suggested by date, distance and fit, and cities are suggested for the days between; waiting applications are shown and don't block booking (needs T111, T112)

Rulings: DECISIONS "Touring, second grilling" (both rounds); they win over the spec.
