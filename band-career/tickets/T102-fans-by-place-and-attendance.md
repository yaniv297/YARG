# T102 Fans by place, attendance anywhere, fatigue from overlapping audiences

**Status:** todo · **Where:** Mac · **Depends on:** T101 · **Spec:** S5-the-road "Fans by place", "Attendance anywhere and fatigue from overlapping audiences"

`Fans` becomes place -> scene -> devoted/casual (a place is a city id or a region id). Gig fans belong to the gig's city; region-pool fans who come to a show move into that city. Who can come to a gig in city c: its own fans + the region pool x the city's share of the region's gig-goers + a small travelling share (`road.travelShare`, devoted travel more). Room for growth per city (`1 - cityFans / sceneAudience[c]`), never a cap. Buzz per region. `Attendance.Compute` uses the venue's city. Fan fatigue per city from the days since that audience last had a show: a gig there, a gig within `road.overlapKm` (at `road.overlapShare`), or a festival in its region. Venue fatigue unchanged; no tour-repetition term anywhere. Test-first.

**Done when:**
- [ ] Region-pool fans come to a city gig by the city's share; fans who came move into the city's place; nobody is counted twice
- [ ] Two gigs in nearby cities on consecutive nights tire the shared audience; the same set in two distant cities costs nothing
- [ ] At home, with one city, attendance and fatigue give the S1 numbers exactly
