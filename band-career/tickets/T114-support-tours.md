# T114 Support tours

**Status:** todo · **Where:** Mac · **Depends on:** T107, T111, S4 event engine · **Spec:** S5-the-road "Support tours"

Offers from S4 with a headliner (a roster artist active that year, or a fictional band if S4 provides one) and an itinerary. Shorter sets (`support.setMinutes`), a share of the fee (`support.feeShare`), travel costs the band's. The headliner's crowd: venue mostly full (`support.headlinerFill`), the headliner's scene mix, arriving during the set (`support.arrival`); the band's own fans in the city come first. Fans placed in the gig's city. The run's facts (how most nights went) feed an S4 thread with the headliner. Asking to support (S5 Q7): the player can ask a roster artist active that year, even one far above the band; the answer, after a few days, comes from musical fit, relative stature (lower odds the bigger the gap), the band's draw in the artist's cities, past relationships (S4 warmth and threads), availability and a little luck; a yes becomes a normal support offer; a no starts `support.askCooldownDays` for that artist.

**Done when:**
- [ ] A support set is shorter, pays less, plays to the headliner's crowd and wins new faces
- [ ] Conflicts are shown before accepting; declining changes nothing
- [ ] A strong run produces the facts S4 needs to start a relationship
- [ ] Asking: the odds fall as the stature gap grows; a yes becomes a support offer; the same artist can't be asked again until the cooldown ends
- [ ] Yaniv, 12-16: the crowd came for someone else. The same set wins a clearly smaller share of them than of strangers at the band's own show; many arrive late; musical fit and a great set make the difference
- [ ] Offers range from one or two gigs to a whole tour
