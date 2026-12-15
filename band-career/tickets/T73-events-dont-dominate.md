# T73 Events don't dominate: CareerSim balance check

**Status:** todo · **Where:** Mac (needs dotnet) · **Depends on:** T72 · **Spec:** S4-events "Events must not dominate"

CareerSim runs the S2 and S3 strategies with events off and on. With events on, fans (London and elsewhere), peak listens, album listeners, acclaim and outcome buckets stay within `events.balance` of events off; the same seed gives the same sparks, and what a credible artist's trust adds afterwards (word of mouth, catalogue exploration) counts in the tolerances; no archetype brings more than `maxArchetypeFanShare` of a career's fans in more than a few careers. Fixes go into event weights, windows or special gig crowds, never S2/S3 numbers.

**Done when:**
- [ ] The check runs as part of CareerSim and fails loudly when a tolerance is broken
- [ ] It passes on the first content pass, or the report says which archetypes break it
