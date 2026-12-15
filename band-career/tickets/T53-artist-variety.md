# T53 Artist variety where the game picks songs (Mac)

**Status:** todo. Decision: DECISIONS.md "Yaniv's V2 songs rated (2026-12-15)".

The rated pool leans on a few artists (Springsteen 28, Neil Young 13, Randy Newman 12, Iggy Pop and Television 11). Wherever the game picks songs for the player, spread artists out; the player can still choose anything.

- A new band's starting songs: at most 1 per artist (tunable).
- Song suggestions (songs to learn, album track suggestions T41): at most a few per artist per list (tunable; T41 already has `album.maxTracksPerArtist`).
- CareerSim's adopted songs: the same rule, so simulated bands don't become cover bands of one artist by accident.
- A test per place; one shared helper.
