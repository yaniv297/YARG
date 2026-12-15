---
id: S4
title: Random events - a world that interferes, surprises, offers and remembers
labels: [draft]
status: draft 2026-12-15, from DECISIONS.md "Random events, round 1" and "round 2", "The Musical Universe" (plus "Roadmap ideas" and the S2/S3 rulings it builds on). Its questions were answered 2026-12-15 ("S4 open questions answered" and "Real songs in the music world"); see "Answered" at the end.
builds on: S2-singles.md (sparks, radio, catalogue), S3-albums.md (publications, reassessment, eras, lapsed fans), S2-records-screens.md section 7 (moments, sung-back history), the S1 gig rules
idea library: vision/events-ideas-2026-12-15.md
tickets: BOARD.md (T54-T76)
---

# S4: Random events

## Problem Statement

After S3 a band can play gigs, put out singles and albums, get reviewed, change its sound and look back on its eras. Everything that happens comes from the player's own choices. That's the right core, but it makes the world feel like a machine that only answers. Real careers are full of things nobody planned: a late-night DJ who plays your B-side, a promoter who saw your third gig and books you again years later, a support slot for a band you love, a van that breaks down on the way to a show, a fan who gets a lyric tattooed, a venue you started in closing its doors.

Yaniv wants "a world that occasionally interferes with your plans, surprises you, presents opportunities and develops its own history with your band". Each save gets its own anecdotes, and the seventh save should be as interesting as the first. Not everything is a reward, a punishment or a decision: sometimes something interesting simply happens.

Four things must stay true:
- **Events must not dominate the simulation.** Every consequence goes through the existing mechanics. A film placement brings listeners who may or may not like the song. A support slot is a performance the crowd may or may not like. A good review brings attention, not devotion.
- **There is one exposure system.** Random bursts of new listeners only ever come from the S2 sparks. Events describe and extend sparks; they never add a second random exposure source. A "cult following" message is backed by real attachment.
- **Stories, not scripts.** Events can have follow-ups years later, but no chain has to complete. Each step only makes later steps possible.
- **Nothing is taken away.** Setbacks are recoverable and fairly rare. They never delete recordings, mastery, songs or progress, and never make the rhythm gameplay itself misbehave. Declining an offer is never punished.

## Solution

An **event engine** in the Sim reads **event archetypes** from JSON. An archetype is a kind of thing that can happen ("a musician recommends your record", "a support slot"); its **variants** are the different situations and wordings it can take. Each archetype says when it's possible (**named conditions** composed with AND, OR and NOT), who or what it's about (**subjects**: a song, an album, a venue, a person, a real artist, a scene, a publication), how often (**weight**, **frequency band**, **cooldown**, one-time or rare), and what it does (**named consequences**). Conditions and consequences are C# functions with tests. A new event needs JSON, not new C#.

Events come from three **sources**:
- **simulation-driven:** they report what really happened (a spark fired, a station picked up a song, a song was sung back for the tenth time, a reassessment moved an album);
- **conditional random:** opportunities the band's situation makes possible (a secret show once there are devoted fans, a radio session once a station plays you);
- **world-building:** colour without stats (a dog named after a B-side, a misprinted poster).

And in three **formats**: **news** (about 60%), **opportunity** (accept, decline or ignore, about 25%) and **decision** with real consequences (about 15%). Some decisions are **artistic dilemmas** with no correct answer. The shares are targets, not enforced.

When an S2 spark fires, the engine gives it a **story**: who picked the song up (a late-night DJ, a playlist, a blog, a TV drama, a film's end credits, a game soundtrack, a real musician's recommendation). The size of the spark decides which stories fit. The spark's contacts don't change. One story, the shorter edit, holds the spark until the player decides.

Each save grows a **cast** of 15-25 recurring fictional people (presenters, promoters, critics, curators, bookers, fellow bands, superfans) with personalities and careers of their own. Events with people form **threads** that can be active, dormant for years, or completed. Ten **families** of multi-stage events (the radio champion, the overlooked song, the promoter...) give threads their shape. A list of **real artists** (400 to start, from legends to small independent acts), rated by ChatGPT like the songs, lets real musicians recommend the band, headline its support slots and cite it, in positive and neutral ways only. Each save draws its own **active roster** of 150-300 of them, each with a light **career state** that changes every year, and events only ever name artists active in the save that year.

Opportunities often become **special gigs**: a support slot, a secret show, a radio session, an acoustic session, a festival slot, an anniversary show, a curated arts night, a record store show and a few more. They use the normal gig rules with their own crowd, set length, fee and expectations, and sometimes a **setlist request** the player can ignore. A **brief** shifts what the crowd is in the mood for (intimate songs, the new album, deep cuts, one era); it isn't an objective, and an unconventional set can still work. Offers have **windows** (1-2 days for a last-minute replacement, months for an anniversary) and show their conflicts before the player accepts. Every open offer sits in one **outstanding offers** list with its deadline. Continue stops only for an offer that would otherwise expire before the player could answer it. An event's circumstances are fixed when it's created, so reloading never rerolls them.

Small items are grouped into a weekly **"Around the scene" digest**, sent only when there's something in it. What matters emotionally (a first fan tattoo, a letter from a fan) gets its own message. Events show in the inbox, on Home, and in the histories of songs, albums, venues and people.

The first content pass is **80 archetypes** chosen from the idea library, all supportable by S1-S3 systems. **EventSim** is the acceptance test: six career types over 5 and 15 years. A **CareerSim balance check** makes sure events don't shift the S2/S3 balance.

## User Stories

**The feel of the world**
1. As a player, I want things to happen that I didn't plan, so that the career feels like it's happening in a world.
2. As a player, I want some events to be good, some bad and some just interesting, so that the world isn't a reward machine.
3. As a player, I want my band's events to differ from my other bands' events, so that each save tells its own story.
4. As a player, I want the seventh band I start to meet things the first never did, so that the game stays fresh across saves.
5. As a player, I want events to come from my band's real situation (its songs, fans, venues and records), so that they feel like they're about us.
6. As a player, I want a busy stretch of my career to be eventful and a quiet one to be quiet, so that the pace follows what I'm doing.
7. As a player, I want small things often, meaningful things every month or two and big things only now and then, so that big events still feel big.
8. As a player, I want some events to happen only once in a career, so that they feel special when they do.
9. As a player, I want some events to be rare enough that I may never see them, so that hearing about one is a story in itself.
10. As a player, I want early-career and late-career events to differ, so that year ten doesn't feel like year one with bigger numbers.
11. As a player, I want events to bring back songs from years ago and records I thought had failed, so that my whole history stays alive.
12. As a player, I want the same archetype not to repeat soon, even with a different song or person, so that I never feel I've seen it already.
12a. As a player, I want an event's circumstances (who, where, the crowd, its luck) fixed when it happens, so that reloading and replaying only changes what my playing changes.

**Sparks with a story**
13. As a player, I want to know who picked up my song when a spark happens (a DJ, a playlist, a blog, a TV drama, a film, a game, a musician), so that the spark is a story and not a number.
14. As a player, I want bigger pickups to come from bigger sources, so that a TV drama means more than a small blog.
15. As a player, I want a spark's story never to change how many people it reaches, so that events never become a second lottery.
16. As a player, I want an older song to be the one a film or reviewer finds sometimes, so that my back catalogue matters.
17. As a player, I want a real musician I admire to be able to recommend my record, so that the world feels like the real music world.
18. As a player, I want a recommendation from a respected scene figure to matter to that scene, so that credibility isn't the same as fame.
18a. As a player, I want a trusted figure's nod to make people in that scene listen more closely, pass the song on and explore my other records, but never to make them like a song, so that the music still decides.
19. As a player, I want a spark into a scene I've never played to be able to start a crossover, so that the audience I wasn't aiming for can find me.
20. As a player, I want a "cult following" message only when people really are attached, so that the words never lie about the numbers.

**Offers and decisions**
21. As a player, I want offers I can accept, decline or ignore, so that I stay in charge of my career.
22. As a player, I want declining an offer to cost nothing, so that I never feel forced.
23. As a player, I want someone I declined to be able to ask again later, so that saying no isn't the end of a relationship.
24. As a player, I want each offer to have a deadline that suits it (a last-minute replacement within a day or two, an anniversary show months ahead), so that offers feel real.
25. As a player, I want to see what an offer would clash with (a booked gig, studio days) before I accept, so that I'm never surprised.
26. As a player, I want decisions with real consequences, so that some choices matter.
27. As a player, I want artistic dilemmas with no right answer (a director wants my experimental B-side shorter and more accessible; a festival wants my first two albums when I've moved on), so that the game asks about my band's identity and not just its numbers.
28. As a player, I want offers to be artistically interesting rather than financially optimal, so that saying yes is about the music.
29. As a player, I want an offer to show where its action lives (a gig offer on Live, a release idea on Records), so that I never have to dig in the inbox.
29a. As a player, I want one list of every open offer with its deadline, so that I can see all my opportunities in one place, not just in inbox messages.
29b. As a player, I want to be able to cancel a special gig I accepted under the normal rules, with consequences that grow the later I cancel, so that two months' notice is mild and the morning of the show is serious.
29c. As a player, I want a promoter or presenter I let down again and again to offer less often, so that people remember how I treated them.

**Special gigs**
30. As a player, I want to open for a real or fictional band at a bigger venue, so that I can play to a crowd that isn't mine.
31. As a player, I want a support slot's crowd to be mostly people who've never heard us, so that it's a real chance and not a guaranteed win.
32. As a player, I want a headliner to invite us back after a support slot that went well, so that a good night can start a relationship.
33. As a player, I want to step in for a band that pulled out tomorrow, so that I have to throw a set together fast.
34. As a player, I want a secret show for devoted fans where deep cuts are welcome, so that I can play the songs only they know.
35. As a player, I want a radio session with a small studio crowd and a broadcast, so that a station can champion us.
36. As a player, I want an acoustic session where intimate songs suit the crowd, so that our quieter material has a place (no acoustic versions needed).
37. As a player, I want a festival discovery slot with a crowd of mixed familiarity, so that I can reach people at a festival before touring exists.
38. As a player, I want an album anniversary show, so that an old record gets its night.
39. As a player, I want a curated arts night or an unusual venue (a church, a gallery, a museum), so that I can build a set for a setting and not just a crowd.
40. As a player, I want a short record store show tied to a new record, so that a release has a live day.
41. As a player, I want a special gig to use the normal gig rules (at least two songs played for real, set length, reactions, fans), so that I already know how it works.
42. As a player, I want a presenter or promoter to sometimes ask for a particular song, so that a forgotten song has a reason to come back.
42a. As a player, I want some events to name one of my existing songs and others to be broad openings, with plenty of the named kind, so that the game shows it knows my band's history.
43. As a player, I want to be able to ignore a setlist request without any penalty, so that the set is still mine.
43a. As a player, I want a special gig's brief to shift what its crowd is in the mood for (intimacy at an acoustic session, the new album at a record store, deep cuts at a secret fan-club show, songs from one era at an anniversary), so that the setting matters without being a test.
43b. As a player, I want an unconventional set to still be able to work (a quiet song at a punk benefit doesn't fail on its own), so that briefs never become objectives.
43c. As a player, I want a residency to have its upsides (regulars who grow attached, a local name, a closer promoter, a place to try new songs) and its limits (the same songs surprise less, few new people, demand can fall), so that it's a real choice.
43d. As a player, I want a residency to make its own stories (the regulars, a song they keep asking for, a song becoming a local anthem, the final night), so that a run of dates at one place feels like its own chapter.
44. As a player, I want special gigs to explore my 6,000-song library ("five songs that work in a church"), never to force me to adopt songs.

**The cast and threads**
45. As a player, I want recurring people (a DJ, a promoter, a critic, a curator, a booker, another band, a superfan) in my band's world, so that the world has faces.
46. As a player, I want each person to have a personality (curious or conservative, bold or careful, local or influential, loyal or fickle, commercial or artist-minded), so that their offers suit who they are.
47. As a player, I want these people to have careers of their own (the small DJ gets a national show, the pub promoter starts a festival, the critic moves to a bigger magazine, a band we supported gets big), so that the world moves without us.
48. As a player, I want a person from year one to be able to return in year nine, so that silence makes a return mean something.
49. As a player, I want threads to be allowed to stop at any step, so that nothing feels scripted.
50. As a player, I want to see my band's history with each person, so that relationships are part of the story.
51. As a player, I want the cast to be different in every save, so that the people are part of what makes a save unique.

**Real artists**
52. As a player, I want real artists to appear (recommending us, headlining a show we open, citing us as an influence), so that my band lives in the music world I love.
53. As a player, I want real artists only in positive or neutral events, so that the game never pins anything unflattering on a real person.
54. As a player, I want scandals, disputes and setbacks to involve made-up people, so that bad news stays fiction.
55. As a player, I want unexpected matches (a metal guitarist praising our folk record), so that real-artist events surprise me.
55a. As a player, I want my band to live in an all-time world where artists from every era can be active at once, so that Led Zeppelin and Radiohead can both be around without the game explaining why.
55b. As a player, I want each save to have its own roster of active artists that stays put from year to year, so that an emerging artist I met can turn up again five years later.
55c. As a player, I want artists to rise, go quiet and come back over the years, with returns and farewells creating openings, so that the music world has its own story.
55d. As a player, I want artists' real stature to be where they start, with only rare reversals, so that the world feels grounded and a surprise is a delight.
55e. As a player, I want events to name only artists active in my world that year, so that nobody inactive recommends my record.
55f. As a player, I want real artists' records to be named only from songs outside my library (once the world catalogue arrives with S8), and left unnamed until then, so that no song I could play ever belongs to another artist.
55g. As a player, I want a real artist never to praise or cover a song they originally recorded that's in my catalogue, so that Bowie never compliments my band's "Life on Mars?".
55h. As a player, I want a genre revival now and then as a rare event, never a trend that steers what I play, so that my music stays my choice.
55i. As a player, I want the real artists to range from legends to small independent acts, so that a support offer from an obscure artist I love can mean more than one from a huge act I don't care about.
55j. As a player, I want syncs and media to mix real names (*Black Mirror*, a FIFA soundtrack, a new Wes Anderson film, BBC Radio 6 Music) with made-up ones, so that the world feels real, with real names only in good or neutral news and made-up productions for the complications.

**Fans and grassroots**
56. As a player, I want fan culture to grow around us (homemade merch, a fan website, a setlist archive, covers, a wedding song, a tattoo, a sing-along ritual), so that fans feel like people and not a count.
57. As a player, I want fans to campaign for a song I've barely played, so that the audience has opinions of its own.
58. As a player, I want a touching fan letter to get its own message, so that the emotional events stand out.
59. As a player, I want fan events to be backed by what fans really feel (a tattoo only for a song people are deeply attached to), so that they mean something.

**Setbacks**
60. As a player, I want occasional setbacks (a venue shuts for a while, gear breaks, the van breaks down, bad weather, a big night across town, a distribution mix-up), so that the world can get in the way.
61. As a player, I want every setback to be recoverable, so that one bad turn never ruins a career.
62. As a player, I want setbacks never to touch my recordings, mastery, songs or progress, or the rhythm game itself, so that the game stays fair.
63. As a player, I want a venue closing on me to cost me nothing beyond the gig, so that I'm not blamed for it.
63a. As a player, I want venues I love not to vanish for no reason (most closures are temporary, iconic venues stay open, and a city never loses its last venue of a size), so that the world changes without taking my favourite places away.

**Strange and funny**
64. As a player, I want odd little things (a karaoke favourite, a children's choir singing our darkest song, a dog named after a B-side, a crossword clue), so that the world has a sense of humour.
65. As a player, I want the joke to depend on which song it hits, so that the same event is funny in a different way each time.

**Legacy**
66. As a player, I want events that only happen after years (an anniversary show, a record rediscovered, a younger band citing us, a farewell night at a famous old venue we played early on), so that the late game has its own stories.
67. As a player, I want a critic to be able to change their mind about an old record, so that opinion keeps moving.
68. As a player, I want an album track to be able to become our signature song, so that the songs people choose can surprise me.
69. As a player, I want the world to change around us (a venue shuts for renovation, a famous old venue holds its farewell night and then closes for good, a publication folds, a radio show ends), so that time passes for everyone.

**Where events show**
70. As a player, I want a weekly "Around the scene" digest for small things, sent only when there's something in it, so that the inbox isn't spammed.
71. As a player, I want important events in their own messages, judged by how much they mean and not by how big the numbers are, so that a first fan tattoo is never buried.
72. As a player, I want open offers and decisions on Home with their deadlines, so that I see them without opening the inbox.
73. As a player, I want a song's page to show the events in its life, so that the song carries its story.
74. As a player, I want an album's story to include its events, so that the record's life is complete.
75. As a player, I want a venue's page to show our history there, so that a place we played twenty times feels like ours.
76. As a player, I want a page for each person we've dealt with, so that I can remember who the DJ who found us was.
77. As a player, I want event texts to vary a lot and be built from my career's facts, so that no two read the same.
78. As a player, I want Continue to stop only for an offer that would otherwise expire before I could answer it, never for news, reviews or fan stories, and to let me dismiss that offer at once, so that events never become chores and I never miss a short offer.

**Optional memory across saves**
79. As a player, I want the game to remember which rare events any of my bands has seen and favour ones I haven't, so that a new save can show me something new.
80. As a player, I want that memory to stay outside my saves and never change a save's simulation when it's off, so that each save stays its own.

**Balancing (designer)**
81. As the designer, I want archetypes, variants, conditions, weights and cooldowns in JSON, so that new content never needs code.
82. As the designer, I want every condition and consequence to be a named, tested C# function, so that content can't break the simulation.
83. As the designer, I want the engine to refuse to load an archetype that names an unknown condition or consequence, so that typos fail early.
84. As the designer, I want EventSim to run six career types over 5 and 15 years and report variety, repeats, unused events, offers, recurring people, follow-ups, event-driven fan growth and how alike careers are, so that I can judge the content.
85. As the designer, I want CareerSim to show that the S2/S3 balance doesn't drift with events on, so that events never dominate.
86. As the designer, I want every event decision explained in the designer breakdown (why it was eligible, its weight, the draw), so that tuning is possible.
87. As the designer, I want every event number in tuning.json, so that balancing never needs code changes.
88. As the designer, I want a rating pipeline for real artists like the song one, so that ChatGPT can rate them in batches.

## Implementation Decisions

Starting values below are placeholders for EventSim and CareerSim to tune. Every number lives in `tuning.json` under a new `events` section, mirrored in the code defaults (unit tests use the code defaults), as with `album`.

### Data files
- **`events.json`** (StreamingAssets/BandCareer): the archetypes. Each has:
  - `id`, `name`, `category` (one of the eight mix categories: live, media, fans, recording and artistic, industry, setbacks, strange, legacy) and `areas` (any of the twelve content areas from round 1);
  - `source` (simulation, conditional, world), `format` (news, opportunity, decision; `dilemma: true` for artistic dilemmas), `band` (detail, meaningful, major, extraordinary), `importance` (0-3, emotional and story weight), `tone` (positive, neutral, negative);
  - `conditions` (a tree of named conditions with AND, OR, NOT), `boosters` (named conditions that only raise the weight), `weight`;
  - `subjects` (named selectors, each picking one subject);
  - `cooldownDays` (per save, per archetype, any subject), `oneTime`, `rare`;
  - for opportunities: `offer` (kind, window range in days, special gig spec or release idea, optional setlist request);
  - for decisions: `options`, each with a label and its consequences;
  - `consequences` (named operations with arguments);
  - `variants` (situations, each with its own extra conditions and its words);
  - `family` and `followUps` (archetypes this one makes possible, with a delay range and the thread they continue);
  - its specificity: a broad opening (a mood, a setting) or a specific one that names an existing song, recording or album of the band.
- **`cast.json`**: the cast roles (presenter, promoter, critic, curator, booker, fellow band, superfan, music supervisor, record shop owner), name parts for made-up names, personality ranges per role, and each role's career ladder (local show, regional show, national show; pub promoter, venue booker, festival organiser...).
- **`real_artists.json`**: the real artists (below), written by the artist importer. The `universe` tuning section holds the roster numbers.
- **Places** in `cities/london.json`: a new `places` list for special gigs that aren't music venues (a record shop, a gallery, a church, a museum, a radio studio, a festival field). Same fields as a venue (capacity, scenes, area), never bookable from the venue directory.
- **Venue marks** for closures, the same ones S5's city data uses: a venue that really closed in real life has the status "closed, historic" and is open and bookable in this world (S5 Q4), and the best-known ones are also marked iconic, so they never close for good. London gains the Astoria and the Marquee as iconic venues.
- **A media list** in the events data: TV series, films, games, radio stations and shows, each marked real or made-up, with the scenes and spark sizes it suits. Real ones are named the way people talk about them (*Black Mirror*, a FIFA soundtrack, a new Wes Anderson film, BBC Radio 6 Music); made-up ones carry the complications.
- A data check (a test) loads every file: unknown condition, selector or consequence names fail with the archetype id; every archetype with a real-artist subject, or a real name from the media list, has `tone` positive or neutral, and dilemmas and negative archetypes only take made-up media; every follow-up names an existing archetype.

### State additions
All sparse, all copied in `CareerState.Copy.cs` (the Foundation copy tests fail if a field is missed).
- **`EventLog`:** every event that fired: id, archetype, variant, date, subjects, thread id, format, the answer (for offers and decisions), the message it posted, and its circumstances (below). Cooldowns, one-time events and EventSim read it; nothing else is stored for them.
- **`Offers`:** open and closed offers: id, archetype, person or artist, kind, window (opens, closes), the special gig or release idea, setlist request, conflicts at the time of offering, status (open, accepted, declined, expired, cancelled after accepting, with the notice given).
- **`Cast`:** the save's people: id, role, made-up name, personality (curiosity, risk tolerance, influence, loyalty, working style, each 0-1), career step and history, linked publication or station or venue, and the band's history with them (a list of event ids plus a warmth that moves with how things went, never with a decline, and a count of let-downs: accepted offers the band cancelled).
- **`Threads`:** id, family, people and subjects, state (active, dormant, completed), steps taken, last activity date.
- **`Roster`:** the save's active roster: artist name, career state, the year it last changed and its state history (below).
- **`HeldSparks`:** sparks waiting on a decision (recording, scene, contacts, the decision's offer id).
- **`Booking`** gains an optional `Special` (kind, place or venue, crowd spec, set minutes, fee, costs, setlist request or brief, offer id). Ordinary bookings leave it null.
- **`Message`** gains optional links: `EventId`, `PersonId`, `VenueId`, `ReleaseId`, plus the `RecordingId` from T52.
- **World flags:** venues closed for a while (with the date they reopen) or for good (after a farewell night, or the very rare permanent closure), and publications and stations closed in this save, with dates, so "the world moves on" changes what's available. Their histories stay.

### The engine
- `Events` is a Sim module called from three hooks, all on states the caller already owns:
  - **every day** in `Continue` (conditional random and world-building events, offer windows, cast careers on their yearly date);
  - **every Monday** in `Continue`, after `Listening.Week` (simulation-driven events from the week's `ListeningEvent`s and the album model's events, then the digest);
  - **after every gig** in `PlayGig` (gig-driven events: setlist archive, sing-along ritual, a forgotten live favourite, how a special gig went).
- **Randomness** uses `Rng.For(seed, "event", ...)` streams of its own, so switching events on or off never changes any other draw. The same save and the same choices give the same events.
- **Fixed at creation, so a reload never rerolls.** When an event is created, its circumstances are drawn and saved with it: who, which venue or place, the crowd for a special gig, and a luck seed for anything drawn later (the crowd's make-up on the night, the noise). Reloading and replaying a special gig changes only what the player's performance changes.
- **A switch,** `events.enabled`, turns the engine off (S2/S3 behaviour exactly). CareerSim and EventSim run both ways.

### Conditions, subjects and boosters
- **Named conditions** are C# functions registered by name and composed in JSON with `all` (AND), `any` (OR) and `not`. They only read state. Examples, each its own tested function:
  - career stage: `yearsActive`, `gigsPlayed`, `releasedAtLeast` (single, EP, album), `playedTierAtLeast`, `fansAtLeast` (per scene or total, London or everywhere);
  - songs and records: `songWith` (a selector matches), `recordingAgeYears`, `bSideOutdidASide`, `unusedRecordingAgeYears`, `albumAgeYears`, `surpriseFavourite`, `reassessed` (up or down);
  - fans and identity: `devotedAtLeast`, `lapsedFansIn`, `eraCount`, `directionFarFromPublic`, `sungBackTimes`;
  - the world: `castMember` (role, personality range, warmth, career step), `thread` (family, state, step), `publicationChampion`, `stationPlaying`, `venueHistory` (first venue, times played);
  - the calendar: `freeDaysWithin`, `bookingWithin`, `releaseWithin`, `noOpenOfferOf`.
- **Career stage** is not a stored value. Archetypes use stage conditions directly (a legacy event needs `yearsActive >= 5` and an album, for example).
- **Subjects** are named selectors that pick one song, recording, album, venue, person, real artist, scene or publication, weighted and seeded. Examples: `overlookedSong` (attachment among the few who know it, low popularity), `oldRecording`, `mostSeriousSong` (from the 22 attributes), `firstVenue`, `castBy(role, personality)`, `artistFor(recording)` (affinity, stature and credibility, below). Selectors lean away from subjects used by recent events, so not everything is about the latest release.
- **Boosters** are conditions that only multiply the weight when true (a loyal person is likelier to return; a song with a strong live reaction is likelier to be requested). They never make an archetype eligible.

### Consequences
- **Named, tested operations** in C#, each going through an existing mechanic. Nothing else changes state. The first set:
  - words: `post` (its own message), `digest` (an "Around the scene" item), `history` (an entry on a song, album, venue or person);
  - offers: `offer` (create an offer with its window), `specialGig` (book a special gig when an offer is accepted), `releaseIdea` (open an S2/S3 action for the player: promote a B-side, schedule an unused recording; the player still does it through the normal commands);
  - exposure, always through existing paths: `deliverSpark`, `holdSpark`, `dropSpark` (below); special gigs reach people through the normal gig and live-play rules;
  - money: `cost` (a repair bill, a breakdown), `fee` (special gig fees);
  - setbacks: `turnout` (a factor on one gig's attendance, through `Attendance`), `cancelNoFault` (cancel a booking with no cooldown, no costs and no buzz loss), `moveStudioSession` (push a session back), `firstWeekReach` (a factor on one release's first-week following contacts), `delayReview` (a publication's review comes weeks later);
  - people and threads: `meet` (add a cast member), `warmth`, `careerStep`, `startThread`, `advanceThread`, `completeThread`;
  - the world: `closeVenue`, `closePublication`, `endShow`. A venue closes either for a while (renovation or another made-up reason, with a reopening date) or for good, which only follows a farewell night or the very rare permanent closure. It never closes for good when it's marked iconic, or when it's the city's last open venue of its size.
- **A guard test** runs every consequence and checks that no recording, mastery point, repertoire song, release, fan history or gig record is ever removed.
- **Fans are never given or taken directly.** They only change through gigs, listening and the S3 change rules.

### Sparks get stories
- `Listening.Spark` stays the only source of random bursts. It still decides whether a spark fires, its recording, its scene and its size, with the same seeded streams. It gains a hook: before adding the contacts, it asks the event engine (when on) for the spark's story.
- **Spark stories** are simulation-driven archetypes with conditions on the spark itself: its **size** (`events.sparkMagnitudes` maps size quantiles to small, medium, large and huge), the recording's age, whether the scene already has fans of the band, and B-side or album track. Small sparks get small sources (a specialist show, a blog), huge ones the rare big ones (a viral clip). A TV, film, game or radio source comes from the media list: a real name when the story is positive or neutral, a made-up one when it brings a complication (the shorter edit).
- **Real-artist recommendations:** the artist is picked from the active roster by affinity to the recording's scene and sound, current career state matched to the spark's size, and scene credibility in the spark's scene, never the recording's original artist (see "Never the original artist"). A credible scene figure can source a small spark; a star needs a big one.
- **Reach and trust.** An artist's stature and career state are reach: they set how big a spark the artist fits, so how many people hear. Scene credibility is trust: the people that spark reaches in that scene listen more closely (more returning listens among those who like the song), pass it on more (word of mouth) and explore the catalogue more, all through the existing S2 listening steps. Trust never changes the liking share or a reaction: the music still decides whether anyone loves a song. The spark's own contacts don't change, so the "same sparks" rule below still holds; the CareerSim balance check covers what trust adds afterwards.
- **Deliver, hold or drop.** Most stories deliver at once, exactly as today. A decision story (the shorter edit) **holds** the contacts until the player answers: accept delivers them on the next Monday, decline or expiry drops them. If every fitting story is cooling down, the spark is delivered with the existing S2 spark words.
- **The rule, tested:** with the same seed, events on and off give the same sparks (recording, scene, size, week). Delivered contacts are identical except for held sparks that were declined.
- **Radio stories** work the same way on the existing radio events: when a station adds a song nobody pitched, the event engine can name the presenter (a cast member) who chose it. Radio decisions don't change.

### Frequency bands, activity and scarcity
- **Bands, not a timer.** Each band has its own rhythm (`events.bands`, placeholders):
  - **detail:** about every 2-4 weeks once there's activity;
  - **meaningful:** about every 4-8 weeks;
  - **major:** about every 6-18 months;
  - **extraordinary:** a tiny chance with strict conditions; maybe never.
- Each day the engine gives conditional random and world-building archetypes in each band a chance: the band's base rate times the band's **activity** (gigs played, releases with listeners, studio sessions and offers taken in the last 8 weeks, 0-1), with a minimum gap per band (`minGapDays`). A dormant band is quiet; a busy stretch can be busy.
- **Simulation-driven** events fire when the Sim says something happened, not on a band's chance. They still respect cooldowns, and minor ones go to the digest.
- **Picking:** among the eligible archetypes in the band, weighted (weight times boosters), seeded.
- **Scarcity:**
  - **per-save cooldown by archetype** (a different musician sharing a different song is the same archetype);
  - **one-time** archetypes never fire twice in a save;
  - **rare** archetypes have low weights and strict conditions; the 80 include 12 of them;
  - **open offers:** at most `events.maxOpenOffers` (2) unanswered offers at once, so offers never pile up.

### The cast
- **15-25 people per save** (`events.castMin`, `castMax`), created from the seed when an event first needs that role, not all at band creation. Made-up names from `cast.json`.
- **Personality** (each 0-1): musical curiosity (conservative to adventurous), risk tolerance, influence (local to industry figure), loyalty, working style (commercial to artist-minded). Personality is a booster and a selector input: an adventurous curator asks for experimental briefs; a loyal promoter returns; a commercial booker offers bigger, safer slots; an influential presenter's radio session reaches more people (through the station's existing scene).
- **Their own careers:** once a year (a seeded date per person) a person may take a step on their role's ladder (the small DJ gets a national show, the pub promoter starts a festival, the critic moves to a bigger publication from `publications.json`, a fictional band grows from small venues to big ones), stay put, or leave the scene for a while. Influence rises with steps. Steps are news when the band knows the person.
- **Fictional bands** are cast members with a scene and a size. They can be the headliner of a support slot, share a double bill, make it big and later ask the band to support them (a London support slot; the tour invitation waits for S5).
- **History:** each person keeps the band's history with them (events, offers taken and declined, how the shows went). Warmth rises with good shared events and dips a little after a bad show together; declining never changes it. A person whose offer was declined can ask again after their own cooldown.

### Threads and families
- A **thread** links the events of one story: the people and subjects, the steps taken, the last activity.
  - **active:** a follow-up is possible within its delay range;
  - **dormant:** nothing has happened for `events.dormantAfterDays` (a year). Never deleted. A dormant thread's people can return years later, often with a career step behind them (the year-one promoter running a festival in year nine);
  - **completed:** the family's last step happened; it stays in the history.
- **Follow-ups** only make later archetypes possible (they add a condition that's now true and a booster). No step is ever required, and nothing breaks if a thread stops.
- **Ten families** in the first pass (the archetypes in each are marked in the content list): the radio champion, the overlooked song, the headliner, the band you knew, the promoter, the early critic, the curator, the sync, the superfan, the first venue.

### Real artists
- **Fields** (one row per artist):
  - `name` (normalised like song keys' artist part, so library songs match);
  - `affinities`: per scene 0-3, plus up to three branch names from scenes.json;
  - `soundLeaning`: experimental to conventional, 0-10;
  - `stature`: real commercial stature 1-5 (cult, underground, established, major, legend). Only the starting tendency for a save's career states (below);
  - `credibility`: scene credibility per scene, 0-3, separate from stature (a Stephen Malkmus nod reaches fewer people but means a lot to indie fans). Stature is reach; credibility is trust (see "Reach and trust" above);
  - `crossScene`: scenes outside their own where a link is believable (unexpected matches are allowed);
  - `events`: the roles they can take (recommend, headline a support slot, cite as an influence, curate, cover a song);
  - `era`: the years the artist was really active (`activeFrom`, `activeTo` or still active, plus any reunion years). All-time fantasy doesn't read it; the later contemporary and era-inspired worlds will;
  - `confidence` and `notes`.
- **Their preferences are game fiction,** not claims about the real person, and S4 never names their songs or albums (see the musical universe below). They appear in positive and neutral events only; anything negative uses made-up people.
- **Rating pipeline** in `band-career/artist-rating/`, built like `band-career/rating/`: Claude drafts the list of artists (**400 to start**) across all seven scenes, Yaniv edits it; `make_batches.py` writes self-contained ChatGPT prompts of about 25 artists each with a guide and calibration artists; `import_artists.py` validates the replies (header, names, ranges, allowed roles), applies `overrides.csv` and writes `real_artists.json`. More later.
- **Not dominated by the famous.** The 400 spread across six tiers: legendary, major international, established alternative, respected cult, specialist, and smaller independent artists. The draft list notes each artist's tier so the spread can be checked. A support offer from an obscure artist the player loves can mean more than one from a huge act they don't care about. A save's roster of 150-300 is drawn from these 400, so rosters differ between saves.

### The musical universe: roster and artist states
- **The world (DECISIONS "The Musical Universe"):** S4 builds the default and first world, **all-time fantasy with partly randomised careers.** Modern infrastructure (streaming, radio, festivals), no real historical year: the calendar runs Year 1, Year 2 and on, with real months, weekdays and seasons. Artists from every era can be active at once.
- **The active roster:** at band creation the save draws `universe.rosterSize` (150-300) artists from `real_artists.json`, seeded, by the band's start: about `universe.headliners` (20-40) at major or legendary, the rest spread over emerging and established. It's persistent and never re-rolled; artists not drawn stay off-stage for this save unless a yearly step brings one in.
- **Artist career state,** one per roster artist (save): emerging, established, major, legendary, inactive, returning. The starting state follows real stature with a seeded chance of a different state (`universe.reversalChance`, small: a rare reversal is a delight, the Beatles as a struggling pub band routinely is not).
- **Yearly step:** at the start of each in-game year the roster moves: some artists enter (from the list, as emerging or returning), some rise, some go quiet (inactive), some inactive ones return. Arcs, not a fixed share per year. Each artist keeps a short history of its states.
- **Events only name artists active in the save that year** (every state except inactive). A named-artist selector (`artistFor`, `artistAny`) only looks at the active roster, and a test holds the rule for every archetype with a real-artist subject. Stature-based checks (who can headline a support slot, who sources a big spark) read the artist's **current state**, not the list's stature.
- **Returns and farewells create openings:** a returning artist looking for support acts for its comeback shows is a variant of the support slot (L1); an artist going quiet or coming back is news through "the world moves on" (I8), in the digest unless the band has a history with them. A `rosterChanged` condition lets archetypes react to this year's steps.
- **The year changes names only.** Scene sizes and tastes stay stable. There are no musical trends as a running modifier (they'd push players toward particular music). What varies per save is the roster, which people and publications take an interest, the opportunities, and the occasional **genre revival**, which is a rare event (M3) and nothing more.
- **Real artists' music (DECISIONS "Real songs in the music world", which replaces the earlier abstraction).** There are two catalogues. The **player catalogue** is the playable library, what the band can adopt. The **world catalogue** is real songs by real artists from outside the whole library, released in the save's world. An event may name a real artist's release only when it comes from the world catalogue, and the world catalogue arrives with S8. **Until then S4 event text never names a real artist's song or album:** templates have no slot for one, and a Words test checks every template that takes a real artist. Real artists still tour, headline, invite the band to support, recommend its records, appear in the press, take breaks, return and may put out **unnamed** records ("their new record").
- **Never the original artist.** An event never links a real artist to a song they originally recorded that is in the player's catalogue, judged by the song's original artist in the song metadata (the library entry's artist, normalised like song keys). No Bowie praising or covering the band's "Life on Mars?". This is an **engine-level check, not a content rule:** whenever an event has both a real artist and a song, recording or record among its subjects, subject selection drops every pairing where the artist is the original artist of that song (for a record, of any of its tracks the event mentions). A cover of the band's song uses a fictional band or a real artist who isn't the original. If no pairing is left, the archetype isn't eligible this time.
- **Hook for the wider world (S8):** charts will list the band, fictional artists and real artists' world-catalogue releases (the default "protected catalogue" world). S8 brings the world catalogue, its runtime exclusion against the scanned library, the per-save log of world releases and the adoption check. The roster's artist career states and the cast's fictional bands are the base it grows on: each fictional band keeps a stable id, a scene and a size, so S8 can give them releases and chart lives without changing S4 data.
- The roster is shared with S5, whose festival lineups draw from it.

### Venue closures
- **The world is a timeless fantasy,** so real-life closures don't apply: a venue that really closed is open and bookable in this world (S5 Q4 says the same for every city). A venue can still change in three ways, in London now and in every city once S5 adds them.
- **Temporary closure** (S1, I8): renovation or another made-up reason. The venue reopens after a while; bookings in that stretch are cancelled with no fault and no cost. This is the usual kind.
- **Farewell night** (G5): occasionally a venue marked historic holds a farewell night, which the band may be offered, and then closes for good in this save.
- **Preservation:** venues marked iconic never close for good.
- **Permanent closure** of any other venue is very rare and never arbitrary. A venue never closes for good when it's the city's last open venue of its size, and the chance is lower still where the city has few of that size.
- A closed venue keeps its history; its page shows the closure and any farewell night.

### Offers, windows and conflicts
- **Windows** by kind (`events.windows`, days, placeholders): last-minute replacement 1-2, radio session 5-7, support slot 7-14, festival several weeks (21-42), anniversary show up to months (30-120). Other kinds have their own entries.
- **The offer is open** from the day it arrives until its window closes. A special gig offer carries its date; a release idea has no date.
- **Conflicts** are listed on the offer and checked again when the player accepts: a booked gig the same day (one gig per day), studio days, a release date that's locked. Accepting with a conflict is refused with a plain message naming it; the player can free the day first under the normal rules.
- **Answers:** accept, decline or ignore (expiry counts as declining). Declining changes nothing but the log. The person may ask again later.
- **Cancelling an accepted special gig** follows the normal cancellation rules, with consequences that grow the shorter the notice: two months ahead is mild, the morning of the show is serious (the venue cools off longer, and late cancels cost money and buzz as in S1). The cancellation counts as a let-down with the person who made the offer. A promoter or presenter remembers repeated let-downs and offers less often; one cancellation with plenty of notice barely registers. Declining is still never a let-down.
- **Where:** a gig offer shows on Live and Home, a release idea on Records and Home, a decision on Home. The inbox holds the message too.
- **Outstanding offers:** one list of every open offer and decision with its deadline and conflicts, not just the inbox messages. Home shows the top of it.
- **Continue stops only for an offer that would otherwise expire** before the player could answer it: one whose window closes before Continue's next normal stop (a gig day, or 7 days). Ordinary news, reviews and fan stories never stop it. The stop is just a stop: Continue ends on that day with the offer showing, and the player can dismiss it at once. There is no forced decision screen.

### Special gigs
- A special gig is a **booking with a `Special` spec**, played through `PlayGig` with the normal rules: at least `resolution.minManualSlots` songs played for real (or every slot when the set is shorter), mastery, debuts, reactions, the reward gate, live-play exposure for released songs, fans through the normal conversion.
- **What changes per kind** (data in `events.specialGigs`, placeholders):
  - **who comes:** the kind's crowd spec replaces the venue's usual draw. A support slot fills the venue with the headliner's crowd (scenes from the headliner's affinities, a small share of the band's own fans); a secret show admits devoted fans only; a festival slot has a mixed crowd, mostly new faces, from the festival's scene mix; a radio session has a small studio crowd; a record store show has fans and shoppers of the shop's scenes. People who've never seen the band are new faces, the exposure lever S1 left for exactly this;
  - **set minutes, fee and costs** (a support slot pays little, a benefit nothing);
  - **broadcast:** a radio session or TV spot adds live-play contacts for the released songs played, in the station's scene, through the existing S2 live-play path, scaled by the station's or show's reach. Unreleased songs played on air get words only;
  - **expectations:** they act through who is in the crowd (an acoustic session draws scenes that like intimate songs), through the brief (below) and through the report's words, which say how the set suited the night.
- **The kinds:** support slot, secret show, radio session, acoustic session, festival slot, album anniversary, curated arts night, record store show, plus last-minute replacement, benefit, university night, double bill, residency date, TV spot and back-to-the-first-venue, which reuse the same spec fields.
- **Festival slot in S4** is a one-day festival stage in the home city on the normal gig rules. Festival identity, stages, time slots, progression and lineup posters are S5.
- **Setlist requests:** an offer can carry a requested song (by song key: an overlooked song, an album in full, the first setlist ever played). The set builder shows it. Meeting it moves the thread on and warms the person; ignoring it costs nothing. Requests can name songs not yet adopted.
- **Briefs shift the crowd's taste, they aren't objectives.** A brief changes how much this crowd's taste weighs each thing for the night, on top of who came. It can be a mood in attributes (acoustic: intimacy and emotion; late-night festival: atmosphere and groove; punk benefit: rawness and energy; arts festival: experimental, distinctive material) or a song-set preference (record store: the new album; secret fan-club show: deep cuts and overlooked favourites; anniversary: songs from one era). The shift is partial, so a song that suits the crowd's usual taste can still go down well: a quiet song at a punk benefit doesn't automatically fail. There is no score, pass or fail, and no bonus or penalty beyond the crowd's own reactions. Suggestions for a brief come from the library like S3 track suggestions, never forced.
- **Residency dates** use the normal rules, so both sides are real. Upsides: the returning regulars' attachment grows, a local reputation builds, the promoter warms, and the regulars are more forgiving of unfamiliar songs, so it's a place to try new material. Limits: songs this crowd heard at a recent residency date surprise less, few new faces come, and normal fatigue applies, so demand can fall over the run. A residency makes its own stories: the regulars, a song they keep asking for, a song becoming a local anthem, the final night. The residency archetype (L11) carries them as news it posts after its own dates (the decision starts the run, each date can add one), so the count stays at 80.
- **Specificity:** some events are broad creative openings (a mood, a setting, "something experimental"); others ask for one existing song, recording or album by name. The specific ones are the most valuable, because they show the game knows the band's history, and the first content pass includes plenty of them. EventSim reports the share.

### Words, the digest and importance
- **Situations over phrasings:** each archetype has several variants that differ in what happened (ten different ways a musician becomes interested, each with different follow-ups), each with several wordings. Words are built from this career's facts (song, album, venue, person, years since, last time).
- `EventWords` uses `WordVariety` to steer away from recently used lines, and adds event messages to the lines it remembers.
- **Importance** (0-3) is emotional and story weight, not stats. An event posts its own message when its importance reaches `events.ownMessageAt` (2). Importance rises for firsts, for returns of a dormant person, and for events about songs people are deeply attached to.
- **"Around the scene":** smaller items collect during the week and go out as one digest on Monday, only when there's at least one item.
- No AI wording. The Words banned-phrase test (its list in `WordsTests.TemplatesAvoidBannedPhrases`, dashes included) covers every event template.

### Where events show
- **Inbox:** event messages (kind `event`), offers (`offer`) and the digest (`digest`), with links to their subjects.
- **Home:** the top of the outstanding offers list (open offers and decisions with their deadlines), the next special gig, the latest digest.
- **Outstanding offers:** the full list as its own read model and screen.
- **Song history:** events about a song or its recordings join the song page (they also add `Recording.Moments` entries from T52 where they're sparks).
- **Album history:** events join the S3 album story as dated entries.
- **Venue history:** a read model per venue (first gig, best night, sell-outs, special gigs, closure and farewell).
- **People:** a read model per cast member and per real artist the band has met: who they are in words, their career steps, and the band's history with them.

### Optional cross-save memory
- A small file outside every save lists the archetypes any band on this PC has seen. The engine takes it as an optional input: unseen rare archetypes get a weight boost (`events.unseenRareBoost`).
- It is **off in CareerSim, EventSim and tests**, and a save's simulation never depends on it when it's off. The game updates the file after each save.

### The first content pass: 80 archetypes
Chosen from the idea library, only where S1-S3 systems can carry them (no touring, other cities, labels, producers or compilations). Format: N news, O opportunity, D decision (dilemma marked). Source: sim, cond, world. **Rare** marks the 12 rare ones. Family names are the multi-stage families.

**Live (12)**
| # | Archetype | Format | Source | Family | Notes |
|---|---|---|---|---|---|
| L1 | Support slot | O | cond | the headliner | real or fictional headliner, a bigger venue; a returning artist's comeback shows |
| L2 | Invited back by the headliner | O | cond | the headliner | after a support slot that went well |
| L3 | Last-minute replacement | O | cond | | window 1-2 days |
| L4 | Secret show | O | cond | | devoted fans only, deep cuts welcome |
| L5 | Radio session | O | cond | the radio champion | small studio crowd plus broadcast; often a request |
| L6 | Acoustic session | O | cond | | intimate songs suit the crowd |
| L7 | Festival discovery slot | O | cond | the promoter | home-city one-day festival |
| L8 | Record store show | O | cond | | short set after a new EP or album |
| L9 | Unusual venue | O | cond | the curator | church, gallery, museum; a set for the setting |
| L10 | Benefit concert | D | cond | | no fee, a different crowd |
| L11 | Venue residency | D | cond | the promoter | several dates at one venue; its dates post their own news (the regulars, a recurring request, a local anthem, the final night) |
| L12 | University night | O | cond | | a young crowd that knows few songs |

**Media (10)**
| # | Archetype | Format | Source | Family | Notes |
|---|---|---|---|---|---|
| M1 | Late-night DJ pick | N | sim (spark) | the radio champion | small to medium spark |
| M2 | Playlist or blog pickup | N | sim (spark) | | small to medium spark |
| M3 | A genre revival | N | world | | Rare; a branch of a scene comes back into fashion for a while; see below |
| M4 | A reviewer digs into the catalogue | N | sim (spark) | | spark on an older recording |
| M5 | A musician's recommendation | N | sim (spark) | | real artist |
| M6 | TV drama sync | N | sim (spark) | the sync | large spark |
| M7 | Film end credits | N | sim (spark) | the sync | Rare; an older recording |
| M8 | Video game soundtrack | N | sim (spark) | | Rare; a scene with no fans of the band |
| M9 | Live TV appearance | O | cond | | Rare; one song, broadcast |
| M10 | Viral clip | N | sim (spark) | | Rare; the biggest sparks only |

**Fans (12)**
| # | Archetype | Format | Source | Family | Notes |
|---|---|---|---|---|---|
| F1 | First fan tattoo | N | world | | one-time; needs deep attachment to the song |
| F2 | Homemade merch | N | world | | |
| F3 | Fan website | N | world | the superfan | one-time |
| F4 | Setlist archive | N | sim | the superfan | built from the real gig history |
| F5 | Deep-cut campaign | D | sim | the overlooked song | a setlist request for a loved, rarely played song |
| F6 | Fan-made video | N | world | | an overlooked song with a loyal core |
| F7 | Wedding song | N | world | | a song with deep attachment |
| F8 | Fan cover | N | world | | |
| F9 | Sing-along ritual | N | sim | | from the per-song sung-back history |
| F10 | Fan letter | N | world | | own message; a record that got someone through |
| F11 | Which record is best | N | sim | | two records with strong attachment; words only, never a ranking |
| F12 | A fan from abroad | N | sim | | one-time; needs fans elsewhere |

**Recording and artistic (10)**
| # | Archetype | Format | Source | Family | Notes |
|---|---|---|---|---|---|
| R1 | Stripped-back session | O | cond | | an EP project with an intimate brief |
| R2 | Record the live favourite | O | sim | the overlooked song | a loved live song never recorded |
| R3 | The B-side people want | D | sim | | promote a B-side as the main song (S2) |
| R4 | The forgotten recording | D | sim | | release an unused recording, or keep it |
| R5 | The shorter edit | D, dilemma | sim (held spark) | the sync | a director wants an experimental track shorter |
| R6 | Something experimental | D, dilemma | cond | the curator | a curator's brief for a strange set |
| R7 | The new album in full | O | cond | | a full-album show after release |
| R8 | Double bill across scenes | O | cond | the band you knew | with a fictional band from another scene |
| R9 | The festival wants the old songs | D, dilemma | cond | | an early-albums set when the band has moved on |
| R10 | Another band covers your song | N | sim (spark) | the overlooked song | a fictional band, or a real artist who isn't the song's original artist; people look up your version |

**Industry (8)**
| # | Archetype | Format | Source | Family | Notes |
|---|---|---|---|---|---|
| I1 | The promoter remembers you | O | cond | the promoter | saw an early show, books you again |
| I2 | The station picks a song itself | N | sim (radio) | the radio champion | an unpitched add, named presenter |
| I3 | The presenter moves up | N | world | the radio champion | cast career step |
| I4 | Another band puts in a word | O | cond | the band you knew | a venue offers a date |
| I5 | The early critic returns | O | sim | the early critic | a champion critic, now somewhere bigger, wants an interview |
| I6 | The promoter's own festival | O | world | the promoter | Rare; cast career step, a festival slot |
| I7 | A band you knew makes it big | N | world | the band you knew | Rare; later a support slot offer |
| I8 | The world moves on | N | world | | a show ends, a publication folds, a small festival struggles, a venue shuts for renovation, an artist goes quiet or returns |

**Setbacks (8)**
| # | Archetype | Format | Source | Family | Notes |
|---|---|---|---|---|---|
| S1 | The venue shuts for a while | N | cond | the first venue | temporary closure (renovation or another made-up reason), it reopens later; booking cancelled, no fault, no cost |
| S2 | Gear trouble | N | cond | | a repair bill |
| S3 | The van breaks down | N | cond | | extra gig cost, the gig still happens |
| S4 | Bad weather | N | cond | | lower turnout at one gig |
| S5 | A big night across town | N | cond | | lower turnout at one gig (made-up event) |
| S6 | Distribution mix-up | N | cond | | fewer reached in a single's first week |
| S7 | Studio session moved | N | cond | | a session pushed back a day or two |
| S8 | A feature falls through | N | cond | | a review comes weeks later |

**Strange (10)**
| # | Archetype | Format | Source | Family | Notes |
|---|---|---|---|---|---|
| X1 | Wrong band | N | world | | people came thinking you were someone else |
| X2 | Karaoke favourite | N | world | | a high sing-along song people know |
| X3 | A novelty cover of your most serious song | N | world | | |
| X4 | A children's choir sings an unlikely song | N | world | | the darkest or heaviest song |
| X5 | The restaurant that plays your album | N | world | | |
| X6 | Mugs with an obscure title | N | world | | the least known released song |
| X7 | Misprinted poster | N | world | | a booked gig |
| X8 | A dog named after a B-side | N | world | | |
| X9 | A crossword clue | N | world | | Rare |
| X10 | A dissertation on an album | N | world | | Rare; an acclaimed album |

**Legacy (10)**
| # | Archetype | Format | Source | Family | Notes |
|---|---|---|---|---|---|
| G1 | Album anniversary show | O | cond | | an album 5, 10 or 15 years old |
| G2 | An overlooked record rediscovered | N | sim | | reassessment up or late rediscovery; in from the start |
| G3 | A critic changes their mind | N | sim | the early critic | Rare; reassessment plus publication memory |
| G4 | A younger band cites you | N | world | | Rare; a fictional or real artist |
| G5 | Farewell night at a historic venue | O | world | the first venue | occasional; a venue that really closed (marked historic, not iconic) holds a farewell night and then closes for good in this save; likelier when the band played there early |
| G6 | Back at the first venue | O | cond | the first venue | after years of bigger venues; can request the first setlist |
| G7 | A forgotten live favourite returns | N | sim | the overlooked song | a song unplayed for years goes down strongly |
| G8 | The signature song | N | sim | | an album track, not a single, becomes the most loved |
| G9 | A scene that ignored you comes round | N | sim | | Rare; fans grow in a scene after years of none |
| G10 | A career-spanning tribute | N | world | the superfan | Rare; a fan-organised tribute night |

- **Tally:** 21 opportunities, 8 decisions (3 dilemmas), 51 news: about 64 / 26 / 10. EventSim measures the shares that actually happen, which also depend on frequency.
- **Rare (13):** M3, M7, M8, M9, M10, I6, I7, X9, X10, G3, G4, G9, G10.
- **The genre revival (M3)** is the only form trends take (DECISIONS "The Musical Universe"). It names a branch from scenes.json (a garage rock revival, an indie folk resurgence). For `events.revivalWeeks` (about a year) it only acts through the event engine: boosters raise the weight of event archetypes about that scene (its people's offers, special gigs for its crowd, spark stories and reviewer pieces about the band's older records that fit the branch, so an old record can become relevant again). It never changes scene tastes or sizes, spark chances or reception, and never tells the player what to play.
- **Families (10):** the radio champion (M1, I2, L5, I3), the overlooked song (F5, R2, R10, G7), the headliner (L1, L2), the band you knew (R8, I4, I7, then L1 with them headlining), the promoter (I1, L11, I6, L7), the early critic (I5, G3), the curator (L9, R6), the sync (M6, R5, M7), the superfan (F3, F4, G10), the first venue (S1, G5, G6).
- **Each archetype needs at least two variants** in the first pass, so 160+ variants in total.

### EventSim (acceptance test)
- A new `events` command in the GigSim tool, on top of CareerSim's player (`tools/GigSim/CareerCmd.cs`).
- **Six career types,** each with its own repertoire (rated library songs), gig rhythm, release strategy and a policy for answering offers:
  - underground punk;
  - mainstream pop;
  - cult singer-songwriter;
  - experimental prog;
  - veteran rock (a steady conventional career; its 5-year run starts after a 10-year warm-up, so the window shows a veteran band);
  - eclectic indie newcomers.
- **Two lengths:** 5 years and 15 years, many seeds each.
- **Metrics** per type and length (from DECISIONS):
  - distinct archetypes seen per career, and coverage of the 80 across seeds;
  - repeats (an archetype more than once in a career);
  - unused eligible events (eligible at some point, never fired);
  - meaningful offers (opportunities and decisions) per year;
  - recurring characters (people who appear two or more times);
  - follow-ups (thread steps after the first; families reaching their later steps);
  - event-driven fan growth (fans won at special gigs and from story-named sparks, as a share of all fans won);
  - how much two careers resemble each other (overlap of archetypes and their order between seeds of the same type, and between types);
  - plus: events per frequency band per year, format shares against 60/25/15, quiet stretches for dormant and busy bands, digest sizes, inbox messages per month, gigs with nothing interesting happening (the S1 player-time question), the share of events that name a specific song, recording or album, Continue stops for expiring offers per year, and venue closures by kind.
- The report goes to `reports/eventsim-<date>.md` for the vision side.

### Events must not dominate
- **CareerSim balance check:** the S2 and S3 CareerSim strategies run with events off and on (offers answered by each strategy's policy). With events on, outcome distributions (fans London and elsewhere, peak listens, album listeners, acclaim, the outcome buckets) stay within `events.balance` tolerances of events off (placeholders: medians within 10%, bucket shares within 5 points).
- **Sparks:** the same seed gives the same sparks with events on and off (a test, not just a report).
- **No single archetype** accounts for more than `events.balance.maxArchetypeFanShare` (15%) of a career's fans in more than a small share of careers.
- If the check fails, the fix is in event weights, windows or special gig crowds, never in S2/S3 numbers.

### Designer breakdown
- Every day's and Monday's event pass: per band, the activity, the chance and the draw; for the chosen archetype, its eligible siblings with weights and boosters, cooldowns blocking others, the subject picks.
- Each spark story: the spark's size and magnitude, the stories that fit, the pick, deliver or hold.
- Each special gig: the crowd spec and how it differed from the venue's usual draw.

## Testing Decisions

- Tests check behaviour through the `Career` facade, as in S1-S3: commands in, state and messages out. Conditions and consequences are also tested one by one on small hand-built states, because they are the public building blocks of the JSON.
- Prior art: `band-career/tests/BandCareer.Sim.Tests` (Records, Albums, Words, Foundation copy tests).
- Key tests:
  - the loader refuses unknown condition, selector and consequence names, naming the archetype; every follow-up exists; real-artist archetypes and real media names are positive or neutral; negative archetypes and dilemmas only take made-up media;
  - every condition: true and false cases; AND, OR and NOT compose; boosters never make an archetype eligible;
  - every consequence: what it changes, and the guard that nothing is ever removed;
  - the engine: same save and choices give the same events; a different seed gives different ones; switching events off gives S2/S3 behaviour exactly; a dormant band gets almost nothing and a busy one more; cooldowns block the same archetype with a different subject; a one-time event never repeats; at most two offers open at once; reloading a save and replaying gives an event the same circumstances (who, where, the crowd, its luck), and only a different performance changes the result;
  - sparks: same seed, same sparks with events on and off; a held spark adds nothing until accepted, then the same contacts a delivered one would; a declined or expired one adds nothing; a huge spark can be a viral clip and a small one never is; a credible artist's spark raises returning listens, word of mouth and catalogue exploration in its scene and never the liking share;
  - offers: windows by kind; a conflict is listed and accepting is refused with a plain message; declining and ignoring change nothing but the log; the person can ask again later; Continue stops for an offer that would expire before its next normal stop and for nothing else from events; cancelling an accepted special gig costs more the shorter the notice, and repeated let-downs make that person offer less often; the outstanding offers list holds every open offer with its deadline;
  - special gigs: a support slot's crowd is mostly new faces and the headliner's scenes; a secret show admits devoted fans only; the minimum manual songs and the set length apply; a radio session reaches the station's scene only through live-play contacts for released songs; ignoring a setlist request costs nothing; a brief shifts the crowd's reactions toward the songs it favours, and a song outside the brief that suits the crowd can still go down well; residency dates get fatigue, fewer new faces and less surprise for repeated songs, and their regulars grow more attached;
  - setbacks: a closed venue's booking is cancelled with no cooldown, no costs and no buzz loss; bad weather lowers one gig's turnout and nothing else;
  - venue closures: a temporary closure reopens on its date; a farewell night is followed by closing for good; an iconic venue never closes for good; a city's last open venue of a size never closes for good;
  - the universe: same seed, same roster and yearly steps; a different seed, a different roster; starting states mostly follow real stature; an inactive artist is never named by any event; a returning artist can open a support-slot offer;
  - the cast: same seed, same people; personality shapes offers (an adventurous curator asks for experimental briefs more often); careers step; a dormant person can return years later;
  - threads: a thread goes dormant after a year of silence and can wake; nothing breaks when a step never happens;
  - never the original artist: for every archetype with a real artist and a song or record among its subjects, run selection over a band whose repertoire includes songs by roster artists (a Bowie song recorded and released) and check that the original artist is never picked with that song; when every candidate artist is an original artist, the archetype isn't eligible;
  - specificity: every archetype is marked broad or specific, and a specific one names an existing song, recording or album of the band;
  - words: the banned-phrase test covers every event template; no template that takes a real artist has a slot for a song or album title; the digest is only sent when it has items; importance 2+ gets its own message;
  - cross-save memory: off by default; with it on, an unseen rare archetype gets more weight; it never changes a save when off.
- EventSim and the CareerSim balance check are the acceptance tests. Their numbers go into reports for the vision side.

## Out of Scope

- Touring, other cities and travel; foreign radio, regional cult followings, homecomings and tour invitations (S5, "the road"). A fictional band that gets big can ask for a London support slot; the tour version waits.
- The S5 festival system: festival identity, stages, time slots, progression, competing acts, lineup posters and festival history. S4's festival slot is one home-city gig.
- Labels, deals and advances; producers and studios; collaborations with other artists on a recording.
- Tribute albums, charity compilations and other compilations (no compilation release kind yet).
- Merch, sales income and any economy beyond fixed placeholder prices and small event costs.
- Other world settings: contemporary (grounded in today), era-inspired (a chosen decade), and the trends, stature and alternate-history options on the new-band screen. All-time fantasy is the only world in S4.
- Musical trends as a running modifier (dropped; only the rare genre revival event), and any effect of the year on scene sizes or tastes.
- Naming real artists' songs and albums in text, and their discographies. Real songs in the world come from the world catalogue, which arrives with S8.
- The commercial side of the world (S8): charts, competing releases, fictional artists' full careers, the world catalogue and world releases, and the other world options (artists claiming library songs as a save modifier, the abstract world). Charts will list the band, fictional artists and real artists' world-catalogue releases. S4 leaves the hook in the roster's career states and the cast's fictional bands.
- Festival lineups drawn from the roster (S5).
- Inventing a specific real episode, or implying a real production or station did something it didn't.
- Scandals, disputes and negative events with real people. Ever.
- Setbacks that delete or reduce recordings, mastery, songs, releases or progress, or that change the rhythm gameplay.
- An event ranking, score or achievement list.

## Further Notes

- **Where the rulings disagreed, the later one was used:**
  - **What S4 is.** The S3 spec put labels in S4. Events round 2 makes S4 the random events, "before labels and touring", and touring round 1 confirms S4 events, then S5 the road. Labels have no slot yet.
  - **What comes after S3.** The roadmap ideas and the BOARD note said cities and touring come next. Events round 2 and touring round 1 put events first.
  - **Festivals.** Events round 2 lists a festival special gig. Touring round 1 (later) gives festivals their own identity, stages and history in S5. So S4 keeps a simple one-day festival slot on the normal gig rules, which S5 replaces.
  - **The band you supported invites you on tour.** Events round 2 says so; tours are S5 (touring round 1). In S4 the invitation is a London support slot.
  - **The world setting.** "World setting per save" made Today (about 2027) the default with real years as an option. "The Musical Universe" (later, refining it) makes all-time fantasy with partly randomised careers the default and first world, with a Year 1, Year 2 calendar; contemporary and era-inspired worlds come later. Its open points are settled too: the roster rotates in arcs (not a fixed share), and the year changes names only for now.
  - **Trends.** The Musical Universe first put trends with the wider world (S8); its last bullets (later) drop trends as a running modifier and keep only occasional genre revivals as rare events. S4 has the revival event (M3) and no trend system.
  - **Real artists and songs.** The idea library has "another artist covers your song" and real-artist praise of a record. The later Musical Universe bullets abstracted real artists' music and forbade linking a real artist to a song they originally recorded, so R10 uses a fictional band or a non-original real artist, and the engine enforces the pairing rule. "Real songs in the music world" (later still) replaces the abstraction: real artists release real songs from the world catalogue, which never holds a library song, so the pairing rule now covers songs in the player's catalogue. The world catalogue is S8, so S4 text still names no real artist's song or album.
  - **Continue and mail.** The inbox ruling (2026-12-14) said Continue never stops for mail. The S4 answers keep that for news, reviews and fan stories, and add one stop: an offer that would otherwise expire before the player could answer it.
  - **Real venues closing.** The draft had real venues closing in the fiction. The S4 answers make the world timeless: closures are mostly temporary, a historic venue may get a farewell night and then close, iconic ones stay open, and permanent closures are very rare.
  - **Where the roster lives.** Events round 2 only asked for a real-artist list. The Musical Universe puts the roster and artist states in S4, because events name artists, and S5 reuses them.
  - **How many archetypes.** Round 1 said 60-80 for the first version; round 2 says a rough mix of 80. The first pass is 80, a mix and not a quota.
  - **Categories.** Round 1 has twelve content areas; round 2's mix uses eight categories. Archetypes carry one mix category and any number of areas.
- **Consistent across rulings,** kept as written: the roadmap's "events are the same kind of thing as sparks" and round 1's "one exposure system"; "real names welcome" (roadmap) with "positive and neutral only" (round 1), now also for real media names.
- **Builds on unbuilt S2/S3 work:** several archetypes need T42-T47 (album model, publications, reassessment, eras, lapsed fans) and T52 (sung-back history, `Recording.Moments`, `Message.RecordingId`). The content tickets name their dependencies.
- **Every number here is a placeholder** for EventSim and CareerSim.
- **The principle from round 2:** not every interesting event involves your latest release or biggest hit. The game should remember a song from seven years ago, make people care about records you thought failed, and offer things that are artistically interesting rather than financially optimal.

## Answered (2026-12-15)

From DECISIONS "S4 open questions answered" and "Real songs in the music world".

1. **Short offer windows and Continue:** Continue stops only for an offer that would otherwise expire before the player could answer it; never for news, reviews or fan stories; the offer can be dismissed at once.
2. **Cancelling an accepted special gig:** normal cancellation rules, with consequences that grow the shorter the notice; a person remembers repeated let-downs and offers less often.
3. **The real-artist list:** Claude drafts, Yaniv edits, as before. The answer didn't say "library only"; its spread down to smaller independent acts means artists beyond the library too. Six tiers (legendary, major international, established alternative, respected cult, specialist, smaller independent), not dominated by the famous.
4. **How big the first list is:** 400 to start, more later; each save's roster draws 150-300 from it.
5. **TV shows, films and games:** a mixed list of real and made-up media; real names only in positive or neutral events and never an invented real episode; made-up ones for complications and bad outcomes.
6. **Special gig briefs:** a brief shifts the crowd's taste for the night (moods and song-set preferences such as the new album, deep cuts or one era); it isn't an objective, and an unconventional set can still work.
7. **Scene credibility:** reach and trust; trust makes people in that scene listen more closely, share and explore the catalogue, and never makes anyone like a song.
8. **Residency dates:** normal rules with both sides (attachment, local reputation, a closer promoter, a place to try new songs; less surprise, few new faces, demand can fall), plus their own news.
9. **Real venues closing:** the world is timeless: temporary closures, an occasional farewell night for a historic venue that then closes for good, iconic venues preserved; permanent closure very rare and never a city's last venue of its size.
