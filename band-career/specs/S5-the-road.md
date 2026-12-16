---
id: S5
title: The road - home cities, other cities, away gigs, tours, support tours and festivals
labels: [draft]
status: draft 2026-12-15, written from DECISIONS.md "Touring and festivals, round 1", "World setting per save" and "The Musical Universe" (and the rules they build on) and data-drafts/TOURING-NOTES.md. Its questions were answered 2026-12-15 (DECISIONS "S5 open questions answered"); see "Answered" at the end, with what's still open.
builds on: S1-rules.md (3, 4.4-4.7), S2-singles.md, S3-albums.md, S4 events (being written in parallel), the Sim (Attendance, Career.Booking, Career.Gig, Listening, SceneFans, VenueRelation)
tickets: BOARD.md (T100-T125)
---

# S5: The road

> **Read with it:** DECISIONS.md "Touring, second grilling" (both rounds), "Support and co-headline tours" and "Setlist variety and extra nights" (2026-12-16). They win where they differ. France is its own region.

## Problem Statement

Today every band lives in London and only ever plays London. S2 already knows that most of a band's listeners live somewhere else: release fans are split 15% London and the rest "elsewhere", one pool per scene, with nowhere to go. A band whose third album became a cult record in Scandinavia can't go and find out what that means.

Yaniv wants the road: choosing where the band starts, playing one-off gigs in other cities, planning tours, opening for bigger acts, and playing festivals. Real careers are full of geography. A band is bigger in Scandinavia than at home. A song nobody cared about at home is the one Madrid sings back. The first time overseas is a milestone. A small festival books you on its discovery stage, and four summers later you're on its second stage.

Things that must stay true:
- **Touring isn't just a way of accumulating more fans.** "It's a way of discovering what your music has become in the world." Geography makes stories: a following is not plain population times scene size.
- **No city locks.** Venues anywhere book you on your draw there, the same rule as at home.
- **The calendar is the cost.** No tiredness penalty on playing or on crowds, no hotels, flights, vehicles or expense forms. Money is transport, accommodation and travel days, shown in the home currency.
- **Losing money on tour can be worth it.** Building an audience in a new country is an investment.
- **Nothing is scripted.** Tour "types" (discovery, album, cult circuit, homecoming, international breakthrough) come out of how dates are organised and what happens, never from a menu.
- **The world grows by data.** A new city is a JSON file. A region can hold an audience before it has a playable city, so adding Tokyo later doesn't invent a following from nothing.

## Solution

A new band chooses a **home city** (London by default). Its gig fans become **home fans**. Every existing London save becomes a London-home save with its numbers intact.

The world gains **regions** with an audience per scene, and **cities** inside them with real venues. Regions follow touring circuits and culture, not borders: Britain and Ireland, Scandinavia, Central Europe, Benelux, Southern Europe, and in North America the Northeast, the South, the Midwest, the Mountain West and the West Coast. Reputation and reach spill over by distance plus how close two regions are, never at a hard border: Copenhagen helps Malmö more than Helsinki. 39 draft cities are ready, 16 in Europe and Israel (Manchester to Tel Aviv) and 23 in the US: the US is a full part of the world, and a band can start in New York, Los Angeles, Nashville or another US city. Regions without a playable city still hold listeners and fans. Because the world is timeless, famous closed venues (CBGB, the Haçienda, Rothschild 12) are open and bookable.

The world is the S4 **musical universe**: by default all-time fantasy, with a calendar of Year 1, Year 2 and so on, and a seeded roster of real artists who are active in this save, each with a career state. Festival lineups and support offers come from that roster.

Every fan and listener now lives somewhere:
- **fans by place:** home fans, fans in each city the band has played, and a pool per region for everyone else;
- **listeners by region:** each recording and album knows roughly where its listeners are, so a band's biggest song in Central Europe can differ from home;
- a hidden, modest **geographic affinity** per band per region, so geography is never just population;
- **live reputation** at three levels (a city, its region, the world), separate from recorded popularity: thousands of New York listeners don't make you a proven live act in New York.

The player can:
- **book a one-off away gig** at any venue anywhere; the venue judges the band's draw there, and the Sim adds the travel and its cost;
- **plan a tour** in the route planner: the whole route is laid out before anything is confirmed, with suggested next cities, conflicts, the return trip and an estimate of the money; confirming books every date or none;
- **play festivals**, by invitation (S4 events) or by applying to small ones, and string festival dates into a summer run;
- **join a support tour** when an established artist offers one (S4 events), or **ask** an artist to take the band on, even one far bigger, at lower odds: shorter sets, less money, crowds that aren't yours, and cities the band could never fill alone.

On the road, travel days pass through Continue. Each night's set comes from a **tour master set** with alternate and rotating slots, per-city sets, suggestions from what's popular locally, and "same as last night" in one step. Fatigue comes only from **overlapping audiences**, never from playing the same songs in different cities.

After a tour, a **tour summary** tells its story: the city that surprised you, the standout song, where the audience grew, and the facts (fans by city, money against the estimate, highlights), so the player can judge whether it was worth it. There is no pass or fail. Each festival keeps a permanent **history** of the band's appearances, with a generated **lineup poster** of real artists and the band in its slot.

Touring gives the S4 event engine new facts and new consequences (a promoter who remembers you, a foreign radio champion, a tour extension, an emotional homecoming...).

CareerSim gains domestic, international cult, support-tour and festival-led careers, and checks that each can work.

## User Stories

**Home city**
1. As a player, I want to choose my band's home city when I create it, so that different starts give different careers.
2. As a player, I want London to be the default home, so that starting a band stays one step.
3. As a player, I want any city with a full venue ladder to be a possible home (Tel Aviv, New York, Los Angeles and Nashville included), so that I can start where I like.
3a. As a player, I want every home city to offer a viable career but not an identical one (a big scene, a strong specialist scene, missing mid-size rooms, good transport, isolation), so that a Tel Aviv metal band may have to tour abroad earlier and that's part of its story.
4. As a player, I want my band's gig fans called home fans, so that the words fit wherever we're from.
5. As a player, I want my existing London bands to keep every fan, song, booking and history when S5 arrives, so that nothing is lost.
6. As a player, I want money shown in my home city's currency, so that the career feels like it's mine.

**The world**
7. As a player, I want many real cities with real venues, so that touring feels like going somewhere.
7a. As a player, I want famous venues that have closed in real life (the Astoria, CBGB, the Haçienda, Rothschild 12) to be open and bookable in my world, so that I can play the places I've read about.
8. As a player, I want smaller cities to feel different, not just smaller, so that Glasgow isn't a little London.
9. As a player, I want people to listen to my records in countries I can't play yet, so that the world is bigger than the cities in the game.
10. As a player, I want a city added later to already have the fans my records won there, so that new cities don't start from nothing.
11. As the designer, I want a new city to be one data file and a new region one data entry, so that the world grows without code.

**Where your audience lives**
12. As a player, I want to see where my fans and listeners live, by city and by country, so that I can decide where to go.
13. As a player, I want my records to reach some countries more than others for no obvious reason, so that geography makes stories.
14. As a player, I want a song to be bigger in one region than at home, so that the road can surprise me.
15. As a player, I want an album to find a following in one region while it does nothing elsewhere, so that the Scandinavian cult record can happen.
16. As a player, I want fans who come to a show in a city to count as that city's fans from then on, so that a city remembers me.
17. As a player, I want my releases to reach the places where my fans already are, so that touring a country pays off for the next record too.
18. As a player, I want local radio and press in other countries, so that a foreign station can champion us.
18a. As a player, I want my band's language never to cost it listeners or crowds abroad, so that an English-language band can be big in Paris, Madrid or Tel Aviv.

**Live reputation**
19. As a player, I want a strong show in Berlin to help me in Berlin most, in nearby cities and Central Europe a little and elsewhere hardly at all, with nearness mattering more than borders, so that neighbouring cities are natural next steps.
20. As a player, I want being a proven live act somewhere to be separate from having listeners there, so that thousands of streams don't make us a sure thing on stage.
21. As a player, I want a bad night in Berlin to hurt me mostly in Berlin, several bad shows in one region to hurt me in that region, and only a consistent pattern abroad to hurt my live reputation everywhere, so that one bad trip doesn't follow me home.
22. As a player, I want one bad night abroad never to damage my reputation, as at home, so that a slightly disappointing gig never erases months of progress.

**Away gigs**
23. As a player, I want to book a gig at any venue in any city, so that nothing is locked.
24. As a player, I want a venue abroad to judge my draw there, so that I start small where nobody knows me and bigger where my records travelled.
25. As a player, I want to see the expected crowd and the trip's cost before I confirm an away gig, so that I know what I'm getting into.
26. As a player, I want a one-off gig in a nearby city to be a simple day out, so that playing Manchester on a Saturday is easy.
27. As a player, I want a gig far away to include the days it takes to get there and back, so that distance means something.
28. As a player, I want the venues and cities I've played to remember me, so that a return visit has a history.

**Travel and money**
29. As a player, I want travel days to pass when I press Continue, so that touring doesn't need extra steps.
30. As a player, I want no tiredness penalty on my playing or the crowd, so that the calendar is the only cost of travel.
31. As a player, I want the money of a trip to be transport, accommodation and travel days only, so that I never fill in expense forms.
32. As a player, I want costs to vary by city (Stockholm dearer, Warsaw cheaper), so that the map has a shape.
32a. As a player, I want fees to vary by city separately from costs (New York can pay well and still be hard to afford), so that some cities suit an independent touring band and others only make sense once we're established.
33. As a player, I want some countries to need planning ahead and a permit cost that covers several dates, so that going overseas is a real step without real visa rules.
34. As a player, I want to be able to lose money on a tour and still be glad I went, so that building an audience abroad is an investment.

**Tours and the route planner**
35. As a player, I want to plan a whole tour before confirming any of it, so that I never end up with a stranded Stockholm date.
36. As a player, I want the planner to suggest next cities and routes, so that I don't need a map to plan a sensible run.
37. As a player, I want the planner to show conflicts (a booked gig, a studio day, a date a venue can't do, a long hop), so that I can fix them before confirming.
38. As a player, I want the planner to add the trip home, so that the tour ends at home without me working it out.
39. As a player, I want an estimate of the tour's money before I confirm, so that I know if I'm paying to build an audience.
40. As a player, I want confirming to book every date or none, so that a tour is one decision.
41. As a player, I want to name my tours, so that they're part of the band's history.
42. As a player, I want tour types (album tour, discovery run, homecoming) to come from what I do and not from a menu, so that tours feel like mine.
43. As a player, I want to fit festival dates into a run, so that a summer of festivals is a tour too.
44. As a player, I want to be unable to book a home gig while I'm away, so that the band is in one place at a time.

**Tour setlists**
45. As a player, I want a tour master setlist I can reuse every night, so that I don't build twenty sets by hand.
46. As a player, I want alternate slots (a choice of songs for one place in the set), so that I can vary a night quickly.
47. As a player, I want rotating slots that change song every night by themselves, so that the set stays fresh without effort.
48. As a player, I want a set for one particular city, so that I can play the song they love there.
49. As a player, I want suggestions from what's popular in the city I'm playing, so that I know Madrid's favourite is in the set.
50. As a player, I want to reuse last night's set in one step, so that a run of shows is quick to play.
51. As a player, I want playing the same songs in different cities to cost nothing, so that a tour set isn't punished for being a tour set.
52. As a player, I want crowds to thin when I play to the same people too often, nearby or not, so that the road has the same honesty as home.

**The tour summary**
53. As a player, I want a summary after each tour, so that I remember what it was.
54. As a player, I want the summary to tell me the city that surprised me, so that the tour has a story.
55. As a player, I want the standout song of the tour, so that I learn what my music has become out there.
56. As a player, I want to see where my audience grew, so that I know where to go back to.
57. As a player, I want the summary to show the facts (fans by city, money against the estimate, highlights) without a pass or fail, so that I judge for myself whether the tour was worth it.
58. As a player, I want past tours kept in the band's history, so that I can look back at them.

**Support tours**
59. As a player, I want to be offered support tours with established artists, so that I can play to crowds and cities I couldn't reach alone.
59a. As a player, I want to be able to ask an artist to take us on as support, even one far bigger than us at lower odds, so that I can go after the artists I love instead of waiting.
59b. As a player, I want a "no" to mean waiting a while before asking the same artist again, so that asking never becomes a lottery.
60. As a player, I want a support tour to have shorter sets and less money, so that it feels like opening for someone.
61. As a player, I want the crowds on a support tour to be the headliner's, not mine, so that winning them over is the point.
62. As a player, I want a great support tour to be able to start a relationship with the headliner, so that it can lead somewhere.
63. As a player, I want to see the whole itinerary and any conflicts before I accept, so that joining a tour is a clear decision.

**Festivals**
64. As a player, I want festivals to have their own identities, so that a metal festival and a folk festival feel like different worlds.
65. As a player, I want my festival crowd to come from my stage and my time slot, not from the festival's total attendance, so that a discovery stage at a huge festival is still a discovery stage.
66. As a player, I want an afternoon slot, an evening slot and a late-night slot to bring different crowds, so that when I play matters.
67. As a player, I want big acts on other stages at the same time to pull people away, so that the lineup matters.
68. As a player, I want people who already know my songs to come and find my stage, so that my records help at festivals.
69. As a player, I want the crowd to grow or drift away during my set depending on how it's going, so that a festival set feels alive.
70. As a player, I want festival crowds to be mostly people who've never seen me, so that festivals are a way to reach new people.
71. As a player, I want to apply to small festivals, so that I don't have to wait to be asked.
72. As a player, I want bigger festivals to invite me when I've earned it, so that an invitation means something.
73. As a player, I want to be able to move up a festival's stages over the years, with no guarantee, so that coming back is a story.
74. As a player, I want each festival to keep a permanent history of my appearances, so that I remember every summer.
75. As a player, I want to see a lineup poster for each festival edition I play, with real artists I love and my band in small print, so that it feels like a real festival and a keepsake.
76. As a player, I want each festival's lineups drawn from the artists active in my world that year, so that the posters change with the world and an emerging act on one poster can headline five years later.
77. As a player, I want each festival to remember where my band sat on every poster, so that I can see us climb (or not) over the summers.
78. As a player, I want real artists shown only in a good light on posters and in festival words, so that the game never puts anything unflattering on a real person.

**Events on the road**
79. As a player, I want touring to produce its own events (an unexpected sell-out, a foreign radio champion, a festival replacement slot while I'm nearby, an emotional homecoming), so that the road tells stories.
80. As a player, I want my first time overseas marked as a milestone, so that it feels like one.
81. As a player, I want fans from my first visit to come back years later, so that the road has a memory.

**Balancing (designer)**
82. As the designer, I want CareerSim to play domestic, international cult, support-tour and festival-led careers, so that each way of touring is tested on its own.
83. As the designer, I want CareerSim to compare home cities, so that I know different starts give different careers and none is a trap.
84. As the designer, I want CareerSim to report where songs and albums found their followings, so that I know geography makes stories.
85. As the designer, I want every away crowd, travel cost, festival crowd and reputation change in the designer breakdown, so that tuning is possible.
86. As the designer, I want every new number in tuning.json and every city, region and festival in data files, so that balancing and expanding never need code changes.

## Implementation Decisions

Starting values are placeholders for CareerSim to tune. Every number lives in `tuning.json` under new `road`, `festival` and `support` sections, mirrored in the code defaults (unit tests use the code defaults). Cities, regions and festivals are data.

### Where the decisions disagree (the later ruling wins)
- **Starting city:** "later the player chooses a starting city from a few major cities" (grilling round 1, 12-14) is replaced by "any city with a full ladder can be home, Tel Aviv included" (touring round 1, 12-15). The US is a full part of the world: New York, Los Angeles, Nashville and other US cities can be home (coordinator relaying Yaniv, 12-15).
- **World setting:** "World setting per save" (12-15) offered Today, a real start year, or all-time fantasy, with Today as default. "The Musical Universe" (later the same day) replaces it: the default, and the first to build, is **all-time fantasy with partly randomised careers**, on a Year 1, Year 2 calendar with no real historical year; "a real year" becomes a later "era-inspired" option. So S5 builds for all-time fantasy only.
- **Trends:** "The Musical Universe" first had musical trends changing over a career (S8), then its later bullets drop them: scene tastes stay stable. So **festivals and cities never change taste over time**; a festival's `sceneMix` and a city's scene audiences are fixed data. Genre revivals exist only as rare S4 events.
- **Real artists' music:** the Musical Universe's last bullets abstracted it; "Real songs in the music world" (later) replaces that. Real artists release real songs from the **world catalogue** (real songs from outside the whole playable library), which arrives with S8. Lineups name artists. Once S8 exists, a touring or festival line may mention a real artist's world-catalogue release ("touring their new single"); until then S5 names no real artist's song or album. No line ever links a real artist to a song they originally recorded that is in the player's catalogue.
- **Fictional artists:** the fictional artists for charts and competing releases are S8 and out of scope here (S8 charts also carry real artists' world-catalogue releases). S5 uses real roster artists, plus fictional bands only where S4 already provides them for events (a local band, a band you supported).
- **Festival history in real years:** "World setting per save" said a festival that didn't exist in a real-year save's year isn't available. In the all-time fantasy default that no longer applies: `founded` and `ended` are recorded in the data for the later era-inspired option and never gate anything now.
- **Fatigue:** "fan fatigue depends only on days since the last gig" (S1 vision review, one city) is replaced by "fatigue comes from overlapping audiences" (touring round 1). At home with one city the two give the same result.
- **Tiredness:** TOURING-NOTES section 4 proposed a tiredness hit after long drives. DECISIONS says no tiredness penalty; the calendar is the cost.
- **Order:** S3 said "labels (S4)" and events round 2 said S4 comes "before labels and touring". Touring round 1 settles it: S4 events, then S5 the road. Labels come after S5.
- **Where fans live:** S2's "release fans 15% London, gig fans stay London" becomes home fans plus fans by place (below). `release.londonShare` is retired; it is used once, by the migration.
- **Live reputation:** S1 built one band-wide 3-in-5 rule. Touring round 1 asks for reputation at three levels (local, regional, global). The 3-in-5 rule moves to the region (below), which gives exactly today's behaviour for a band that never leaves home. S5 Q6 confirms it: a bad night mostly hits its city, several bad shows hit the region, and only a consistent pattern abroad hits the band-wide reputation.
- **What a region is:** touring round 1 said "local (Berlin), regional (Germany), global", and the first draft of this spec made a region "a market, usually a country". S5 Q9 (later) makes regions follow touring circuits and culture, not borders, with spillover by distance plus regional affinity. So the regional level for Berlin is Central Europe, a region can span countries (Britain and Ireland), a country can hold several regions (the US), and permits and currency stay with the country.
- **Closed venues:** the first draft kept "closed, historic" venues unbookable until Yaniv decided. S5 Q4 makes them bookable in the default world and actively wanted. S4's closure ruling then applies to every city: a venue can shut for a while, a historic venue can get a farewell night and then close for good in that save, and iconic venues are preserved.
- **Did the tour do what you hoped:** touring round 1 asked the summary to say whether the tour did what you hoped. S5 Q8 (later) makes aims optional and personal: the summary shows the facts and the player judges.
- **Support tours:** touring round 1 has support tours offered through S4 events. S5 Q7 adds asking: the player can ask any artist, at lower odds the bigger they are.

### Data

**Cities** (`cities/*.json`, one file per city, the london.json format):
- Existing fields: `format`, `id`, `name`, `currency`, `note`, `sceneAudience` (the city's gig-goers per scene), `venues` (`id`, `name`, `area`, `capacity`, `scenes`, optional `fee`, `slotMinutes`, `regulars`).
- New fields (already in the drafts): `country` (ISO code), `lat`, `lon`, `currencyCode`.
- `region`: the id of the city's region in `regions.json`. The drafts' `region` values are already circuits (UK, Ireland, Western Europe, Central Europe, Nordics, Southern Europe, Eastern Mediterranean, US Northeast, US South, US Midwest, US Mountain West, US West Coast) and become region ids. They are aligned with S5 Q9 when the drafts move in: the UK and Ireland become one region, Britain and Ireland; Benelux (Amsterdam, Brussels) becomes its own region apart from Paris; the Nordics become Scandinavia.
- `costLevel` (1.0 = London): scales accommodation and day costs.
- `feeLevel` (1.0 = London): scales venue fees, separately from `costLevel`. New York can pay well and still be hard to afford; some cities suit an independent touring band, others only make sense once a band is established.
- `home`: true when the city has venues at every size (at least one venue in each tier, T1 to T5). Gaps in a scene at some tier don't block it; they are the city's character (see "Home city").
- Venues may carry `status` ("open", "closed, historic" with `closed`, "unconfirmed"), as tel-aviv.json and the US drafts do. **Every status is bookable in the default world:** the world is timeless, and closed venues are actively wanted. `closed` is kept for words and the later era-inspired option.
- `iconic`: true for the best-known closed venues: the Astoria and the Marquee (London), CBGB and Max's Kansas City (New York), Winterland (San Francisco), the Haçienda (Manchester), Rothschild 12 and The Block (Tel Aviv). S4 never closes an iconic venue for good. Other "closed, historic" venues can get S4's farewell night and then close for good in that save; any venue can shut for a while (S4 "Venue closures").
- **One physical space, one venue:** a space that had several names over the years is listed once, under one name, with the others in its note. The validator flags two venues in a city at the same coordinates.
- Optional `gigNights` (weekday weights): the city's big gig nights (Tel Aviv: Thursday, Friday late, Saturday after Shabbat). It only shifts the seeded busy-night chance by weekday.
- **Venue ids are unique across the whole world** (the drafts already are). The 3D venue lookup (T37) and the band's venue history depend on it. The validator checks it.
- london.json gains `country: "GB"`, the Britain and Ireland region id, `lat`, `lon`, `currencyCode: "GBP"`, `costLevel: 1`, `feeLevel: 1`, `home: true`, and the Astoria and the Marquee (marked iconic; it has neither yet). The 39 drafts in `data-drafts/cities/` (16 in Europe and Israel, 23 in the US) move to `Assets/StreamingAssets/BandCareer/cities/` once they validate.

**Regions** (`regions.json`, new): a region is a touring circuit with a shared culture, not a border (S5 Q9). The three reputation levels are local (Berlin), regional (Central Europe) and global.
- `id`, `name`, `area` (the broad grouping used for reach and routing: Europe, North America, Eastern Mediterranean...).
- `affinity`: how close the region is to each neighbouring region (0..1), used with distance for live reputation spillover. Scandinavia and Central Europe are close; Scandinavia and Southern Europe less so.
- `sceneAudience`: the region's gig-goers per scene, its cities included.
- `listenerShare`: per scene, the share of the S2 world size (`release.worldSize`) who live in the region. A "rest of the world" region takes what's left, so the shares add up to 1 per scene.
- `roadGroup`: cities in one road group can be driven between (Britain, Ireland, mainland Europe, North America, Israel are separate groups); between groups the trip needs a listed crossing or a flight. Set per region, with a per-city override where a region spans water (Dublin in Britain and Ireland).
- `costLevel` and `feeLevel` (defaults for its cities).
- **Countries** (in the same file): `code`, `currencyCode` and `permit` (`planDays`, `cost`, `coversDays`, `freeFor`: the countries whose bands don't need one). A permit is per country, so one US permit covers every US region. Paperwork is abstract: no real visa rules or prices.
- **Currencies:** a fixed rate per currency against tuning units (S5 Q2). Fixed, not a live exchange rate.
- Regions without a playable city are normal regions (Japan, Australia, Canada...). Their fans and listeners exist from the start.

**Festivals** (`festivals/*.json`, one file per festival). The drafts are in `data-drafts/festivals/`: `festivals-south.draft.json` holds 88 festivals (France, Southern, Central and Southeast Europe, the Baltics, Israel; notes in FESTIVALS-SOUTH.md). A north file (the UK, Ireland, Benelux, the German-speaking countries, the Nordics) and the US festivals are still to come. The drafts are combined files in a slightly different shape (a `billStructure` with acts-per-day ranges, slots grouped by stage kind and time-band profiles, month names, a `check` field on headliner entries, free-text status); the shape below is settled when they move in.

```json
{
  "format": 1,
  "id": "roskilde",
  "name": "Roskilde Festival",
  "city": "copenhagen",
  "region": "dk",
  "country": "DK",
  "lat": 55.62, "lon": 12.08,
  "status": "active",
  "founded": 1971,
  "ended": null,
  "months": [6, 7],
  "days": 4,
  "dailyAttendance": 80000,
  "camping": true,
  "identity": "a week-long camp where people come for the whole thing and wander between stages",
  "vibeTags": ["camping", "discovery", "big"],
  "sceneMix": { "indie": 0.3, "rock": 0.2, "pop": 0.2, "punk": 0.08, "metal": 0.1, "folk": 0.05, "prog": 0.07 },
  "stages": [
    { "id": "orange", "name": "Orange Stage", "kind": "main", "capacity": 60000, "books": { "rock": 0.4, "pop": 0.4, "indie": 0.2 } },
    { "id": "pavilion", "name": "Pavilion", "kind": "discovery", "capacity": 3000, "books": { "indie": 0.6, "punk": 0.2, "folk": 0.2 } }
  ],
  "slots": [
    { "timeBand": "afternoon", "setMinutes": 40 },
    { "timeBand": "evening", "setMinutes": 60 },
    { "timeBand": "late", "setMinutes": 75 }
  ],
  "bill": { "main": { "headliners": 1, "subs": 2, "rest": 3 }, "discovery": { "rest": 6 } },
  "headlinerPool": [ { "artist": "Arcade Fire", "played": [2005, 2007, 2017] } ],
  "fitPool": [ "Slowdive", "Idles" ],
  "sources": [ "roskilde-festival.dk", "Wikipedia" ]
}
```

(The values above only show the shape; the research agents fill the real files.)
- `city`: the nearest playable city, or null; `region` is required, so a festival outside playable cities still has a place.
- `status`, `founded`, `ended`: "active", "hiatus" or "ended", with the founding year and the last year. They are recorded for the later era-inspired option and **don't gate anything in the all-time fantasy default**: every festival in the data has editions in every game year (DECISIONS "The Musical Universe"; the coordinator's ruling 12-15).
- `months` and `days`: each game year, an edition's dates are drawn once per save inside those months (starting Thursday or Friday), the same for every band in that save.
- `sceneMix`: the festival crowd's taste over the seven scenes (the crowd chose the festival, not you). `identity` and `vibeTags` feed the words.
- `stages`: `kind` is one of main, second, specialist, tent, discovery (more kinds are data); `books` is the stage's scene mix, like a venue's `scenes`.
- `slots`: time bands (afternoon, evening, late) with set lengths.
- `bill`: how many acts each stage kind has per day, by billing level; it shapes the lineup poster.
- `headlinerPool`: real artists who headlined, with the real years they played; `fitPool`: real artists who fit the festival for lower lines. Both are **affinity hints**, not the lineup: an edition only ever bills artists who are in the save's active roster that year (S4). Real years never map to game years. Artist names match the S4 artist data where an entry exists.
- `sources`: where the facts came from.
- Festival stages can be bigger than 5,000; they aren't venues and use no tier.

**Tuning:** a `road` section (travel, costs, permits, fan places, reputation levels and spillover, fatigue overlap, planner), a `festival` section (slot fill, competing pull, crowd movement, applications, fees) and a `support` section (set length, fee, crowd arrival, asking odds and cooldown).

### State model
- `CareerState.CityId` becomes `HomeCityId`.
- **Fans by place:** `Fans` becomes place id to scene id to `{Devoted, Casual}`. A place is a city id (fans who have come to a show there, or were won there) or a region id (everyone else in that region). `SceneFans.ElsewhereDevoted/ElsewhereCasual` go away (migration).
- **Buzz** becomes per region (home region gets today's value). Gigs raise their region's buzz; the weekly fade is unchanged.
- **Live reputation:** per city and per region a standing (0..1) and the region's damage date; a band-wide global standing.
- **Recording** and **album release** gain a sparse per-region split of their listeners (aware and engaged, and for albums committed and core), next to the existing per-scene state.
- **Geographic affinity**, **regional resonance** (per recording and per album release) are drawn from the seed when needed, never stored.
- **Trips:** id, name, kind (one-off, tour, support tour, festival run), status (planning, confirmed, under way, done, cancelled), legs (date, kind gig/festival/support/travel/off, city, venue or festival stage, booking id), the planner's estimate at confirmation, actual money, permits bought.
- **Tour set:** per trip, a master set (slots: fixed song, alternates, or a rotating pool; PLAY or SIM), city sets, and the last played set.
- **Festival history:** per festival, every appearance (game year, stage, day, time band, billing level, crowd, reaction, songs, fans won) and the poster as generated (stored, never regenerated).
- **Support relationship hooks** for S4 (headliner id, how the run went).
- `GigRecord` gains city id, trip id, and for festivals and support slots the stage and slot. Save additions stay sparse.

### Home city and the migration
- `Career.CreateBand` takes a home city id (default `london`). Only cities with `home: true` are offered.
- **Home-eligible** means venues at every size (S5 Q3): at least one venue in each tier, T1 to T5. The validator checks it and also lists each city's scene gaps (TOURING-NOTES section 1 table), but **gaps are character, not a bar:** Tel Aviv's gaps (metal T2, punk T4) stay, and a Tel Aviv metal band may have to tour abroad earlier. Every home city should offer a viable career, not an identical one (a big scene, a strong specialist scene, missing mid-size rooms, good transport, isolation). New York, Los Angeles and Nashville are among the US drafts.
- The home city's venues, fans and region are the band's starting world. A home-only career behaves exactly as today (a test).
- Words say "home fans", "your home crowd", or the city's name; never "London fans" unless home is London. The banned-phrase test covers the new templates.
- **Money is shown in the home currency.** Internally money stays in tuning units (today's £). Each currency has a fixed rate in data (S5 Q2; fixed, never a live exchange rate), so a Tel Aviv band sees shekel amounts of a sensible size. Costs and fees abroad show in the home currency too.
- **Migration (CareerState version 1 to 2),** in `StateMigrations`:
  - `CityId` "london" becomes `HomeCityId` "london";
  - `Devoted/Casual` per scene become the `london` place's fans, unchanged;
  - `ElsewhereDevoted/ElsewhereCasual` per scene are split over the region places by each region's listener share times reach from the home region times geographic affinity (largest remainder, so the totals are exact); the home region's pool (the rest of Britain and Ireland) gets its share too;
  - each recording's and album's listeners are split over regions the same way;
  - `LiveRepDamagedUntil` becomes the Britain and Ireland region's damage date; `Buzz` becomes that region's buzz;
  - bookings, venue relations, gigs, recordings and releases keep their ids (venue ids are unique worldwide).
  - Tests: a version-1 London save loads with the same home fans, the same total fans everywhere, the same bookings, and a home-only Continue and gig give the same result as before.

### Fans by place
- **Gig fans** belong to the city of the gig.
- **Fans who come to a show** in a city move from their region pool into that city's place (they're local now). Nobody is counted twice.
- **Release fans** (S2 and S3) are placed by where the new listeners were (next section): into the home city by the home city's share of its region's gig-goers, into a played city by its share, and the rest into the region pool.
- **Who can come to a gig in city c:** the city's own fans, plus the region pool's fans times the city's share of the region's gig-goers (`sceneAudience[c][s] / region.sceneAudience[s]`), plus a small travelling share of the rest of the region pool (`road.travelShare`, placeholder 0.05). Devoted fans travel more than casual ones (`road.devotedTravel`).
- **Diminishing returns** stay per city: `room = 1 - cityFans / sceneAudience[c]` (S1 4.7). There is no cap on a city's fans: the ceiling emerges from exposure, never a fan cap (DECISIONS 12-15).
- **Time away never costs fans**, at home or abroad.
- Lapsed fans (S3) are kept by place as well.

### Where listeners live (recordings and albums)
- The S2 and S3 weekly models stay per scene. Each week, the new listeners of a recording (or album) in scene s are spread over regions by where that week's contacts came from:
  - **following:** where the band's fans in s live;
  - **campaigns and general exposure:** by each region's listener share times reach from the home region (TOURING-NOTES section 3 reach table as the starting values: same region 1.0, then by area, down to 0.25) times geographic affinity;
  - **radio:** the station's region;
  - **live play:** the gig's region;
  - **reviews:** the publication's region (null = spread like general exposure);
  - **sparks:** a seeded region, weighted like general exposure;
  - **word of mouth and catalogue exploration:** where the newly engaged listeners are.
- **Liking** in region r adds a small regional term: `appeal + affinity[r] + regionalResonance[rec, r]`, both bounded and narrower than song resonance (placeholders: affinity within ±0.04, regional resonance ±0.03 for 70%, ±0.06 for 30%). They make a song's following differ by country, and let one album become a cult record in one country. CareerSim checks they never decide a career on their own; if exposure alone gives enough variety, regional resonance goes to 0.
- **Geographic affinity** is per band per region, persistent, modest, drawn once from the seed. Never shown; discovered through what happens.
- Drift, attachment and the core work per scene as now; the region split follows them proportionally.
- **Recorded popularity by place:** each recording's engaged listeners per region give a per-region popularity (same log scale as S2 popularity, against the region's share of the world size). It feeds set suggestions, words ("your biggest song in Central Europe") and the audience screen. The band-wide S2 popularity is unchanged.
- **Local recognition** at gigs (S2 `Reception.LocalRecognition`) uses the recording's aware listeners in the venue's region times the city's share of the region, over the city's scene audience. At home this replaces the London share.
- **Regional radio and press:** S2's one station per scene becomes the home region's stations. Every other region with a playable city gets one station per scene by the same S2 rules and lower reach (`road.foreignRadioReach`); contacts go to its region. Publications (S3) gain an optional `region` (null = international); the publication research can add foreign titles later. Pitching (S2) goes to every station, as now.

### Live reputation at three levels
- **Local** (per city), **regional** (per region) and **global**, each 0..1, shown only in words ("a proven live act in Berlin", "word has got round in Central Europe").
- Each gig moves the city's standing toward how it went (reaction, how full it was, a sell-out), the region's by a share (`road.repRegionalSpill`, 0.25) and the global one by a small share (`road.repGlobalSpill`, 0.03). Festivals count more for regional and global standing (`festival.repWeight`). Standing fades slowly without gigs (`road.repFade`).
- **Spillover by distance plus regional affinity, not borders** (S5 Q9): a gig also moves the standing of other cities by a share that falls off with distance and is scaled by the affinity between their regions (full within a region), and moves neighbouring regions' standing by their affinity. Copenhagen helps Malmö more than Helsinki; a strong New York show helps Boston a little and Los Angeles hardly at all.
- **Effects** use the levers that already exist: more curious locals (the positive mirror of S1's damage factor, `road.repLocalBonus`, modest) and better chances in S4 offers (festival invitations, support tours, promoters). It never adds fans by itself.
- **Separate from recorded popularity:** listeners and popularity never feed it. A band with thousands of listeners in New York has a large region pool there (a real draw) but no live standing until it plays well there.
- **Bad gigs spread gradually** (S5 Q6):
  - a bad night mostly hits its city, through that city's standing like any gig;
  - the S1 3-in-5 rule counts the last 5 gigs in a region and damages that region only (its locals and its venues' acceptance, as today);
  - only a consistent pattern abroad, damage in two or more regions within a year (placeholder), lowers the band-wide global standing;
  - a bad night is not a reputation for disappointing: one bad gig never triggers damage. A band that only plays at home behaves exactly as in S1.

### Attendance anywhere and fatigue from overlapping audiences
- `Attendance.Compute` takes the venue's city: fans from the places above, locals from the venue's regulars with the region's buzz and the city's and region's live standing, and the city's scene audience.
- **Fatigue from overlapping audiences only:**
  - fan fatigue for a city uses the days since that city's fans last had a show they could come to: a gig in the city, or one in a city close enough to share its audience (`road.overlapKm`, placeholder 150 km, at `road.overlapShare`), or a festival in the region the band played (its crowd is partly the same people);
  - venue fatigue stays per venue (S1);
  - playing the same songs in a different city costs nothing; reception has no tour-repetition term.
- At home, with one city, this gives the S1 numbers exactly.

### Booking away
- Any venue in any city can be requested. The answer uses the same booking rule: the forecast on the date against `acceptShare[tier] × capacity`. No locks.
- The forecast abroad uses that city's draw: its fans, the region pool share, the travelling share, its locals, the region's buzz and live standing.
- Lead days abroad add `road.awayLeadDays` (placeholder +14) to the tier's window, so a tour is booked one to three months out.
- **Permits:** if the venue's country needs a permit for the home country, a date inside `permit.planDays` can only be booked when a permit already covers it; otherwise the answer is "not yet" with the reason. Buying a permit is part of confirming a trip; it covers `permit.coversDays` from its first date.
- Busy nights stay seeded per venue and date, shifted by the city's `gigNights` if it has them.
- Existing reasons (not enough draw, no free date, cooldown, bad last show, bad reputation) apply abroad; new ones: "you're away then", "not enough notice for a permit".

### Travel, whereabouts, costs and permits
- **Whereabouts:** on every date the band is at home or on a trip, in a city or travelling. Home bookings, studio days and rehearsal-free days follow it: no home gig and no studio day while away (rehearsal takes no time and stays allowed).
- **Travel rules** (placeholders from TOURING-NOTES section 4, in `road`): road distance = 1.25 × great-circle; up to `road.sameDayKm` (900 km by road) the band travels and plays the same day; further, one travel day per `road.kmPerTravelDay`; between road groups a listed crossing (adds a fare and half a day, rounded up) or a flight (one travel day, two across the Atlantic); New York to Los Angeles is a flight. **No tiredness:** long drives and jet lag never change execution, mastery or crowds.
- **Continue** passes through travel and off days without stopping (Mondays still run the release week) and stops on gig days as now. On a trip's last day the band is home again.
- **Costs**, paid on the day they happen, all in the home currency:
  - transport: per road km, or a crossing fare, or a flight by distance band (plus backline hire on flown dates);
  - accommodation: a per-night cost × the city's `costLevel`;
  - travel days: a per-day cost.
  - That's all: no hotels, flights or vehicles to choose. The Sim picks the mode from the rules.
- Gig costs stay by venue tier as in S1. **Fees vary by city** (S5 Q1): the tier fee times the city's `feeLevel`, which is separate from its `costLevel`. Fees don't follow costs: New York can pay well and still be hard to afford.
- A **permit** is a cost paid when the trip is confirmed.

### Trips: one-off away gigs and tours
- Every away date belongs to a **trip**: legs from home and back. A one-off away gig is a trip with one gig; a tour is a trip with several; a support tour and a festival run are trips whose fixed legs come from an offer or a festival booking.
- **One-off away gig:** requesting a venue abroad returns the answer plus the trip it needs (outbound travel, the gig, the way back) and its cost. A gig within same-day distance is a day out: only the gig day is away. Accepting books the gig and the trip together.
- **Cancelling** follows the S1 rules per booking (free before the day, cooldown at that venue); travel costs not yet paid are not paid; a bought permit is not refunded.

### The route planner (Sim side)
- `Career.PlanTrip(state, draft)` checks a draft trip and returns, without changing the state:
  - each leg's reachability from the one before (travel days needed, mode, conflicts if there's no time);
  - each gig's booking answer on that date (accepted, or "not yet" with the reason), with the forecast;
  - conflicts with existing bookings, studio days, other trips, release-day nothing (releases happen wherever the band is), and permit planning;
  - the return trip, added automatically;
  - the estimated money: fees, costs by leg, permits, net;
  - suggestions (below).
- `Career.ConfirmTrip(state, draft)` books **every date or none**: if any gig would be refused or any leg conflicts, nothing changes and the result lists why. There are no stranded dates.
- **Suggestions:** next cities ranked by a mix of distance from the previous leg, the band's draw there (fans by place, region pool, live standing) and the region's listeners, with venues sized to the forecast. Also "fill this gap" (an off day between two legs within reach of a city with a following) and a suggested order for the chosen cities (nearest next, avoiding back-tracking). Suggestions are optional, like S3 track suggestions.
- Trips get a default name ("First time in Germany", "Spring 2029") that the player can change.
- No tour types menu. Words may describe a trip after the fact from what it was (the first time abroad, the run after an album, a return to cities played before).

### Tour setlists (Sim side)
- **Master set:** an ordered list of slots. Each slot is a fixed song, an **alternate** slot (a short list; the night uses the one picked, default the first), or a **rotating** slot (a pool; each night takes the next song in turn). Each slot keeps PLAY or SIM.
- **City sets:** a copy of the master set for one city, edited freely.
- `Career.TonightsSet(state, bookingId)` builds the night's set: the city set if there is one, else the master set with rotations applied, cut to fit the venue's slot minutes (S1: the builder never exceeds the slot), with at least `resolution.minManualSlots` PLAY slots.
- `Career.SameAsLastNight(state, bookingId)` returns the last played set, checked against tonight's slot length.
- `Career.SuggestForCity(state, bookingId)`: songs in the repertoire that are popular in that city's region (recorded popularity by place, fans' live attachment in that place) and aren't in tonight's set, each with a reason in words ("the one they know here"). Never a score.
- Ordinary gig rules apply to every night: debut, mastery, simulated slots, the 2-manual minimum, short sets.

### The tour summary
- A Sim read model per trip after its last leg, used by the summary screen, words and CareerSim:
  - dates, cities, attendance against capacity, sell-outs, money (planner estimate against actual);
  - **the city that surprised you:** the biggest positive gap between what happened (attendance, reaction, fans won) and the forecast;
  - **the standout song:** the best reaction across the trip among songs played at least twice (or the most sung back);
  - **where the audience grew:** fans won and live standing gained per city and region, with firsts (first fans in a country);
  - **the facts to judge it by:** fans won by city, money against the planner's estimate at confirmation, and the highlights. No verdict, no pass or fail and no aim to set: tour aims are optional and personal, and the player decides whether it was worth it (S5 Q8);
  - notable moments from the gigs (first sell-out abroad, a song sung back in a new city).
- An inbox message at the end of each trip with the summary in short; the full summary stays on the trip's page in the band's history.

### Support tours
- **Offers come from S4 events** (support slot, a headliner inviting you back, a fictional band you supported becoming big, a returning artist looking for support acts). An offer carries the headliner (a real artist **active in the save's roster** that year, of a career state that tours, or a fictional band if S4 provides one), the itinerary (dates, cities, venues sized to the headliner) and its offer window. Conflicts are shown before accepting; declining is never punished (S4 rules).
- **Asking to support** (S5 Q7): the player can ask a roster artist active that year for a support slot or a place on their next run, including artists far above the band, at lower odds. The answer comes after a few days, from musical fit (the artist's affinities against the band's material), relative stature (the bigger the gap, the lower the odds), the band's draw in the artist's cities, past relationships (S4 warmth and threads), availability and a little luck. A yes becomes a normal S4 support offer with its itinerary. A no means that artist can't be asked again for a while (`support.askCooldownDays`), so repeated asks never become a lottery.
- **Shorter sets** (`support.setMinutes`, placeholder 30) and **less money** (`support.feeShare` of the venue's fee). Travel costs are the band's.
- **The crowd is the headliner's:** the venue mostly full (`support.headlinerFill`), with the headliner's scene mix (from the artist's musical affinities in S4 data), arriving during the set (`support.arrival`: the crowd grows song by song). The band's own fans in that city come too (devoted first). Most of the crowd are new faces, so support tours are exposure in cities the band couldn't fill.
- Fans won are placed in the gig's city; live standing moves as for any gig.
- **A relationship:** a support run with strong reactions across most nights starts an S4 thread with the headliner (they may invite the band back later). The Sim provides the run's facts; S4 owns the thread.

### Festivals

**The audience comes from the stage and the slot, not total attendance.**
- **Stage crowd at the start of the set:** `stage capacity × slotFill[timeBand][stage kind] × (1 - competing pull)`, placeholders in `festival.slotFill`. Afternoon discovery stages start thin; evening second stages start busy; late-night tents depend on the festival's identity (vibe tags).
- **Competing acts:** the generated lineup (below) puts real and fictional acts on other stages at the same time; each takes a share by its stature (S4 artist data) and fit to the festival's mix (`festival.competingPull`).
- **Who is in the crowd:** scenes from the festival's `sceneMix` blended with the stage's `books`.
- **Existing awareness:** festival-goers from the region know the band's songs at the region's aware share (as local recognition at gigs), plus everyone who saw the band at this festival before. The band's fans in the region who are at the festival (`festival.fanAttendance` × the festival's draw over the region's gig-goers) come to the band's stage first.
- **Crowd movement:** during the set, after each song the stage crowd changes by its reaction: a strong reaction draws passers-by in (up to capacity), a flat or poor one lets people drift to other stages (`festival.inflow`, `festival.outflow`). The report says when the tent filled up or emptied. Reception, conversion and reputation use the people actually there for each song.
- **Most of the crowd are new faces:** festivals are exposure, a fresh pool of people who haven't seen the band. Fans won go to the festival's region (and its city, if it has one, by its share).
- **Festival identity** shapes the words, and through `sceneMix` and the stage mix who is there. The crowd chose the festival, not the band.
- **Fee** by stage kind and billing (`festival.fee`); set length from the slot; travel costs as any trip.
- The festival day is a gig day for Continue and the calendar; the gig is played like any other (setlist, PLAY/SIM, the 2-manual minimum).

**Entry**
- **By invitation:** S4 offers (festival slot, discovery slot, late-night slot, main-stage opportunity, festival replacement while nearby). The stage and slot offered depend on the band's draw and live standing in the festival's region, its fit to the festival's mix, the global standing and its history at this festival. Moving up the stages over the years is possible, never guaranteed.
- **By applying** to small festivals (`dailyAttendance` at most `festival.applyMaxAttendance`, placeholder 15,000): `Career.ApplyToFestival(state, festivalId, year)` while applications are open (`festival.applyOpensDays` to `festival.applyClosesDays` before the edition). The answer comes later (`festival.answerDays`) by the same factors, with a reason in words when it's "not this year". An accepted application books a discovery or early slot on the stage that fits the band best.
- **Festival runs:** accepted festival dates are fixed legs in the route planner; the player can plan the trip around them.

**History**
- Each festival keeps a permanent history per band: every appearance with edition year, stage, day, slot, crowd at the start and at the end, reaction words, the songs, fans won, and the poster. Never deleted; the festival page and the band's history read from it.

**Lineup poster**
- `Career.FestivalPoster(state, festivalId, year)` generates a fictional lineup for an edition: per day and stage, acts by billing level following `bill`.
- **Lineups come from the save's active roster** (S4 builds it: a seeded set of real artists, each with a career state of emerging, established, major, legendary, inactive or returning). Each edition draws by:
  - **affinity:** the artist's musical affinities against the festival's `sceneMix` and each stage's `books`, raised for artists in `headlinerPool` (more for those who played it often) and `fitPool`;
  - **stature:** the career state and stature set the billing level (major and legendary acts headline, established acts sit mid-bill, emerging acts open, a returning act can be a big draw);
  - **availability:** only artists active that year; inactive artists never appear; an artist plays at most one festival on the same dates.
  - If the roster can't fill a line, the poster bills fewer acts on it (fictional bands only if S4 provides them; fictional chart artists are S8).
  - Posters name artists only, never their songs or albums.
- No real historical year: real artists from any era share a poster, as the all-time fantasy world intends.
- Seeded per save, festival and game year, so the same save always shows the same poster, and an act that opened one year can headline years later as its career state rises.
- **Real artists only in positive slots:** billed by name, never shown as cancelled, never as an act that did badly, never in a negative line of words. Competing-act words stay neutral ("Slowdive were on the main stage at the same time"). Anything negative uses fictional acts (DECISIONS events rounds 1-2).
- The band appears in its slot (stage, day, time) in the size its billing gets: usually small print.
- The poster of an edition the band played is stored in the festival history as generated, so later roster changes never change a keepsake. The history also keeps **where the band sat**: billing level, stage, day and line on the poster, so the festival page shows the climb over the years ("small print on the Pavilion in Year 2, second line on the Arena stage in Year 6").
- Posters of editions the band didn't play can be generated for show (the festival page), from the same seed.

### Touring events (hooks into S4)
S5 doesn't add an event engine. It gives S4's named conditions new facts and S4's named consequences new operations, and drafts the archetypes as S4 JSON. Each describes what really happened or opens a real opportunity; consequences go through the normal mechanics.

From DECISIONS (touring round 1):
1. Unexpected sell-out (an away gig sells out well above its forecast).
2. A local favourite song (a song's popularity in a region far above its standing at home).
3. The promoter who remembers you (a city or venue played years ago books you again; a recurring S4 person).
4. A festival replacement while nearby (on a trip within reach of a festival edition with a gap; offer window 1-2 days).
5. A tour extension (a trip going well; offer of extra dates in its region).
6. A local band connection (a fictional local band; later a shared bill or support).
7. A foreign radio champion (a regional station keeps playing the band; S4 recurring person).
8. A venue upgrade (an away date's demand far above capacity; offer to move it to a bigger venue in the same city).
9. First time overseas (milestone, once per career: the first gig in another road group).
10. A difficult market (a region where crowds and reactions stay low over several visits; news only).
11. An emotional homecoming (the first home gig after a long trip).
12. A festival cult moment (an exceptional festival set with a big crowd inflow).
13. Fans returning years later (a city revisited after years; fans from the first visit come back).
14. An overseas signature song (a song whose biggest following is abroad).

From events-ideas (geography and live), also hooks: a foreign festival invite based on local listening; a fan petition for a concert in an unvisited city (region pool fans, no city played); a small market with an intensely devoted following; uneven reception (a flop at home, big elsewhere); an overseas cover version; a homecoming offer; a headliner inviting you back; a fictional band you supported becoming big and inviting you on tour; a festival cancellation (setback, recoverable).

S5 provides:
- **Conditions:** played in region, first time in region or road group, on a trip near (city or festival, km), regional popularity of a song against home, region pool fans without a played city, a city not played for N years, support run quality, festival set quality and inflow, trip status.
- **Consequences:** offer an away gig, offer a support tour, offer a festival slot, add a date to a trip, move a booking to a bigger venue in the same city, add contacts in a region (through the existing exposure), record trip or festival history.

### Words and inbox
- Away gig reports mention the city and what it means ("your first time in Glasgow", "more people knew the songs than you expected").
- Messages only for real events: a trip confirmed (with the estimate), a permit needed, a trip's end with the summary, firsts (first gig abroad, first fans in a country, first sell-out abroad), festival application answers, festival invitations (through S4), a festival set's story, support tour moments, live standing words when they change band.
- Real artists are named, never their songs or albums until the S8 world catalogue exists; after that a line may mention a world-catalogue release. A line never puts a song from the player's catalogue next to the real artist who originally recorded it (on a support tour with a real headliner, the band may well play one of that artist's songs; the words don't connect the two). A Words test checks it against the song metadata's original artist.
- Many templates per event, built from career facts (cities, songs, the last visit). No AI wording, no "landed"/"land", no "the room": the Words banned-phrase test covers every new template.

### Designer breakdown
- Attendance abroad: fans by place, region pool share, travelling share, locals with region buzz and live standing, overlap fatigue.
- Listener region split per week: contacts per source per region, affinity and regional resonance terms.
- Live reputation: each gig's change at city, region and global level.
- Trip: every leg's travel rule, mode and cost; the planner's checks and estimate.
- Festival set: start crowd and its parts (capacity, slot fill, competing pull), awareness, inflow and outflow per song, new faces.
- Support set: headliner fill, arrival per song, own fans.

### CareerSim
- Road strategies in the `career` command, on top of the S2 and S3 ones:
  - **domestic:** home city plus the other cities of the home region;
  - **international cult:** a niche scene (metal, prog, folk) touring the regions where its scene is strong;
  - **support-tour led:** accept every support offer that fits and ask artists who fit (CareerSim generates offers with an S4 stub when the event engine isn't there);
  - **festival led:** apply to small festivals every summer and accept invitations;
  - plus the less optimised ones: a first tour that loses money, touring without releases, releases without touring.
- **Home cities:** the same strategies from London, Tel Aviv, Berlin, Glasgow, New York, Los Angeles and Nashville (whichever are home-eligible).
- **Checks:**
  - each strategy can succeed in some seeds and none dominates;
  - every home city gives a viable career, not an identical one, and none is a trap;
  - a first tour that loses money can pay back later (fans and standing abroad, later releases reaching them);
  - neighbouring cities are natural next steps (standing and fans spread in a region);
  - geography makes stories: a song's biggest region differs from home in some careers, an album finds a following in one country in some, and affinity and regional resonance never decide a career alone;
  - festivals and support tours reach new people without lifting the live-only ceiling by themselves (the ceiling still comes from exhausted exposure);
  - a home-only band gives the S2/S3 results unchanged;
  - player time: gigs played, manual songs, estimated hours, how often something interesting happens on the road.
- Reports outcome distributions, not only medians, with live stature, recording success and audience size reported separately.

## Testing Decisions

- Tests check behaviour through the `Career` facade, like S1-S3: commands in, state and messages out. No tests of private formulas.
- Prior art: the S1 suites (Audience, Booking, Resolution), S2 Records, S3 Albums and Words, and `BandCareer.Save.Tests/MigrationTests.cs` for the save migration.
- Key tests:
  - a band can be created in any home-eligible city and nowhere else; London is the default;
  - a version-1 London save migrates with the same home fans, exact totals for fans everywhere, bookings and history intact; a home-only career gives the same gig and release results as before;
  - every city file and regions.json load; venue ids are unique worldwide; every city's region exists; listener shares add up to 1 per scene; no two venues in a city share coordinates; a city is home-eligible exactly when it has a venue in every tier, whatever its scene gaps;
  - a "closed, historic" venue can be booked in the default world; an iconic venue never closes for good;
  - fees vary with a city's fee level and costs with its cost level, independently; money shows in the home currency at the fixed rate;
  - a venue abroad accepts or refuses on the band's draw there; a band with no fans and no listeners in a region is refused at a T2 there and accepted at a T1;
  - region pool fans come to a city gig by the city's share; fans who came move into the city's place; nobody is counted twice;
  - a release's new fans are placed where its listeners were; a campaign spreads by listener share and reach; radio in a region adds listeners there only;
  - the same seed gives the same affinity and regional resonance; a different seed gives different ones; a song can have a different biggest region from another song;
  - a strong show raises the city's standing most, the region's a little, the world's hardly; listeners alone never raise live standing; a nearer city gains more from a show than a farther one, and a region with high affinity more than one with low; three bad gigs in five in one region damage that region only; one bad gig never does; damage in two or more regions within a year lowers the global standing;
  - two gigs in nearby cities on consecutive nights tire the shared audience; the same set in two distant cities costs nothing;
  - travel days pass through Continue; there's no home booking or studio day while away; no tiredness term exists in reception;
  - a permit is needed inside its planning window and covers several dates;
  - the planner returns answers, conflicts, the return trip and an estimate without changing the state; confirming books every date or none;
  - the master set rotates rotating slots night by night, uses city sets, fits each venue's slot, keeps the 2-manual minimum; "same as last night" works; suggestions come from the region's popular songs and carry no score;
  - the tour summary names a surprising city, a standout song and where the audience grew, and shows fans by city and money against the estimate with no verdict;
  - a festival discovery stage at a huge festival gets a discovery-sized crowd; a competing headliner thins it; a strong set grows the crowd song by song; a poor one lets it drift;
  - applying works only for small festivals in the application window; an accepted application books a slot; the festival history keeps every appearance;
  - the lineup poster is the same for the same save and year, follows `bill`, bills only artists active in the save's roster that year, puts major acts above emerging ones, places the band in its slot, keeps where the band sat in the festival history, and never puts a real artist in a negative line;
  - in the default world an ended festival (by its `ended` year) still has editions;
  - support offers only name roster artists active that year;
  - no poster or road line names a real artist's song or album, or puts a song next to its original artist;
  - a festival's sceneMix and a city's scene audiences are the same in Year 1 and Year 10;
  - a support set is shorter, pays less, plays to the headliner's crowd and wins new faces;
  - asking to support: the odds fall as the stature gap grows; a yes becomes a support offer; after a no the same artist can't be asked until the cooldown ends.
- CareerSim is the balancing test. Its strategy and story counts go into a report for the vision side.

## Out of Scope

- The screens: route planner, tour summary, festival lineup and history, where your audience lives, home city choice, tour setlist builder (Windows tickets T119-T125).
- Labels and deals (after S5).
- Real visa rules, real prices, real exchange rates, hotels, flights and vehicles as choices, crew, merch on tour, per diems as a screen.
- Any tiredness, jet lag or illness mechanic.
- Arenas and venues over 5,000 (a T6), more cities beyond the 39 drafts plus London (data later; TOURING-NOTES Q15, Q16).
- An iconic-venues database across eras (later, per S5 Q4).
- Charts by country.
- Translating the game's words into other languages. A band's language never costs it audiences (S5 Q5), so there is no language mechanic.
- The S4 event engine itself, the real-artist data, the seeded active roster and career states, and its recurring people (S4).
- The era-inspired world option and other world options on the new-band screen (later). Musical trends (dropped; scene, festival and city tastes stay stable). Fictional artists for charts and competing releases (S8).
- Real artists' releases: the world catalogue, world releases and charts are S8. S5 names no real artist's song or album until then.
- Festivals the band organises or curates (an S4 event idea for later).

## Further Notes

- Every audience number stays people, not points: only people actually reached exist, only new people convert, and a person is one fan in one place.
- A band that never leaves home must play exactly as it does today. That's the safety net for every S5 rule.
- The 3D venue lookup (T37) works for every city because venue ids are unique; festival stages get looks by stage kind and size (T125).
- Every placeholder number is expected to change after the first CareerSim runs.

### TOURING-NOTES questions: answered or open

| # | Question | Status |
|---|---|---|
| 1 | Elsewhere fans by city | **Answered** (touring round 1: regional followings, audiences outside playable cities): fans live by place, release fans placed by region as they're won (variant c); existing elsewhere fans split once by the variant (a) formula in the migration. |
| 2 | Reach, language, touring raising reach | **Partly answered:** reach differs by region and by a modest geographic affinity; touring raises later reach through the fans it places there. Language: **answered** (S5 Q5), no penalty. |
| 3 | Unlocking cities | **Answered:** no city locks; draw decides. |
| 4 | Tours as a unit or free booking | **Answered:** both. One-off away gigs, player-routed tours, support tours, festival runs. |
| 5 | Money: currency and city scaling | **Answered:** home currency at a fixed rate per currency; costs and fees both vary by city, separately (S5 Q1, Q2). |
| 6 | A cap on a city's fans | **Answered** (12-15): never a fan cap; diminishing returns only. |
| 7 | Fatigue per city | **Answered:** from overlapping audiences. |
| 8 | Travel time and its effects | **Answered:** travel days pass through Continue; no tiredness penalty. |
| 9 | Support slots | **Answered:** support tours, offered through S4 events, and the player can ask (S5 Q7). |
| 10 | Festivals | **Answered:** in S5, with identity, stages, slots, lineups and history. |
| 11 | Starting city | **Answered:** chosen at band creation, London default, any city with a full ladder, Tel Aviv and US cities (New York, Los Angeles, Nashville...) included. A full ladder means venues at every size; scene gaps are character (S5 Q3). |
| 12 | Venue ids unique worldwide | **Decided here** (an implementation detail): unique worldwide; the validator checks. |
| 13 | Bad shows abroad | **Answered** (S5 Q6): a bad night hits its city, several bad shows the region (3-in-5 per region), a consistent pattern abroad the global standing. |
| 14 | Visas and paperwork | **Answered:** abstract: advance planning plus a permit cost covering several dates. |
| 15 | More cities | 39 drafts now (16 in Europe and Israel, 23 in the US). More stay **open**, not needed for S5 (expandable by data). |
| 16 | Over 5,000 / T6 | **Open**, not needed for S5 ("arenas come later"). |
| 17 | 3D venues for every city | **Answered** by the venue-looks decisions, given unique ids; festival stages added in T125. |
| (4) | Closed venues (tel-aviv.json `status`) | **Answered** (S5 Q4): bookable and wanted; iconic ones marked; S4 closures apply. |

### Answered (2026-12-15)
From DECISIONS "S5 open questions answered".
1. **Fees abroad:** fees and costs both vary by city, separately; fees don't follow costs (New York can pay well and still be hard to afford).
2. **Money display:** a fixed rate per currency, everything shown in the home currency.
3. **Home cities:** any city with venues at every size; scene gaps are character, and every home city offers a viable career, not an identical one.
4. **Closed venues:** bookable in the default world and actively wanted (the Astoria, the Marquee, CBGB, Max's Kansas City, Winterland, the Haçienda, Rothschild 12, The Block); one physical space listed once; an iconic-venues database later.
5. **Language:** no penalty.
6. **Bad shows abroad:** reputation spreads gradually: a bad night hits its city, several bad shows the region, a consistent pattern abroad the band-wide reputation; a bad night isn't a reputation for disappointing.
7. **Support tours:** the player can ask, even artists far above, at lower odds; acceptance from fit, relative stature, local draw, past relationships, availability and a little luck; a cooldown stops repeated asks.
8. **"Did the tour do what you hoped":** aims are optional and personal; the summary shows the facts and the player judges.
9. **The US as regions:** regions follow touring circuits and culture, not borders; the US has several (Northeast, South, Midwest, Mountain West, West Coast); spillover uses distance plus regional affinity.

### Still open
- **France's region.** S5 Q9 names Benelux as its own region but not France; the drafts put Paris with Amsterdam and Brussels in "Western Europe". Until decided, Paris keeps a "Western Europe" region of its own.
- **Region names vs the drafts.** The drafts have the UK and Ireland apart and "Nordics"; the ruling says Britain and Ireland, and Scandinavia. The spec follows the ruling; the data is aligned when it moves in (T100).
- **More cities and arenas** (TOURING-NOTES 15, 16): later, by data.
- **The festival drafts:** the north file and the US festivals don't exist yet, and the south file's shape differs from the spec's in a few fields (settled in T110).
