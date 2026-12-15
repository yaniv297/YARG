# T45 Identities and eras

**Status:** done · **Where:** Mac · **Depends on:** T40, T42 · **Spec:** S3-albums "Identities and eras"

Current direction (latest release, project in progress, recent live); public identity (22 attributes weighted by who knows and cares about each release, moving slowly); eras from sustained change across all 22 attributes, albums weighing most, recognised in hindsight; one-offs stay temporary departures; automatic names; player renaming.

**Done when:**
- [x] One acoustic EP between two similar albums doesn't start an era; two albums in a new sound do
- [x] A failed experiment barely moves public identity; a widely heard one moves it clearly
- [x] A renamed era keeps the player's name

**Built 12-15:** `Rules/Albums/Identity.cs`: `IdentityWeek` (Mondays, after reassessment): eras and public identity; `Career.IdentityOf` (public identity, current direction, the gap between them, eras) and `Career.RenameEra`. State: `BandIdentity.Pending` (changed releases waiting to see if the change holds), `Era.Departures` (one-offs inside an era). Automatic names in `AlbumWordTemplates.EraNames` ("the {record} years" and two more). Event `EraRecognised`.
**Tests:** `Albums/IdentityTests.cs` (5: the three checks above, the current direction follows the latest work at once while public identity lags, identity state round-trips).

**Choices made:**
- A release's sound = its tracks' attribute averages (and, for EPs and albums, their variation). Distance = root-mean-square over the attributes (0..10 scale), plus half the variation distance when both records have one.
- Eras are built as releases come out: a release within `album.eraDistance` of the current era joins it; a release away from it waits in Pending; the waiting releases start a new era (recognised in hindsight, starting with the first of them) once they weigh `album.eraSustain` (album 1, EP 0.5, single 0.25, so two albums). A return to the era's sound turns whatever waited into temporary departures; a change that doesn't sound like the other waiting changes makes those departures too.
- Public identity: each week it moves `album.identityDrift` (5%) toward what the people who care hear: each out recording by its engaged listeners and core, each EP or album by its committed listeners and core, the last eight gigs' songs by the London fans. Set outright the first time.
- Current direction (derived, never stored): the latest release, the project in development and the recent live songs, averaged.
- Era names come from the defining record: its first album, else EP, else single. An automatic name changes only while the player hasn't renamed it.
- `album.eraDistance` is 2.0: on the live data a new song in a band's own style sits about 1.7 from its identity (p90 about 2.5) and an album's average much closer, while punk to a sad folk record is about 3. Placeholders: every number under `album.identity`, `identityDrift`, `eraDistance`, `eraSustain`.

**Left:** era words, "known for old material" words and the era in the album story (T47).
