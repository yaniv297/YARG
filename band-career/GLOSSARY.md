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
| **City** | A place with real venues where the band can play. One is the band's **home city** (S5; London by default). A data file each. |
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
| **Inbox** | Messages on Home. Never required; mail never stops Continue. |
| **Continue** | Advance day by day until a gig day or 7 days pass (Start button). From S4 it also stops for an offer that would otherwise expire before the player could answer it, and for no other event. |
| **Tuning** | Every balancing number, in `tuning.json`. All provisional. |
| **Breakdown** | The numbers behind a result, for the designer view and GigSim. |
| **GigSim** | Command-line tool that resolves a gig without the game, for tuning. |
| **Studio days** | The days a studio session takes: today and tomorrow for a single, about a day per track for an album session. Kept in the state (`StudioSessions`); no gig can be booked on them, and a session never overwrites a booked gig. |
| **Usual take** | The band's simulated take of a mastered song, drawn once before a studio session and fixed until the song is recorded. The player can record from it or from their own best take. |
| **Release day** | Singles come out on Fridays, from the first Friday at least 14 days after recording. A scheduled single can be moved or cancelled for free until 7 days before. |
| **Popularity words** | Popularity (0-100, current interest) in words: barely known, a few people care, a small following, getting around, caught on (60), popular, huge. |
| **Standing among fans** | How much the people who know a song love it, against the band's own following whatever its size: well liked, an emerging favourite, a fan favourite, a beloved classic, divisive. Separate from caught on and from a breakthrough. |
| **Moment** | A marker on a recording's chart: spark, radio add or drop, new peak (a second wave), first live play since release, first sing-along. Code only; never a word in game text. |
| **Artist variety** | Where the game picks songs for the player (starting songs, songs to learn, track suggestions, CareerSim), a list takes only a few songs per original artist. The player can still pick anything. |

**Branch** — one musical direction inside a scene (indie: shoegaze, post-punk, slacker rock…), defined by a few reference songs. A song fits a scene by sounding like one of its branches.
**Reference song** — a rated song a scene's branch loves; the anchor for compatibility. Draft lists live in scenes.json.
**Trait objection** — a range a scene tolerates (folk: heaviness 0–4). Outside it counts against a song; inside never adds anything.


**S3: EPs and albums** (`specs/S3-albums.md`)

| Term | Meaning |
|---|---|
| **Album project** | An EP or album in the making: its recordings, ordered tracklist, advance singles and artwork. Editable until **finalised**; unused recordings are kept for good. |
| **Format** | Single, EP or album, a guideline checked on track count and duration together (EP 3–6 tracks or 12–30 min, album 8–14 or 30–65 min). |
| **Artist cap** | `album.maxTracksPerArtist` (3) tracks by the same original artist. Suggestions never go past it; the album itself isn't limited (a fourth just gets a note) unless `album.enforceArtistCap` is on. |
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
| **Album story** | The read model behind an EP's or album's page (`Career.AlbumStory`): its sound in words, tracks, singles, reviews, listeners over time, how it's seen now, its era and dated events. Computed, never stored. Album messages carry `ReleaseId` (as T52's carry `RecordingId`) so they link to it. |
| **Release-week report** | The one inbox message for a new EP or album: who tried it, the opener, the advance singles, that day's reviews. Later news posts only on events (a later review bundle, set points, surprise favourite, new era, retrospective article, fans drifting or returning). |


**S5: the road** (`specs/S5-the-road.md`)

| Term | Meaning |
|---|---|
| **Home city** | The city a band starts in, chosen at creation (London by default). Any city with venues at every size (a venue in each tier, `home: true`) can be home; scene gaps are the city's character, not a bar. |
| **Home fans** | The band's fans in its home city: the ones who come to home gigs. Replaces "London fans". |
| **Region** | A touring circuit with a shared culture, not a border (Britain and Ireland, Scandinavia, Central Europe, Benelux, US Northeast...). Holds gig-goers and a share of each scene's listeners, playable cities or not. Reputation spills over by distance plus **regional affinity** between regions. Data in `regions.json`. |
| **Area** | A broad group of regions (Nordics, Central Europe, North America) used for reach and routing. |
| **Place** | Where a fan lives: a city (fans who came to a show there or were won there) or a region (everyone else in it, the **region pool**). |
| **Geographic affinity** | A hidden, modest, seeded per band per region pull that makes some countries take to the band more than others. Never shown. |
| **Regional resonance** | A narrow hidden modifier per recording or album per region, so a song's following can differ by country. |
| **Live reputation (local / regional / global)** | How proven a live act the band is in a city, its region and the world. Words only. Separate from recorded popularity by place. |
| **Overlapping audiences** | People who could see two of the band's shows (same city, nearby cities, a festival in the region). The only source of fatigue on the road. |
| **Trip** | A run of dated legs from home and back: a one-off away gig, a tour, a support tour or a festival run. |
| **Leg** | One day of a trip: gig, festival, support, travel or off. |
| **Away gig** | A gig outside the home city. Booked on the band's draw there; no city locks. |
| **Route planner** | Plans a whole trip before anything is booked: answers, conflicts, the return trip, the money estimate, suggestions. Confirming books every date or none. |
| **Permit** | Abstract paperwork for some countries: needs planning ahead and costs money, covering several dates (one US permit covers every US region). No real visa rules. |
| **Cost level / fee level** | A city's (or region's) multipliers on accommodation and day costs, and separately on venue fees: a city can pay well and still be hard to afford. Money always shows in the home currency, at a fixed rate per currency. |
| **Tour master set** | A reusable tour setlist with fixed, **alternate** (pick one of a few) and **rotating** (changes each night) slots, plus **city sets** for one city. |
| **Tour summary** | The story of a finished trip: the city that surprised you, the standout song, where the audience grew, and the facts (fans by city, money against the estimate, highlights). No verdict: the player judges. |
| **Support tour** | Joining an established artist's itinerary: shorter sets, less money, the headliner's crowd. Offered through S4 events, or asked for by the player (lower odds the bigger the artist; a cooldown after a no). |
| **Festival edition** | One year of a festival in a save, with dates drawn once inside its months. |
| **Stage kind / time band** | A festival stage's role (main, second, specialist, tent, discovery) and a slot's time (afternoon, evening, late). The crowd comes from these, not total attendance. |
| **Crowd movement** | At festivals and support slots, the crowd grows or drifts away song by song with the reaction. |
| **Lineup poster** | A generated lineup for a festival edition, drawn from the save's active roster of real artists (names only, never their songs), with the band in its slot. Kept in the festival history. |
| **Festival history** | Every appearance of the band at a festival, including where it sat on each poster. Permanent. |


**S4: random events** (`specs/S4-events.md`)

| Term | Meaning |
|---|---|
| **Event** | Something that happens to the band that it didn't plan. Fired by the event engine and kept in the save's event log. |
| **Archetype** | A kind of event ("a musician recommends your record", "a support slot"), defined in `events.json`. A different person or song is the same archetype. |
| **Variant** | One situation an archetype can take, with its own extra conditions and wordings. Situations matter more than phrasings. |
| **Event source** | Where an event comes from: **simulation-driven** (reports what really happened), **conditional random** (an opportunity the band's situation makes possible) or **world-building** (colour without stats). |
| **Event format** | **News**, **opportunity** (accept, decline or ignore) or **decision** (options with real consequences). An **artistic dilemma** is a decision with no right answer. Targets about 60 / 25 / 15. |
| **Condition** | A named, tested C# check on the state, composed in JSON with AND, OR and NOT. Decides when an archetype is eligible. |
| **Booster** | A condition that only raises an archetype's weight when true. Never makes it eligible. |
| **Subject** | What or who an event is about (song, recording, album, venue, person, real artist, scene, publication), picked by a named selector. |
| **Consequence** | A named, tested operation an event performs, always through an existing mechanic. Never removes recordings, mastery, songs or progress. |
| **Frequency band** | How often a kind of event comes: **detail** (every few weeks), **meaningful** (every 4-8 weeks), **major** (every 6-18 months), **extraordinary** (maybe never). Scaled by activity; not a global timer. |
| **Activity** | How busy the band has been over the last 8 weeks (gigs, releases with listeners, studio sessions, offers taken), 0-1. A dormant band is quiet. |
| **Cooldown / one-time / rare** | Per-save limits by archetype: a minimum gap before it can fire again (any subject), never twice, or a low weight with strict conditions. |
| **Spark story** | The named source the event engine gives an S2 spark (a DJ, a playlist, a TV drama, a musician), chosen by the spark's size. It never changes the spark's contacts. |
| **Held spark** | A spark whose contacts wait on a decision (the shorter edit): delivered if accepted, dropped if declined or ignored. |
| **Offer** | An opportunity with a **window** (from 1-2 days to months) and the **conflicts** it would clash with. Declining is never punished. Every open one is in the **outstanding offers** list with its deadline. Cancelling an accepted special gig follows the normal rules, costs more the shorter the notice, and counts as a **let-down** with the person who offered it. |
| **Special gig** | A gig from an event (support slot, secret show, radio session, acoustic session, festival slot, anniversary, arts night, record store show and others), played on the normal gig rules with its own crowd, set length and fee. |
| **Venue closure** | A venue shuts for a while (renovation, made-up reasons) and reopens, or, occasionally, a historic venue holds a farewell night and then closes for good in the save. Iconic venues stay open; permanent closure is very rare and never a city's last venue of its size. |
| **Place** | A non-venue location for special gigs (record shop, gallery, church, radio studio, festival field), listed in the city data and never bookable directly. |
| **Setlist request / brief** | A request is a song (or the first setlist, or an album in full) an offer asks for; optional, ignoring it costs nothing. A brief shifts what the crowd is in the mood for that night (a mood in attributes, or a song-set preference such as the new album, deep cuts or one era). Never an objective: an unconventional set can still work. |
| **Cast** | The save's 15-25 recurring made-up people (presenters, promoters, critics, curators, bookers, fellow bands, superfans), each with a **personality** (curiosity, risk tolerance, influence, loyalty, working style) and a career of their own. |
| **Warmth** | How a cast member feels about the band, from shared events. Declining an offer never lowers it. |
| **Thread** | The events of one story: **active**, **dormant** (silent for a year, never deleted, can wake) or **completed**. No step is ever required. |
| **Family** | A multi-stage kind of thread (the radio champion, the overlooked song, the promoter...). Ten in the first pass. |
| **Real artist** | A real musician from `real_artists.json`, with affinities, a stature (only a starting tendency), scene credibility, event roles and active years. Positive and neutral events only. Their own songs are named only from the **world catalogue** (S8); until then no text names a real artist's song or album. 400 to start, spread across six tiers from legendary to smaller independent. |
| **Scene credibility** | How much an artist means to a scene, separate from stature: a respected cult figure can matter more to one scene than a star. Stature is **reach** (how many hear); credibility is **trust** (people in that scene listen more closely, share and explore the catalogue). Neither makes anyone like a song. |
| **Musical universe** | The world a save lives in. S4 builds all-time fantasy: Year 1, Year 2..., artists from every era active at once. |
| **Roster / artist state** | The save's persistent draw of 150-300 active real artists from the list of 400, each **emerging, established, major, legendary, inactive or returning**, changing once a year. Events only name artists active that year. |
| **Never the original artist** | The engine rule that no event links a real artist to a song they originally recorded that is in the player catalogue (judged by the song's metadata artist). A real artist releasing their own world-catalogue song is fine. |
| **Player catalogue** | The playable library: every song the band could adopt. Never released by another artist in the default world. |
| **World catalogue** | Real songs by real artists from outside the whole playable library, which real artists release in the save's world (S8). The default world is the **protected catalogue**. Not only famous singles: deep cuts can become hits, from the artist's career state and luck in the save. Artists claiming library songs you haven't adopted is an optional save modifier, never the default; the abstract world (releases left unnamed) is another option. Real album titles only when none of the album's tracks is in the player catalogue. |
| **World release** | A world-catalogue song released by a real artist in a save, kept in that save's log by song key. History is never rewritten: a song released before its chart joined the library can't be adopted as original material in that save, but is free in a new career. |
| **Genre revival** | A rare event that brings one scene branch back into fashion for a while. It only raises the weight of events about that scene; there are no trends. |
| **Around the scene** | The Monday digest of small event items, sent only when it has any. Events with high **importance** (emotional and story weight, 0-3) get their own message. |
| **Cross-save memory** | An optional file outside the saves listing archetypes any band has seen, so unseen rare ones are favoured. Off in CareerSim, EventSim and tests. |
| **EventSim** | The S4 acceptance test: six career types over 5 and 15 years, reporting variety, repeats, offers, recurring people, follow-ups, event-driven growth and how alike careers are. |
