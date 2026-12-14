# T41 Track suggestions

**Status:** todo · **Where:** Mac · **Depends on:** T39, T40 · **Spec:** S3-albums "Track picking"

`Career.SuggestTracks(state, projectId)`: once the tracklist has `album.suggestAfterTracks` (3) songs, up to `album.suggestCount` (10) library songs, mastered or not, close to the album's sound and mood (profile averages, spread allowed) and the scenes it fits best. Each carries readiness and a reason in words, never a score. Leaves out chosen tracks and anything that would break the artist cap; untagged songs only as a last resort. It never ranks, scores or comments on the tracks already chosen.

**Done when:**
- [ ] No suggestions below the minimum; unmastered library songs can be suggested
- [ ] Suggestions never include chosen tracks or a fourth song by one artist, and return nothing about the chosen tracks
- [ ] A sad, quiet tracklist gets sad, quiet suggestions
