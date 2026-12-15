# T79 Agent-built career venue

**Status:** todo · **Where:** Windows laptop (Unity, batch mode) · **Depends on:** T14, T37 · **Research:** research/yarg-venues-2026-12-16.md

Yaniv won't hand-build venues: an agent builds them on the laptop by driving Unity, never clicking in the editor. The art comes from CC0 kits (Kenney, Quaternius, Poly Haven) plus simple shapes made in code; the official YARG venues are not shipped in the fork.

- **One career shell venue** (`.yarground`): band slots, cameras for the chart's camera cuts, lights for the lighting cues, 3-4 room sets (pub, club, theatre, arena), crowd groups, a spot for a sign with the venue's name.
- **Built by Unity editor scripts** run in batch mode, exported with the existing `BackgroundHelper.ExportBackground`. The agent checks its work from screenshots Unity renders the same way, and adjusts.
- **A career dresser** (C#, in `BackgroundManager.LoadYargroundPrefab`, before the venue's managers wake): picks the room set and crowd groups from the gig's capacity and attendance, writes the venue name on the sign. Visual only: never gameplay or scoring.

**Done when:**
- [ ] The build script makes the venue from scratch in one batch-mode run
- [ ] A song with a V2 VENUE track plays in it with its lighting cues and camera cuts; a song without one gets generated lighting
- [ ] Pub, club, theatre and arena gigs each look different, and the crowd follows attendance
- [ ] Screenshots of each room go back to Yaniv
