# Touring notes (draft for the design grilling)

Status: data and design notes only. Nothing here is loaded by the game, and nothing in the Sim or in `Assets/StreamingAssets/BandCareer/` was changed. **Every number in this note and in the draft city files is a placeholder** until the grilling and CareerSim settle it.

Roadmap context: DECISIONS.md "Roadmap ideas" (touring beyond London comes soon after albums; S2 keeps release fans per scene as "elsewhere"), S2 spec (15% London / 85% elsewhere, world size per scene), S1-rules §3 to §4.5 (city data, attendance, booking).

## 1. What is in this folder

- `cities/*.json`: 39 draft city files in the london.json format. Europe and Israel: Manchester, Glasgow, Bristol, Dublin, Paris, Berlin, Amsterdam, Brussels, Copenhagen, Stockholm, Barcelona, Madrid, Milan, Prague, Warsaw, Tel Aviv. United States (section 4b): New York, Los Angeles, Nashville, Chicago, Austin, Seattle, Boston, Philadelphia, Atlanta, San Francisco and Oakland, Portland, Detroit, Minneapolis, New Orleans, Washington DC, Denver, and the small cities Athens GA, Asbury Park, Memphis, Omaha, Louisville, Pittsburgh, Cleveland.
- `validate_cities.py`: checks every draft file and prints a ladder report. Run `python3 band-career/data-drafts/validate_cities.py` from the repo root.

### Format

Same fields as london.json (`format`, `id`, `name`, `currency`, `note`, `sceneAudience`, `venues` with `id`, `name`, `area`, `capacity`, `scenes`), plus four new top-level fields for travel and grouping:

| Field | Example | Use |
|---|---|---|
| `country` | `"DE"` | ISO code; visas, work permits, language later |
| `region` | `"Central Europe"` | groups for fan reach (section 3) and tour routing |
| `lat`, `lon` | `52.52, 13.405` | distances between cities (section 4) |
| `currencyCode` | `"EUR"` | conversion if fees are shown in local money |

Venues can also carry `status`: `"open"`, `"closed, historic"` (with a `closed` year) or `"unconfirmed"` (real, current status not confirmed). Tel Aviv and all the new US files use it. **Decision (Yaniv, 2026-12-15): historic closed venues are wanted in the default world and are bookable.** Each physical room is listed once: a room that changed its name is one entry under its current name (El Corazón in Seattle is the old Off Ramp Café; The Mil in Nashville is the old Mercy Lounge; Franklin Music Hall is the second Electric Factory building; HQ in Denver is the old 3 Kings Tavern), while a club that moved to a new building can have its old room as a separate historic entry (the 9:30 Club's first home at 930 F Street, the Masquerade's Excelsior Mill, the Checkerboard Lounge on 43rd Street). The validator checks status values and that every historic venue has a year.

london.json would need `country: "GB"`, `region: "UK"`, `lat: 51.5074`, `lon: -0.1278`, `currencyCode: "GBP"` when this goes live. Venues are sorted by capacity. Capacities stay at or under 5,000 so the five tiers in tuning.json still cover every venue.

### Venue counts and ladders

| City | Venues | T1 | T2 | T3 | T4 | T5 | Scene gaps (no venue with weight 0.2+ in that tier) |
|---|---|---|---|---|---|---|---|
| Manchester | 26 | 6 | 6 | 8 | 3 | 3 | folk T5 |
| Glasgow | 22 | 6 | 7 | 5 | 4 | 0 | none (tops out at T4) |
| Bristol | 18 | 5 | 6 | 3 | 4 | 0 | none (tops out at T4) |
| Dublin | 19 | 5 | 4 | 4 | 6 | 0 | none (tops out at T4) |
| Paris | 28 | 4 | 7 | 7 | 8 | 2 | none |
| Berlin | 28 | 5 | 7 | 9 | 4 | 3 | none |
| Amsterdam | 20 | 3 | 7 | 5 | 4 | 1 | pop T1; punk, metal, folk, prog T5 |
| Brussels | 18 | 5 | 5 | 4 | 4 | 0 | none (tops out at T4) |
| Copenhagen | 21 | 3 | 7 | 6 | 4 | 1 | pop T1; punk, folk, prog T5 |
| Stockholm | 19 | 4 | 3 | 6 | 5 | 1 | punk, folk, prog T5 |
| Barcelona | 21 | 3 | 6 | 6 | 5 | 1 | punk, folk, prog T5 |
| Madrid | 18 | 3 | 5 | 6 | 4 | 0 | none (tops out at T4) |
| Milan | 20 | 3 | 6 | 4 | 5 | 2 | prog T1; folk, prog T5 |
| Prague | 22 | 4 | 8 | 6 | 3 | 1 | punk, metal, folk T5 |
| Warsaw | 15 | 3 | 6 | 3 | 2 | 1 | pop T1; folk T4; punk, folk, prog T5 |
| New York | 28 | 6 | 7 | 7 | 4 | 4 | none |
| Los Angeles | 29 | 5 | 9 | 7 | 6 | 2 | folk, prog T5 |
| Tel Aviv | 21 | 5 | 7 | 5 | 3 | 1 | metal T2; punk T4; punk, folk, prog T5 |

(T1 up to 150, T2 up to 400, T3 up to 1,000, T4 up to 2,500, T5 up to 5,000.)

US cities added 2026-12-15, built to work as home cities (a full ladder from bar to 5,000 where the city has one). "Hist." counts closed historic venues, "Unconf." counts status "unconfirmed". New York and Los Angeles are in the table above and have no `status` fields yet.

| City | Venues | T1 | T2 | T3 | T4 | T5 | Hist. | Unconf. | Scene gaps (no venue with weight 0.2+ in that tier) |
|---|---|---|---|---|---|---|---|---|---|
| Nashville | 20 | 7 | 4 | 3 | 5 | 1 | 0 | 0 | pop, metal, prog T2; metal, prog T3; punk, prog T4; rock, indie, punk, metal, prog T5 |
| Chicago | 27 | 3 | 11 | 6 | 4 | 3 | 3 | 0 | pop, metal T1; folk, prog T4; punk T5 |
| Austin | 21 | 4 | 6 | 5 | 5 | 1 | 3 | 0 | pop, metal T1; metal, prog T3; indie, punk, metal, prog T5 |
| Seattle | 21 | 3 | 10 | 4 | 3 | 1 | 1 | 1 | pop T1; prog T3; punk T4; folk, punk, metal, prog T5 |
| Boston | 20 | 6 | 3 | 4 | 4 | 3 | 3 | 0 | pop T1; pop, folk, prog T2; prog T3; prog T5 |
| Philadelphia | 18 | 3 | 4 | 5 | 3 | 3 | 3 | 1 | pop, rock, folk T1; metal, prog T2; folk, prog T4; indie T5 |
| Atlanta | 18 | 2 | 6 | 4 | 4 | 2 | 1 | 0 | pop, prog T1; prog T2; folk, prog T3; punk, prog T4; indie, punk, prog T5 |
| San Francisco and Oakland | 25 | 3 | 6 | 8 | 4 | 4 | 3 | 0 | pop, prog T1; metal T2; folk T4; metal T5 |
| Portland | 17 | 4 | 5 | 5 | 2 | 1 | 1 | 1 | pop, indie T1; metal T2; folk, prog T4; rock, indie, punk, metal T5 |
| Detroit | 16 | 4 | 3 | 3 | 4 | 2 | 2 | 0 | pop, indie, folk T1; folk T2; folk, prog T3; folk, prog T4; punk, prog T5 |
| Minneapolis | 17 | 3 | 5 | 5 | 2 | 2 | 2 | 2 | pop, prog T1; folk, metal T2; punk T3; metal, prog T4; folk, metal T5 |
| New Orleans | 19 | 5 | 5 | 5 | 3 | 1 | 0 | 0 | pop, rock, metal T1; punk T4; indie, punk, metal, prog T5 |
| Washington DC | 20 | 5 | 4 | 4 | 5 | 2 | 2 | 0 | pop, metal T1; metal, prog T2; pop, prog T3; punk, metal, prog T5 |
| Denver | 19 | 2 | 7 | 3 | 5 | 2 | 1 | 2 | pop, indie, metal, prog T1; pop T2; prog T4; punk, prog T5 |
| Athens GA | 9 | 2 | 2 | 3 | 2 | 0 | 0 | 2 | pop, rock, metal T1; pop, metal, prog T2; metal T3; indie, punk, metal T4 |
| Asbury Park | 9 | 1 | 3 | 2 | 1 | 2 | 1 | 1 | pop, indie, punk, metal, prog T1; folk, metal, prog T2; pop, folk, metal, prog T3; indie, punk, metal, prog T4; indie, folk, metal, prog T5 |
| Memphis | 10 | 1 | 6 | 0 | 2 | 1 | 1 | 1 | pop, rock, metal, prog T1; prog T2; pop, rock, indie, folk, punk, metal, prog T3; indie, punk, prog T4; pop, punk, metal, prog T5 |
| Omaha | 9 | 2 | 2 | 1 | 2 | 2 | 0 | 1 | pop, rock, metal, prog T1; folk, prog T2; pop, punk, metal, prog T3; indie T4; punk, metal, prog T5 |
| Louisville | 8 | 1 | 2 | 2 | 2 | 1 | 1 | 1 | pop, indie, metal, prog T1; pop, folk, metal, prog T2; pop, folk, prog T3; punk, metal, prog T4; indie, punk, metal, prog T5 |
| Pittsburgh | 11 | 4 | 1 | 3 | 2 | 1 | 1 | 1 | metal, prog T1; rock, folk, metal, prog T2; pop, prog T3; folk, punk, prog T4; rock, indie, punk, metal T5 |
| Cleveland | 11 | 3 | 3 | 1 | 2 | 2 | 0 | 0 | pop, folk, metal T1; pop T2; pop, punk, metal, prog T3; indie, folk, punk, prog T4; indie, punk, prog T5 |

How to read the US gaps:
- **The big cities have a full ladder for their signature scenes.** Nashville folk and rock up to T4 (its T5 is the Opry House, folk and pop), Chicago punk and indie (and blues, see below), Austin everything up to T4, Seattle indie, rock and metal to T4, Boston punk and folk, Philadelphia indie and punk, Atlanta metal and pop, San Francisco punk and rock, Portland indie and punk to T4, Detroit rock and punk to T4, Minneapolis indie and rock, New Orleans prog (jazz) and folk (brass, zydeco, roots) to T4, DC punk to T4, Denver rock and folk. A band in those scenes can start at a bar and climb without leaving home.
- **T5 gaps are the same story as Europe:** the 2,500 to 5,000 halls are generalist rock and pop rooms, and the next step is an arena or an amphitheatre over 5,000.
- **Real holes worth knowing:** Nashville has almost nothing for metal above a dive bar; Memphis has no room between Growlers (400) and Minglewood Hall (1,300) until Live Nation's Satellite Music Hall (1,300, Crosstown, opening late 2026) is confirmed; Pittsburgh has one T2 room; Asbury Park's only T1 is the historic Upstage Club, so a new Asbury band starts at The Saint or the Wonder Bar; the small cities are gappy by nature, and that is part of their character (a punk band from Asbury Park plays the Wonder Bar and Asbury Lanes, then has to go to New York).
- **pop T1 gaps** are everywhere, as in Europe: pop acts start at T2 or play the rock and indie bars.

How the US scene mixes treat genres outside our seven: **jazz is prog** (as Smalls and The Baked Potato are), **blues is folk plus rock** (Rosa's, Kingston Mines, Buddy Guy's, B.B. King's), **country, bluegrass and Americana are folk** with some rock (the Bluebird, the Station Inn, Robert's Western World, the Broken Spoke), **soul, R&B and hip hop rooms lean pop** (the Howard Theatre, Echostage, Republic NOLA), and **brass bands and zydeco are folk and prog** (Le Bon Temps Roulé, Rock 'n' Bowl).

Winterland in San Francisco held about 5,400; it is listed at 5,000 so it fits T5 until a T6 exists (question 16).

Most gaps are real and at the top: in most cities the one or two 2,500 to 5,000 venues are generalist rock and pop halls, and the next step up is an arena. That matches the game: a folk or prog act's top is a concert hall at T4. The T1 gaps (pop in Amsterdam, Copenhagen, Warsaw; prog in Milan) mean a band starting there would begin at a T2 venue, which needs a forecast. Glasgow, Bristol, Dublin, Brussels and Madrid have no T5 venue under 5,000 in the data (Glasgow's next step is the OVO Hydro, Brussels' is Forest National, Dublin's is 3Arena).

Like the London metal fix, each city has small dedicated metal and punk venues where they exist (for example The Gryphon in Bristol, Ivory Blacks in Glasgow, Le Klub in Paris, Saint Vitus in New York, Slaughter Club and Legend Club in Milan, Klub 007 Strahov in Prague, VooDoo Club in Warsaw, Pub Anchor in Stockholm, Mayhem in Copenhagen), and folk and prog get their pub-sized venues too (The Cobblestone, Zimmer 16, The Baked Potato, Smalls, Glenn Miller Café, Reduta).

Left out on purpose: venues over 5,000 (US: Red Rocks 9,525, Ascend Amphitheater, the Greek Theatre Berkeley, Fox Theatre Detroit 5,048, The Anthem 6,000, Bill Graham Civic Auditorium, Wolf Trap, the Salt Shed's outdoor lawn, all arenas; Zénith Paris 6,300, AFAS Live 6,000, Forest National, Greek Theatre 5,900, Radio City, all arenas, including Tel Aviv's Menora Mivtachim Arena and the 3,500-seat Shlomo Group Arena, plus Expo Tel Aviv's pavilions and Live Park in Rishon LeZion), O2 ABC Glasgow (closed since the 2018 fire), Debaser in Stockholm (closed).

## 2. sceneAudience: how the numbers were made

Placeholder formula, scaled from London (metro about 14 million, total about 352,000 scene gig-goers):

`sceneAudience[c][s] = London[s] x (metro[c] / 14m) x gigGoing[c] x strength[c][s]`, rounded to 500 (1,000 above 20,000).

- `gigGoing`: 1.0 for UK, Ireland, Berlin, Amsterdam, the Nordics; 0.9 Brussels, New York, LA, Tel Aviv; 0.85 Prague; 0.8 Paris, Spain; 0.75 Milan, Warsaw.
- `strength` per scene, relative to London's mix. The calls made: Glasgow and Manchester indie strong, Glasgow and Dublin folk strong, Bristol punk and folk strong, Berlin punk and indie strong (its electronic scene is out of our seven), Stockholm metal very strong (1.8) and pop and prog strong, Copenhagen and Warsaw and Prague metal strong, Amsterdam and Milan prog strong, Paris, Madrid and LA pop heavy, New York indie and punk strong, Tel Aviv indie strong (1.3; its electronic club culture is out of our seven, so clubs like Kuli Alma and The Block are split indie and pop), prog strong (1.2, its jazz scene), pop and folk a little strong (1.1), metal 0.9, punk 0.8.
- **US cities (added 2026-12-15).** Same formula, US metro areas (metropolitan statistical area, millions) and the factors below. `gigGoing` is 0.9 by default as for New York and LA; it goes up for live-music towns and college towns and down for car-bound sprawl with a smaller club circuit. Strengths are relative to London's mix.

| City | Metro (m) | gigGoing | indie | rock | pop | punk | metal | folk | prog | Why |
|---|---|---|---|---|---|---|---|---|---|---|
| Nashville | 2.1 | 1.0 | 0.9 | 1.3 | 1.1 | 0.6 | 0.7 | 2.5 | 0.8 | country, Americana and songwriter rooms are folk |
| Chicago | 9.4 | 0.95 | 1.2 | 1.1 | 1.0 | 1.4 | 1.0 | 1.0 | 1.3 | punk and indie city; blues (folk and rock) and jazz (prog) |
| Austin | 2.5 | 1.05 | 1.3 | 1.3 | 0.9 | 1.2 | 1.1 | 1.5 | 1.0 | "live music capital": strong across the board |
| Seattle | 4.1 | 0.95 | 1.4 | 1.3 | 0.8 | 1.2 | 1.4 | 1.0 | 0.9 | grunge, indie, metal |
| Boston | 4.9 | 0.95 | 1.2 | 1.1 | 0.9 | 1.3 | 1.0 | 1.3 | 1.1 | college town: hardcore, folk (Passim), Berklee jazz |
| Philadelphia | 6.3 | 0.85 | 1.2 | 1.1 | 1.0 | 1.2 | 0.9 | 1.1 | 1.0 | indie and punk |
| Atlanta | 6.3 | 0.85 | 1.0 | 0.9 | 1.3 | 0.9 | 1.2 | 0.8 | 0.8 | hip hop and R&B sit in pop; Mastodon-era metal |
| San Francisco and Oakland | 4.6 | 0.9 | 1.2 | 1.1 | 1.0 | 1.3 | 1.2 | 1.0 | 1.1 | Gilman punk, Bay Area thrash, psychedelic rock, SFJAZZ |
| Portland | 2.5 | 1.0 | 1.5 | 1.1 | 0.8 | 1.3 | 1.1 | 1.3 | 0.8 | indie and punk, folk |
| Detroit | 4.3 | 0.85 | 1.0 | 1.4 | 0.9 | 1.3 | 1.0 | 0.7 | 1.0 | garage rock and punk (MC5, Stooges, White Stripes) |
| Minneapolis | 3.7 | 1.0 | 1.4 | 1.3 | 1.0 | 1.3 | 0.9 | 1.1 | 0.8 | Replacements, Hüsker Dü, Prince |
| New Orleans | 1.0 | 1.1 | 0.8 | 1.0 | 0.9 | 0.9 | 1.3 | 1.8 | 3.0 | jazz is prog, brass and roots are folk; sludge metal |
| Washington DC | 6.4 | 0.9 | 1.1 | 1.0 | 1.0 | 1.8 | 0.9 | 1.0 | 1.0 | Dischord hardcore |
| Denver | 3.0 | 1.0 | 1.1 | 1.2 | 0.9 | 1.0 | 1.1 | 1.3 | 1.1 | rock, bluegrass, jam bands |
| Athens GA | 0.22 | 1.3 | 2.2 | 1.6 | 0.8 | 1.3 | 0.8 | 1.4 | 0.8 | college town; R.E.M., the B-52's, Elephant 6 |
| Asbury Park | 0.65 (Monmouth County) | 1.1 | 1.0 | 2.2 | 0.9 | 1.4 | 0.9 | 1.0 | 0.6 | Springsteen and the Jersey Shore sound; shore punk |
| Memphis | 1.3 | 0.85 | 0.9 | 1.2 | 1.1 | 1.0 | 0.8 | 1.6 | 0.9 | blues, soul, rockabilly; Goner garage punk |
| Omaha | 1.0 | 0.9 | 1.7 | 1.0 | 0.8 | 1.0 | 0.9 | 1.1 | 0.7 | Saddle Creek indie |
| Louisville | 1.4 | 0.9 | 1.2 | 1.1 | 0.8 | 1.2 | 1.0 | 1.4 | 1.1 | post-hardcore and math rock (Slint), bluegrass |
| Pittsburgh | 2.4 | 0.85 | 1.0 | 1.2 | 0.9 | 1.1 | 1.1 | 0.9 | 0.9 | rock and heavy |
| Cleveland | 2.2 | 0.85 | 0.9 | 1.4 | 0.9 | 1.3 | 1.1 | 0.8 | 0.8 | rock and proto-punk (Pere Ubu, Dead Boys) |

  The small cities come out tiny (Athens GA about 500 to 2,500 per scene), which is right: they are towns where a band can start and get known, not places to stay big.
- Metro sizes used (millions): Manchester 2.8, Glasgow 1.8, Bristol 1.0, Dublin 1.5, Paris 12, Berlin 4.5, Amsterdam 2.5, Brussels 2.1, Copenhagen 2.1, Stockholm 2.4, Barcelona 5.6, Madrid 6.8, Milan 4.3, Prague 2.7, Warsaw 3.1, New York 20, LA 13, Tel Aviv 4.4 (Gush Dan).

These set diminishing returns per city exactly as London's do (S1-rules §4.4). The open question is whether they should also cap a city's fans (section 6).

## 3. Spreading the elsewhere fans across cities

S2 keeps `elsewhere[s]` (devoted and casual) as one pool per scene. A tour needs to know how many of them live in, say, Berlin.

**Proposal (placeholder):** don't store a location for each fan. Work out a city's share when it's needed:

`share(c, s) = modelled x sceneAudience[c][s] x reach[region(c)] / sum over all draft cities of (sceneAudience x reach)`

`elsewhereIn(c, s) = elsewhere[s] x share(c, s)`

- `modelled` (0.4): the part of the elsewhere pool that lives in a city we model. The rest live in towns we don't have; they still listen, stream and buy, they just can't come to a gig.
- `reach` by region, for a London band (how far releases travel without touring): UK 1.0, Ireland 0.8, Western Europe and Nordics 0.5, Central and Southern Europe 0.35, North America 0.3, Eastern Mediterranean (Tel Aviv) 0.25. Tel Aviv's row is not in the table below yet. The US files now use finer regions (US Northeast, US South, US Midwest, US Mountain West, US West Coast; new-york.json and los-angeles.json were moved from "North America" to US Northeast and US West Coast; DC and Pittsburgh are grouped with the Northeast for I-95 and Pennsylvania routing). For a London band they all take the North America value. The 21 US cities added on 2026-12-15 are not in the table below yet. For a US home band, a placeholder reach: home region 0.8, the rest of the US 0.6, UK and Ireland 0.3, the rest of Europe 0.25, Tel Aviv 0.15.
- London is left out of the sum: London fans are tracked on their own.

What it gives, per 1,000 elsewhere fans in a scene (placeholder numbers):

| City | indie | rock | pop | punk | metal | folk | prog |
|---|---|---|---|---|---|---|---|
| Manchester | 46 | 43 | 31 | 39 | 35 | 45 | 34 |
| Bristol | 15 | 12 | 10 | 18 | 15 | 23 | 17 |
| Glasgow | 34 | 28 | 20 | 28 | 25 | 40 | 17 |
| Dublin | 18 | 17 | 15 | 11 | 12 | 32 | 14 |
| Paris | 44 | 49 | 58 | 42 | 48 | 40 | 55 |
| Brussels | 11 | 12 | 11 | 9 | 11 | 9 | 13 |
| Amsterdam | 16 | 16 | 17 | 12 | 15 | 11 | 26 |
| Berlin | 23 | 18 | 15 | 32 | 19 | 16 | 24 |
| Copenhagen | 15 | 13 | 14 | 12 | 19 | 14 | 17 |
| Stockholm | 15 | 15 | 19 | 14 | 28 | 14 | 26 |
| Prague | 8 | 12 | 8 | 11 | 13 | 12 | 9 |
| Warsaw | 7 | 11 | 9 | 9 | 14 | 8 | 12 |
| Milan | 9 | 13 | 15 | 10 | 14 | 8 | 21 |
| Barcelona | 18 | 16 | 19 | 17 | 16 | 12 | 15 |
| Madrid | 17 | 22 | 25 | 17 | 21 | 16 | 15 |
| New York | 68 | 55 | 65 | 68 | 47 | 61 | 56 |
| Los Angeles | 36 | 45 | 51 | 49 | 48 | 39 | 31 |

Read it like this: a metal band with 3,000 elsewhere metal fans has about 84 in Stockholm and 57 in Berlin before it has ever played there. With S1's `pDevoted`/`pCasual`, that's a T1 or small T2 show in most cities, and a first tour feels like starting again with a head start, which seems right.

Once a band plays a city, fans won at those gigs become that city's own fans (like London gig fans today), stored per city. The elsewhere share is only the starting audience a release built.

Variants for the grilling: (a) the formula above, always recomputed; (b) the first time you book a city, its share moves out of the pool into the city's own fans and is stored from then on; (c) releases split fans into regions at the time they're won (a release that got radio in Sweden puts fans in Stockholm). (c) is the most alive and fits "radio stations with memory" later, but needs S2's release code to know where a spark happened.

## 4. Travel between cities (placeholders)

Coordinates are in each city file; distance is great-circle km. Road distance = 1.25 x that.

**Days (placeholder rules):**
- Up to 500 km road: drive and play the same day.
- 500 to 900 km: same day, but it counts as a long drive (a tiredness hit on the night, if tiredness exists).
- Over 900 km: one travel day with no gig.
- Sea crossing (London to the continent, Britain to Dublin): ferry or tunnel, adds half a day and a fixed fare.
- Transatlantic: fly; 2 days out, 2 back; New York to LA is a flight (1 day) or 3 days by road.

**Costs (placeholder, £):** van and fuel £150 a day plus £0.25 per road km; hotel £60 per person per night (×0.7 Central Europe, ×1.3 Nordics, ×1.5 New York and LA); per diems £25 per person per day; Channel or Irish Sea crossing £250; flights £300 per person in Europe, £600 transatlantic; backline hire £300 a day when flying.

Distances from London (km, straight line): Bristol 170, Manchester 262, Brussels 321, Paris 344, Amsterdam 358, Dublin 463, Glasgow 555, Berlin 932, Copenhagen 956, Milan 959, Prague 1,034, Barcelona 1,139, Madrid 1,263, Stockholm 1,433, Warsaw 1,449, Tel Aviv 3,556, New York 5,570, LA 8,756.

Example runs (straight-line legs, km):
- UK and Ireland: London 170 Bristol 227 Manchester 295 Glasgow 308 Dublin (sea). Five gigs in five or six days.
- Northern Europe: London 344 Paris 264 Brussels 173 Amsterdam 576 Berlin 355 Copenhagen 522 Stockholm. Amsterdam to Berlin is about 720 km by road (long drive); Copenhagen to Stockholm about 650.
- Central: Berlin 281 Prague 517 Warsaw.
- South: Paris 831 Barcelona 505 Madrid (Paris to Barcelona needs a travel day).

**Tel Aviv.** Fly only: there is no usable road route from Europe. Flights into Ben Gurion take about 5 hours from London, 4.5 from Paris, 4 from Berlin, 3.5 from Milan or Prague and 2 from Athens (straight line: Berlin 2,850 km, Warsaw 2,500, Milan 2,650). Placeholder rules: one travel day each way, flights £300 per person like the rest of Europe, backline hire £300 a day, hotel ×1.3 (Tel Aviv is dear). The weekend is Friday and Saturday: the big gig nights are Thursday, Friday night (late, after Friday dinner) and Saturday night after Shabbat ends; Sunday is a working day. Friday daytime is quiet, with shops shutting by mid-afternoon, and from Friday evening to Saturday evening most buses and trains stop, so gear moves by van or taxi. Shows start late (doors 21:00 to 22:00). Money is the shekel (₪, ILS), about 4.5 to a pound as a placeholder. Two booking notes: the Zappa chain plans to close on Saturdays from 2027, and Zappa's Tel Aviv club may move out of Midtown. tel-aviv.json is the first draft with a per-venue `status` field ("open", "closed, historic" with a `closed` year, or "unconfirmed"): Yaniv asked for the venues that made the scene, open or not, so Rothschild 12, HaPasaz and The Block are in. Barby is listed at its current Jaffa Port home (since January 2024); its old Kibbutz Galuyot hall closed on 31 December 2023 and is not a separate entry. Closed venues: decided 2026-12-15, they are bookable in the default world (section 1, Format).

## 4b. The United States (placeholders)

**A US band's home works exactly as London does.** Any US city file can be the home city: its fans are the home fans, its sceneAudience sets diminishing returns, its venues are the home ladder, and everything else is "elsewhere" spread by reach (section 3). A Nashville band's first gig is a T1 bar in Nashville; London is just another far-away city it can fly to.

**Money:** US dollars ($, USD). Placeholder conversion for anything still costed in pounds: $1.25 to £1. Fees and gig costs stay by tier as in tuning.json, shown in dollars.

**Distances.** The US is big. Coordinates are in the files; road distance is about 1.2 x straight line on the interstates. Straight-line legs (km): New York 55 Asbury Park; New York 130 Philadelphia 198 Washington DC; New York 306 Boston; DC 305 Pittsburgh 185 Cleveland 145 Detroit 381 Chicago 571 Minneapolis; Chicago 433 Louisville 249 Nashville 316 Memphis 578 New Orleans 739 Austin; Nashville 346 Atlanta 98 Athens GA; Chicago 694 Omaha 784 Denver; Seattle 234 Portland 861 San Francisco 559 Los Angeles. The long gaps: New York to Chicago 1,144, New York to Nashville 1,221, Denver to Austin 1,242, Denver to LA 1,336, Chicago to Denver 1,478, Denver to Seattle 1,641, Chicago to Seattle 2,789, New York to LA 3,936. From London: New York 5,570, Chicago 6,353, Nashville 6,736, Seattle 7,700, Austin 7,910, LA 8,756.

**Drive or fly (placeholder rules):**
- Same day-count rules as Europe (up to 500 km road: drive and play; 500 to 900: long drive; over 900: a travel day). US bands are used to this: six to eight hours in the van between gigs is a normal touring day.
- Over 1,500 km straight line (coast to coast, the Midwest to the Pacific Northwest, Denver to anywhere but Omaha): fly with one travel day, or drive with two travel days. A van band would usually drive and route through the cities in between.
- No sea crossings and no border inside the US. Flying in from the UK or Europe: as transatlantic in section 4 (2 days out, 2 back), plus the US work permit cost (question 14).

**Van-tour culture.** The classic first US tour is a van, a trailer for the gear, four people and a loop of clubs booked by the band or a small agent: the East Coast run (Boston, New York, Philadelphia, DC), the Midwest run (Pittsburgh, Cleveland, Detroit, Chicago, Minneapolis), the South (Louisville, Nashville, Memphis, New Orleans, Austin, Atlanta, Athens) and the West Coast run (Seattle, Portland, San Francisco, LA). Clubs pay a guarantee or a door split, and some offer a floor or a band house to sleep on. All-ages shows (924 Gilman, the Vera Project, the Fireside Bowl) are a big part of punk and indie, while bar shows are 21+. Shows start around 20:00 to 21:00 on weeknights; Friday and Saturday are the big nights. Austin's SXSW (March) is the US showcase week, a natural festival hook.

**Costs (placeholder, $):** van rental and fuel $200 a day plus $0.20 per road km; motel $100 per room per night (two people a room; x1.5 New York, San Francisco, Boston, DC; x0.8 the small cities); per diems $30 per person per day; domestic flight $250 per person; transatlantic flight $750 per person; backline hire $350 a day when flying.

Example runs (straight-line legs, km):
- East Coast: Boston 306 New York 130 Philadelphia 198 DC, with an Asbury Park night 55 km from New York. Four or five gigs in five days.
- Midwest: Pittsburgh 185 Cleveland 145 Detroit 381 Chicago 571 Minneapolis (a long drive at the end).
- South: Louisville 249 Nashville 316 Memphis 578 New Orleans 739 Austin; Nashville 346 Atlanta 98 Athens.
- West Coast: Seattle 234 Portland 861 San Francisco (travel day or long drive) 559 LA.

## 5. A tour in data terms

A tour is a named run of dated legs across cities, booked as a unit before it starts.

```json
{
  "id": "tour-1",
  "name": "First European run",
  "status": "booking",
  "start": "Y2-03-02",
  "vehicle": "van",
  "crew": 1,
  "legs": [
    { "date": "Y2-03-02", "kind": "gig",    "city": "paris",     "venue": "la-maroquinerie" },
    { "date": "Y2-03-03", "kind": "gig",    "city": "brussels",  "venue": "botanique-rotonde" },
    { "date": "Y2-03-04", "kind": "gig",    "city": "amsterdam", "venue": "paradiso-small-hall" },
    { "date": "Y2-03-05", "kind": "travel", "from": "amsterdam", "to": "berlin" },
    { "date": "Y2-03-06", "kind": "gig",    "city": "berlin",    "venue": "privatclub" },
    { "date": "Y2-03-07", "kind": "off",    "city": "berlin" }
  ]
}
```

- **Gig legs** are normal gigs (S1 §4.3 to §4.7) with the city's fans, its sceneAudience and its venues. Each gig's attendance, fee and fans are worked out as now, only per city.
- **Travel and off legs** cost money and days, never fans.
- **Routing:** each leg's city must be reachable from the previous one under section 4's rules. The booking screen could suggest an order (nearest next city) and warn about long drives.
- **Booking:** each gig still goes through venue acceptance (S1 §4.5), with the forecast using that city's fans plus its elsewhere share. Lead days abroad are probably longer (a tour is booked one to three months out).
- **While on tour** you can't play London, and London fan fatigue keeps counting days since your last London gig.
- **Tour totals** for the inbox and a tour page: gigs, attendance, sell-outs, money in and out, fans won per city.

## 6. Questions the grilling needs to settle

Status 2026-12-15: marked against DECISIONS.md; the full table and the open ones are in `specs/S5-the-road.md` ("TOURING-NOTES questions" and "For Yaniv").

1. **Elsewhere fans by city:** computed share (3a), moved into the city on first booking (3b), or regional from the start (3c)? *Status: **Answered** (DECISIONS touring round 1): regional from the start (3c); existing elsewhere fans split once by 3a in the migration.*
2. **Reach:** does a London band's release reach Europe and the US at those placeholder strengths? Does language matter (English-language bands in Paris or Madrid)? Should touring a region raise its reach for later releases? *Status: **Partly answered:** reach by region plus a modest geographic affinity; touring raises later reach through fans placed there. Language **open**.*
3. **Unlocking cities:** are all cities open from day one, or unlocked by elsewhere fans, an album, an agent or a label? UK cities first, then Europe, then the US? *Status: **Answered:** no city locks; draw decides.*
4. **Tours as a unit, or free booking anywhere?** Can a band book one gig in Manchester on a Saturday and come home, or only whole tours? *Status: **Answered:** both: one-off away gigs and tours (plus support tours and festival runs).*
5. **Money:** show fees in local currency (€, kr, zł, Kč, $) or keep everything in £? Should fees and costs scale by city (Stockholm dearer, Warsaw cheaper) or stay by tier? *Status: **Answered:** home currency; costs vary by city. Whether fees vary by city **open**.*
6. **sceneAudience per city:** only diminishing returns, as in London, or also a cap on a city's fans? *Status: **Answered** (12-15): never a fan cap; diminishing returns only.*
7. **Fatigue:** per city (playing Berlin twice in a month tires Berlin, not Paris)? London's mild fatigue rules assume one city. *Status: **Answered:** fatigue from overlapping audiences.*
8. **Travel time:** does Continue run through travel days, and do long drives or jet lag cost anything on the night (execution, mastery) or only money? *Status: **Answered:** Continue passes travel days; no tiredness penalty.*
9. **Support slots:** opening for a bigger band in a new city as the way in (ties to "an offer to open for a real band" in the random events idea)? *Status: **Answered:** support tours, offered through S4 events.*
10. **Festivals:** separate from tours, later? Summer festivals are the other main way bands reach new cities. *Status: **Answered:** festivals are part of S5.*
11. **Starting city:** DECISIONS.md says the player will later choose a starting city. If so, "London / elsewhere" becomes "home / elsewhere" and these files are the choice list. Which cities can be a start? *Status: **Answered:** chosen at creation, London default, any city with a full ladder (Tel Aviv, US cities included). What "full ladder" means **open**.*
12. **Venue ids:** unique across the whole world (as the drafts are now, checked against london.json too), or only within a city? *Status: **Decided in the S5 spec:** unique worldwide.*
13. **Bad shows abroad:** does live reputation (S1 3-in-5 rule) work per city or across the whole band? *Status: **Answered in principle** (three reputation levels); the per-region 3-in-5 mapping is **open** for confirmation.*
14. **Visas and paperwork:** US work visas, post-Brexit carnets for EU touring. Flavour and cost, or leave out? *Status: **Answered:** abstract planning ahead plus a permit cost covering several dates.*
15. **More cities:** Helsinki, Oslo, Gothenburg, Hamburg, Cologne, Vienna, Lisbon, Toronto, Tokyo, Melbourne? (21 US cities added 2026-12-15, Chicago among them.) Smaller UK cities (Leeds, Birmingham, Brighton, Nottingham)? *Status: **Open**, not needed for S5.*
16. **Over 5,000:** a T6 for arenas and Zénith-size halls when bands get that big? (Winterland, about 5,400, is listed at 5,000 until then.) *Status: **Open**, not needed for S5.*
17. **3D venues (T37):** the same "named venue, then tier + main scene" lookup should work for every city as long as venue ids are unique. *Status: **Answered** by the venue-looks decisions, given unique ids (S5 T125 adds festival stages).*

## 7. Sources and confidence

Capacities and what each venue books come from the venues' official websites and their Wikipedia articles as I know them (for example Ancienne Belgique, Paradiso, Melkweg, Vega, Barrowland Ballroom, King Tut's, Vicar Street, Le Bataclan, L'Olympia, La Cigale, Columbiahalle, Tempodrom, SO36, Razzmatazz, La Riviera, Alcatraz, Fabrique, Lucerna, Forum Karlín, Progresja, Stodoła, Torwar, Bowery Ballroom, Brooklyn Steel, Terminal 5, Beacon Theatre, Hammerstein Ballroom, The Troubadour, Whisky a Go Go, The Wiltern, Hollywood Palladium). Figures are rounded standing capacities; halls and theatres use seated capacity. They were not all fetched live in this pass. Spot checks done online on 2026-12-15:

- K.B. Hallen (Copenhagen): about 4,500 for concerts, rebuilt and reopened December 2018 (Wikipedia, kbhallen.dk).
- Annexet (Stockholm): about 3,400 standing (Wikipedia); still booking concerts in 2026 (Songkick, Stereoboard).
- Fibber Magees (Dublin): rock and metal venue since 1979, gigs listed through 2025 and 2026 (Concert Archives, ma.to).
- VooDoo Club (Warsaw): active metal venue, shows listed into 2027 (ebilet.pl, last.fm, Shazam).
- Stockholm small metal venues: deathdoom.com's Stockholm metal guides (Pub Anchor, Fryshuset, Slaktkyrkan, Hus 7, Nalen and Nalen Klubb). A "Kraken" metal bar could not be confirmed, so it was left out.
- Tel Aviv (checked online 2026-12-15): Hangar 11 up to 3,500 (Hebrew Wikipedia; 3,000 in its body text). Heichal HaTarbut 2,412 seats (Wikipedia). Smolarz Auditorium 1,200 seats (Tel Aviv University). UpTown 900 standing / 500 seated, opened July 2026 (Maariv, Time Out). Zappa Midtown planned at 1,700 standing / 600 seated over two halls (2019 report); Midtown closure and Saturday closing reported late November 2026 (Globes via Kikar HaShabbat, ice.co.il). Gagarin up to about 1,000 (Atly; Viberate 500 to 1,200), metal and hardcore shows (45worlds, Never Forget Festival 2025). Reading 3 about 980 m² (Time Out), shows into December 2026 (Songkick). Barby moved to Jaffa Port in January 2024 (Hebrew Wikipedia, Time Out), shows into 2027 (Songkick). Levontin 7 turned 20 in July 2026 (Time Out). Shablul Jazz now on Carlebach St (Maariv listings, 2026). The Block closed August 2022 (Mixmag, Time Out). Rothschild 12 closed 2019 for a hotel (Time Out). HaPasaz closed August 2019 (Time Out Tel Aviv). Time Out Tel Aviv's 2018 punk piece names Levontin 7 as the punk scene's main venue.

- United States (checked online 2026-12-15, mostly Songkick and venue listings for status, local news for closures): Cannery Hall in Nashville reopened January 2024, Mainstage 1,275 and The Mil 625 (Nashville Scene, WTVF). DRKMTTR has shows through 2026 (Songkick). The End raised rent money in January 2026 and stayed open (Axios, WSMV). Great Scott (Boston) closed 2020; a reopening at about 300 is planned in Allston (Boston.com, WBUR), so it is historic until it opens. World Cafe Live (Philadelphia) closed 31 October 2026 (Inquirer). The Star Community Bar (Atlanta) passes to Red Light Café on 31 December 2026 (AJC); still listed as open. Bottom of the Hill (San Francisco) was due to close at the end of 2026 and was bought by a new owner (Axios, KQED); listed as open. Thee Parkside closed July 2026 and Eli's Mile High Club announced its closing in September 2026 (KTVU), so neither is used. Mabuhay Gardens reopened in 2025 after closing in 1987, The Mab room about 250 (KQED, Wikipedia). Slim's closed March 2020 (KQED). Winterland about 5,400, closed 31 December 1978; Fillmore West 3,000 (a period Rolling Stone piece says 2,200), 1968 to 1971 (Wikipedia). The Lost Well moved to Airport Boulevard in August 2025, about 300 (Austin Chronicle). Cheer Up Charlies' owners were locked out in March 2026, but shows continue in listings. Valhalla, Empire Garage and Marlow on Red River closed in 2026 (KUT, Axios), not used. The Kraken reopened on Roosevelt after its 2023 closing (Seattle Times); Highline is closed and Madame Lou's closed in 2025 (not used); Substation and Conor Byrne (a co-op since 2024, about 150) are open. Palmer's Bar closed in September 2025 after 119 years. UFO Factory/UFO Bar in Detroit closed June 2026 (not used). Harpos about 2,500, with metal bookings in 2026. Siberia (New Orleans) about 200, shows into October 2026. The Admiral in Omaha is the old Sokol Auditorium, 1,500 (Wikipedia). 40 Watt Club 460 (40watt.com). Stone Pony 850 indoors, Summer Stage 4,500 (Wikipedia); Asbury Lanes 726; Wonder Bar 325 indoors; Convention Hall 3,600; Paramount Theatre 1,600. The Upstage Club ran 1968 to 1971 (Wikipedia). d.c. space closed 1991 (Washingtonian); the first 9:30 Club at 930 F Street had a legal capacity of 199 (washington.org). The Channel (Boston) closed 31 December 1991, legal capacity 1,700. Rainbow Music Hall (Denver) 1,485, closed 1989. The OK Hotel closed after the 2001 Nisqually earthquake. Liberty Lunch closed 1999 (1,100 to 1,200); Raul's closed 1981. The Electric Banana closed 2000 (one source says 1999); the Antenna Club ran 1981 to 1995; Tewligans 1981 to 1996; the Checkerboard Lounge left 43rd Street in 2003. 3 Kings Tavern (Denver) closed 2020 and HQ opened in the same space.

**Lower confidence, check before going live** (still operating, or capacity rough):
- Manchester: Matt & Phred's, Retro Bar, Star & Garter (redevelopment threat), Aatma.
- Glasgow: Audio, Bloc+, The Old Hairdresser's.
- Bristol: Strange Brew, Old Market Assembly, Fiddlers, The Golden Lion.
- Dublin: Bello Bar, Voodoo Lounge, The Academy; National Stadium hosts few gigs now.
- Paris: Le Pop In, La Mécanique Ondulatoire, Studio de l'Ermitage, Glazart capacity.
- Berlin: Monarch, Urban Spree, Zimmer 16, Metropol and Heimathafen capacities.
- Amsterdam: Melkweg Upstairs, Cinetol, Zaal 100, Vondelbunker; Gashouder is mostly a club venue.
- Brussels: Rock Classic Bar (how often it has live bands), Bonnefooi, VK.
- Copenhagen: Mayhem, Bremen Teater, Den Grå Hal and Rust capacities.
- Stockholm: Nalen Klubb, Hus 7, Kägelbanan, Mosebacke; Fryshuset Arenan capacity.
- Barcelona: Harlem Jazz Club, Sala Wolf (area unknown), Rocksound capacity.
- Madrid: Café Central, Sala Copérnico, Teatro Barceló.
- Milan: Germi, Auditorium San Fedele, Serraglio, Teatro Lirico; Live Club capacity.
- Prague: Modrá Vopice, Underdogs' Ballroom, SaSaZu as a gig venue, Lucerna Great Hall capacity.
- Warsaw: Jassmine, Chmury, Pogłos capacity.
- New York: Gold Sounds; Saint Vitus Bar (news results say the city shut it over building violations: check before going live).
- US, status "unconfirmed" (real, but no recent confirmation found): Central Saloon (Seattle), First Unitarian Church R5 shows (Philadelphia), Jack London Revue (Portland), 331 Club and The Cabooze (Minneapolis), Skylark Lounge and Herman's Hideaway (Denver), Nowhere Bar and Caledonia Lounge (Athens; one listing says Caledonia closed, Songkick still lists shows), The Saint (Asbury Park), Bar DKDC (Memphis), O'Leaver's (Omaha), Highlands Tap Room (Louisville), The Mr. Roboto Project (Pittsburgh).
- US, open but not checked live this pass: most long-running rooms (the Bluebird, the Ryman, Metro, the Empty Bottle, First Avenue, the 9:30 Club, the Crocodile, the Fillmore, the 40 Watt and so on), plus Bender's, The Knockout, Hotel Utah, Comet Ping Pong, Pie Shop, Lion's Lair, Kenton Club, High Water Mark and Laurelthirst (all named as active in 2025 to 2026 guides, but no dated listing checked).
- US capacities that are estimates (no figure found): Nashville's The End, Springwater, The 5 Spot, the Basement, the Third Man Blue Room, 3rd & Lindsley, War Memorial; Chicago's Fireside Bowl, Cobra Lounge, Kingston Mines, Checkerboard Lounge (one low-quality source says about 200); Austin's Raul's, C-Boy's, Broken Spoke, Scoot Inn, the Mohawk (900 is the outdoor stage); Seattle's Substation, OK Hotel, Vera Project; Boston's Rathskeller; Philadelphia's Main Point and First Unitarian; Atlanta's Star Bar, 529, Aisle 5, the Excelsior Mill Masquerade; San Francisco's Bender's, the Knockout, Hotel Utah; Portland's Satyricon, Kenton Club, High Water Mark; Detroit's The Sanctuary, Gold Dollar, Grande Ballroom; Minneapolis's Uptown VFW and Hexagon Bar; New Orleans's Frenchmen Street clubs and Tipitina's (800 to 1,000); DC's d.c. space, Pie Shop, Madam's Organ; Denver's HQ and Cervantes; Athens's Nowhere Bar and Caledonia; Asbury Park's House of Independents and The Saint; Memphis's Hi-Tone, Growlers, Lafayette's, B.B. King's, Antenna Club, the Levitt Shell lawn; Omaha's Waiting Room and Reverb; Louisville's Tewligans, Zanzabar, Headliners, Paristown Hall; Pittsburgh's Spirit, Thunderbird, Rex, Electric Banana; Cleveland's Mahall's, Music Box, Jacobs Pavilion.
- US, not used: Ruthie's Inn (Berkeley thrash club; no closing year found), the Great Southeast Music Hall (Atlanta, the Sex Pistols' first US show; no closing year found), the Student Prince (Asbury Park, where Springsteen met Clarence Clemons; closing year unclear), the original Pirate's Cove (Cleveland; no closing year), Douglas Corner Cafe (Nashville), Valhalla and Elysium (Austin, closing or for sale), Satellite Music Hall (Memphis, opening late 2026), Come and Take It Live (Austin), Cattivo and Belvedere's (Pittsburgh), Santos Bar and Banks Street Bar (New Orleans), Kaiju (Louisville), Thunder Road (Somerville), Avalon Ballroom (San Francisco, not checked).
- Los Angeles: The Smell, Cafe NELA, Five Star Bar.
- Tel Aviv: Barby capacity (no figure found for the Jaffa Port hall; 1,200 is a guess); Rebel Bar and HaTeiva (real, but no 2025-2026 listings found: status "unconfirmed"); Ozen Bar (open, but its 2026-2027 listings are mostly stand-up and parties); Zappa Tel Aviv (may close or move); capacities of Levontin 7, Radio EPGB, Hoodna, Kuli Alma, Tzavta, HaPasaz, Rothschild 12 and The Block are estimates. Not used: Hameretz 2 (DIY space, capacity unknown), The Zone/HaEzor and Haoman 17 (status unclear), the old punk bars Hapatifon, Rogetka and Koro (no address or capacity found), Tmuna Theatre.

Scene weights are judgement calls from what each venue is known for, not measured booking data.
