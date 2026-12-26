# T176 Breakthroughs: exposure breeds exposure

> "Let the songs have a life of their own." (Yaniv, 2026-12-21) Each song has its own story: where it caught on, who found it,
> what it led to, years later too. The band makes it; after that it goes where people take it.

Yaniv, 2026-12-21. See DECISIONS "Many shapes of career; breakthroughs grow out of exposure" and "Pace of a career".

## The rule

- Reliable progress, unpredictable breakthroughs (Yaniv 12-21): a decent record with some promotion builds an audience steadily on its
  own; the cascade turns steady growth into exceptional growth. No release depends on a lucky pickup.

- The same channel again gets less likely: the same blog covering a song a fifth time, the same playlist re-adding it.
- Success spreads across channels and gets more likely: a good review makes other blogs find it; growing radio play draws playlists, press and festival interest; growing live popularity sends people to the records.
- So diminishing returns stay (per outlet, per channel), and breakthroughs aren't suppressed (across channels).

## Channels

Playlists, radio, press (critics and specialist publications), word of mouth (passionate recommendations), live (gigs and festival sets).
Each recording keeps a fading heat per channel. A pickup in one channel raises the chance in the others for a few weeks; then it cools.

## Songs catch on for different reasons

From the song's attributes: catchy, accessible, sing-along songs spread through radio and playlists; complex, experimental, lyrical
songs through critics, specialist press and recommendation; songs that go down well live through gigs. A song's best channel
is where its first pickup most likely comes from.

## Seen by the player

Not just a higher number on Monday: successive messages as a song gains traction (a blog, then another, a radio add, a playlist,
people at gigs singing it), its listens visibly accelerating, and offers that say they came because of it. The feeling that
something is happening.

## Fixes in the current rules (found 12-21)

- Spark repeat factor 0.25: each pickup made the next 4x less likely. Becomes per outlet/channel; across channels it rises.
- Momentum capped at x3 for sparks and radio; spark size a fixed share of the scene regardless of buzz.

## Measured by

RoadSim pace table (10th/50th/90th percentile of each milestone) and fan sources by year: most careers grow steadily, a few
break early (a debut single before ten gigs), some late (an old song rediscovered). No scripted breakthrough year.

## Shown, not told (Yaniv 12-21: "as much of this to the user, in graphic ways, not just text")

- The song's own page: its weekly listens as a curve, with a marker on the week of each pickup (the blog, the radio add, the
  playlist, the festival set where it went off), so the bend in the curve is visibly caused by something.
- Which channels it is moving in now: a small row per channel (radio, playlists, press, word of mouth, live) lit by its heat.
- Where it is spreading: the fan map (MapScreen) for this song, cities lighting up week by week, abroad included.
- The inbox tells each step as it happens, and an offer that came because of the song says so and links to it.
- The career's own story: a timeline of the band's breakthroughs and milestones (achievements included) to look back on.

## Built (Windows, 2026-12-26/27): the sim side

- `Recording.Heat`: channel -> heat ("playlists", "radio", "press", "live"), fading x0.8 a week (`release.heatDecay`). Added by a spark
  (playlists, 1.0), a radio add (1.0), a warm or better review of its record (press, 0.25), a crowd singing it back (live, 0.5).
- Heat in the other channels makes a spark or a radio add likelier (`heatCross`) and lifts word of mouth back toward full (`heatLift`).
- Word of mouth slows among strangers again (`womBeyond` 0.4, was 1.0): without it every liked song was a chain reaction.
- Songs catch on for different reasons: `Heat.Affinity(world, state, rec, channel)`, 0.4..1.6 from the song's attributes
  (`channelLean` 0.6), scales radio adds, sparks, review heat and live heat.
- Catching on: two channels at `heatCatchingOn` (1.0) or more at once, at most once a year per song: `ListeningEventKind.CatchingOn`
  (inbox message naming the channels) and `RecordingMomentKind.CatchingOn` (chart marker; the song page shows it).
- Offers that came because of a hot song say so, and `RoadOffer.BecauseOf` holds its recording id (festival, promoter invite, support).
- Measured: reports/roadsim-2026-12-26-2259.md and for-yaniv "sim report (27 Dec)".

## Left for the screens (UI session)

- Song page: the listens curve with the pickup markers (moments exist: Spark, RadioAdded, RadioDropped, SungBack, CatchingOn, NewPeak).
- A row per channel lit by `Recording.Heat` (radio, playlists, press, live).
- The song's own fan map, an offer linking to `RoadOffer.BecauseOf`, a career timeline of breakthroughs and achievements.
