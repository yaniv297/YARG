# T113 Festival lineup poster

**Status:** todo · **Where:** Mac · **Depends on:** T110, S4 artist roster · **Spec:** S5-the-road "Festivals" (Lineup poster)

`Career.FestivalPoster(state, festivalId, year)`: per day and stage, acts by billing level following `bill`, drawn from the save's active roster (S4) by affinity (sceneMix, stage books, headlinerPool and fitPool as boosts), stature (career state sets billing) and availability (active that year, one festival at a time). If the roster can't fill a line, fewer acts are billed (fictional bands only if S4 provides them; chart artists are S8). Artists only, never their songs or albums. Real artists only in positive slots. Seeded per save, festival and year. The band's line is placed in its slot; the poster of a played edition is stored in the history as generated.

**Done when:**
- [ ] Same save and year, same poster; only roster artists active that year are billed; major acts sit above emerging ones
- [ ] The band appears in its slot; the stored poster never changes when the roster moves on
- [ ] No real artist ever appears in a negative line
