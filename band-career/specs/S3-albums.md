---
id: S3
title: EPs and albums - album projects, whole-record listening, the press, eras and the band's history
labels: [ready-for-agent]
status: agreed 2026-12-15 (S3 grilling rounds 1-3 and the track-picking note, see DECISIONS.md "S3 albums grilling" onwards; design closed)
builds on: S2-singles.md, S1-rules.md (4.4-4.7), the S2 Sim (Recording, Release, RecordingAudience, Listening, Popularity)
tickets: BOARD.md (T38-T50)
---

# S3: EPs and albums

## Problem Statement

S2 gives a band singles: songs that each take on a life of their own. But Yaniv loves albums, and a career without them is missing its centre. Real bands are remembered by their records: the debut with two big singles and not much else, the overlooked second album that people found ten years later, the strange third one that lost half the old fans and found a new crowd, the comeback that won some of them back.

An album is more than a bag of singles. People sit down with it, or try the first few tracks and drift off. A quiet track in the middle can matter more to the whole than the catchiest song on it. Track nine can become the song everybody loves. The press writes about it, or ignores it, and the magazines don't agree with each other. Years later, opinion moves.

The player should finish ten fictional years with a history worth being nostalgic about: records they love more than others, each with its own sound, its own era, its own press and its own story.

Three things must stay true:
- **The simulation tells us what happened after we made the record we wanted to make. It is not a machine that tells us how to make a good record.** Album-level effects are modest, there are no objectively correct answers, and neither variety nor uniformity is rewarded automatically.
- **Nothing is scripted.** The cult classic, the difficult follow-up and the late reappraisal come out of the rules, never from an album category.
- **Every approach can succeed.** A short straightforward punk record, a long ambitious prog record and an intimate album with no obvious single all have a real chance. Complexity and experimentalism never win on their own.

Money stays fixed placeholder prices. Labels are S4.

## Solution

The player starts an **album project** (an EP or an album), gives it a name, and fills it over several studio sessions, about one studio day per track, around the band's gigs. Every track must be mastered, as in S2. Released singles can go on the album without being recorded again. Until the project is **finalised**, the player can add, drop and reorder tracks, replace a take, record more songs than end up on the record (unused recordings are kept for later singles, B-sides or albums), and put out **advance singles**, even rethinking the album after one. Track picking is the player's free choice. A **suggestion helper** can offer library songs that would fit the album so far; it never suggests a fourth song by the same original artist, but the player can put as many songs by one artist on a record as they like.

The format is a guideline, checked on track count and duration together: a single is 1-2 tracks or 3-12 minutes, an EP 3-6 tracks or 12-30 minutes, an album 8-14 tracks or 30-65 minutes. Five long prog pieces make an album; so do sixteen two-minute punk songs.

Once released, a record has two layers:
- **each track keeps its own S2 life** (weekly listens, fans, popularity, radio, sparks);
- **the album has its own listeners**: people who play the whole record, slower to gather than a single's listeners and more devoted.

Some people **sample** an album and stop early; how many keep going depends a lot on the opener. **Committed listeners** hear every track, so a track far down the order can become a surprise favourite. Whole-album appeal comes from the tracks as each scene hears them, the album's shape as a matter of taste, a strong opener, small order effects and a hidden, bounded **album resonance**.

A set of **publications** of many kinds, each with its own taste, temperament, reach and memory of the band, decide whether to review a record and what they think of it. Being reviewed at all is a sign of relevance; an obscure debut can get no reviews. Reviews bring listeners, never guarantee them. Acclaim builds the band's **artistic reputation**, separate from sales. Years later, albums are quietly **reassessed**, and when there's a story, someone writes about it, in either direction.

The band has three identities: its **current direction** (what it makes now), its **public identity** (what most people know it for) and its **historical identity** (its **eras**). Fans react to change through their own **tolerance of change**, separate from their appetite for new material; some leave, some love it, new scenes arrive, and fans who left can come back.

Every album gets a page that reads like a character: its sound in words, its era, its press, its songs people took to and how it's seen now.

CareerSim gains album strategies and checks the story shapes and the seven album approaches across many seeds.

## User Stories

**Album projects**
1. As a player, I want to start an EP or album project and give it a name, so that I can build a record over time.
2. As a player, I want to record tracks for a project over several sessions, about one studio day per track, so that making an album fits around gigs.
3. As a player, I want gigs, bookings and rehearsals to carry on while an album is in progress, so that the career never freezes.
4. As a player, I want every album track to be mastered first, as with singles, so that recording follows the same rule everywhere.
5. As a player, I want to put an already released single on the album without recording it again, so that the single and the album track are the same recording.
6. As a player, I want to add, drop and reorder tracks until I finalise the project, so that I can change my mind as the record takes shape.
7. As a player, I want to replace a take on an unreleased recording, so that I can improve a track before the album is out.
8. As a player, I want to record more songs than end up on the album, so that I can choose the best record from what I made.
9. As a player, I want unused recordings kept for good, so that they can become later singles, B-sides or part of a later album.
10. As a player, I want to release advance singles from a project while it's still in development, so that the album has a run-up.
11. As a player, I want to rethink the album after an advance single, so that what happens to a single can shape the record.
12. As a player, I want to release later singles from an album after it comes out, so that a record can have a long life.
13. As a player, I want to pick the format myself, with the game checking track count and duration together, so that five long pieces or sixteen short ones can both be an album.
14. As a player, I want a very long record to count as a double album, so that a sprawling record is a real option.
15. As a player, I want to finalise the project and set a release date at least two weeks later, so that the album has a release day.
16. As a player, I want to choose custom artwork for a release, so that my records look like mine.
17. As a player, I want artwork to have no effect on how the record does, so that it's purely mine.
18. As a player, I want recording costs to be simple fixed prices, so that I can afford an album without an economy to manage.

**Picking tracks**
19. As a player, I want to pick album tracks freely from my repertoire, so that the record is my choice.
20. As a player, I want the game to suggest library songs that would fit the album once a few tracks are chosen, so that I can find material that suits its sound, mood and scene.
21. As a player, I want suggestions to include songs I haven't mastered yet, so that I can plan new material for the record.
22. As a player, I want the suggestion list to be optional and easy to ignore, so that it never feels like the game is making the album for me.
23. As a player, I want the helper never to rank or judge the songs I've already chosen, so that there's no right answer hidden in the game.
24. As a player, I want the suggestion helper never to offer a fourth song by the same original artist, so that its suggestions don't turn my record into someone else's album.
25. As a player, I want to put as many songs by one artist on my record as I like (recreating a Beatles record track by track is fine), with a plain note when it passes three, so that the album is still my choice.

**The album's sound**
26. As a player, I want an album described by its sound as a whole, so that I recognise it as a record and not a list.
27. As a player, I want a record full of sad songs to be heard as a sad album, without that being a fault, so that the album is what it is.
28. As a player, I want ten medium songs, five quiet and five explosive, and a build from quiet to overwhelming to be described differently, so that the shape of a record matters.
29. As a player, I want the opener, the singles and the closer to weigh more in how the album is described, so that the record's face matches how people meet it.
30. As a player, I want an eclectic album to be able to have a strong identity, so that range is a sound too.

**How albums live**
31. As a player, I want an album to have its own listeners besides each track's listeners, so that a record can matter as a whole.
32. As a player, I want album listeners to gather more slowly than a single's but to be more devoted, so that albums build fans who stay.
33. As a player, I want people who only sample an album to stop early, so that the first tracks matter.
34. As a player, I want a strong opener to keep more samplers listening, so that sequencing is a real decision.
35. As a player, I want the closer and the order to matter a little, so that sequencing has a feel without a formula.
36. As a player, I want committed listeners to hear every track, so that deep cuts get their chance.
37. As a player, I want a later track to sometimes become the most loved song on the record, so that the album can surprise me.
38. As a player, I want a quiet track, an interlude or a long instrumental never to count as filler by itself, so that a record is more than its catchiest songs.
39. As a player, I want an album with no obvious single to be able to become a cult classic, so that intimate records have a chance.
40. As a player, I want an album with two big singles and little interest in the rest to be possible, so that the classic debut story can happen.
41. As a player, I want an album to sometimes break through with hits, album listeners and acclaim all at once, so that a breakthrough feels earned and rare.
42. As a player, I want a commercially disappointing follow-up to still find a new generation of devoted fans, so that a difficult album can still matter.
43. As a player, I want each album to carry a hidden uncertainty of its own that never decides everything, so that the same tracklist isn't predictable but my choices still count.
44. As a player, I want a single's listeners to be likely to try the album it's from, so that advance singles build the album's audience.
45. As a player, I want new fans to explore my older albums, so that a breakthrough lifts the whole catalogue.
46. As a player, I want to run a campaign for an album, so that I can back a record I believe in.
47. As a player, I want promotion to bring people to a record but never make them like it, so that money can't buy a classic.
48. As a player, I want nobody counted twice across singles and albums, so that one person is one fan.

**The press**
49. As a player, I want many different publications (a mainstream magazine, an indie weekly, a metal monthly, a punk zine, a folk journal, a prog magazine, blogs and others), so that the press feels like a world and not one voice.
50. As a player, I want each publication to have its own taste, temperament and reach, so that their reviews feel like theirs.
51. As a player, I want publications to disagree sometimes, so that a mixed reception is possible.
52. As a player, I want a great punk, pop or folk record to be able to get exceptional reviews, so that no genre is the critics' favourite by default.
53. As a player, I want an obscure debut to sometimes get no reviews at all, so that being reviewed means something.
54. As a player, I want how many publications cover a record to be separate from how much they like it, so that attention and acclaim are different achievements.
55. As a player, I want a publication to remember my band, so that the one that championed us early is part of our story.
56. As a player, I want a publication that championed us to be able to sour on us later, and another to discover us late, so that the press has a history with the band.
57. As a player, I want reviews to bring listeners in the publication's scenes, so that good press helps without guaranteeing anything.
58. As a player, I want an artistic reputation separate from my fans and listens, so that a respected band with modest sales is a real kind of success.

**Looking back**
59. As a player, I want albums to be reassessed years after release, so that how a record is seen can change.
60. As a player, I want a neglected record to be able to become a classic, and an acclaimed one to fade, so that opinion moves both ways.
61. As a player, I want reassessment to depend on how much people kept caring about the record, not on my later sales, so that an obscure band's overlooked masterpiece can stay its most acclaimed record.
62. As a player, I want a retrospective article only when there's a story, so that the inbox never fills with anniversaries.

**Identity and eras**
63. As a player, I want the band's current direction to follow what we make now, so that a new record is a new start for us.
64. As a player, I want the band's public identity to catch up slowly, so that people still knowing us for our old sound is part of the story.
65. As a player, I want a failed experiment to barely move what people think of us and a successful one to be able to redefine us, so that identity follows what people actually heard.
66. As a player, I want the band's history divided into eras that come out of the body of work, so that I can see our stylistic evolution.
67. As a player, I want one unusual release (an experimental B-side, a Christmas single, an acoustic EP) not to start an era, so that a detour stays a detour.
68. As a player, I want eras to be named, and to rename them myself, so that the history reads in my words.
69. As a player, I want eras judged on the whole sound and not on genre, so that two indie albums can be two different directions.

**Fans and change**
70. As a player, I want fans' appetite for new material to be separate from their tolerance of change, so that fans can want new songs that sound like the last album.
71. As a player, I want some fans to love it when we change, so that reinvention isn't always punished.
72. As a player, I want fans who dislike a new direction to drift away, and new scenes to arrive when the new sound suits them, so that change has real consequences both ways.
73. As a player, I want fans who left to be able to come back with a later record, so that no fan relationship is final.
74. As a player, I want expectations for the next album to build on the last one, so that a follow-up to a loved record is a bigger occasion and a bigger risk.
75. As a player, I want crowds to be a bit warmer about songs from the new album for a while, so that touring a new record feels right, without being forced to play it.

**The album page and words**
76. As a player, I want every album to have a page that tells its life story (release, singles, reviews, the songs people took to, how it's seen now), so that each record feels like a character.
77. As a player, I want the album page to show album listeners over time, so that I can watch the record's life.
78. As a player, I want the inbox to tell me when reviews arrive, when a track becomes a surprise favourite, when an era is recognised and when a record is reassessed, so that I follow the story without reading numbers.
79. As a player, I want album and review texts to vary a lot, so that no two records read the same.

**Balancing (designer)**
80. As the designer, I want CareerSim to play album-oriented careers, so that albums are balanced over real careers.
81. As the designer, I want CareerSim to show the debut, the cult classic, the breakthrough, the difficult follow-up, the surprise favourite, the late reappraisal and fans won back across seeds, so that I know the stories emerge.
82. As the designer, I want CareerSim to show that each of the seven album approaches can succeed and none has an inherent artistic advantage, so that the press and audiences are fair.
83. As the designer, I want every album number, review decision, identity change and reassessment to be explainable in the designer breakdown, so that tuning is possible.
84. As the designer, I want every new value in tuning.json and every publication in a data file, so that balancing never needs code changes.

## Implementation Decisions

Starting values below are placeholders for CareerSim to tune. Every number lives in `tuning.json` under a new `album` section, mirrored in the code defaults (unit tests use the code defaults). Publications are data in a new `publications.json` next to `scenes.json`.

### Data model
- **Song, recording and release stay separate** (S2). Listening state stays on the **recording**; the album's own listening state is on the **album release**. Nothing is counted twice.
- **Recording** gains `AppearsOn` (release ids, in order). `FirstReleaseId` and `ReleasedOn` keep meaning the first release, so a single that later sits on an album keeps its history. A recording can belong to a project without being released (`ProjectId`), and an unused recording stays in the save for good.
- **Album project:** id, title, format (EP or album), the recordings made for it, the ordered tracklist (a subset of those, plus any released recordings the player adds), the advance singles released from it, artwork, a state (in development, finalised, released) and its release date once finalised.
- **Release** gains `Kind` EP and Album, an ordered `Tracks` list of recording ids, `ProjectId`, artwork and the album's listening state (below). Singles keep `ASide` / `BSide`.
- **Artwork** is a reference to an image (a file the player chose, or a track's album art by default). The Sim never reads it.
- **Album audience** per scene, sparse like `RecordingAudience`: samplers (people who tried it), committed (whole-record listeners), core (a lasting devoted core), pending contacts, last listens. Plus weekly album listens, total, peak and fans won, on the release.
- **Publication** (data): id, a made-up name, kind, the scenes it reaches and how far (reach), its taste (below), its temperament, how well known a band must be before it notices (attention threshold) and a review style. **Publication memory** (save): per publication and band, the records it reviewed, what it thought, whether it championed the band, and its last impression.
- **Band identity** (save): the public identity profile (22 attributes), the eras (start, end, defining releases, name, player-renamed or not) and the current direction (derived, not stored).
- **Fans** gain a **lapsed** count per scene (London and elsewhere): fans who drifted away over a change of sound. They aren't fans any more, but they're kept, so they can come back.
- **Album standing** per album (save): the original critical reception, its retrospective standing and the checkpoints already run.
- Save additions stay sparse.

### Formats
- Guidelines, checked on **count and duration together** (`album.formats`):
  - single: 1-2 tracks or 3-12 minutes (the S2 flow);
  - EP: 3-6 tracks or 12-30 minutes;
  - album: 8-14 tracks or 30-65 minutes.
- A format is valid when the record is inside its track-count range **or** its duration range, and not inside a smaller format on both. A gap between two formats' ranges (7 tracks) belongs to both. Where two formats are valid (7 tracks and 28 minutes), the player chooses.
- An album has no upper limit. Over 65 minutes it is described as a long or double album; a high track count alone isn't (sixteen 2-minute songs are 32 minutes, not a double album). Five 10-minute pieces is an album; sixteen 2-minute songs is an album; three 3-minute songs is an EP.

### Album projects
- A project stays editable until **finalised**: add, drop and reorder tracks, change the format, record more songs, replace a take.
- **Studio sessions:** the player books studio days for the project; each track takes about **1 studio day** (`album.studioDaysPerTrack`). Gigs, bookings and rehearsals carry on around them, as in S2. A session follows the singles studio rule (Yaniv, 12-15): it starts today and runs on consecutive days, it never overwrites a booked gig, and if a gig falls on its days it is refused with a plain message saying when the band is next free (`Studio.Check`, shared with singles).
- **Mastery:** as in S2. A mastered song records without playing (the simulated take, capped at the band's best); an unmastered song needs real takes, which earn mastery, and is recorded once mastered. Performance quality uses the S2 take tiers (small on purpose).
- **Replacing a take:** a new session for a song that already has an *unreleased* recording replaces that recording's take and quality. A released recording can't be replaced (re-recording a released song stays out of scope).
- **Released singles** go on the album as the same recording: their listening history carries on.
- **Advance singles:** any unreleased recording of the project can go out as a single (S2 `ScheduleSingle`), with an optional B-side from the project's unused recordings or elsewhere. The project stays editable afterwards.
- **Finalising** locks the tracklist and order and needs a valid format. The release date is at least `release.minDaysToRelease` (14) after the last session.
- **Later singles** from a released album use the same S2 single flow on its recordings.
- **Unused recordings** stay in the save, can be released later in any way, and are listed with the project they came from.
- **Prices (placeholders):** £200 per track recorded (`album.trackCost`; an S2 single session stays £400 for A- and B-side), album campaign small £300 / big £1,000 (`album.campaignSmallCost` / `campaignBigCost`). No release fee. Starting funds unchanged.

### Track picking: free choice, a suggestion helper and the artist cap
- **The player picks every track.** Nothing in the game marks a chosen track as good or bad.
- **Suggestion helper** (`Career.SuggestTracks(state, projectId)`): once the tracklist has at least `album.suggestAfterTracks` (3) songs, it returns up to `album.suggestCount` (10) songs from the installed library, mastered or not, that would fit the album so far:
  - **sound and mood:** closeness of the song's attributes to the album profile's averages, with the profile's spread allowed (an eclectic record accepts a wider range);
  - **scene:** fit to the scenes the album fits best so far.
  - It leaves out songs already on the tracklist, songs whose release history makes them unavailable (a released recording is offered as itself, not as a new recording), and songs that would break the artist cap.
  - Each suggestion carries its readiness (mastered, in the repertoire, or not adopted yet) and a short reason in words ("in the same mood", "suits the indie crowd"), never a score.
  - It only lists suggestions. It never ranks, scores or comments on the tracks already chosen, which keeps the "no ranking feature" ruling.
  - Untagged songs use their genre average and are suggested only when nothing else fits, so suggestions rest on rated songs.
- **Artist cap (Yaniv, 12-15): it shapes suggestions, not the album.** `album.maxTracksPerArtist` (3) counts the original artist of each track (every song is a cover; the song entry's artist, normalised like song keys). The suggestion helper never offers a song that would take an artist past it. The tracklist itself is not limited: someone can recreate a Beatles record track by track. Adding a fourth goes on with a plain note ("That's a fourth song by {artist} on this album."). A switch, `album.enforceArtistCap` (default **false**), turns the cap into a refusal on the tracklist ("That would be a fourth song by {artist} on this album. {max} is the most one artist can have.") if that's ever wanted. The check is a Sim function (`Career.CheckArtistCap`) used by the tracklist commands and by the suggestion helper.

### Album profile
- For each of the 22 attributes, the album keeps three things (`album.profile`):
  - **average:** weighted by track length, with extra weight on the opener, the singles and the closer (`album.faceWeight` 1.5 each);
  - **variation:** the spread across tracks;
  - **development:** how the attribute moves through the running order (the slope from first to last track, and where its peak sits).
- Ten medium songs, five quiet plus five explosive, and a build from quiet to overwhelming have the same average and different variation or development.
- The profile drives the sound in words ("a sad record", "a restless record that never sits still", "builds from quiet to overwhelming"), reviews, identity and fan reactions. A sad album is described as sad, never as a fault.
- Eclectic is a shape too: high variation across many attributes is described as range, not as a lack of identity.

### Whole-album appeal
Album appeal in scene s is **taste, not quality**, in appeal points like S2:

`albumAppeal[s] = tracks[s] + shape[s] + closer[s] + order[s] + albumResonance + noise`

- **tracks[s]:** the tracks as that scene hears them, using the S2 recording appeal (fit + recorded resonance + take quality) per track: a soft mix of the album's best tracks (`album.peakWeight`), weighted by length.
  - **No weak-track penalty (Yaniv, 12-15):** a weaker track never pulls the album's appeal down. It just gets fewer listeners of its own (its recording's S2 appeal), samplers may stop before it, and a review may mention it. An interlude, a quiet track or a long instrumental is never filler. It is never an average of the tracks' commercial potential: appeal is per scene taste, and catchiness is just one of the 22 attributes a scene may or may not care about.
- **shape[s]:** a scene's taste for album shape, from scene data (`albumShape` per scene and optionally per branch: leanings on variation, development and length). Small (±0.04 at most), and zero unless the data says otherwise. Shoegaze can like sustained sameness; prog can like long development; punk can like short and direct. Neither variety nor uniformity is rewarded by default.
- **Opener:** its effect is on samplers (below), which makes it the strongest order effect, stronger than the closer or anything else.
- **closer[s]:** small (`album.closerWeight`), from the closer's appeal in s relative to the album's.
- **order[s]:** small and conservative: a long stretch of near-identical tracks in attributes the scene dislikes costs a little; contrast is never counted as incompatibility.
- **Album resonance:** hidden, save-specific, drawn once per album release from the seed (keyed on the release, so a different tracklist is a different record). Narrower than song resonance (±0.03 for 70%, ±0.08 for 25%, ±0.15 for 5%). It adds uncertainty and occasional surprises and never makes track choice irrelevant (a CareerSim check).
- **Liking** uses the S2 S-curve with its own midpoint (`album.likeMid`), so whole-record listeners are a smaller, more devoted group than a single's.

### The weekly album model
Runs every Monday after the S2 recording tick, per album release, per scene. People, not listens, as in S2.
1. **Exposure** for the album: the band's following (the soft attention share, with an album counting as a bigger event than a single, `album.followWeight`), album campaigns, reviews, word of mouth, catalogue exploration by new fans, **single spill** (a share of each track's newly engaged listeners look the album up, `album.singleSpill`) and live play of its tracks.
2. **New listeners** from people not yet aware, saturating on the scene's world size (the S2 formula).
3. Each new listener is either a **committed listener** (by album appeal, through the album liking curve) or a **sampler**.
4. **Samplers** play from the top and stop early. After the opener, the share who carry on is set strongly by the opener's appeal in their scene (`album.openerHold`), then each later track keeps a share by its own appeal (`album.trackHold`). Most samplers hear a few tracks.
5. **Committed listeners** hear every track, return to the record weekly (more with higher attachment) and drift slowly; a lasting core drifts very slowly (as S2's core).
6. **Track exposure:** every track heard by a new album listener is one contact for that track's recording in the S2 model. So early tracks get more first exposure, and later tracks are heard mainly by committed listeners, who already like the record. That's how track nine can become the most loved song: a later track with high appeal to committed listeners gains engaged listeners and word of mouth of its own. People who already knew a track are not new listeners for it again.
7. **Album listens** = whole-record plays by committed listeners + sampler sessions. Shown on the album page.
8. **Word of mouth** for the album comes only from this week's newly committed listeners.
9. **Fans:** a share of the newly committed become fans of the band, with a higher devoted share than singles (`album.devotedShare`), split London / elsewhere as in S2. Each person converts at most once across the whole catalogue: someone who met the band through one of its singles converts at the S2 repeat rate. Track contacts from album listeners use the same rule, so nobody is counted twice.
10. **Recognition:** London fans who heard the album know its tracks (S1 4.7), so the album's songs are known songs at gigs.

### Track exposure and favourites
- A track's popularity, radio and sparks stay S2 rules on its recording.
- A track that gets more engaged listeners than the singles on its album is flagged a **surprise favourite** (once per album) for words, the inbox and the album story.
- Unequal track exposure is intended: singles and early tracks reach more people first, later tracks mostly reach committed listeners.

### Publications and reviews
- **15-20 publications** in `publications.json`, of many kinds: mainstream music magazine, broadsheet arts pages, indie weekly, music blog, metal monthly, punk zine, folk and singer-songwriter journal, prog magazine, pop site, underground scene zines, an alternative radio show's reviewer, a "classic albums" retrospective magazine, and others. Names are made up.
- **Taste:** each has its own weights over the 22 attributes and album shape, built from the scene tastes it serves plus its own leanings (for example independent press: distinctiveness and identity; mainstream press: songwriting, impact, accessibility; underground: commitment to its culture; prog press: ambition, composition, musicianship; singer-songwriter press: lyrics and emotion; retrospective critics: longevity, influence, development). Tendencies, not formulas. Data checks make sure every scene has publications that can love its best records, so complexity and experimentalism never win on their own.
- **Temperament:** generosity (harsh to kind), contrarianism (likes what others don't), loyalty (sticks with bands it championed), fashion (follows buzz).
- **Reach:** how many people in each scene read it.
- **Critical attention** is separate from acclaim. On release, each publication decides whether to review the record. The chance rises with the band's relevance in its scenes (fans, recent buzz, the advance singles' popularity, its artistic reputation), its memory of the band and how interesting the record is to its taste, and falls with its attention threshold. Zines notice small bands in their scene; mainstream titles need the band to matter already. An obscure debut can get no reviews at all. Reviews can also come weeks later, when a record keeps growing.
- **Acclaim:** each review's verdict is the publication's taste applied to the album the way scenes apply theirs (tracks, shape, opener, closer), plus album resonance, its temperament, its history with the band and seeded noise. Shown in words, with a short quote-style line per review.
- **Disagreement** comes from different tastes, temperaments and noise; nothing forces consensus.
- **Memory of the band:** a publication that reviews early and loves a record can **champion** the band (it notices later records more and starts warmer). A champion can sour when the band moves away from what it loved, and a publication that ignored the band can discover it later. A publication championing the band before anyone else is an inbox milestone and part of the album story.
- **Reviews as exposure:** each review gives contacts in the publication's scenes by its reach, more for a warm review. Exposure only; liking still depends on appeal.

### Artistic reputation
- A band-level standing, 0-1 internally, shown only in words ("a cult name among indie writers", "widely respected"). It comes from critical acclaim weighted by each publication's reach and standing, and from albums' retrospective standing.
- It is **independent of sales**: fans, listens and popularity never feed it directly.
- Effects: more critical attention for the next record, and slightly more patience from publications that respect the band. It never buys listeners on its own.
- Commercial standing is simply the fans and listeners the band already has; there is no separate commercial reputation in S3.

### Retrospective reassessment
- **Checkpoints** at 3, 5 and 10 years after release (`album.reassessYears`). They are internal, not guaranteed articles.
- **Inputs:** how much the record's listeners kept caring (the share of its committed listeners and core still with it, not their number), devoted fans' attachment to its tracks, rediscovery (new committed listeners arriving years later through catalogue exploration), critical reconsideration (publications' tastes, especially retrospective ones, judging it again without the buzz of the time) and how it relates to the band's later development (a record the later eras grew from, or the peak nothing matched).
- **Never** later sales, total listens or the band's later commercial success. An obscure band's overlooked masterpiece can stay its most acclaimed record.
- **Both directions:** acclaim can fade and a neglected record can become a classic.
- **An article only when there's a story** (`album.reassessStory`): the standing moved clearly from the original reception, or the record has become the band's defining work. Nothing is written on a mechanical anniversary.

### Identities and eras
- **Current direction:** the profile of what the band makes now: its latest release, the recordings of a project in progress and its recent live material. It changes at once.
- **Public identity:** what most people associate with the band. A 22-attribute profile weighted by how many people currently know and care about each release (engaged listeners, committed album listeners, fans who know songs live), plus what the band plays live. It moves a little each week (`album.identityDrift`). A failed experiment barely moves it because few people heard it; a successful one can redefine the band.
- **Historical identity: eras.** An era is a stretch of the body of work with a consistent sound across all 22 attributes (averages and variation), never genre or scene. Two indie albums can be two eras.
  - A new era starts only on **sustained change**: the body of work moves away from the current era's profile and stays there (`album.eraDistance`, `album.eraSustain`), with albums weighing most, EPs less, singles least. It's recognised in hindsight, so the first record of a new era joins it once the change has held.
  - **One unusual release doesn't start an era** (an experimental B-side, a Christmas single, an acoustic EP): it is a temporary departure inside its era.
  - Eras get an automatic name from their defining record or sound ("the Nothing to Declare years", "the acoustic period"). The player can rename any era.
- Being known for ten-year-old material is a story, not a bug: the words say it when public identity and current direction are far apart.

### Fans, change and the next album
- **Appetite for new material** stays the S1 scene value. **Tolerance of change** is a new scene value (`changeTolerance` in scenes.json) with a spread: within one scene some fans love unpredictability, most want something like before, some want exactly the same.
- When a release reaches the band's fans, its distance from the public identity matters on top of its fit: fans with high tolerance can like it more for being different, fans with low tolerance like it less. Its fit to their scene still counts most, so a change that still suits a scene's taste loses few of its fans.
- Fans who dislike a new direction can **lapse** (casual fans first, devoted fans only after sustained change). Lapsed fans stop coming to gigs and hearing new releases as followers, and are kept per scene. Meanwhile a new sound can bring new listeners and fans in scenes it now suits, through the normal S2 and album exposure.
- **Winning fans back:** lapsed fans are contacts for every later release at a reduced rate; one who likes it returns as a fan (not counted as a new fan). Fan relationships are never irreversible.
- **Expectations for the next album:** after an album, its followers expect the next one. A loved album raises anticipation (more of the following tries the next record early) and the stakes (the next one is judged partly against it by low-tolerance fans and by publications with memory). That's how the difficult follow-up emerges. Sizes small.
- **Recent material live:** for some months after an album (`album.recentLiveMonths` 6), fans who heard it react a little warmer to its songs live (`album.recentLiveBonus` +0.03, fading). Leaving them out costs nothing.

### The album story and page data
- A Sim read model per album, used by the album page, words and CareerSim: format and length, tracklist with each track's listeners and popularity, the sound in words, its era, release date, advance and later singles, reviews (publication, verdict in words, quote line), critical attention and acclaim in words, album listeners per week, fans won, surprise favourite, the most played tracks live, retrospective articles and how it's seen now, artwork.
- The story is a list of dated events (release, advance single, reviews, champion, peak, surprise favourite, rediscovery, reassessment, era recognised) so the page can tell it in order.
- No ranking or rating of albums or songs, anywhere.

### Words and inbox
- Album release-week report, then messages only for events:
  - reviews arriving (bundled per week);
  - a publication championing the band;
  - a surprise favourite;
  - album listeners rising or falling past set points;
  - an advance single doing well before the album;
  - a new era recognised;
  - a retrospective article;
  - fans drifting over a new sound, and lapsed fans returning.
- Many templates per event. No AI wording, no "landed"/"land", no "the room"; the Words banned-phrase test covers every new template.

### Designer breakdown
- Each album's weekly update: contacts per source per scene, samplers and committed listeners, continuation after each track, track contacts handed to each recording, album appeal split into its parts (tracks, shape, closer, order, resonance, noise), fans and lapses.
- Each review decision: the attention chance and its parts, and the verdict's parts.
- Identity: public identity movement, era detection distances, fan change responses.
- Reassessment: every input at each checkpoint, and whether a story was written.

### CareerSim
- Album strategies in the `career` command, on top of the S2 ones:
  - debut album after a few singles;
  - an album every 18 months with two advance singles;
  - an EP route;
  - albums only, no singles;
  - the less optimised careers: underground, inconsistent, reinvention, one-hit follow-up.
- **The seven approaches (Q7),** each built from rated library songs by attributes and length:
  - a short straightforward punk album;
  - a long ambitious prog album;
  - a very eclectic double album;
  - a consistent atmospheric shoegaze album;
  - a commercial singles-led album;
  - an intimate album with no obvious singles;
  - a radical reinvention.
- **Checks:**
  - each approach can succeed (high acclaim, a devoted following or a breakthrough in some seeds), none with an inherent artistic advantage: their acclaim distributions overlap, even though audiences, commercial potential and reception differ;
  - the story shapes all occur and none dominates: the debut with two singles and little else, the cult classic, the breakthrough, the difficult follow-up, track nine as surprise favourite, an obscure debut with no reviews, a publication championing early, reassessment both up and down, an overlooked masterpiece staying the most acclaimed record, a one-off not starting an era, fans won back;
  - album resonance never decides on its own: swapping a tracklist for a weaker-fitting one changes outcomes more than resonance does across seeds;
  - the artist cap never blocks a Q7 album.
- Reports outcome distributions, not only medians. The shapes are measured for reporting only; the game never labels an album.

## Testing Decisions

- Tests check behaviour through the `Career` facade, like S1 and S2: commands in, state and messages out. No tests of private formulas.
- Prior art: the S2 suites in `band-career/tests/BandCareer.Sim.Tests/Records` and the Words tests.
- Key tests:
  - format: five 10-minute tracks is a valid album; sixteen 2-minute tracks is a valid album; three 3-minute tracks is an EP and not an album;
  - a project can't be finalised in an invalid format; after finalising, the tracklist can't change;
  - an unmastered song can't be recorded for a project; a mastered one records without playing; each track takes about one studio day and gigs carry on;
  - a released single put on an album is the same recording and keeps its weekly history;
  - replacing a take changes an unreleased recording; a released recording can't be replaced;
  - unused recordings stay after the album is out and can be released later;
  - an advance single can go out while the project is still editable;
  - the artist cap: by default a fourth track by one original artist goes on with a note; with `album.enforceArtistCap` on it is refused with the plain message and three are fine; the limit comes from tuning;
  - suggestions: none before the minimum number of tracks; they include unmastered library songs; they never include tracks already chosen or songs that would break the artist cap; they never return anything about the chosen tracks; a sad, quiet tracklist gets sad, quiet suggestions;
  - the profile tells ten medium songs from five quiet plus five explosive and from a quiet-to-loud build;
  - a stronger opener keeps more samplers; committed listeners hear every track;
  - a quiet interlude lowers album appeal less than its own single appeal would suggest;
  - a later track with high appeal can end with more engaged listeners than the album's singles;
  - nobody converts twice across singles and albums; aware never exceeds world size;
  - the same save and choices give the same album history; a different seed gives a different one;
  - promotion raises album reach but not liking;
  - an obscure band's debut can get no reviews; a known band's album gets several; two publications can disagree on one record;
  - a publication that championed the band is likelier to review the next record;
  - artistic reputation doesn't move with listens or fans alone;
  - reassessment can raise and lower a record's standing and doesn't read later sales; no article without a story;
  - one acoustic EP between two similar albums doesn't start an era; two albums in a sustained new sound do; a renamed era keeps the player's name;
  - a release far from the public identity loses some low-tolerance fans and keeps high-tolerance ones; lapsed fans can return with a later release;
  - fans who heard a new album react a little warmer to its songs live for a few months, and leaving them out costs nothing.
- CareerSim is the balancing test. Its approach and story counts go into a report for the vision side.

## Out of Scope

- Labels, deals, advances, creative control and a commercial reputation for labels (S4).
- Money beyond fixed prices: budgets, producers, studio choice, manufacturing, sales income, royalties.
- Charts and chart positions, sales figures.
- Compilations, live albums, deluxe editions, reissues.
- Re-recording a released song.
- Touring, other cities, festivals and support slots.
- Radio as a relationship with memory (later; the S2 per-station airplay records stay).
- A ranking or rating screen for songs or albums (dropped, round 3).
- Any effect of artwork on the simulation.
- Different attribute weights for live and recorded listening.

## Further Notes

- The album model has the same shape as S2: only people actually reached exist, and only new people can convert.
- The words carry the history. The more the game remembers (who reviewed what, who left, who came back), the less it needs scripted content.
- Every placeholder number here is expected to change after the first CareerSim runs.
