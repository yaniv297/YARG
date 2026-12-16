# T142 Count one person's talk once

**Status:** done 2026-12-16 (Yaniv ruled 12-16: yes, before job 2, as long as it removes duplicate discovery and fan conversion and doesn't limit genuine word of mouth) · **Where:** Mac · **Depends on:** T141 · **Source:** reports/hits-2026-12-16.md "T141", "Still open"

Someone who heard an EP or album talked about the record, and then, the next Monday, again about every track they had heard on it. One person's talk counted up to a dozen times; it reached new people, and some of those looked the album up.

**Fix:** each person talks once, in the album model (`AlbumWeek`):
- Whole-record listeners talk about the record, as strongly as the best thing on it moved them: the record itself or the song they liked best, whichever is stronger. Never once per song.
- Samplers (stopped early) talk about the one song they liked best among those they heard. That talk goes to the song as ordinary word of mouth: new people hear the song, and if it is a single some look the album up.
- People who came to the record from one of its singles already talked about the single: they don't talk again.
- In the weekly song model (`Listening`), people who reached a track through an EP or album add no talk about it (`PendingFromAlbum`, T141). Their plays, liking, fans and replays are unchanged.

No tuning changed, no new state. Tests: `TalkOnceTests` (album listeners add no talk about the song; each new album listener talks once, at least as strongly as about the record alone). `EventsOffTests` re-pinned: with the rule neutralised the run is the T141 one byte for byte. Measured in reports/hits-2026-12-16.md, section "T142".
