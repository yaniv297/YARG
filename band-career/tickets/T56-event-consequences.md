# T56 Event consequences

**Status:** todo · **Where:** Mac · **Depends on:** T54 · **Spec:** S4-events "Consequences"

Test first. Named operations that go through existing mechanics: post, digest, history; offer, specialGig, releaseIdea; deliverSpark, holdSpark, dropSpark; cost, fee; turnout, cancelNoFault, moveStudioSession, firstWeekReach, delayReview; meet, warmth, careerStep, start/advance/completeThread; closeVenue (for a while with a reopening date, or for good after a farewell night or the very rare permanent closure), closePublication, endShow. Fans are never given or taken directly.

**Done when:**
- [ ] Each consequence has a test of what it changes
- [ ] A guard test runs every consequence and finds no recording, mastery point, repertoire song, release, fan history or gig record removed
- [ ] `cancelNoFault` leaves no cooldown, costs or buzz loss
- [ ] A temporary closure reopens on its date; `closeVenue` never closes for good an iconic venue or the city's last open venue of its size
