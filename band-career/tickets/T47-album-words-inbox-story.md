# T47 Album words, inbox, story and breakdown

**Status:** done · **Where:** Mac · **Depends on:** T41, T43, T44, T46 · **Spec:** S3-albums "The album story and page data", "Words and inbox", "Designer breakdown"

Album story read model (sound in words, era, reviews, singles, surprise favourite, listeners over time, how it's seen now, dated events); release-week report and event messages (reviews, champion, surprise favourite, set points, advance single, era, retrospective, fans drifting and returning); many templates; designer breakdown for albums, reviews, identity and reassessment. No ranking anywhere.

**Done when:**
- [x] Only events reach the inbox
- [x] Words tests pass on all new templates
- [x] Every weekly album number and review decision has a breakdown

**Built:**
- `AlbumNews` (Rules/Albums/AlbumNews.cs): turns the week's album events into inbox messages, after `ReleaseWords`. One release-week report per record (who tried it, whether the opener held people, the advance singles helping, the difficult follow-up, that day's reviews quoted, champion or soured lines). Later reviews bundled into one press message per record per week. Own messages only for: the band's first champion (milestone), a surprise favourite, a new set point of weekly listeners, falling back below one it held, an advance single catching on, a new era, a retrospective article, fans drifting away and coming back (once per release, all scenes together).
- New listening events: `AdvanceSingleCaughtOn`, `AlbumListenersRose`, `AlbumListenersFell` (set points 1k / 5k / 25k / 100k / 500k weekly listens, fall counted after 4 weeks held).
- `AlbumStory` read model (Rules/Albums/AlbumStory.cs) and `Career.AlbumStory(state, releaseId)`: format and length, sound in words, tracks in running order (listeners, standing words, times played live), advance and later singles, reviews, attention and acclaim in words, weekly listens, committed / core / tried, fans won, surprise favourite, most played live, articles, how it's seen now, era (part of one or a one-off), dated events (released, reviews, champion, soured, peak, surprise favourite, later singles, reassessed, rediscovered, era recognised). Plus `Career.ReputationWords` and `Career.IdentityWords` ("known for their old sound").
- `Message.ReleaseId` (next to T52's `RecordingId`) so album pages and messages link the same way; `Era.RecognisedOn`. Both deep-copied and round-tripped in the Save tests.
- Designer breakdown: `Continue(state, explain: true)` returns a tree per Monday: albums (per album and scene: appeal parts, exposure, committed, samplers, continuation, track contacts, fans won, listens), press (per publication: chance parts and roll, verdict parts, readers, champion / soured), reassessment (each checkpoint's parts and story), identity (each release's distance to eras, the public identity moving). Explaining changes nothing.
- Templates in Rules/Words/AlbumNewsWordTemplates.cs, several variants per situation. Numbers under `album.words` (C# and tuning.json).

**Tests:** AlbumNewsTests (10), AlbumStoryTests (6), AlbumBreakdownTests (4), Words fills + key lines, Save round trip. Sim 367, Save 36.

**Choices made:**
- What posts its own message vs a line: reviews on release day go in the release report; later ones are bundled per record per week; champion and soured are lines, except the band's first champion ever. Rising/falling only at set points, never weekly numbers.
- Fans drifting and returning: one message per latest release each, only when at least 10 lapsed / 5 returned across all scenes.
- Retrospective article: only when a reassessment has a story (rose, fell, defining); names the years since.
- The difficult follow-up line: when the record before was loved by 30%+ of its committed fans and this one keeps under 70% of that.
- "Known for their old sound": shown when the public identity is 2.0+ away from the current direction; names the nearest era.
- GigSim effect: singles careers now get era and fans messages too, which take ids, which moves id-keyed random draws. With album messages off the output is identical to HEAD; with them on, punk/folk 2-year smoke is identical and longer runs differ by noise from year 3 (quarterly London y5 median 5,617 vs 5,805). No balance change.

**Left:** the album screen (T50) shows the story; the designer breakdown has no UI yet. Contacts still pending from earlier weeks aren't split by where they came from in the breakdown.

