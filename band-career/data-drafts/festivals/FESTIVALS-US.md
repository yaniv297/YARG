# Festivals, United States (draft)

Status: research draft for S5 (the road). Nothing here is loaded by the game. Data file: `festivals-us.draft.json` (59 festivals). Same shape as `festivals-north.draft.json` and `festivals-south.draft.json` (Europe and Israel).

## How to read the JSON

- Top-level fields match the Europe files: `id, name, city, region, country, lat, lon, status, founded, months, days, dailyAttendance, camping, identity, vibeTags, sceneMix, stages, slots, billStructure, headlinerPool, fitPool, sources`.
- `region` is descriptive, like the north file: "California (Coachella Valley)". Touring festivals (Warped Tour, Ozzfest, Lilith Fair) use "National tour" and one reference site for lat/lon, named in `status`.
- `status` is a string. Besides `active` and `defunct (...)` I used `hiatus (...)` for festivals that skipped recent years without saying they're finished (Boston Calling, Forecastle, Music Midtown, Desert Daze, Punk Rock Bowling, When We Were Young, RoSfest). One-off events (Woodstock 1969, Monterey Pop 1967) are `defunct (one-off, year; ...)`, like the south file.
- `headlinerPool.played` is a year list where I had one, `2027 (announced)` for announced bills, or `yes (year not checked)` when a source lists the act without a year (81 of 751 entries).
- `fitPool` is game fiction, always labelled "fits". Nobody there is claimed to have played. No artist is in both pools of one festival.
- `slots` and `billStructure` use the north file's shapes. Time bands come from format profiles, not per-festival research: city park (22:00 curfew), desert late (Coachella and Stagecoach, to past midnight), farm late (Bonnaroo-style tents to 03:30), rock weekend (paired alternating main stages), one-day, club crawl, roots day, roots evening, free park, jazz fair, jazz arena, touring day (Warped's 30-minute sets), touring amphitheater, stadium day, marathon (Woodstock), theatre prog and field prog. `perStage` is counted from those bands, so treat it as a shape, not a fact.
- Stage names I could not confirm are written as "Main stage (generic name)" and so on. Sponsor-named stages (Lollapalooza, ACL) are marked where the sponsor changes. Capacities are my estimates unless the note says otherwise.
- Scenes: jazz counts as prog (Jazz Fest, Monterey, Newport Jazz, Big Ears); country and Americana go to folk and rock (Stagecoach, Bourbon & Beyond, the bluegrass festivals). Hip-hop and electronic stages (Sahara, Perry's, The Dolores) are listed as "not a band stage" and carry no scene weight.
- Left out on purpose, to keep real artists in a positive or neutral light: a handful of headliners with well-known controversies, even where they topped the bill (at Coachella, Governors Ball, FYF, Ozzfest and Riot Fest). Woodstock '99 is left out for the same reason.
- Generator (scratch, not in the repo): `/private/tmp/claude-501/s/702978758508/scratchpad/fest/build.py` with `profiles.py` and `data1.py` to `data3.py`.

## The festivals

Size is typical daily attendance: giant 60,000+, large 20,000-59,999, mid 5,000-19,999, small under 5,000.

| Festival | State | Month | Size (per day) | Identity | Top scenes | Status |
|---|---|---|---|---|---|---|
| Coachella Valley Music and Arts Festival | CA | April | giant (125,000) | The desert festival that opens the season: two identical April weekends on a polo field, with pop stars, reunions and buzz bands on one poster. | pop, indie | active |
| Lollapalooza | IL | July, August | giant (115,000) | Perry Farrell's touring alternative circus became a four-day giant in Grant Park, with the Chicago skyline behind the main stages. | pop, rock | active |
| Bonnaroo Music and Arts Festival | TN | June | giant (70,000) | Four days of camping on a Tennessee farm, born from the jam-band world and grown into an anything-goes bill. | rock, pop | active |
| Austin City Limits Music Festival | TX | October | giant (75,000) | Named after the long-running public TV concert show, ACL fills Zilker Park for two October weekends. | pop, rock | active |
| Governors Ball Music Festival | NY | June | large (50,000) | New York's big summer festival, now in Flushing Meadows Corona Park in Queens after years on Randall's Island. | pop, indie | active |
| Outside Lands | CA | August | giant (75,000) | Golden Gate Park in the August fog, where the food and wine stalls draw almost as much talk as the music. | pop, indie | active |
| Summerfest | WI | June, July | giant (67,000) | A lakefront grounds with about a dozen stages over three weekends, long billed as the world's largest music festival. | rock, pop | active |
| Boston Calling Music Festival | MA | May | large (40,000) | Memorial Day weekend on Harvard's athletic fields, started by local promoters who wanted a big festival in their own city. | pop, rock | hiatus (2013-2019, 2022-2025) |
| BottleRock Napa Valley | CA | May | large (40,000) | Memorial Day weekend at the Napa Valley Expo, where wine, food and celebrity chefs share the grounds with arena-sized bands. | pop, rock | active |
| Kilby Block Party | UT | May | large (25,000) | What began as a birthday party for a tiny all-ages club grew into the best-curated indie festival in the West. | indie, rock | active |
| Shaky Knees Music Festival | GA | September | large (40,000) | Atlanta's guitar festival: a rock and indie bill without much pop padding, now in Piedmont Park. | rock, indie | active |
| Forecastle Festival | KY | July | large (25,000) | A riverside festival on the Ohio River with a nautical theme, grown from a small neighbourhood show. | indie, rock | hiatus (2002-2019, 2022) |
| Firefly Music Festival | DE | June | giant (60,000) | The East Coast's camping festival in the woods beside Dover's speedway, built for a young crowd that wanted a Bonnaroo within driving distance. | pop, rock | defunct (2012-2019, 2021-2022) |
| Music Midtown | GA | September | large (50,000) | Atlanta's big two-day festival in Piedmont Park, a mainstream bill where arena rock and pop sit side by side. | pop, rock | hiatus (1994-2005, 2011-2019, 2021, 2023) |
| Stagecoach: California's Country Music Festival | CA | April | giant (75,000) | Coachella's country sibling on the same polo field, with RV camping, cowboy hats and a Southern rock streak. | folk, pop | active |
| Riot Fest | IL | September | large (50,000) | Chicago's punk-rooted festival that loves reunions, full-album sets and strange pairings, with carnival rides between stages. | punk, rock | active |
| Welcome to Rockville | FL | May | large (57,000) | Four days of hard rock and metal in the infield of Daytona's speedway, the biggest of the American rock weekends by attendance. | metal, rock | active |
| Sonic Temple Art + Music Festival | OH | May | large (46,000) | The Midwest's big hard-rock weekend at the old Crew Stadium, carrying on from Rock on the Range. | metal, rock | active |
| Louder Than Life | KY | September | large (45,000) | Four days of rock and metal at Louisville's fairgrounds, with bourbon and barbecue as the side show. | metal, rock | active |
| Aftershock Festival | CA | October | large (40,000) | The West Coast's big rock and metal weekend, in a riverside park in Sacramento. | metal, rock | active |
| Sick New World | NV | April | large (40,000) | A one-day nu-metal and alt-metal blowout in Las Vegas, built around the bands that ruled late-90s rock radio and the heavy acts they inspired. | metal, rock | active |
| Psycho Las Vegas | NV | August | mid (8,000) | A doom, stoner, psych and cult-metal weekend inside Las Vegas casino resorts, with sets by the pool and in the small hours. | metal, rock | defunct (2016-2019, 2021-2022) |
| Maryland Deathfest | MD | May | mid (5,000) | America's flagship extreme metal festival: death, black, grind and doom bands from around the world across a cluster of Baltimore venues. | metal, punk | active |
| Furnace Fest | AL | September, October | mid (15,000) | A metalcore, hardcore and emo reunion festival among the rusted towers of an old Birmingham ironworks. | punk, metal | active |
| The Fest | FL | October | mid (5,000) | A punk weekend that takes over a college town's bars and plazas, with 300 bands, many playing twice. | punk, indie | active |
| Punk Rock Bowling and Music Festival | NV | May | mid (12,000) | A Memorial Day punk reunion in downtown Las Vegas, with a bowling tournament, an outdoor stage and club shows on Fremont Street. | punk, rock | hiatus (1999-2025) |
| When We Were Young | NV | October | large (50,000) | An emo and pop-punk nostalgia festival that sold out on its first poster, with My Chemical Romance and Paramore leading a generation's mixtape. | punk, pop | hiatus (2022-2025) |
| Cruel World Festival | CA | May | large (35,000) | A one-day festival for goth, post-punk, new wave and synth-pop, run by Coachella's promoter in the Rose Bowl's shadow. | indie, pop | active |
| Vans Warped Tour | tour | June, July, November | large (40,000) | The summer punk tour that played parking lots across America for 25 years, where every band got a 30-minute slot and the running order changed daily. | punk, metal | active |
| Ozzfest | tour | June, July, August | large (20,000) | Ozzy and Sharon Osbourne's summer metal tour, with a main stage of legends in the amphitheater and a second stage in the parking lot for hungry young bands. | metal, rock | defunct (1996-2010 ) |
| Pitchfork Music Festival (Chicago) | IL | July | mid (18,000) | The indie critics' festival in Union Park: three stages, cheap tickets and a bill that read like the site's year-end list. | indie, pop | defunct (2006-2019, 2021-2024) |
| Newport Folk Festival | RI | July | mid (10,000) | The festival where Dylan went electric in 1965, now a weekend at an old harbour fort that sells out before the lineup is announced. | folk, indie | active |
| Newport Jazz Festival | RI | July, August | mid (10,000) | The festival that invented the American outdoor jazz weekend, where Ellington's 1956 set and Miles Davis's 1955 comeback became legend. | prog, pop | active |
| SXSW Music Festival | TX | March | large (30,000) | The industry showcase where thousands of bands play short sets in every bar, church and backyard in downtown Austin, hoping the right person is watching. | indie, pop | active |
| Treefort Music Fest | ID | March | mid (12,000) | A five-day festival of up-and-coming bands spread across downtown Boise, with a main stage in the park and every club in use. | indie, rock | active |
| Hopscotch Music Festival | NC | September | mid (8,000) | A downtown Raleigh festival that puts indie rock, hip-hop, noise and metal in the same clubs on the same night, plus big outdoor shows on City Plaza. | indie, rock | active |
| Pickathon | OR | July, August | mid (5,000) | A small festival on a farm outside Portland where every artist plays twice, once in the woods and once in a barn or field. | indie, folk | active |
| Desert Daze | CA | October | mid (10,000) | A psychedelic rock festival by a lake in the Inland Empire, made for long guitar jams, light shows and sunset sets. | indie, rock | hiatus (2012-2019, 2021-2022) |
| Levitation | TX | September | mid (8,000) | Austin's psych festival, started by The Black Angels, now spread across Red River and East Side clubs. | indie, rock | active |
| Big Ears Festival | TN | March, April | mid (10,000) | An adventurous festival in downtown Knoxville's theatres and churches, where avant-garde jazz, modern classical, art rock and folk share one schedule. | prog, indie | active |
| FYF Fest | CA | July, August | large (30,000) | A DIY punk showcase that grew into Los Angeles's hip indie festival, run by a promoter who started it as a teenager. | indie, punk | defunct (2004-2017) |
| Sasquatch! Music Festival | WA | May | large (25,000) | Memorial Day weekend at the Gorge Amphitheatre, with the Columbia River canyon behind the stage, often called the most beautiful festival setting in America. | indie, rock | defunct (2002-2018) |
| Hardly Strictly Bluegrass | CA | October | giant (100,000) | A free festival in Golden Gate Park, paid for by a banjo-playing billionaire's endowment, with bluegrass, folk, country and rock on six stages. | folk, rock | active |
| MerleFest | NC | April | large (20,000) | A traditional-plus Americana festival in the Blue Ridge foothills, started by Doc Watson in his son's memory. | folk, rock | active |
| Telluride Bluegrass Festival | CO | June | mid (11,000) | Four days of bluegrass and newgrass in a box canyon in the Rockies, with a capped crowd camping by the river. | folk, rock | active |
| Philadelphia Folk Festival | PA | August | mid (8,000) | One of America's oldest folk festivals, on a farm outside Philadelphia, where the campground is as famous as the stage. | folk, rock | active |
| New Orleans Jazz & Heritage Festival | LA | April, May | giant (65,000) | Two long weekends at the city's racetrack, with jazz, blues, gospel, zydeco, brass bands and funk on a dozen stages, plus food stalls the crowd plans its day around. | prog, rock | active |
| Monterey Jazz Festival | CA | September | mid (15,000) | A jazz weekend at the oak-shaded county fairgrounds, running since 1958, with an arena for the big names and smaller rooms for the night owls. | prog, pop | active |
| NEARfest (North East Art Rock Festival) | PA | June | small (1,000) | A seated prog-rock weekend in a university concert hall, run by fans, where European cult bands made rare American appearances. | prog, rock | defunct (1999-2010, 2012) |
| RoSfest (Rites of Spring Festival) | PA | May | small (800) | A small prog festival in a restored theatre in Gettysburg, where symphonic and progressive metal bands from Europe and the Americas play long sets to a loyal crowd. | prog, metal | hiatus (2004-2019) |
| ProgDay | NC | August, September | small (400) | An outdoor prog festival in a field on a North Carolina farm, running since 1995. | prog, rock | active |
| Lilith Fair | tour | July, August | mid (15,000) | Sarah McLachlan's summer tour of women songwriters and bands, which proved promoters wrong about who could sell tickets. | pop, folk | defunct (1997-1999, 2010) |
| Woodstock Music & Art Fair | NY | August | giant (400,000) | Three days of peace and music that became four, on a dairy farm in the Catskills, with a crowd far bigger than anyone planned for. | rock, folk | one-off 1969 |
| Monterey International Pop Festival | CA | June | large (30,000) | The first big rock festival, at the Monterey fairgrounds in the Summer of Love, where Hendrix set his guitar on fire, Janis Joplin broke through and Otis Redding won over a hippie crowd. | rock, pop | one-off 1967 |
| US Festival | CA | September, May | giant (200,000) | Steve Wozniak's giant festival in a purpose-built bowl, mixing rock with new technology tents. | rock, pop | defunct (1982-1983) |
| California Jam | CA | April, March, October | giant (250,000) | A one-day mega-concert at a racetrack, filmed for TV, where hard rock and prog shared a stage in front of a quarter of a million people. | rock, prog | defunct (1974, 1978, 2017-2018) |
| Day on the Green | CA | May, June, July, August, September, October | large (55,000) | Bill Graham's all-day stadium shows in Oakland, the Bay Area's summer rock ritual for two decades. | rock, metal | defunct (1973-1992) |
| Bumbershoot | WA | September | large (25,000) | Seattle's long-running Labor Day arts and music festival at the foot of the Space Needle, now relaunched with cheaper tickets and an art side. | indie, pop | active |
| Bourbon & Beyond | KY | September | large (52,000) | Louder Than Life's mellower sibling: classic rock, Americana and big songwriters, with bourbon tastings from Kentucky distilleries. | rock, folk | active |

## Coverage

59 festivals: 39 active, 7 on hiatus, 11 defunct, 2 one-off historic events. By size: 13 giant, 25 large, 18 mid, 3 small. Active only: 9 giant, 16 large, 13 mid, 1 small.

A festival counts for a scene here when that scene is at least 0.3 of its `sceneMix`.

| Scene | Festivals (all) | Active | Active giant | Active large | Active mid | Active small | Active festivals |
|---|---|---|---|---|---|---|---|
| pop | 12 | 8 | 6 | 2 | 0 | 0 | Coachella Valley Music and Arts Festival, Lollapalooza, Austin City Limits Music Festival, Governors Ball Music Festival, Outside Lands, Summerfest, BottleRock Napa Valley, Stagecoach: California's Country Music Festival |
| rock | 16 | 8 | 1 | 7 | 0 | 0 | Summerfest, BottleRock Napa Valley, Shaky Knees Music Festival, Welcome to Rockville, Sonic Temple Art + Music Festival, Louder Than Life, Aftershock Festival, Bourbon & Beyond |
| indie | 13 | 9 | 0 | 5 | 4 | 0 | Kilby Block Party, Shaky Knees Music Festival, Cruel World Festival, SXSW Music Festival, Treefort Music Fest, Hopscotch Music Festival, Pickathon, Levitation, Bumbershoot |
| folk | 10 | 8 | 2 | 2 | 4 | 0 | Stagecoach: California's Country Music Festival, Newport Folk Festival, Pickathon, Hardly Strictly Bluegrass, MerleFest, Telluride Bluegrass Festival, Philadelphia Folk Festival, Bourbon & Beyond |
| punk | 6 | 4 | 0 | 2 | 2 | 0 | Riot Fest, Furnace Fest, The Fest, Vans Warped Tour |
| metal | 9 | 7 | 0 | 5 | 2 | 0 | Welcome to Rockville, Sonic Temple Art + Music Festival, Louder Than Life, Aftershock Festival, Sick New World, Maryland Deathfest, Furnace Fest |
| prog | 7 | 5 | 1 | 0 | 3 | 1 | Newport Jazz Festival, Big Ears Festival, New Orleans Jazz & Heritage Festival, Monterey Jazz Festival, ProgDay |

What a US band career can climb, scene by scene (active only):
- **Pop:** a giant-only ladder. The big six park festivals are all pop-led. There's no small or mid pop festival, which is realistic: US pop acts tour arenas instead.
- **Rock:** large rock weekends everywhere (the Danny Wimmer circuit: Rockville, Sonic Temple, Louder Than Life, Aftershock, Bourbon & Beyond) plus Shaky Knees for guitar indie. Rock also sits under every giant.
- **Indie:** the healthiest ladder: Bumbershoot, Kilby and Shaky Knees at the top, SXSW, Treefort, Hopscotch and Levitation as discovery crawls, Pickathon as the cult farm. Pitchfork Chicago, FYF and Sasquatch are history now.
- **Folk:** strong in the mid range (Newport Folk, MerleFest, Telluride, Philly Folk, Pickathon) with Hardly Strictly as the free giant. Country tops out at Stagecoach.
- **Punk:** thin while Punk Rock Bowling and When We Were Young are on hiatus. Riot Fest is the top, The Fest the grassroots, Furnace Fest the hardcore reunion, Warped the revived tour.
- **Metal:** large weekends are plentiful (five), Maryland Deathfest covers extreme metal. Psycho Las Vegas is gone, so doom and stoner have no US home now.
- **Prog:** only jazz props it up. ProgDay is the one active prog-rock festival, and it's tiny. NEARfest and RoSfest are history.

## Gaps

- **Prog rock proper.** One active festival of about 400 people. In the real US, prog lives on Cruise to the Edge (a cruise, not a city festival) and in theatre tours. If prog careers need a US festival ladder, the game may have to lean on Big Ears and the jazz festivals, or bring NEARfest and RoSfest back as historic-era events.
- **Small festivals (under 5,000) for every scene but prog.** The US club-crawl festivals (The Fest, Treefort, Hopscotch, SXSW) sit around 5,000-12,000 per day. Candidates I didn't research: This Is Hardcore (Philadelphia), Decibel Metal & Beer Fest (Philadelphia), Inkcarceration (Ohio), Rocklahoma (Oklahoma), CMA Fest (Nashville), Detroit Jazz Festival, Capitol Hill Block Party (Seattle), Fun Fun Fun Fest (Austin, historic), CMJ Music Marathon (New York, historic showcase).
- **Regions.** The Northeast has Governors Ball, Newport and the prog history, but no active New York club or indie festival, and Boston Calling is off until 2028. Nothing in Minneapolis, Detroit, Denver or Phoenix. The Pacific Northwest has only Bumbershoot and Pickathon now. Las Vegas has a cluster of heavy one-dayers, two of them paused.
- **Historic tours.** Lollapalooza's touring years are folded into its Chicago entry. Not included: H.O.R.D.E., Family Values, Projekt Revolution, Gigantour, Mayhem, Rock on the Range (folded into Sonic Temple's status), Woodstock '94.
- **Touring festivals** have one reference site. The game may want them modelled as tours with dates rather than places.

## Uncertain or not double-checked

- **Status calls.** Sick New World's first Texas edition (Fort Worth, October 2026): announced, not confirmed it happened. Cruel World 2026: a date was listed, no lineup or report found. Forecastle: paused since 2023; one undated item mentions a July lineup, not confirmed. Hopscotch's pandemic years not checked. Desert Daze: nothing announced since the cancelled 2024 edition.
- **Headliner years from memory, not checked one by one:** most pre-2020 years for Coachella, Lollapalooza, Bonnaroo, ACL, Governors Ball, Outside Lands and Firefly; Ozzfest (Tool 1997, Pantera, Slipknot, System of a Down years); Warped Tour's Sublime 1995, Eminem 1999 and Katy Perry 2008; the US Festival and Woodstock lineups; Riot Fest's Paramore 2017; Monterey Jazz 1958; Newport Jazz's Miles Davis 1955, Ellington 1956, Nina Simone and Muddy Waters 1960.
- **Sources that disagree:** Louder Than Life 2021 (Metallica headlined, but one source says a set was cancelled). Psycho Las Vegas 2021 (Danzig and Emperor were the carried-over 2020 headliners; I didn't confirm both played). Maryland Deathfest venues (sources list different venues for 2026).
- **Stage names from memory:** Lollapalooza's Tito's and BMI stages, ACL's sponsor stages, Bonnaroo's tents, Coachella's tents, Outside Lands, Newport Folk and Jazz, Hardly Strictly, MerleFest, Telluride, Jazz Fest, Monterey Jazz, Shaky Knees (Peachtree, Piedmont, Ponce de Leon), Pickathon's Galaxy Barn, Warped's Kevin Says and Ernie Ball stages, Treefort and Hopscotch club venues. Confirmed in sources: Summerfest, Boston Calling, Forecastle, Sasquatch!, Riot Fest's Rise, Radical and Rebel, Aftershock's Shockwave and DWPresents, Louder Than Life's Loudmouth, Lilith Fair, Ozzfest, NEARfest, Pickathon's Woods Stage.
- **Numbers.** Daily attendance is my estimate for Psycho Las Vegas, Treefort, Hopscotch, SXSW, Hardly Strictly (crowd counts for a free park festival vary a lot), Jazz Fest, Monterey Pop, the US Festival and Day on the Green. Stage capacities are estimates throughout. Welcome to Rockville camping is from memory.
- **Coordinates** are approximate for farm and field sites (Pickathon, Philadelphia Folk, ProgDay) and for the demolished Ontario Motor Speedway (California Jam).
- **Summerfest headliners** other than the Rolling Stones (2015) and Sly and the Family Stone (1970) come from a local TV history list without years.
