# T57 Event engine: hooks, bands, activity and scarcity

**Status:** todo · **Where:** Mac · **Depends on:** T55, T56 · **Spec:** S4-events "The engine", "Frequency bands, activity and scarcity", "Designer breakdown"

Test first. Hooks in `Continue` (daily; Monday after `Listening.Week`) and `PlayGig` (after the gig). Frequency bands (detail, meaningful, major, extraordinary) with a daily chance scaled by activity and a minimum gap per band; simulation-driven events fire when the Sim reports them; weighted, seeded picks with their own `Rng.For(seed, "event", ...)` streams; per-save cooldown by archetype, one-time, rare, at most 2 open offers; each event's circumstances (who, where, the crowd, a luck seed) drawn once at creation and saved, so a reload never rerolls them; the designer breakdown for each pass.

**Done when:**
- [ ] Same save and choices give the same events; a different seed gives different ones
- [ ] Reloading a save and replaying gives an event the same circumstances; only a different performance changes the result
- [ ] With `events.enabled` false every S1-S3 test result is unchanged
- [ ] A dormant band gets almost nothing, a busy one more; a cooldown blocks the same archetype with a different subject; a one-time archetype never repeats
