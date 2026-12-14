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

