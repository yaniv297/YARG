# T71 Optional cross-save memory

**Status:** todo · **Where:** Mac (Sim input), Windows (where the file lives) · **Depends on:** T57 · **Spec:** S4-events "Optional cross-save memory"

Test first. An optional input listing archetypes any band on this PC has seen; unseen rare archetypes get `events.unseenRareBoost`. Off by default, off in CareerSim, EventSim and tests. The game reads and updates the file outside the saves.

**Done when:**
- [ ] With memory off, a save's events are identical whatever the file holds
- [ ] With memory on, an unseen rare archetype is weighted up
