# T104 Live reputation at three levels

**Status:** todo · **Where:** Mac · **Depends on:** T102 · **Spec:** S5-the-road "Live reputation at three levels"

Local (per city), regional (per region) and global standing, 0..1, words only. Each gig moves the city's standing, other cities' by a share that falls off with distance and is scaled by regional affinity (full within a region), the region's by `road.repRegionalSpill`, neighbouring regions' by their affinity, and the world's by `road.repGlobalSpill`; festivals weigh more (`festival.repWeight`); slow fade. Regions are touring circuits, not countries (S5 Q9). Effects through existing levers only: more curious locals (`road.repLocalBonus`, modest) and better odds in S4 offers. Listeners and popularity never feed it. Bad shows spread gradually (S5 Q6): a bad night hits its city's standing; the S1 3-in-5 rule counts each region's last 5 gigs and damages that region only; damage in two or more regions within a year (placeholder) lowers the global standing; one bad gig never triggers damage.

**Done when:**
- [ ] A strong show raises the city's standing most, the region's a little, the world's hardly; a nearer city gains more than a farther one, and a high-affinity region more than a low one (Copenhagen helps Malmö more than Helsinki)
- [ ] Listeners alone never raise live standing
- [ ] Three bad gigs in five in one region damage that region only; one bad gig never does; damage in two regions within a year lowers the global standing; a home-only band behaves as in S1
