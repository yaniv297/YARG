# T126 Recording demands (idea)

**Status:** approved 2026-12-16 (money round 2), built with the money spec · **Where:** Mac (rating pipeline, Sim) · **Depends on:** the money spec · **Spec:** DECISIONS "Money, grilling round 1" (last bullet)

An optional 1-5 song field for how much a song costs to record (instrumentation, session players, orchestration, overdubs, engineering), separate from musical complexity. It multiplies the recording cost moderately (about 0.7x for 1 to about 2.5x for 5, around a standard band song at 2). No studio-level locks; a demanding song on thin resources has a small risk of shortcomings. Default 2 when unrated.

**If approved:**
- [ ] `recording_demands` as an optional column in the song rating batches (band-career/rating), imported into song_attributes.json; unrated = 2
- [ ] Recording cost uses it; tests for cost by level and the default
- [ ] Rated gradually with future batches; never blocks the first playable
