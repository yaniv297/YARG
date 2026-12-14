# T37 Venue looks: gigs load a YARG venue that fits the place

**Status:** todo · **Where:** Windows (Yaniv + Claude) · **Depends on:** T14, T21

Yaniv: download a big variety of YARG venues; a metal club and a folk club should look different, not one generic small venue; some may resemble real venues.

- Survey the downloadable and installed venues (name, preview, author). Tag each with a size tier (T1–T5) and a look (punk pub, metal club, folk room, indie club, jazz/seated, theatre, academy, arena...).
- A data file maps looks: named venue → its look-alike; else tier + the venue's main scene; else tier; else the player's normal rotation.
- The gig passes the pick through the venue hint YARG's own career uses (`BackgroundManager` career hint), extended to find custom `.yarground` files too.

**Done when:**
- [ ] A gig at a metal venue and one at a folk venue of the same size load different-looking stages
- [ ] A missing venue falls back silently to the normal rotation
