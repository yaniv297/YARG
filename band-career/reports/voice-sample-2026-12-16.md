# Voice sample, 2026-12-16

A sample of the new game voice (DECISIONS.md, "The game's voice (Yaniv, 2026-12-16)" and "Famous song references"): the band's mate down the pub or a cheeky music paper, not a press release. Nothing here is in the code yet. Every new line keeps its array's placeholders and the KeyLinesCarryTheirFacts rules (e.g. SoldOut says "sold out", ReleasedBody says "{n} listens"), and was checked against the banned list. Watch out: the test matches substrings, so "bedroom", "mushroom", "momentum", "electric guitar" and "Promised Land" would all fail it.

Most lines are plain and cheeky. A few are proper jokes, the good nights swagger, and the sad or serious material stays straight. Song references are welcome anywhere now (Yaniv, 2026-12-16), so seven of the rewrites nod to a famous song (marked *nod*). Every one still reads fine if you miss the reference. They use titles, plus one chant of a few words, never a lyric passage. After the pairs: ten lines built on the band's own history, thirty-three more song-nod lines, and ninety-seven event and achievement names built on song titles.

## Forty before/after pairs

### Great gigs

**1. WordTemplates.cs, `Headline[Storm]`**
- Now: "What a gig at {venue}"
- New: "You flattened {venue}"

**2. WordTemplates.cs, `Night[Storm]`**
- Now: "One of the best gigs you've played."
- New: "Ears ringing, shirts soaked, nobody wanted to go home."

**3. WordTemplates.cs, `Night[Storm]`**
- Now: "They wouldn't let you off. You could've played another hour." (keep)
- Extra: "The venue put the lights up and the crowd still wouldn't leave."

**4. WordTemplates.cs, `Night[Warm]`**
- Now: "It went well. You'd happily play that one again."
- New: "Good crowd, decent beer, a proper cheer at the end. Can't complain."

### Middling and bad gigs

**5. WordTemplates.cs, `Headline[Fine]`**
- Now: "{venue} was fine"
- New: "{venue} was fine. Nobody's writing a song about it"

**6. WordTemplates.cs, `Night[Fine]`**
- Now: "It was fine. You played the set and it did the job."
- New: "People clapped like it was someone's leaving do at work."

**7. WordTemplates.cs, `Headline[Flat]`**
- Now: "Flat night at {venue}"
- New: "Tumbleweed at {venue}"

**8. WordTemplates.cs, `Night[Flat]`**
- Now: "It felt like a soundcheck with an audience." (keep)
- Extra: "Between songs you could hear the fridges humming behind the bar."

**9. WordTemplates.cs, `Night[Poor]`**
- Now: "They weren't into it, and you could tell."
- New: "The bar staff had a better night than you did."

**10. WordTemplates.cs, `Night[Lost]`**
- Now: "A disaster, to be honest."
- New: "Should they stay or should they go? Most of them went." *nod: The Clash*

**11. WordTemplates.cs, `Night[Lost]`**
- Now: "Somebody shouted for you to get off. Nobody argued." (keep)
- Extra: "The loudest noise all night was the fire door."

**12. WordTemplates.cs, `Headline[Lost]`**
- Now: "That went badly at {venue}"
- New: "{venue}: let's never speak of it"

### Sold out and empty

**13. WordTemplates.cs, `SoldOut`**
- Now: "Sold out, and {n} people were turned away."
- New: "Sold out. {n} people left outside, knocking on heaven's door." *nod: Bob Dylan*

**14. WordTemplates.cs, `SoldOutNoQueue`**
- Now: "Completely full."
- New: "Sold out. Even the guest list was full."

**15. WordTemplates.cs, `FirstSellOutBody`**
- Now: "{n} people turned away at {venue}. You've sold out a gig for the first time."
- New: "Your first sell-out. {venue} was full and {n} people were left on the pavement, looking jealous."

**16. WordTemplates.cs, `Full[Empty]`**
- Now: "{n} people. The bar staff nearly outnumbered the crowd." (keep)
- Extra: "{n} people at {venue}. You could have learnt all their names."

**17. WordTemplates.cs, `Full[Thin]`**
- Now: "Not many in: {n}."
- New: "{n} came. Plenty of space to dance, not that anyone did."

### Money

**18. WordTemplates.cs, `MoneyProfit`**
- Now: "{fee} for the night, {costs} in costs. {net} profit."
- New: "{fee} fee, {costs} costs, {net} profit. First round's on you."

**19. WordTemplates.cs, `MoneyLoss`**
- Now: "The fee was {fee}. The costs were {costs}. You're {net} worse off."
- New: "{fee} in, {costs} out, {net} down. It's a long way to the top." *nod: AC/DC*

**20. WordTemplates.cs, `MoneyNoFee`**
- Now: "Nothing from the venue. Costs were {costs}."
- New: "Money for nothing? Other way round. No fee, and {costs} in costs." *nod: Dire Straits*

### Best and worst songs

**21. WordTemplates.cs, `BestSong`**
- Now: "{song} was the highlight."
- New: "{song} is the one they'll be humming on the way home."

**22. WordTemplates.cs, `BestSongModest`**
- Now: "{song} did OK."
- New: "{song} was the best of a bad bunch."

**23. WordTemplates.cs, `WorstSong`**
- Now: "{song} didn't go down well."
- New: "{song} was when people went to get a round in."

**24. WordTemplates.cs, `SongCrowd[Lost]`** (fragment after the title, lower case)
- Now: "went down terribly"
- New: "had people checking the bus times"

### Records doing well and flopping

**25. ReleaseWordTemplates.cs, `ReleasedBody[0]`** (fans loved it)
- Now: "{n} listens, and loads of repeat plays. People love it."
- New: "{n} listens in a week. Somebody's neighbours must be sick of it."

**26. ReleaseWordTemplates.cs, `ReleasedBody[3]`** (nobody bit)
- Now: "{n} listens. It's barely been noticed."
- New: "{n} listens. Mostly you, checking how it's doing."

**27. AlbumNewsWordTemplates.cs, `ReleasedTried[2]`** (most stopped early)
- Now: "{n} people put the {kind} on, and most drifted off early."
- New: "{n} people tried {record}. Most bailed after a song or two."

**28. AlbumNewsWordTemplates.cs, `FallingBody`**
- Now: "Fewer new people are finding {record} now. Under {n} listens a week, from a peak of {peak}."
- New: "The rush is over. {record} is under {n} listens a week, down from {peak}. The diehards are still spinning it."

### Radio

**29. ReleaseWordTemplates.cs, `RadioAddedBody`**
- Now: "The {scene} station said yes to {song}."
- New: "{scene} radio has gone ga ga for {song}." *nod: Queen*

**30. ReleaseWordTemplates.cs, `RadioDroppedBody`**
- Now: "The {scene} station dropped {song} after {weeks}."
- New: "{weeks} on {scene} radio, then {song} got the elbow. Not a bad run."

### Album reviews, one magazine voice each

The catch: review lines are pooled by **style** (`ReviewPlain`, `ReviewFan`, `ReviewCritic`), not by publication. The punk zine and the pop site draw from the same `ReviewFan` pool. So line 32 would show up under Sugar Rush, and line 33 under Spit and Sawdust. If each magazine should sound like itself, it needs its own small pool. That could be an optional `lines` block per publication in publications.json (rave/warm/mixed/cool/pan), used first, with the style pool as a fallback. The lines below are written for that. Lines 31 and 34 also work as they are in the shared pools.

**31. The Backbeat (rock weekly), `ReviewPlain[0]`** (rave)
- Now: "Every track earns its place. This is {band} at full strength."
- New: "{band} plugged in, turned up and never looked back. {song} is a monster."

**32. Spit and Sawdust (punk zine), `ReviewFan[0]`** (rave)
- Now: "This is why we started writing about music."
- New: "Hey ho, let's go. {record} is loud, fast and rude. Buy it." *nod: the Ramones, a three-word chant*

**33. Sugar Rush (pop site), `ReviewFan[4]`** (pan)
- Now: "Honestly a chore to get through."
- New: "Not toxic, just dull. Not one chorus we could sing in the shower, {band}." *nod: Britney Spears, right for a pop site*

**34. The Sunday Ledger (broadsheet arts pages), `ReviewCritic[1]`** (warm)
- Now: "There's real craft here, and real feeling."
- New: "A grown-up record that hasn't forgotten to have tunes. {song} is the pick."

### Album news

**35. AlbumNewsWordTemplates.cs, `SouredLine`**
- Now: "{pub} don't like where you're heading."
- New: "{pub} have gone off you. Now they tell everyone they preferred the early stuff."

**36. AlbumNewsWordTemplates.cs, `FollowUp`**
- Now: "A few fans of {prev} wanted more of the same."
- New: "Some fans wanted {prev} part two. This isn't it."

**37. AlbumNewsWordTemplates.cs, `SurpriseBody`**
- Now: "{single} was meant to be the big one. Turns out the {nth} song, {song}, is the one people keep going back to." (keep)
- Extra: "You picked {single} as the single. Your fans picked {song}, the {nth} song on {record}. Fans win."

### Events (events.json)

**38. `bad-weather`, variant `rain`**
- Now: "Rain all day. Some people who meant to come stayed in."
- New: "It poured all day, and a few people who swore they'd come stayed on the sofa."

**39. `venue-shuts-for-a-while`, variant `flood`**
- Now: "A pipe burst at {venue} and the place is shut until it dries out. Anything booked there is off for now, no charge."
- New: "A pipe burst at {venue} and the stage is a paddling pool. Anything booked there is off for now, no charge."

**40. `dog-named-after-b-side`, variant `puppy`**
- Now: "A fan wrote in to say their new puppy is called {recording}. After the B-side, not the single." (keep)
- Extra: "A fan's new puppy is called {recording}. It's already chewed the sleeve of the single."

## Ten new lines from the band's history

None of these exist yet. Each one needs a fact the sim would have to work out (or already tracks) and pass in as a placeholder.

1. "That's your {nth} sell-out at {venue}. They should give you a key."
   Needs: sell-outs at this venue, as an ordinal word ({nth}). Fire from the second one on.
2. "Closed with {song} again. Wouldn't be one of your gigs without it."
   Needs: the song played last in most recent sets (a closer streak of three or more), as {song}.
3. "Opened with {song}, like always. At this point it's tradition."
   Needs: an opener streak, as {song}.
4. "Back at {venue}, where it all started."
   Needs: the band's first ever venue, plus a flag that tonight is there again after time away.
5. "Last time {venue} wanted you off. Tonight they wanted more."
   Needs: the last reaction at this venue was Poor or worse, and tonight is Warm or better. That makes it a real redemption, which DECISIONS allows only after an actively bad night.
6. "First time you played {venue}, {then} people came. Tonight it was {n}."
   Needs: attendance at the first gig here ({then}, a new placeholder), with tonight's {n} well above it.
7. "{venue} usually loves you. Not tonight."
   Needs: the average reaction at this venue is Warm or better, and tonight is Flat or worse.
8. "{song} is back in the set after {weeks} away, and people noticed."
   Needs: the gap since the song was last played ({weeks}), plus a cheer from the crowd tonight.
9. "That's {n} good gigs on the bounce. Don't jinx it."
   Needs: a streak of Warm-or-better gigs in a row ({n}, three or more).
10. "Not many {oldera} songs tonight, and a few old fans shouted for them."
   Needs: the share of the set from an earlier era ({oldera}) is low, and fans who came in during that era are in the crowd.

## Thirty-three more lines that nod to famous songs

These are new variants for existing arrays, with the same placeholders. Every one makes sense without the reference. Mostly titles; the few-word winks are marked.

**Gig reports**
1. `Headline[Storm]`: "Whole lotta love at {venue}" (Led Zeppelin)
2. `Headline[Storm]`: "{venue} was thunderstruck" (AC/DC)
3. `Headline[Poor]`: "{venue}: a hard day's night" (The Beatles)
4. `Night[Flat]`: "Comfortably numb. That was the crowd, not you." (Pink Floyd)
5. `Night[Poor]`: "Under pressure all night, and the crowd didn't help." (Queen and David Bowie)
6. `Full[Empty]`: "{n} people at {venue}. Is there anybody out there?" (Pink Floyd)
7. `BestSong`: "{song} was the one. Simply the best." (Tina Turner)
8. `WorstSong`: "{song} went down like a lead balloon." (the joke Led Zeppelin took their name from)
9. `SongCrowd[Storm]`: "had them twisting and shouting" (The Beatles)
10. `SongCrowd[Flat]`: "got the sound of silence" (Simon and Garfunkel)
11. `Spreading`: "The {scene} crowd have heard it through the grapevine." (Marvin Gaye)
12. `BadGig`: "{venue} won't be rushing to have you back. Don't look back in anger." (Oasis)
13. `CtxRegular`: "{venue} again. Home sweet home." (Motley Crue)
14. `CtxFirstGigEver`: "Gig number one, done. Only a long way to the top from here." (AC/DC; use this or pair 19, not both)
15. `Promoted`: "Some of your regulars are hooked now. Hooked on a feeling." (Blue Swede)
16. `MoneyLoss`: "{net} down on the night. Money's too tight to mention." (Simply Red)
17. `MoneyProfit`: "{fee} in, {costs} out, {net} profit. Money, it's a gas." (Pink Floyd, a four-word wink)

**Releases, radio and inbox**
18. `ReleasedBody[0]`: "{n} listens in a week. Your fans can't get it out of their heads." (Kylie Minogue)
19. `ReleasedBody[3]`: "{n} listens. So far it's lost in the supermarket." (The Clash)
20. `SparkBody`: "Out of nowhere, {source} got behind {song}. Like a rolling stone, it's picking up {scene} listeners as it goes." (Bob Dylan)
21. `RadioAddedBody`: "Video may have killed the radio star, but the {scene} station is playing {song}." (The Buggles)
22. `RadioDroppedBody`: "{weeks} on {scene} radio, and now {song} is off. Another one bites the dust." (Queen)
23. `RefusedNotEnoughDraw`: "Love to, but you'd need to pull a bigger crowd. Come back when you're big in Japan, or at least big round here." (Alphaville)
24. `RefusedCancelledOnUs`: "You cancelled on us last time. Won't get fooled again. Try later." (The Who)
25. `RepDamagedBody`: "A few bad gigs in a row and you've got a bit of a bad reputation. Venues will be warier and fewer walk-ins will come for a while." (Joan Jett)

**Reviews and album news**
26. `ReviewFan[0]`: "Played {record} on repeat all week. {song} is pure TNT." (AC/DC)
27. `ReviewFan[3]`: "We tried. {record} just didn't give us any satisfaction." (The Rolling Stones)
28. `ReviewPlain[4]`: "{record} is a slog. Not even {song} can light our fire." (The Doors)
29. `ReviewCritic[0]`: "{record} is the sound of {band} breaking on through to the other side." (The Doors)
30. `ReviewCritic[2]`: "{record} is a bit of a magical mystery tour: lots of turns, not many arrivals." (The Beatles)
31. `ChampionBody`: "{pub} heard {record} and fell head over heels. They're the first in the press to really back you." (Tears for Fears)
32. `SouredLine`: "{pub} have gone cold as ice on you." (Foreigner)
33. `DriftingBody`: "About {n} {scene} fans have drifted off since {record}. Go your own way, they said." (Fleetwood Mac)

## Event and achievement names from famous song titles

Ninety-seven titles, grouped by situation and spread across the eras and all seven scenes. Each is just the title as a name (no lyrics). All of them pass the banned list: no "room", " land", "moment" and so on, and no digits, which rules out the likes of "Summer of '69" and "Song 2". Scene tags say whose crowd would catch the reference first.

### Gigs and tours
1. **Born to Run** (Bruce Springsteen, rock). The first night of the first tour.
2. **Ticket to Ride** (The Beatles, pop). The first tour is booked.
3. **The Boys Are Back in Town** (Thin Lizzy, rock). `support-slot`, `comeback` variant: a returning headliner wants you on first.
4. **Road to Nowhere** (Talking Heads, indie). The van breaks down on the way to a gig.
5. **Highway to Hell** (AC/DC, rock). An overnight drive between two gigs at opposite ends of the country.
6. **Homeward Bound** (Simon and Garfunkel, folk). The homecoming gig after a tour.
7. **London Calling** (The Clash, punk). The first booking at one of London's iconic venues.
8. **Leaving on a Jet Plane** (John Denver, folk). The first gig overseas.
9. **Holidays in the Sun** (Sex Pistols, punk). A summer festival slot.
10. **Fairytale of New York** (The Pogues, folk). The Christmas gig.
11. **Waterloo Sunset** (The Kinks, rock). An outdoor gig on a summer evening.
12. **Teenage Kicks** (The Undertones, punk). A student union gig.
13. **Common People** (Pulp, indie). A crowd of locals who'd never heard of you.
14. **Free Bird** (Lynyrd Skynyrd, rock). A heckler keeps shouting for a song you don't play.
15. **Basket Case** (Green Day, punk). Nerves before your biggest gig yet.
16. **Fear of the Dark** (Iron Maiden, metal). A power cut in the middle of the set.
17. **Breaking the Law** (Judas Priest, metal). The set runs past curfew and the venue gets a noise complaint.
18. **Smoke on the Water** (Deep Purple, rock). A fire shuts a made-up venue.
19. **Here Comes the Rain Again** (Eurythmics, pop). `bad-weather`, `rain` variant.
20. **Mystery Train** (Elvis Presley, rock). `bad-weather`, `strike` variant: no trains tonight.
21. **When the Levee Breaks** (Led Zeppelin, rock). `venue-shuts-for-a-while`, `flood` variant.
22. **Closing Time** (Semisonic, rock). `farewell-night`: a historic venue's last night.
23. **Big Yellow Taxi** (Joni Mitchell, folk). A favourite venue closes for good to become flats.

### Records and charts
24. **Mr. Brightside** (The Killers, indie). A spark from a big playlist.
25. **Smells Like Teen Spirit** (Nirvana, rock). The first spark that properly blows up.
26. **Creep** (Radiohead, indie). A sleeper hit that catches on long after release.
27. **Underdog** (Kasabian, indie). An album track overtakes the single (`SurpriseTitle`).
28. **Seven Nation Army** (The White Stripes, indie). Football crowds start chanting your riff.
29. **Do I Wanna Know?** (Arctic Monkeys, indie). A single the fans can't make their minds up about (`ReleasedBody[2]`).
30. **The Spirit of Radio** (Rush, prog). The first radio add.
31. **Radio Radio** (Elvis Costello, punk). `station-picks-song`: the station finds a song by itself.
32. **Do You Remember Rock 'n' Roll Radio?** (Ramones, punk). A song drops off the radio.
33. **Video Killed the Radio Star** (The Buggles, pop). `tv-drama-sync`.
34. **Cut Here** (The Cure, indie). `shorter-edit`: the film wants a shorter version.
35. **Bohemian Rhapsody** (Queen, rock). Putting out a very long track as a single.
36. **Supper's Ready** (Genesis, prog). The first double album.
37. **Blue Monday** (New Order, indie). A record's quiet first week.
38. **Gold** (Spandau Ballet, pop). A record passes a big listens mark.
39. **Lazarus** (David Bowie, rock). An old record gets rediscovered.

### The press
40. **Hallelujah** (Leonard Cohen, folk). The first rave review.
41. **Paperback Writer** (The Beatles, pop). `early-critic-returns`.
42. **Heart of Gold** (Neil Young, folk). A folk journal champions you.
43. **Anarchy in the UK** (Sex Pistols, punk). A punk zine champions you.
44. **Iron Man** (Black Sabbath, metal). A metal magazine champions you.
45. **Roundabout** (Yes, prog). A prog magazine champions you.
46. **Toxic** (Britney Spears, pop). A pop site goes off you.
47. **Both Sides Now** (Joni Mitchell, folk). The critics can't agree on a record.
48. **Second Hand News** (Fleetwood Mac, rock). A review that turns up weeks late.
49. **Glory Days** (Bruce Springsteen, rock). A look back says a record was better than people thought.
50. **Don't Look Back in Anger** (Oasis, indie). A look back says a record hasn't aged well.
51. **Heroes** (David Bowie, rock). A record gets called the one that sums you up.

### Studio
52. **Under Pressure** (Queen and David Bowie, rock). Sessions for the difficult follow-up.
53. **Time** (Pink Floyd, prog). A session runs over.
54. **Do It Again** (Steely Dan, rock). Re-recording a song.
55. **Overkill** (Motorhead, metal). Too many overdubs on one track.
56. **Hold the Line** (Toto, rock). Waiting for a studio date (`GigInTheWay`).
57. **Strange Brew** (Cream, rock). An adventurous record.
58. **Feel Good Hit of the Summer** (Queens of the Stone Age, rock). A joyful summer single.

### Money and trouble
59. **Money** (Pink Floyd, prog). The first gig that properly pays.
60. **Money for Nothing** (Dire Straits, rock). An unpaid gig.
61. **Taxman** (The Beatles, pop). Costs eat the whole fee.
62. **Rent** (Pet Shop Boys, pop). The rent on the rehearsal space is due.
63. **Close to the Edge** (Yes, prog). The money's nearly gone.
64. **Can't Buy Me Love** (The Beatles, pop). A sponsorship offer you could turn down.
65. **Bad Reputation** (Joan Jett, punk). The reputation-damaged message (`RepDamagedTitle`).
66. **Running Up That Hill** (Kate Bush, pop). Winning your name back after a bad run.
67. **Shake It Off** (Taylor Swift, pop). A great gig straight after a disaster.
68. **Should I Stay or Should I Go** (The Clash, punk). Deciding whether to cancel late.
69. **Ace of Spades** (Motorhead, metal). Booking a venue well above your level.
70. **Stop Me If You Think You've Heard This One Before** (The Smiths, indie). A venue cancels on you for the second time.

### Band life and milestones
71. **Changes** (David Bowie, rock). A new era gets recognised.
72. **Yesterday** (The Beatles, pop). People still know you for an old era (`KnownForOld`).
73. **Wish You Were Here** (Pink Floyd, prog). Fans drift off after a new sound.
74. **Back in Black** (AC/DC, rock). Back after a long break.
75. **My Generation** (The Who, rock). A younger band says you inspired them.
76. **Mr. Tambourine Man** (Bob Dylan, folk). `musician-recommends`.
77. **Tattoo** (The Who, rock). `first-fan-tattoo`.
78. **Hound Dog** (Elvis Presley, rock). `dog-named-after-b-side`.
79. **Teenage Dirtbag** (Wheatus, punk). A crossover hit with a younger crowd.
80. **Hey Hey, My My** (Neil Young, rock). `genre-revival`.
81. **The Long and Winding Road** (The Beatles, pop). Your longest tour.
82. **Starman** (David Bowie, rock). Your first time on telly.
83. **Celebrity Skin** (Hole, rock). The first time someone recognises you in the street.

### Achievements
84. **Start Me Up** (The Rolling Stones, rock). Your first ever gig.
85. **Hysteria** (Def Leppard, metal). The first gig where the crowd went mental.
86. **Everybody Wants Some!!** (Van Halen, rock). The first sell-out with people turned away.
87. **Thunderstruck** (AC/DC, rock). Your biggest crowd yet.
88. **Don't Stop Me Now** (Queen, rock). The crowd wouldn't let you off.
89. **Sing** (Travis, indie). The first singalong.
90. **Wonderwall** (Oasis, indie). A song every crowd asks for.
91. **This Must Be the Place** (Talking Heads, indie). Become a venue's regular.
92. **Blitzkrieg Bop** (Ramones, punk). A whole set with no song over three minutes.
93. **Master of Puppets** (Metallica, metal). A heavy set with the pit going all night.
94. **Dancing Queen** (ABBA, pop). A gig where every song had people dancing.
95. **Rock and Roll All Nite** (Kiss, rock). Gigs three nights in a row.
96. **Forever Young** (Alphaville, pop). A band anniversary.
97. **Don't Stop Believin'** (Journey, rock). The breakthrough after years of slog.
