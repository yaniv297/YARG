# T141 Singles and their album count the same listeners twice

**Status:** done 2026-12-16 (Yaniv ruled 12-16: fix it now) · **Where:** Mac · **Depends on:** T140 · **Source:** reports/hits-2026-12-16.md "Still open"

Someone who hears an album also hears its singles on it. The model then counted them as new single listeners who "look up the album" (`album.singleSpill`) and sent them back to the album as if they were new people.

**Fix:** a recording now remembers which of its new listeners came from an EP or album (`RecordingAudience.PendingFromAlbum`, `LastNewFromAlbum`). Only the single's other new listeners (word of mouth, radio, campaigns, its own fans) look the album up. Album listeners still hear and play the single, and replays are untouched. No tuning changed. Test: `AlbumListeningTests.OnlySingleListenersWhoFoundItElsewhereLookUpTheAlbum`. Measured in reports/hits-2026-12-16.md, section "T141".

**Still open (a design question, not decided):** album listeners still talk about each track as well as about the album; see the report. Ruled and fixed in T142.
