# T61 Real artists: list, guide and pipeline

**Status:** done · **Where:** Mac · **Depends on:** nothing · **Spec:** S4-events "Real artists"

`band-career/artist-rating/`, built like `band-career/rating/`: Claude drafts the artist list across all seven scenes (400 to start, more later; spread across six tiers: legendary, major international, established alternative, respected cult, specialist, smaller independent; the draft notes each artist's tier); a rating guide; `make_batches.py` (about 25 artists a batch, with calibration artists); `import_artists.py` validating fields (affinities, sound leaning, stature as the starting tendency, credibility per scene, cross-scene links, event roles, era: active years and reunions, confidence), applying `overrides.csv` and writing `real_artists.json`. Positive and neutral roles only; no song or album fields (real songs belong to the S8 world catalogue, a separate file). The fields include credibility per scene (trust) apart from stature (reach).

**Done when:**
- [x] `make_batches.py` writes self-contained prompts
- [x] `import_artists.py` rejects bad headers, unknown names, out-of-range values and unknown roles, and applies overrides
- [x] Tested with a fake reply
- [x] The draft list has about 400 artists across all seven scenes and all six tiers, not dominated by the famous
