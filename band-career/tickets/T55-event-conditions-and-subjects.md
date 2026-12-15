# T55 Event conditions, subjects and boosters

**Status:** done (2026-12-15) · **Where:** Mac · **Depends on:** T54 · **Spec:** S4-events "Conditions, subjects and boosters", "Never the original artist"

Test first. Named C# conditions registered by name and composed with `all` / `any` / `not`; career-stage conditions (no stored stage); subject selectors (song, recording, album, venue, person, real artist, scene, publication) that lean away from recent subjects; boosters that only multiply weight. The real-artist selectors read only the active roster and drop any pairing of a real artist with a song they originally recorded that is in the player's catalogue (song metadata artist, normalised). A media selector picks from the media list: real names only for positive or neutral archetypes, made-up ones for complications.

**Done when:**
- [x] Each condition has a true and a false test on a small hand-built state; AND, OR and NOT compose
- [x] A booster never makes an archetype eligible
- [x] A selector never returns an inactive roster artist, and never pairs a real artist with their own original song from the player's catalogue; with no valid pairing the archetype isn't eligible
- [x] The media selector never returns a real name for a negative archetype or a dilemma

**Built:** (`Rules/Events/`)
- `EventConditions`: 30 named conditions (career stage from years active, gigs, releases, tier played and fans; songs, recordings, B-sides, albums, surprise favourites, reassessments; devoted and lapsed fans, eras, identity direction, sung-back; cast, threads, champions, station play, venue history, roster changes; free days, bookings and releases coming up, open offers; the trigger and the spark size). Composed with `all` / `any` / `not`. They only read; no career stage is stored.
- `EventSelectors`: 23 selectors over songs (any, overlooked, loved, most of some attributes, live favourite, unplayed for a while), recordings (the trigger's, old, unused, B-side, least known), albums, venues (tier, above the best played, historic, iconic, played; open ones only) and places, cast (`castBy`, or `new:<role>` when nobody fits, for T59 to create), real artists (`artistAny`, `artistFor` weighted by fit, affinity and sound), scenes, publications (closed ones never) and media.
- `EventSubjects` / `EventEligibility.Check`: conditions first, then subjects in order with backtracking (an earlier pick that leaves a later slot empty is retried), at least one variant that fits, then boosters multiply the weight. Subjects used by an event in the last `recentSubjectDays` are weighted by `recentSubjectFactor`. Seeded and read-only.
- `OriginalArtist`: the never-the-original-artist check, in the engine. A song's metadata artist is split on collaborations (`&`, `+`, commas, `feat.`, `and`, `with`, `vs`, `x`) and normalised like song keys (a leading "the" dropped too); it matches the artist's key, name and aliases. Applies to songs, recordings and every track of an album, whichever slot is picked first.
- `EventContext` (world, state, trigger), `CompileScope`, `DataArgs`; `EventConsequences` registers the consequence names only (T56 gives them their operations).

**Tests:** `Events/EventConditionTests.cs` (34: a true and a false case for every condition, a guard that every registered condition has one, composition, read-only), `Events/EventSelectorTests.cs` (11: boosters, the active roster, the original-artist rule incl. shared credits, aliases and albums, no valid pairing means not eligible, media for complications, media by spark, the recent lean, seeded picks, each selector).

**Choices made:**
- With no valid pairing the archetype is not eligible (rather than picked with an empty slot).
- Shared credits count: Bowie is never paired with "Under Pressure" (Queen & David Bowie), McCartney never with a Wings song through his aliases. Better to drop a pairing too many than name the original artist.
- Real-artist lines don't name the band's song title in the starting archetypes ("your new song"); T66 decides how lines name things.
- A complication with only real media to pick from is not eligible.

**Left:**
- Arguments for consequences and their operations (T56); cooldowns, one-time and frequency in the engine (T57); creating people from `new:<role>` subjects (T59); the per-save roster draw (T63).
