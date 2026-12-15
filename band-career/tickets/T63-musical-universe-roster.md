# T63 The musical universe: roster and artist states

**Status:** todo · **Where:** Mac · **Depends on:** T54, T61 · **Spec:** S4-events "The musical universe: roster and artist states"; DECISIONS "The Musical Universe"

Test first. All-time fantasy (Year 1, Year 2...): at band creation a seeded, persistent roster of `universe.rosterSize` (150-300) artists drawn from the 400, 20-40 major or legendary; each with a career state (emerging, established, major, legendary, inactive, returning) starting from real stature with a small reversal chance; a yearly step where artists enter, rise, go quiet and return (arcs, not a fixed share), with a state history; the `rosterChanged` condition for returns and farewells. Active = every state but inactive. The year changes names only. No real artist's songs or records are named in S4; world releases come with the S8 world catalogue, which builds on these career states.

**Done when:**
- [ ] Same seed, same roster and yearly steps; different seed, different roster
- [ ] Starting states mostly follow real stature; reversals are rare
- [ ] An inactive artist is never named by any event; a returning artist can open a support-slot offer
