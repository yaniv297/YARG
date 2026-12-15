# T107 Tours and the route planner (Sim)

**Status:** todo · **Where:** Mac · **Depends on:** T106 · **Spec:** S5-the-road "The route planner (Sim side)"

`Career.PlanTrip(state, draft)`: reachability per leg, each gig's booking answer and forecast, conflicts (bookings, studio days, other trips, permit planning), the return trip added, the money estimate, suggestions (next cities by distance, draw and listeners; fill a gap; a sensible order). No state change. `Career.ConfirmTrip` books every date or none. Trip names (default, renamable). Festival dates and support itineraries are fixed legs the planner works around. No tour-type menu.

**Done when:**
- [ ] The planner returns answers, conflicts, the return trip and an estimate without changing the state
- [ ] Confirming books every date or none; a refused Stockholm date leaves nothing booked
- [ ] Suggestions rank nearby cities with a following above distant unknown ones
