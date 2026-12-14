# T04 Sim foundation: tests, RNG, data, song lookup

**Status:** done · **Where:** Mac (code); tests run with dotnet · **Depends on:** T03 · **Rules:** S1-rules §2, §3

NUnit project in `band-career/tests/` compiling the Sim sources (C# 9). `Rng.For`, resonance draw, world/tuning/attribute loading from strings, song lookup with fallbacks. `SongKey` treats id `0` as missing.

**Done when:**
- [x] Same seed + parts = same numbers; different parts differ
- [x] Resonance distribution: mostly neutral, some ±15%, rare ±30%
- [x] Lookup: key, then artist|title, then genre default (flagged untagged)
