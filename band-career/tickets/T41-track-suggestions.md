# T41 Track suggestions

**Status:** done · **Where:** Mac · **Depends on:** T39, T40 · **Spec:** S3-albums "Track picking"

`Career.SuggestTracks(state, projectId)`: once the tracklist has `album.suggestAfterTracks` (3) songs, up to `album.suggestCount` (10) library songs, mastered or not, close to the album's sound and mood (profile averages, spread allowed) and the scenes it fits best. Each carries readiness and a reason in words, never a score. Leaves out chosen tracks, recordings already on another EP or album, and anything that would take an artist past `album.maxTracksPerArtist` (always, even though the tracklist itself isn't limited by default: Yaniv, 12-15, the cap only shapes suggestions); untagged songs only as a last resort. It never ranks, scores or comments on the tracks already chosen.

**Done when:**
- [x] No suggestions below the minimum; unmastered library songs can be suggested
- [x] Suggestions never include chosen tracks or a fourth song by one artist, and return nothing about the chosen tracks
- [x] A sad, quiet tracklist gets sad, quiet suggestions

Code: `Rules/Albums/Career.Suggestions.cs`; tests `Albums/TrackSuggestionTests.cs`.
