# T46 Fans and change

**Status:** done · **Where:** Mac · **Depends on:** T45 · **Spec:** S3-albums "Fans, change and the next album"

Tolerance of change (scene value with a spread) separate from appetite for new material; distance from public identity on top of fit when fans hear a release; lapsed fans (casual first, devoted only after sustained change) kept per scene; winning them back with later releases; expectations for the next album (anticipation and stakes); a small, fading live warmth for recent album songs.

**Done when:**
- [x] A release far from the public identity loses some low-tolerance fans and keeps high-tolerance ones
- [x] Lapsed fans can return with a later release and aren't counted as new fans
- [x] Recent album songs go down a little better live for a few months; leaving them out costs nothing

**Built 12-15:** `Rules/Albums/Change.cs` (`ChangeModel`), used by the S2 tick (`Listening.cs`), the album tick (`AlbumWeek.cs`) and gig reactions (`Reception.cs`). Lapses and returns move fans between `SceneFans` casual/devoted and `Lapsed`/`ElsewhereLapsed`. Events `FansLapsed`, `FansReturned` (per scene and week).
**Tests:** `Albums/ChangeTests.cs` (4: the three checks above and a loved album raising anticipation for the next). The S2 and T42 "fans counted once" tests now count lapsed fans as fans won once (they are).

**Choices made:**
- The `changeTolerance` spread: each scene's fans split into low, middle and high tolerance; at tolerance 1 that's 25% / 55% / 20%; the low share is divided by the scene's tolerance and the high share multiplied by it.
- Felt change = (distance of the release's sound from the public identity - `free`) / `scale`, 0..1. With `free` 2.0 and `scale` 1.5 (live data: a new song in a band's own style is about 1.7 away, a punk band's sad folk song 3.4 to 3.7), ordinary variety isn't change. 0 before the band is known for anything.
- At full change low-tolerance fans' appeal drops 0.12, the middle 0.03, high-tolerance fans' rises 0.05. Fit to the scene still counts most.
- Lapses: low-tolerance fans who heard it and didn't take to it lapse at 30% x felt change. Casual only, unless the change is sustained (changed releases waiting already weigh half an era, or within a year of a new era); then 30% of the lapses are devoted.
- Lapsed fans hear fresh releases at 30% of the following's pull on them (only the fresh part, never the catalogue rate); half of those who like it come back as casual fans, never counted in `FansWon`. A scene's lapsed are people of it: fans + lapsed never exceed its world size.
- Anticipation: after an EP or album, the next one's pull on the following gets + up to 50% (fresh part only) by the share of the last one's listeners who committed. Stakes: low-tolerance fans hold the last record against the next (0.1 x how far its appeal falls short); publications that loved the last one dock 0.1 x how far the verdict falls short (`press.stakesWeight`).
- Recent live: fans take songs from an EP or album out under 6 months a little warmer, +0.03 fading to nothing, times the share of the scene's fans who heard it. Only a bonus.
- Effect on singles-only careers: change now applies to every release. GigSim smoke (punk, folk, quarterly, 2 years, 2 seeds) against HEAD: one folk career lost about 5 fans out of about 1,700 over a real change of sound; everything else identical.
- Placeholders: every number under `album.change`, `recentLiveMonths`, `recentLiveBonus`, `press.stakesWeight`.

**Left:** fans drifting and returning in the inbox, the difficult follow-up in words (T47); CareerSim story counts for the difficult follow-up and fans won back (T48).
