# T54 Events: data files and state

**Status:** todo · **Where:** Mac · **Depends on:** T38 · **Spec:** S4-events "Data files", "State additions"

Test first. Schemas and loader for `events.json`, `cast.json`, `real_artists.json` , the `places` list and venue marks (historic, iconic) in `cities/london.json`, and the media list (real and made-up TV series, films, games, radio, with the scenes and spark sizes each suits); the `events` and `universe` sections in tuning.json (code defaults = tuning.json); state additions (`EventLog`, `Offers`, `Cast`, `Threads`, `Roster`, `HeldSparks`, `Booking.Special`, message links, closed publications/shows, venues closed for a while with a reopening date or for good), each event's and offer's circumstances fixed at creation (who, where, the crowd, a luck seed), offer status `cancelled` with the notice given, a let-down count per cast member, and each archetype's specificity (broad or names an existing song, recording or album), sparse and copied in `CareerState.Copy.cs`. The `events.enabled` switch.

**Done when:**
- [ ] The loader refuses an unknown condition, selector or consequence name and names the archetype; every follow-up names an existing archetype; an archetype with a real-artist subject or a real media name must be positive or neutral; negative archetypes and dilemmas only take made-up media; every archetype is marked broad or specific
- [ ] Foundation copy tests pass with every new field (event circumstances and let-downs included); old saves load with the new fields empty
- [ ] tuning.json `events` and `universe` sections are identical to the code defaults
