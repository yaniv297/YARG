# T101 Home city and the save migration

**Status:** todo · **Where:** Mac · **Depends on:** T100, T15 · **Spec:** S5-the-road "Home city and the migration", "Where the decisions disagree"

`CreateBand` takes a home city (default `london`; only cities with `home: true`). `CareerState.CityId` becomes `HomeCityId`. "London fans" become home fans in every word template (city name or "home"); `release.londonShare` is retired. Money shows in the home currency at a fixed rate per currency from data (S5 Q2; never a live exchange rate). Migration v1 to v2 in `StateMigrations`: home fans unchanged; elsewhere fans split over region places by listener share x reach from the home region x geographic affinity (largest remainder, exact totals); recordings' and albums' listeners split the same way; `LiveRepDamagedUntil` and `Buzz` become the Britain and Ireland region's. The fan-by-place storage itself lands in T102; this ticket defines the v2 shape with T102 and writes the migration.

**Done when:**
- [ ] A band can be created in any home-eligible city and nowhere else; London is the default
- [ ] A v1 London save loads with the same home fans, exact totals everywhere, bookings and history intact (MigrationTests)
- [ ] A home-only career gives the same gig and release results as before; no new template says "London fans" for a non-London band
