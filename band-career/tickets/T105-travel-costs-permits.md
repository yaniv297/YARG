# T105 Travel, whereabouts, costs and permits

**Status:** todo · **Where:** Mac · **Depends on:** T100 · **Spec:** S5-the-road "Travel, whereabouts, costs and permits"

`road` tuning: road distance (1.25 x great-circle), same-day distance, km per travel day, crossings between road groups, flights (one travel day, two across the Atlantic), costs (per road km, crossing fare, flight bands, backline hire on flown dates, accommodation x costLevel, per travel day), permits per country (one US permit covers every US region). Fees vary by city: the tier fee times the city's `feeLevel`, separate from `costLevel` (S5 Q1). Whereabouts on every date (home, a city, travelling): no home booking or studio day while away (new refusal "you're away then"). Continue passes travel and off days without stopping; Mondays still tick. Costs paid on the day, in tuning units shown in the home currency at the fixed rate. No tiredness anywhere.

**Done when:**
- [ ] Travel days pass through Continue; there's no home booking or studio day while away
- [ ] A trip's cost is transport, accommodation and travel days only, varying with city cost level
- [ ] Fees follow a city's fee level and costs its cost level, independently
- [ ] A permit is needed inside its planning window and covers several dates; no tiredness term exists
