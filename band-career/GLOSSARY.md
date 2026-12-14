# Band Career glossary

The words the code, specs and tickets use. When a term changes, change it here first.

| Term | Meaning |
|---|---|
| **Band** | One career and one save (its own SQLite file). There can be several; none ever has to retire. |
| **Break** | A band not being played. Only its buzz fades. |
| **Library** | The songs installed in YARG. |
| **Song key** | A song's career identity: `rb:<DTA song_id>`, else `guid:<yarg_guid>`, else `at:<artist>\|<title>`, normalized. Never a hash or path. Id `0` counts as no id. |
| **Attributes** | The 22 hidden 0–10 values per song (`attributes.json`). Never shown to the player. |
| **Untagged** | A song without rated attributes. It uses its genre's average. |
| **Resonance** | A song's hidden, save-specific modifiers (live, later commercial/critical/longevity), drawn once from the seed. |
| **Scene** | A potential audience to explore, not a judge. It has a taste profile over the attributes (indie & alternative, rock, pop, punk, metal, folk & singer-songwriter, prog). Data, not code. |
| **Fit / compatibility** | How likely a scene's people are to enjoy a song *if they hear it*: −1 to +1. Hidden, there from the start. |
| **Awareness** | Whether people have heard the band at all. Only people actually reached (admitted crowds and the fans they became) exist in the simulation. |
| **Attachment** | How much the fans who know a song care about it, −1 to +1. It's stored only where the song was really heard. |
| **Friends** | Friends and family who come to early shows. They have no scene, never convert and never grow. |
| **Identity fit** | How well the band's recent live material suits a scene. |
| **City** | Where the band lives and plays. London first. Real venues. |
| **Venue** | A real place with capacity, the scenes it books, a fee, a slot length, a booking lead time and regulars. Size tier T1–T5. |
| **Regulars / locals** | A venue's own crowd. The curious locals at a gig come from them. |
| **Fans** | People who follow the band, counted per scene as **devoted** (come to most shows) and **casual** (come sometimes). Time away never costs fans; a bad gig can lose some casual ones. |
| **Buzz** | Short-term heat, 0–1. Brings curious locals. Fades weekly. |
| **Draw** | The expected attendance at a venue. Bigger venues book on draw, not raw fan count. |
| **Fatigue** | Smaller crowds when the band played the city, or that venue, recently. |
| **Sell-out** | Demand at or above capacity. The first one is a milestone. |
| **Repertoire** | The songs the band has adopted. Never shrinks. |
| **Adopt** | Add a library song to the repertoire ("new material"). No limit. |
| **Mastery** | Points (0–100+) a song earns from counted manual plays. **Mastered** at 100, for good. Band-wide. |
| **Debut** | A song's first completed manual play at a gig. Rehearsal never counts. |
| **Eligible** | Mastered and debuted, so the song can be simulated. |
| **Rehearsal** | Optional manual plays outside a gig: mastery only, no in-game time. |
| **Booking** | A venue, date and slot. Several can exist; one gig per day. Answered *accepted* or *not yet* (with a reason). |
| **Gig** | A booked show on its day: a setlist, then its resolution. |
| **Setlist / slot** | The ordered songs of a gig. Each slot is **PLAY** (manual, in YARG) or **SIM** (eligible songs only). At least one PLAY. |
| **Slot length** | The minutes the venue gives the band. The set can't exceed it. |
| **Attempt** | One run of one song in YARG, recorded at start and at end. |
| **Slot outcome** | Performed, Rough, Practice, Skipped, Not reached or Simulated (S1 §4.3). |
| **Cut short** | A gig that was quit or crashed. No fee, no gains, costs still paid; completed songs keep mastery and debut. |
| **Gig costs** | Transport, backline and crew for a gig, by venue tier. Always paid. |
| **Reaction** | How a crowd took a song (−1 to +1), shown only as words. |
| **Report** | The words-and-facts summary of a gig. |
| **Inbox** | Messages on Home. Never required, never stops Continue. |
| **Continue** | Advance day by day until a gig day or 7 days pass (Start button). |
| **Tuning** | Every balancing number, in `tuning.json`. All provisional. |
| **Breakdown** | The numbers behind a result, for the designer view and GigSim. |
| **GigSim** | Command-line tool that resolves a gig without the game, for tuning. |

**Branch** — one musical direction inside a scene (indie: shoegaze, post-punk, slacker rock…), defined by a few reference songs. A song fits a scene by sounding like one of its branches.
**Reference song** — a rated song a scene's branch loves; the anchor for compatibility. Draft lists live in scenes.json.
**Trait objection** — a range a scene tolerates (folk: heaviness 0–4). Outside it counts against a song; inside never adds anything.


**S3: EPs and albums** (`specs/S3-albums.md`)

| Term | Meaning |
|---|---|
| **Album project** | An EP or album in the making: its recordings, ordered tracklist, advance singles and artwork. Editable until **finalised**; unused recordings are kept for good. |
| **Format** | Single, EP or album, a guideline checked on track count and duration together (EP 3–6 tracks or 12–30 min, album 8–14 or 30–65 min). |
| **Artist cap** | At most `album.maxTracksPerArtist` (3) tracks by the same original artist on one album. A fourth is refused. |
| **Track suggestions** | An optional list of library songs (mastered or not) that would fit the album so far. Never ranks or comments on the chosen tracks. |
| **Album profile** | Per attribute (all 22): the **average** (extra weight on opener, singles, closer), the **variation** across tracks and the **development** through the running order. |
| **Album resonance** | An album's hidden, save-specific modifier, drawn once per release. Narrower than song resonance: surprises, never the decider. |
| **Sampler / committed listener** | A sampler tries an album from the top and stops early (the opener decides how many carry on). A committed listener hears every track and keeps coming back. |
| **Surprise favourite** | An album track that ends up with more engaged listeners than the album's singles. |
| **Publication** | A made-up magazine, zine, blog or paper (15–20 of many kinds) with its own taste, temperament, reach, attention threshold and memory of the band. Data in `publications.json`. |
| **Critical attention / acclaim** | Attention: how many publications cover a record (being reviewed at all is relevance). Acclaim: what they think of it. Kept separate. |
| **Champion** | A publication that loved the band early. It notices later records more, and can still sour. |
| **Artistic reputation** | The band's standing with critics and over time, from acclaim and retrospective standing. Never from sales. Words only. |
| **Retrospective reassessment** | Internal checkpoints (3/5/10 years) that re-judge an album from how much people kept caring, rediscovery, critics and the band's later development. Moves both ways; an article only when there's a story. |
| **Current direction / public identity / historical identity** | What the band makes now (changes at once) / what most people know it for (catches up slowly, weighted by who heard what) / its eras. |
| **Era** | A stretch of the body of work with a consistent sound across all 22 attributes, recognised in hindsight after sustained change. One unusual release is a temporary departure, not an era. The player can rename eras. |
| **Tolerance of change** | How a scene's fans take a change of sound, with a spread (some love it). Separate from **appetite for new material**. |
| **Lapsed fans** | Fans who drifted away over a change of sound. Kept per scene; a later record can win them back. |
