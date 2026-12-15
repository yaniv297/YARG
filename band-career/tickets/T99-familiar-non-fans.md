# T99 Familiar non-fans: songs remembered from gigs

**Status:** todo · **Where:** Mac (needs dotnet) · **Depends on:** T78 · **Spec:** DECISIONS "CareerSim part 1 reviewed (2026-12-16)"

People can know a song without being fans of the band: they heard it at a gig (or later a festival or support slot), it stuck, and when the record comes out they recognise it, look it up, or send it to a friend. Today only the band's fans get the live head start (T78), and it adds about 1% to a live favourite's peak because fans hear new singles anyway.

- Keep, per scene, how many non-fans heard each unreleased song live and liked it (from the gig crowd's locals and their reaction to that song), fading slowly over months.
- When the record comes out, some of them become immediate listeners in its first weeks (contacts, not liking): the record's own appeal still decides whether they like it.
- Never an appeal bonus. Especially valuable later for support tours and festivals (S5), where most of the crowd aren't fans.

**Done when:**
- [ ] Tests: a song played often to non-fan crowds gets more first-month public listeners than the same song unplayed, with the same like rate; the memory fades
- [ ] The choice experiment's `--no-head-start` shows the live favourite's head start, now including non-fans
