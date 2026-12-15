# T80 Real artists: event chances derived from their numbers

**Status:** todo · **Where:** Mac (needs dotnet) · **Depends on:** T55, T56 · **Spec:** S4-events "Real artists"; DECISIONS "Artist ratings, second look (2026-12-16)"

Roles are no longer rated: ChatGPT gave every artist nearly every role, because almost any musician *could* recommend, headline or cover. How *likely* an artist is to take each event comes from their existing numbers instead. The real-artist selectors weight candidates per event:

| Event | Main factors |
|---|---|
| recommends your record | musical affinity with the record's scene, openness |
| invites you as support (`headline`) | their stature above yours, compatibility, relationship |
| cites you as an influence | your band's artistic reputation, their openness |
| covers your song | the song's attachment, musical compatibility, openness |
| curates you (festival, playlist) | their credibility, stature, artistic affinity |
| supports your band (`support`) | your stature above theirs, relationship |

**Style match first (Yaniv, 2026-12-16).** Who the band opens for, who supports it and who collaborates with it fit the band's genre, branches and sound (affinity, branch overlap, sound leaning). Leftfield artists (low affinity, high openness) can still cover or praise the band, but rarely, and the event text marks it as a surprise ("an unlikely fan"), never as natural. Support and headline slots never go leftfield.

`known_in` decides where an artist's endorsement, support slot or event counts most. It never sets a country's touring difficulty: the artist list reflects Yaniv's taste, not the world's music industry, and country demand comes from the audience and scene model.

A non-empty `events` list on an artist still limits them (an optional artist-specific modifier); empty means any role.

**Done when:**
- [ ] One weight function per role, with the factors above, in tuning (`events.artistWeights`, C# defaults and tuning.json)
- [ ] Tests: an open, high-affinity artist recommends far more often than a closed, low-affinity one; a support invite needs the artist bigger than the band; a support slot needs the band bigger; known_in raises an artist's weight for events in that country
- [ ] Tests: a punk band's support slots and headliners come from punk-compatible artists; a leftfield cover carries the surprise wording
- [ ] EventSim (T72) reports the spread of artists per role, and no single artist dominates a role
