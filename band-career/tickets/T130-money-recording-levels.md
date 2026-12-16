# T130 Money: recording levels per song

**Status:** done 2026-12-16 · **Where:** Mac (needs dotnet) · **Depends on:** T127, T126 · **Spec:** MONEY "Recording"

Home, basic studio and professional, chosen per song (album tracks mix freely); cost = level price x recording demands (T126, default 2); better facilities lift recorded appeal a little for demanding songs, never a song's character; small shortcoming risk for demanding songs on thin resources.

**Done when:**
- [x] Tests: cost follows level and demands; a professional studio helps a demanding song more than a simple one; reception effect stays small

**Built:** home 30, basic 150, professional 500 pounds a song, x 0.7-2.5 by demands. `RecordSingle` and `RecordForProject` take a level per song (default basic, which changes nothing about reception). At most +/-0.04 appeal, scaled by what the song needs; a demanding song at home or in a basic studio can fall short (-0.03). Each recording keeps its studio, cost and payer, with an empty producer slot for S6. GigSim bands record in a basic studio, at home if they can't pay for that, or save up.
