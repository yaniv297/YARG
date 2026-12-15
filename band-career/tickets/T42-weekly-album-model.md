# T42 Weekly album model

**Status:** done · **Where:** Mac · **Depends on:** T39, T40, T28 · **Spec:** S3-albums "Whole-album appeal", "The weekly album model", "Track exposure and favourites"

Monday tick per album per scene after the S2 tick: exposure (following as a bigger event, album campaigns small/big, single spill, word of mouth from newly committed, catalogue exploration, live play) → new listeners → committed or sampler. Album appeal = tracks (soft mix of the best tracks; no weak-track penalty, a weaker track only gets fewer listeners of its own) + scene shape taste + small closer and order terms + bounded album resonance + noise. Samplers stop early (opener holds them strongly); committed hear every track. Every track heard is a contact for its recording; surprise favourite flag. Fans with a higher devoted share, once per person across the catalogue; recognition for London fans.

**Done when:**
- [x] A stronger opener keeps more samplers; committed listeners hear every track
- [x] A quiet interlude lowers album appeal less than its single appeal would suggest
- [x] A later track can end with more engaged listeners than the album's singles
- [x] Nobody converts twice across singles and albums; promotion raises reach, never liking; same seed, same history

**Built 12-15:** `Rules/Albums/AlbumAppeal.cs` (album appeal parts per scene: tracks, shape taste, closer, order, album resonance, noise; `Career.AlbumAppeal`, `Career.PromoteAlbum`), `Rules/Albums/AlbumWeek.cs` (Monday tick after S2), `Resonance.Album`, `AlbumTracks` helpers in `AlbumProfile.cs`. S2 changes in `Rules/Records/Listening.cs`: album-first tracks get no follow of their own (fans meet them through the album), albums count in the follow split, track contacts from albums go to `RecordingAudience.Pending` (public) and `PendingFans` (fans) and are turned into listeners by S2 the next Monday; met-the-band counts albums. Live play also reaches out albums holding the song (`Career.Gig.cs`). New events: `AlbumReleased`, `SurpriseFavourite`.
**Tests:** `Albums/AlbumListeningTests.cs` (12 tests: the four checks above plus campaigns EP/album only, album fans devoted + London recognition, advance singles build an audience, new fans explore old albums, and an album in the making never changes the singles draws).

**Choices made:**
- Tracks term = soft mix of the best 4 tracks (rank weights 0.6^rank x minutes). No weak-track penalty (DECISIONS); a weak track is simply outside the top 4.
- Shape taste uses T40's shape and length words as features (eclectic/restless vs steady, build/arc/wind-down, short songs vs long pieces/double), times the scene's `albumShape`, capped at `album.shapeTaste.max`.
- Samplers vs committed by the album's liking (logistic around `album.likeMid`); fans get the S2 fan warmth on top. Samplers stop by the opener's hold, then each later track's hold; committed hear every track.
- Single spill only from tracks already out as singles (plus their engaged audience in release week). Album campaigns (small/big) are a `Promotion` with `ReleaseId`; they buy reach only.
- Album fans start with `album.devotedShare` (30%) devoted; a person converts once across singles and albums (shared met/heard counts, clamped so album "heard" never exceeds the scene's people).
- Surprise favourite: a track that wasn't a single ending with more engaged listeners than every single on the album, once at least `album.surpriseMinEngaged` people are engaged; needs at least one single on the album.
- Determinism: own streams (`album-appeal`, `album-fans`, `resonance/album`); with no album out the singles model is bit-identical (test, plus a GigSim smoke diff against HEAD).
- Placeholders: every new number under `album` in tuning.json (see its note). Live-data check 12-15: `likeMid` moved to 0.3 (real records of strong songs sum to about 0.3, singles use 0.25).

**Left:** album messages in the inbox (T47); CareerSim strategies that make albums (T48). Later singles were added 12-15 (below).

**Later singles (12-15, with T44-T46):** a track of an EP or album that is already out can go out as a single through the S2 flow (`ScheduleSingle`), A- or B-side. The recording carries on: its first release stays the record, `AppearsOn` gains the single, the single's `ProjectId` names the record (not an advance single). It goes out as a single only once. In S2 it is a fresh release again from the single's date (fans' follow, B-side follow, campaigns starting with the single); its newly engaged listeners spill over to the album (`album.singleSpill`), so the album gains listeners. Moving keeps a single on its side of the record (advance before, later after); cancelling puts the track back to the record only, and a campaign booked for it runs from today. Tests: `AlbumProjectTests.ALaterSingleFromAReleasedAlbumUsesTheSingleFlowOnItsRecordings`, `AlbumListeningTests.ALaterSingleBringsItsAlbumNewListeners`.
