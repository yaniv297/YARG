# T108 Tour setlists (Sim)

**Status:** todo · **Where:** Mac · **Depends on:** T107, T103 · **Spec:** S5-the-road "Tour setlists (Sim side)"

Master set with fixed, alternate and rotating slots (each PLAY or SIM); city sets; `Career.TonightsSet` (city set or master with rotations, cut to the venue's slot minutes, at least `resolution.minManualSlots` PLAY), `Career.SameAsLastNight`, `Career.SuggestForCity` (songs popular in that region and loved by fans there, with a reason in words, never a score). Ordinary gig rules on every night.

**Done when:**
- [ ] Rotating slots change song night by night; city sets override the master
- [ ] Every night fits its venue's slot and keeps the 2-manual minimum; "same as last night" works
- [ ] Suggestions come from the region's popular songs and carry no score
