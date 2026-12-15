# T110 Festival data

**Status:** todo · **Where:** Mac · **Depends on:** T100 · **Spec:** S5-the-road "Data" (Festivals)

`festivals/*.json` in the shape in the spec: id, name, city, region, country, lat, lon, status, founded, ended, months, days, dailyAttendance, camping, identity, vibeTags, sceneMix (7 scenes), stages (id, name, kind, capacity, books), slots (time band, set minutes), bill, headlinerPool (artist, played years), fitPool, sources. Source data in `data-drafts/festivals/`: `festivals-south.draft.json` (88 festivals: France, Southern, Central and Southeast Europe, the Baltics, Israel; notes in FESTIVALS-SOUTH.md). The north file (UK, Ireland, Benelux, the German-speaking countries, the Nordics) and the US festivals are still to come. The drafts are combined files in a slightly different shape (`billStructure` with acts-per-day ranges, slots grouped by stage kind as time-band profiles, month names, a `check` field on headliner entries, free-text status); settle the shape, split into one file per festival, map their `region` names to region ids, validate, then move them in. `founded`/`ended` are recorded and never gate anything in the default all-time fantasy world. Edition dates drawn once per save per game year inside `months`. `festival` tuning section.

**Done when:**
- [ ] Every festival file loads and validates (region exists, sceneMix and stage books sum to 1, slots and bill present)
- [ ] An ended festival still has editions in the default world; edition dates are stable per save and year
