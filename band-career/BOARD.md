# Band Career board

Local tickets only (never ClickUp, no GitHub issues). Spec: `specs/S1-first-playable.md`; rules in detail: `specs/S1-rules.md`. Terms: `GLOSSARY.md`.
Statuses: todo, doing, blocked, done. Update a ticket's status line and this table together.

**Now (Mac, before the laptop):** re-run GigSim on the new audience maths, add player-time + career questions to it, fix the venue ladder for pop/metal/prog, then S2 singles (T26–T35, spec agreed 2026-12-15). ChatGPT is auditing `reports/scenes-for-review.md`. Sim tests: `cd tests/BandCareer.Sim.Tests && ~/.dotnet/dotnet test` (180 passing on 2026-12-15).
**When the laptop arrives:** T14, then T15–T24, then T25.

| Ticket | What | Status | Where | Depends on |
|---|---|---|---|---|
| [T01](tickets/T01-rating-pipeline.md) | Rating pipeline | done | Mac | — |
| [T02](tickets/T02-rate-the-sample.md) | Rate the sample | done | Yaniv + ChatGPT, then Mac | T01 |
| [T03](tickets/T03-world-data-scenes-london-tuning.md) | World data: scenes, London, tuning | done | Mac | — |
| [T04](tickets/T04-sim-foundation-tests-rng-data-song-lookup.md) | Sim foundation: tests, RNG, data, song lookup | done | Mac (code); tests run with dotnet | T03 |
| [T05](tickets/T05-calendar-and-continue.md) | Calendar and Continue | done | Mac | T04 |
| [T06](tickets/T06-repertoire-mastery-debut-rehearsal.md) | Repertoire, mastery, debut, rehearsal | done | Mac | T04 |
| [T07](tickets/T07-performance-rules.md) | Performance rules | done | Mac | T06 |
| [T08](tickets/T08-audience-and-attendance.md) | Audience and attendance | done | Mac | T04 |
| [T09](tickets/T09-booking.md) | Booking | done | Mac | T05, T08 |
| [T10](tickets/T10-reception-and-simulated-slots.md) | Reception and simulated slots | done | Mac | T06, T08 |
| [T11](tickets/T11-gig-resolution-and-breakdown.md) | Gig resolution and breakdown | done | Mac | T07, T09, T10 |
| [T12](tickets/T12-words.md) | Words | done | Mac | T11 |
| [T13](tickets/T13-gigsim-tool.md) | GigSim tool | done | Mac (needs dotnet) | T11 |
| [T14](tickets/T14-laptop-setup-and-spike-checklist.md) | Laptop setup + spike checklist (runbook: [LAPTOP-DAY.md](LAPTOP-DAY.md)) | todo | Windows (Yaniv + Claude) | — |
| [T15](tickets/T15-saving.md) | Saving | doing | Mac (code), Windows (verify) | T11, T14 |
| [T16](tickets/T16-screen-kit.md) | Screen kit | done | Windows | T14 |
| [T17](tickets/T17-your-bands-and-create-band.md) | Your bands + Create band | done | Windows | T15, T16 |
| [T18](tickets/T18-home-and-continue-and-inbox-preview.md) | Home + Continue + inbox preview | done | Windows | T17 |
| [T19](tickets/T19-repertoire.md) | Repertoire | done | Windows | T17 |
| [T20](tickets/T20-live-venues-and-booking.md) | Live: venues and booking | done | Windows | T18 |
| [T21](tickets/T21-setlist-builder-and-playing-the-gig.md) | Setlist builder + playing the gig | done | Windows | T19, T20 |
| [T22](tickets/T22-gig-report.md) | Gig report | done | Windows | T21 |
| [T23](tickets/T23-inbox.md) | Inbox | done | Windows | T18 |
| [T24](tickets/T24-designer-view.md) | Designer view | done | Windows | T22 |
| [T25](tickets/T25-first-playtest-and-tuning.md) | First playtest + tuning | todo | Yaniv | T02, T22 |
| [T26](tickets/T26-recordings-and-releases-data.md) | S2: recordings and releases data | todo | Mac | T11 |
| [T27](tickets/T27-studio-recording.md) | S2: studio recording | todo | Mac | T26 |
| [T28](tickets/T28-weekly-listening-model.md) | S2: weekly listening model | todo | Mac | T27 |
| [T29](tickets/T29-promotion-and-radio.md) | S2: promotion and radio | todo | Mac | T28 |
| [T30](tickets/T30-sparks-and-catalogue.md) | S2: sparks and catalogue | todo | Mac | T28 |
| [T31](tickets/T31-releases-at-gigs.md) | S2: releases at gigs | todo | Mac | T28 |
| [T32](tickets/T32-popularity.md) | S2: popularity | todo | Mac | T28, T31 |
| [T33](tickets/T33-release-words-and-inbox.md) | S2: release words and inbox | todo | Mac | T29, T30, T31 |
| [T34](tickets/T34-careersim.md) | S2: CareerSim | todo | Mac (needs dotnet) | T29, T30, T31 |
| [T35](tickets/T35-s2-tuning-report.md) | S2: tuning report | todo | Mac, then Yaniv + ChatGPT | T34 |
| [T36](tickets/T36-records-screens.md) | S2: Records screens | done | Windows | T16, T19, T33 |
| [T37](tickets/T37-venue-looks.md) | Venue looks: each gig loads a fitting YARG venue | todo | Windows (Yaniv + Claude) | T14, T21 |
| [T38](tickets/T38-albums-data.md) | S3: albums data, state and tuning (publications.json, press memory, identity, lapsed fans, standing; `changeTolerance` replaces `stylisticTolerance`) | done | Mac | T26 |
| [T39](tickets/T39-album-projects-and-studio.md) | S3: album projects, studio, formats, artist cap (cap shapes suggestions only; `album.enforceArtistCap` false) | done | Mac | T38, T27 |
| [T40](tickets/T40-album-profile.md) | S3: album profile and its sound in words | done | Mac | T38 |
| [T41](tickets/T41-track-suggestions.md) | S3: track suggestions | done | Mac | T39, T40 |
| [T42](tickets/T42-weekly-album-model.md) | S3: weekly album model | done | Mac | T39, T40, T28 |
| [T43](tickets/T43-publications-and-reviews.md) | S3: publications and reviews | done | Mac | T42 |
| [T44](tickets/T44-reputation-and-reassessment.md) | S3: artistic reputation and retrospective reassessment | done | Mac | T43 |
| [T45](tickets/T45-identities-and-eras.md) | S3: identities and eras | done | Mac | T40, T42 |
| [T46](tickets/T46-fans-and-change.md) | S3: fans and change (with the `changeTolerance` spread; later singles from a released album added too) | done | Mac | T45 |
| [T47](tickets/T47-album-words-inbox-story.md) | S3: album words, inbox, story and breakdown | done | Mac | T41, T43, T44, T46 |
| [T48](tickets/T48-careersim-albums.md) | S3: CareerSim albums | done | Mac (needs dotnet) | T47, T34 |
| [T49](tickets/T49-s3-tuning-report.md) | S3: tuning report | Mac done, waiting on Yaniv + ChatGPT | Mac, then Yaniv + ChatGPT | T48 |
| [T50](tickets/T50-album-screens.md) | S3: album screens | done | Windows | T36, T47 |
| [T51](tickets/T51-rated-songs-playlist.md) | Rated-songs playlist in YARG song select | done | Windows check | T14 |
| [T52](tickets/T52-records-sim-additions.md) | Records Sim additions: studio days, Fridays, move/cancel, usual take, sung-back history, popularity words | done | Mac | T31 |
| [T53](tickets/T53-artist-variety.md) | Artist variety where the game picks songs for you | done | Mac | T41 |
| [T54](tickets/T54-events-data-and-state.md) | S4: events data files, state and tuning | done | Mac | T38 |
| [T55](tickets/T55-event-conditions-and-subjects.md) | S4: named conditions, subjects and boosters (never a real artist with their own song) | done | Mac | T54 |
| [T56](tickets/T56-event-consequences.md) | S4: named consequences through existing mechanics | done | Mac | T54 |
| [T57](tickets/T57-event-engine.md) | S4: event engine: hooks, frequency bands, activity, cooldowns, scarcity | done | Mac | T55, T56 |
| [T58](tickets/T58-spark-stories.md) | S4: spark stories (deliver, hold, drop; same sparks on and off) | todo | Mac | T57, T30 |
| [T59](tickets/T59-the-cast.md) | S4: the cast: recurring people, personalities, careers | todo | Mac | T54 |
| [T60](tickets/T60-threads-and-families.md) | S4: threads and the ten families | todo | Mac | T57, T59 |
| [T61](tickets/T61-real-artist-pipeline.md) | S4: real-artist list, guide and import pipeline | done | Mac | none |
| [T62](tickets/T62-rate-the-artists.md) | S4: rate the real artists | todo | Yaniv + ChatGPT, then Mac | T61 |
| [T63](tickets/T63-musical-universe-roster.md) | S4: musical universe: per-save roster and artist career states | todo | Mac | T54, T61 |
| [T64](tickets/T64-offers-windows-conflicts.md) | S4: offers, windows and conflicts | todo | Mac | T56, T57 |
| [T65](tickets/T65-special-gigs.md) | S4: special gigs on the normal gig rules | todo | Mac | T64, T11 |
| [T66](tickets/T66-event-words-and-digest.md) | S4: event words, importance and the digest | todo | Mac | T57, T12 |
| [T67](tickets/T67-event-histories.md) | S4: event histories and read models (song, album, venue, people, Home) | todo | Mac | T57, T52, T47 |
| [T68](tickets/T68-content-live-industry-setbacks.md) | S4: content 1: live, industry, setbacks (28) | todo | Mac | T59, T60, T63, T65, T66 |
| [T69](tickets/T69-content-media-fans-strange.md) | S4: content 2: media, fans, strange (32) | todo | Mac | T58, T66, T52 |
| [T70](tickets/T70-content-recording-legacy.md) | S4: content 3: recording and artistic, legacy (20) and families | todo | Mac | T68, T69, T43, T44, T45, T46 |
| [T71](tickets/T71-cross-save-memory.md) | S4: optional cross-save memory | todo | Mac (Sim), Windows (file) | T57 |
| [T72](tickets/T72-eventsim.md) | S4: EventSim (six career types, 5 and 15 years) | todo | Mac (needs dotnet) | T70, T48 |
| [T73](tickets/T73-events-dont-dominate.md) | S4: events don't dominate: CareerSim balance check | todo | Mac (needs dotnet) | T72 |
| [T74](tickets/T74-s4-tuning-report.md) | S4: tuning report | todo | Mac, then Yaniv + ChatGPT | T73 |
| [T75](tickets/T75-event-screens-offers.md) | S4: event screens: offers, decisions, special gigs | todo | Windows | T20, T21, T23, T68 |
| [T76](tickets/T76-event-screens-histories.md) | S4: event screens: histories, people, digest | todo | Windows | T36, T50, T67 |
| [T77](tickets/T77-artist-exclusions-support.md) | Real artists: player exclusion list, support role, Bones Garage | todo | Mac, Windows | T55, T61 |
| [T78](tickets/T78-live-familiarity-reach.md) | S2: live familiarity helps a record's reach | done (choice-run numbers pending) | Mac (needs dotnet) | T52 |
| [T79](tickets/T79-agent-built-career-venue.md) | Agent-built career venue (Unity batch mode, CC0 art, per-gig dressing) | todo | Windows laptop | T14, T37 |
| [T80](tickets/T80-derived-artist-event-chances.md) | Real artists: event chances derived from their numbers | todo | Mac (needs dotnet) | T55, T56 |
| [T81](tickets/T81-publications-atmosphere-and-gaps.md) | S3: an atmospheric magazine and an editorial gaps audit | todo | Mac (needs dotnet) | T43, T49 |
| [T82](tickets/T82-favourites-per-audience.md) | S3: favourites per audience, four levels of surprise | todo | Mac (needs dotnet) | T42, T47, T49 |
| [T83](tickets/T83-reassessment-trajectories.md) | S3: reassessment trajectories, per publication | todo | Mac (needs dotnet) | T44, T49 |
| [T84](tickets/T84-album-shapes-concentration.md) | S3: album shapes (singles vehicle, beloved, album listener's) | todo | Mac (needs dotnet) | T42, T48 |
| [T85](tickets/T85-devotion.md) | Devotion: depth of a following (design first) | done: spec FANS-devotion | Mac, then Yaniv + ChatGPT | T46 |
| [T86](tickets/T86-voice-pass.md) | Voice pass: lighter, funnier, more rock and roll | done | Mac | |
| [T87](tickets/T87-fans-six-counts.md) | Fans: six counts, alienated and lost, era attachment | done | Mac (needs dotnet) | T46 |
| [T88](tickets/T88-fans-climbing.md) | Fans: climbing through meaningful encounters | done (balance in T95) | Mac (needs dotnet) | T87 |
| [T89](tickets/T89-fans-dormancy.md) | Fans: engagement, dormancy and reach | done (balance in T95) | Mac (needs dotnet) | T87 |
| [T90](tickets/T90-fans-tier-behaviour.md) | Fans: what each tier does | done (balance in T95) | Mac (needs dotnet) | T87 |
| [T91](tickets/T91-fans-change-resilience.md) | Fans: eras, alienation and devoted resilience | done | Mac (needs dotnet) | T87, T88 |
| [T92](tickets/T92-announcements-anticipation.md) | Announcements, anticipation and comebacks | done | Mac (needs dotnet) | T89, T44 |
| [T93](tickets/T93-audience-words.md) | Audience words and screen data | done | Mac (needs dotnet) | T87, T91 |
| [T94](tickets/T94-audience-screen.md) | Audience screen | done | Windows | T93, T16 |
| [T95](tickets/T95-careersim-devotion.md) | CareerSim: devotion measures, strategies, hiatus and comeback tests | todo | Mac (heavy, overnight) | T88-T92 |
| [T96](tickets/T96-streaming-page.md) | The band's Spotify page | doing | Mac, Windows | T36 |
| [T97](tickets/T97-packed-rooms.md) | Packed rooms: atmosphere, conversion, turned-away demand, buzz | done (tuning in T98) | Mac (needs dotnet) | T88 |
| [T98](tickets/T98-booking-balance-check.md) | CareerSim booking balance check (three styles x gig patterns) | todo | Mac (heavy) | T97 |
| [T99](tickets/T99-familiar-non-fans.md) | Familiar non-fans: songs remembered from gigs | todo | Mac (needs dotnet) | T78 |
| [T100](tickets/T100-world-data-regions-cities.md) | S5: world data: regions, cities, multi-city world | todo | Mac | T03, T04 |
| [T101](tickets/T101-home-city-and-migration.md) | S5: home city and the save migration ("home fans") | todo | Mac | T100, T15 |
| [T102](tickets/T102-fans-by-place-and-attendance.md) | S5: fans by place, attendance anywhere, fatigue from overlapping audiences | todo | Mac | T101 |
| [T103](tickets/T103-where-listeners-live.md) | S5: where listeners live (regional listening, affinity, regional radio and press) | todo | Mac | T102, T42, T43 |
| [T104](tickets/T104-live-reputation-three-levels.md) | S5: live reputation at three levels | todo | Mac | T102 |
| [T105](tickets/T105-travel-costs-permits.md) | S5: travel, whereabouts, costs and permits | todo | Mac | T100 |
| [T106](tickets/T106-away-gigs.md) | S5: away gigs (booking abroad, one-off trips) | todo | Mac | T102, T104, T105 |
| [T107](tickets/T107-tours-route-planner-sim.md) | S5: tours and the route planner (Sim) | todo | Mac | T106 |
| [T108](tickets/T108-tour-setlists-sim.md) | S5: tour setlists (Sim) | todo | Mac | T107, T103 |
| [T109](tickets/T109-tour-summary.md) | S5: tour summary | todo | Mac | T107 |
| [T110](tickets/T110-festival-data.md) | S5: festival data | todo | Mac | T100 |
| [T111](tickets/T111-festival-gigs.md) | S5: festival gigs (audience from stage and slot) | todo | Mac | T110, T103, T104 |
| [T112](tickets/T112-festival-entry-and-history.md) | S5: festival entry, applications and history | todo | Mac | T111, S4 event engine |
| [T113](tickets/T113-lineup-poster.md) | S5: festival lineup poster | todo | Mac | T110, S4 artist roster |
| [T114](tickets/T114-support-tours.md) | S5: support tours | todo | Mac | T107, T111, S4 event engine |
| [T115](tickets/T115-touring-event-hooks.md) | S5: touring event hooks for S4 | todo | Mac | T109, T112, T114, S4 event engine |
| [T116](tickets/T116-road-words-and-inbox.md) | S5: road words and inbox | todo | Mac | T109, T112, T114 |
| [T117](tickets/T117-careersim-road.md) | S5: CareerSim the road | todo | Mac (needs dotnet) | T115, T116, T48 |
| [T118](tickets/T118-s5-tuning-report.md) | S5: tuning report | todo | Mac, then Yaniv + ChatGPT | T117 |
| [T119](tickets/T119-home-city-choice-screen.md) | S5: home city choice on Create band | todo | Windows | T17, T101 |
| [T120](tickets/T120-tour-planner-screen.md) | S5: tour planner screen | todo | Windows | T20, T107 |
| [T121](tickets/T121-tour-setlists-screen.md) | S5: tour setlists screen | todo | Windows | T21, T108 |
| [T122](tickets/T122-tour-summary-screen.md) | S5: tour summary screen | todo | Windows | T120, T109 |
| [T123](tickets/T123-festival-poster-and-history-screens.md) | S5: festival lineup poster and history screens | todo | Windows | T16, T112, T113 |
| [T124](tickets/T124-where-your-audience-lives.md) | S5: where your audience lives (map and list) | todo | Windows | T16, T103, T104 |
| [T125](tickets/T125-venue-looks-away-and-festivals.md) | S5: venue looks abroad and on festival stages | todo | Windows (Yaniv + Claude) | T37, T110 |
| [T126](tickets/T126-recording-demands.md) | Recording demands: songs that cost more to record | done (songs still to be rated) | Mac | money spec |
| [T127](tickets/T127-money-ledger.md) | Money: ledger, commitments, day jobs | done | Mac (needs dotnet) | |
| [T128](tickets/T128-money-gig-deals.md) | Money: venue deals, booking estimates, merch | done | Mac (needs dotnet) | T127, T97 |
| [T129](tickets/T129-money-record-income.md) | Money: streaming, direct sales, catalogue | done | Mac (needs dotnet) | T127 |
| [T130](tickets/T130-money-recording-levels.md) | Money: recording levels per song | done | Mac (needs dotnet) | T127, T126 |
| [T131](tickets/T131-money-promotion-channels.md) | Money: promotion channels, scalable campaigns | done | Mac (needs dotnet) | T127 |
| [T132](tickets/T132-money-milestones-words.md) | Money: milestones, monthly summary, words | done | Mac (needs dotnet) | T127-T131 |
| [T133](tickets/T133-careersim-economy.md) | CareerSim: the economy check | todo | Mac (heavy) | T127-T132 |
| [T134](tickets/T134-money-screens.md) | Money screens | done | Windows | T132, T16 |
| [T135](tickets/T135-words-match-the-song.md) | Gig words match the song's character (quiet songs) | todo | Mac | T86 |
| [T136](tickets/T136-word-of-mouth.md) | Word of mouth after gigs (friends of fans, curious newcomers) | done | Mac | T97 |
| [T137](tickets/T137-keen-new-fans.md) | Newly won fans are keen | done | Mac | T136 |
| [T138](tickets/T138-overplaying-london.md) | Overplaying: the same fans don't come every week | done | Mac | T137 |
| [T139](tickets/T139-strangers-and-unknown-songs.md) | Strangers mind unknown songs by venue size; nine small venues | done | Mac | T136 |
| [T140](tickets/T140-rarer-hits.md) | Rarer hits: talk through people who like the record, word of mouth slows beyond the band's circle | done | Mac | T136 |
| [T141](tickets/T141-single-album-lookup-loop.md) | Singles and their album count the same listeners twice: only single listeners who didn't come from the record look it up | done | Mac | T140 |
| [T142](tickets/T142-talk-once.md) | Count one person's talk once: album listeners talk once (about the record, or a sampler about one song), not again per track | done | Mac | T141 |
| [T143](tickets/T143-promoter-backed-gigs.md) | Money: promoter-backed gigs (the promoter carries the costs for a smaller share) | done | Mac (needs dotnet) | T128 |
| [T144](tickets/T144-big-shows-tire-the-city.md) | Big shows tire the city for longer; big halls bring no crowd of their own | done | Mac | T138, T143 |
| [T145](tickets/T145-show-promotion.md) | Money: promoting a show (any budget, mostly newcomers, each pound a little less) | done | Mac | T143, T144 |
| [T146](tickets/T146-shared-attention.md) | Releases share the public's attention (no production line of albums) | proposed | Mac | T133 |
| [T147](tickets/T147-record-making-time.md) | Making a record takes time by what it needs | todo | Mac | T130 |
| [T148](tickets/T148-setlist-variety.md) | Setlist variety for people who have already seen you | todo | Mac | T102 |
| [T149](tickets/T149-extra-night.md) | A second night when a show sells out | todo | Mac | T144, T148 |
| [T168](tickets/T168-co-headline-tours.md) | S5: co-headline tours, and taking a support act (T150-T167 are kept for S6) | todo | Mac | T107, T114 |
| T169 | RoadSim: sim bands with personalities (touring obsessive, studio perfectionist, commercially ambitious, artistically adventurous, financially cautious, part-time, balanced) | todo | Windows (dotnet) | T117 |
| T170 | Touring risk: find what makes tours safe (guarantees, forecasts, online reach abroad, support pay, merch), three kinds of tour, a forecast the player can gamble on | todo | Windows (dotnet) | T169 |
| T171 | Records can beat the road: six career archetypes, quality and sales kept apart, slow burners and catalogue years later | todo | Windows (dotnet) | T169 |
| T172 | ~~Money eras~~ dropped: the world is timeless (Yaniv 12-21) | dropped | - | - |
| T173 | Recording budgets per project: production as its own score, what a record gains from the songs and identity, expectations by identity, studio prestige (DECISIONS 12-21) | todo | Windows (dotnet) | T169 |
| [T174](tickets/T174-long-promotion.md) | Long promotion: one campaign that runs for months (up to six) or a standing monthly budget, instead of clicking Promote again and again (Yaniv 12-21: "exhausting"); each campaign domestic or multinational (where its fans land, shown on the map) | doing: sim done 12-28, screens left (UI session) | Windows | T131 |
| T175 | Achievements: badges for what the band does, every kind of career, hidden and silly ones. 150 from ChatGPT in StreamingAssets/BandCareer/achievements.json; facts read off the save (Rules/Achievements), earned Mondays and after each gig, change nothing else; RoadSim reports who earns what. Left: a screen and a pop-up; encores and fans lost after a change aren't kept yet; more very-first ones (first song learned, booking, recording) | doing | Windows | - |
| [T176](tickets/T176-breakthroughs.md) | Breakthroughs: exposure breeds exposure; same channel fades, success spreads across channels; songs catch on for different reasons; seen by the player as it happens | doing: sim done 12-27, screens left (UI session) | Windows | T171 |

**S2 singles:** spec `specs/S2-singles.md` (agreed 2026-12-15), tickets T26–T36. **S3 albums:** spec `specs/S3-albums.md` (agreed 2026-12-15), tickets T38–T50. **After S3:** more cities and touring, invitations, My Band tabs.
**S4 random events:** spec `specs/S4-events.md` (draft 2026-12-15, questions answered 2026-12-15), tickets T54-T76. Then S5 the road (cities, tours, festivals).
**S5 the road:** spec `specs/S5-the-road.md` (draft 2026-12-15; questions answered 2026-12-15, a few items still open at its end; city drafts in `data-drafts/cities/` (39), festival drafts in `data-drafts/festivals/`), tickets T100-T125 (numbered from T100 to stay clear of S4). Build order: T100, T101, T102, then T103/T104/T105 side by side, T106, T107, T108/T109, festivals T110, T111, T113, T112, then T114, T115, T116, T117, T118. Windows screens T119-T125 after their Sim tickets. T112-T115 need the S4 event engine and artist roster.
