# T01 Rating pipeline

**Status:** done · **Where:** Mac · **Depends on:** — · **Rules:** S1-rules §3

Rating guide, batch prompts and an importer for ChatGPT's answers (`rating/`).

**Done when:**
- [x] `make_batches.py` writes self-contained prompts with 3 calibration songs each
- [x] `import_ratings.py` validates replies (header, keys, ranges, confidence), reports drift, applies `overrides.csv`, writes `song_attributes.json`
- [x] Tested with a fake reply
