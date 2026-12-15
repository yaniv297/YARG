# T53 Artist variety where the game picks songs (Mac)

**Status:** done. Decision: DECISIONS.md "Yaniv's V2 songs rated (2026-12-15)".

The rated pool leans on a few artists (Springsteen 28, Neil Young 13, Randy Newman 12, Iggy Pop and Television 11). Wherever the game picks songs for the player, spread artists out; the player can still choose anything.

- [x] A new band's starting songs: at most 1 per artist (tunable).
- [x] Song suggestions (songs to learn, album track suggestions T41): at most a few per artist per list (tunable; T41 already has `album.maxTracksPerArtist`).
- [x] CareerSim's adopted songs: the same rule, so simulated bands don't become cover bands of one artist by accident.
- [x] A test per place; one shared helper.

**Built:**
- `ArtistVariety.Spread(ranked, artistOf, maxPerArtist, count, counts)`: the shared helper. Keeps the ranking order, skips a song that would take its artist past the cap, can count songs already chosen (an album's tracklist). Artist names are normalised like song keys (`ArtistVariety.Key`). No artist name, or a cap of 0, means no cap.
- `Career.StartingSongs(ranked, count)`: `variety.startingPerArtist` (1).
- `Career.NewMaterial(state, ranked, count)`: songs to learn picked for the band, skipping the repertoire, `variety.suggestionsPerArtist` (2) per list.
- `Career.SuggestTracks` (T41) now goes through the helper, keeping `album.maxTracksPerArtist` (3) counted with the tracklist.
- CareerSim (`tools/GigSim/CareerCmd.cs`, three lines): its 40 starting songs through `StartingSongs`, `EnsureMaterial`'s batches of 6 through `NewMaterial`, and the reinvention's 30 through the helper at `suggestionsPerArtist`.

**Choices made:**
- The game has no starting-song or songs-to-learn picker yet (the player picks starting songs through the library search). `StartingSongs` and `NewMaterial` are the Sim functions such a screen (and CareerSim) calls; the ranking is the caller's.
- "A few per list" is 2. The cap is per list, as the ticket says: songs the band already has don't count against it (CareerSim's later batches can still add more by an artist, at most 2 at a time).
- Album suggestions keep their own cap (3, with the tracklist) rather than the new 2.
- CareerSim's changed starting sets mean its numbers move a little from earlier reports. `ChoiceCmd`, `TimeCmd`, `MatrixCmd` and the other GigSim commands still pick their songs as before.

Code: `Rules/Repertoire/ArtistVariety.cs`, `Rules/Albums/Career.Suggestions.cs`, `World/VarietyTuning.cs`; tests `Repertoire/ArtistVarietyTests.cs`.
