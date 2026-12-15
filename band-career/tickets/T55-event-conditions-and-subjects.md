# T55 Event conditions, subjects and boosters

**Status:** todo · **Where:** Mac · **Depends on:** T54 · **Spec:** S4-events "Conditions, subjects and boosters", "Never the original artist"

Test first. Named C# conditions registered by name and composed with `all` / `any` / `not`; career-stage conditions (no stored stage); subject selectors (song, recording, album, venue, person, real artist, scene, publication) that lean away from recent subjects; boosters that only multiply weight. The real-artist selectors read only the active roster and drop any pairing of a real artist with a song they originally recorded that is in the player's catalogue (song metadata artist, normalised). A media selector picks from the media list: real names only for positive or neutral archetypes, made-up ones for complications.

**Done when:**
- [ ] Each condition has a true and a false test on a small hand-built state; AND, OR and NOT compose
- [ ] A booster never makes an archetype eligible
- [ ] A selector never returns an inactive roster artist, and never pairs a real artist with their own original song from the player's catalogue; with no valid pairing the archetype isn't eligible
- [ ] The media selector never returns a real name for a negative archetype or a dilemma
