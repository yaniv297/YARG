# T44 Artistic reputation and retrospective reassessment

**Status:** done · **Where:** Mac · **Depends on:** T43 · **Spec:** S3-albums "Artistic reputation", "Retrospective reassessment"

Artistic reputation from acclaim (by reach and standing) and retrospective standing, never from sales; more attention for the next record. Checkpoints at 3/5/10 years: share of listeners still caring, attachment, rediscovery, critical reconsideration, relation to later development. Both directions; an article only when there's a story.

**Done when:**
- [x] Reputation doesn't move with listens or fans alone
- [x] Reassessment can raise and lower standing and never reads later sales
- [x] No article is written without a story

**Built 12-15:** `Rules/Albums/Reassess.cs`: artistic reputation (`Career.ArtisticReputation`: overall and per scene, derived from the save every time, nothing stored) and `ReassessWeek` (Mondays after the press: checkpoints at 3, 5 and 10 years, `Career.ReassessPreview` for the breakdown). State: `AlbumStanding.Baseline` and `Reassessments` (every input at each checkpoint, the story, who writes it), `AlbumAudience.CommittedEver`. Publications gain `standing` and `retrospective` (publications.json; `the-crate` is the classic albums magazine). Reputation joins a publication's relevance (`press.relevanceReputation`) and gives a little patience from publications that liked the last record (`press.respectPatience`). Event `Reassessed` (only with a story).
**Tests:** `Albums/ReassessTests.cs` (5: reputation ignores fans and listens but moves with writers; reputation brings attention, and a record's own reviews never count toward its own attention; reassessment rises and falls and gives the same result at ten times the listeners; no article without a story; the three-year checkpoint runs once and only a story makes an article), publication data checks in `AlbumDataTests`.

**Choices made:**
- Reputation = 1 - e^-(evidence / scale); each review adds publication standing x readers/(readers + readerHalf) x 2 x (verdict - 0.5); a reassessed record counts its retrospective standing at 60% against its reviews. Per scene the same, by the publication's taste scenes.
- A record's own reviews don't count toward the attention it gets, so the order publications decide in a release week never matters.
- Reassessment: after = before + 0.4 x (the press now - before) + caring + attachment + rediscovery + development + small noise, kept 0..1. Caring = share of everyone who ever committed still with it (committed + core). Attachment = fans' S1 attachment to its songs (known-weighted). Rediscovery = share of its committed listeners who came after the last look (a year after release, then each checkpoint). The press now = each publication's taste over the record with no hype, loyalty or history, weighted by standing, how much it looks back and how interesting the record is to it. Development = a record later eras grew from, or the peak no later record matched. All shares and levels: scaling every count by ten gives the same answer (tested).
- A story only when the standing moved at least `album.reassessStory` (0.12) from where it stood (the reception, or the last article; a record nobody reviewed counts as 0.4) or the record became the band's defining work. The writer is the publication weighing most in the reconsideration.
- Placeholders: everything under `album.reputation`, `album.reassess`, `reassessYears`, `reassessStory`, `press.relevanceReputation`, `press.respectPatience`, and every publication's standing and retrospective.

**Left:** reputation and reassessment words, articles in the inbox and the album story (T47); CareerSim checks that reassessment goes both ways and an overlooked masterpiece can stay the most acclaimed (T48).
