# T141 Singles and their album count the same listeners twice

**Status:** todo (for Yaniv to rule) · **Where:** Mac · **Depends on:** T140 · **Source:** reports/hits-2026-12-16.md "Still open"

Someone who hears an album also hears its singles on it. The model then counts them as new single listeners who "look up the album" (`album.singleSpill`) and sends them back to the album as if they were new people. This loop is most of why a strong album with two singles first reaches 3 million plays a week in a 500,000-person scene (with the look-up switched off as a test: 0.8 million, near the album alone). Possible fix: only single listeners who didn't come from the album look it up. Not decided.
