# Festivals, north (draft)

Status: research draft for S5 (the road). Nothing here is loaded by the game. Data file: `festivals-north.draft.json` (91 festivals: 82 active, 9 defunct).

Region covered: the UK, Ireland, the Nordics (Denmark, Sweden, Norway, Finland, Iceland), the Benelux (Belgium's Flemish side and the Netherlands) and Germany, Austria, Switzerland. Dour (Wallonia) is in the south file; Paléo is here.

## How to read the JSON

- Fields: `id, name, city, region, country, lat, lon, status, founded, months, days, dailyAttendance, camping, identity, vibeTags, sceneMix, stages, slots, billStructure, headlinerPool, fitPool, sources`. Same names and shapes as `festivals-south.draft.json`, so the two merge as one array.
- `country` is an ISO code (GB, IE, DK, SE, NO, FI, IS, BE, NL, DE, AT, CH). `region` is a descriptive local region ("Somerset, South West England"); the south file uses macro regions, so pick one style at merge time.
- `status` is `active`, or `defunct (years)`, with notes in brackets (fallow years, moves, relaunches).
- `stages[].kind` is one of main, second, specialist, tent, discovery, club. Capacities are estimates unless a source gave a number.
- `slots` are grouped by stage kind and come from timing profiles, not per-festival research: `uk` (curfew about 23:00), `eu` (headliners to about 00:15), `nordic` (light nights, headliners to about 01:00), `metal` (11:00 starts, late tents), `park` (one-day city park shows, 22:30 curfew), `city` (club and hall festivals). Indoor and showcase festivals (Rebellion, Celtic Connections, The Great Escape, Other Voices, ESNS, Reeperbahn, Montreux, Iceland Airwaves) have hand-written slots.
- `billStructure.actsPerDay` is a [low, high] range; `perStage` is the rough number of acts per stage per day.
- `headlinerPool[].played` is a year list where a source (mostly Wikipedia lineup tables) gave one, or `yes (year not checked)` when I know the act played but did not confirm the year. 1,210 of 1,325 entries carry years.
- `fitPool` is game fiction, always labelled "fits". It is not a claim that the act played. Acts already in a festival's headliner pool are removed from its fit pool.
- Left out of all pools on purpose, to keep real artists in a positive or neutral light: Marilyn Manson, Ryan Adams, Morrissey, Pantera and Bloodhound Gang, even where they played. Two calls for Yaniv: Rammstein and Arcade Fire both appear in many pools; both have faced allegations (no convictions). Drop them if you'd rather not.
- Generator (scratch, not in the repo): `/private/tmp/claude-501/s/702978758508/scratchpad/fest-north/build_north.py` plus its `data_*.py` modules.

## The festivals

| Festival | Country | Month | Size (per day) | Identity | Top scenes | Status |
|---|---|---|---|---|---|---|
| Glastonbury Festival | GB | June | giant (210,000) | The biggest greenfield festival in the world, on a dairy farm. | indie, pop | active |
| Reading Festival | GB | August | giant (87,000) | The late-August rite of passage for teenagers who just finished exams, twinned with Leeds on the same weekend. | rock, indie | active |
| Leeds Festival | GB | August | giant (75,000) | Reading's northern twin at Bramham Park, with the same bill on the same weekend in reverse order. | rock, indie | active |
| Download Festival | GB | June | giant (80,000) | Britain's home of rock and metal, on the old Monsters of Rock racetrack site. | metal, rock | active |
| Monsters of Rock | GB | August | giant (70,000) | The original one-day hard rock and metal pilgrimage at Donington Park, a single stage and a field of denim. | rock, metal | defunct (1980-1996) |
| Bloodstock Open Air | GB | August | large (20,000) | The UK's independent metal festival, run by metal fans in a Derbyshire park. | metal, prog | active |
| Isle of Wight Festival | GB | June | giant (60,000) | An island festival with a famous 1970 past and a crowd that crosses on the ferry. | rock, pop | active |
| Latitude Festival | GB | July | large (40,000) | A grown-up, middle-class weekend in a Suffolk park with pink sheep, comedy and theatre. | indie, pop | active |
| End of the Road | GB | August, September | mid (15,000) | A small, devoted festival for record-shop people in the Larmer Tree Gardens, with peacocks and a piano in the woods. | indie, folk | active |
| Green Man | GB | August | large (25,000) | An independent Welsh festival in the Brecon Beacons, ending with the burning of a giant wicker Green Man. | indie, folk | active |
| Truck Festival | GB | July | mid (15,000) | A farm festival near Oxford that started with a stage on a truck trailer. | indie, rock | active |
| ArcTanGent | GB | August | small (6,000) | The festival for post-rock, math-rock and progressive metal, run by fans. | prog, metal | active |
| Rebellion Festival | GB | August | small (7,000) | The world's biggest punk gathering, indoors at Blackpool's Victorian Winter Gardens. | punk, rock | active |
| Cambridge Folk Festival | GB | July, August | mid (10,000) | One of the oldest folk festivals anywhere, in the grounds of Cherry Hinton Hall. | folk, indie | active |
| Celtic Connections | GB | January, February | small (6,000) | Glasgow's winter festival of folk, roots and Celtic music across the city's concert halls and ballrooms. | folk, indie | active |
| TRNSMT | GB | July | giant (50,000) | A city-centre festival on Glasgow Green that replaced T in the Park as Scotland's big summer show. | indie, pop | active |
| T in the Park | GB | July | giant (70,000) | Scotland's giant camping festival on a disused airfield, loud, wet and famous for its crowds. | indie, rock | defunct (1994-2016) |
| Fairport's Cropredy Convention | GB | August | large (20,000) | Fairport Convention's own annual gathering in a sloping field by a canal. | folk, rock | active |
| Ramblin' Man Fair | GB | July | mid (15,000) | A classic rock, prog, blues and outlaw country weekend in Mote Park, made with Classic Rock and Prog magazines. | rock, prog | defunct (2015-2019) |
| Sonisphere UK | GB | July | giant (60,000) | A touring metal festival that brought the Big Four to Knebworth Park in 2011. | metal, rock | defunct (2009-2011, 2014) |
| BST Hyde Park | GB | June, July | giant (65,000) | A run of one-day stadium-size shows in Hyde Park, each built around one giant headliner. | pop, rock | active |
| All Points East | GB | May, August | large (40,000) | A run of one-day shows in Victoria Park, east London, with indie, alternative and electronic headliners. | indie, pop | active |
| The Great Escape | GB | May | large (20,000) | The UK's big new-music showcase: hundreds of new bands in Brighton's clubs, pubs and churches, watched by fans and industry scouts. | indie, pop | active |
| Kendal Calling | GB | July, August | large (35,000) | A Lake District festival in Lowther Deer Park, fancy dress and northern indie anthems. | indie, pop | active |
| Tramlines | GB | July | large (40,000) | Sheffield's city festival in Hillsborough Park, proud of the city's bands. | indie, pop | active |
| 2000trees | GB | July | mid (15,000) | An independent festival in the Cotswolds for alternative rock, punk and post-hardcore, started by six friends. | rock, punk | active |
| Y Not Festival | GB | July, August | large (30,000) | A Peak District festival that grew from a party in a back garden. | indie, rock | active |
| Desertfest London | GB | May | small (5,000) | Camden's weekend of stoner, doom and psych rock, spread over its old rock venues. | rock, metal | active |
| Damnation Festival | GB | November | small (6,000) | The UK's autumn festival for extreme, doom and post-metal, indoors in a big exhibition hall. | metal, prog | active |
| Electric Picnic | IE | August, September | giant (80,000) | Ireland's biggest festival, in the grounds of Stradbally Hall. | indie, pop | active |
| Oxegen | IE | July | giant (60,000) | Ireland's big rock and indie camping festival of the 2000s, at Punchestown racecourse. | rock, indie | defunct (2004-2011, 2013) |
| Slane Castle Concert | IE | May, June, August | giant (80,000) | A one-day concert in a natural amphitheatre below an Irish castle, by the River Boyne. | rock, pop | active |
| Other Voices | IE | December | small (2,000) | A tiny televised festival in an 80-seat church on the Dingle peninsula, with a music trail through the town's pubs. | indie, folk | active |
| Roskilde Festival | DK | June, July | giant (80,000) | Northern Europe's great non-profit festival: a week-long tent city, then four days of music under the orange canopy. | indie, pop | active |
| NorthSide | DK | June | large (35,000) | A green city festival in an Aarhus riverside park, all-organic food and renewable power. | indie, pop | active |
| Smukfest | DK | August | giant (50,000) | 'Denmark's most beautiful festival', set in a beech forest by a lake. | pop, rock | active |
| Copenhell | DK | June | large (30,000) | Copenhagen's metal festival on the old shipyard island of Refshaleoen, dressed as a post-apocalyptic hell. | metal, rock | active |
| Tonder Festival | DK | August | mid (15,000) | Scandinavia's big folk and roots festival near the German border, run by 2,500 volunteers. | folk, rock | active |
| Way Out West | SE | August | large (30,000) | A stylish city festival in Gothenburg's Slottsskogen park, meat-free on site, with club shows across town after dark. | indie, pop | active |
| Sweden Rock Festival | SE | June | large (35,000) | A classic rock and metal festival by the Baltic in Norje, for an older crowd in band shirts. | rock, metal | active |
| Hultsfred Festival | SE | June | large (25,000) | Sweden's legendary lakeside rock festival in a small Smaland town, where a generation of Swedish indie bands grew up. | indie, rock | defunct (1986-2009, 2011-2013) |
| Oya Festival | NO | August | large (20,000) | Oslo's tasteful city festival in Toyen park, eco-minded with a strong Norwegian bill. | indie, pop | active |
| Tons of Rock | NO | June | large (38,000) | Norway's biggest festival: hard rock and metal on a hilltop meadow above Oslo, with stages named after Munch paintings. | metal, rock | active |
| Bergenfest | NO | June | mid (9,000) | Bergen's festival inside the old Bergenhus fortress by the harbour, grown from a blues and roots event. | pop, rock | active |
| Inferno Metal Festival | NO | March, April | small (2,000) | Oslo's Easter festival for black and extreme metal, in the city's rock clubs. | metal, prog | active |
| Traena Festival | NO | July | small (2,000) | A tiny festival on an island past the Arctic Circle, reached by boat, with gigs in a sea cave and under the midnight sun. | indie, folk | active |
| Flow Festival | FI | August | large (30,000) | Helsinki's stylish urban festival in an old power plant area, with design, food and a big electronic side. | indie, pop | active |
| Ruisrock | FI | July | large (35,000) | Finland's oldest rock festival, on the green island of Ruissalo by the sea. | pop, rock | active |
| Provinssi | FI | June | large (25,000) | A rock festival on Tornava island in the Ostrobothnian countryside, with a loyal camping crowd. | rock, pop | active |
| Tuska | FI | June, July | large (22,000) | The big Nordic metal festival in central Helsinki, in the Suvilahti industrial yard. | metal, rock | active |
| Ilosaarirock | FI | July | large (22,000) | An eastern Finnish rock festival by the river in Joensuu, eco-minded and sold out year after year. | rock, pop | active |
| Iceland Airwaves | IS | November | mid (8,000) | Reykjavik's November club festival of new music, from tiny bars to the Harpa concert hall. | indie, pop | active |
| Eistnaflug | IS | July | small (2,000) | A metal and heavy rock festival in a remote East Iceland fishing village, small and very friendly. | metal, rock | active |
| Pukkelpop | BE | August | giant (66,000) | Belgium's alternative giant in a field by Kiewit, famous for its many tents and wide taste. | indie, pop | active |
| Rock Werchter | BE | July | giant (88,000) | One of Europe's biggest rock festivals, in fields outside a small Flemish village, often voted the best. | rock, indie | active |
| Graspop Metal Meeting | BE | June | giant (55,000) | Belgium's metal giant in the Kempen countryside, grown from a village rock party. | metal, rock | active |
| Lowlands | NL | August | giant (60,000) | The big Dutch alternative festival on reclaimed polder ground, with stages named after the NATO alphabet. | indie, pop | active |
| Pinkpop | NL | June | giant (60,000) | The oldest pop festival in the Netherlands, held around Whitsun in a hilly Limburg park. | rock, pop | active |
| Best Kept Secret | NL | June | large (25,000) | A lakeside festival in the Beekse Bergen safari park, small enough to be comfortable and booked with real taste. | indie, rock | active |
| Down the Rabbit Hole | NL | July | large (37,000) | A playful festival around a lake near Nijmegen, stages named after rabbit breeds. | indie, pop | active |
| Roadburn | NL | April | small (4,000) | The world's most respected festival for heavy, strange and experimental music, in Tilburg's 013 venue and nearby halls. | metal, prog | active |
| Into the Great Wide Open | NL | September | small (6,000) | A car-free island festival on Vlieland at the end of summer, reached by ferry, with stages in the woods and dunes. | indie, folk | active |
| Eurosonic Noorderslag (ESNS) | NL | January | mid (10,000) | Europe's main new-music showcase in January, in Groningen's clubs, where festival bookers from all over Europe pick their summer acts. | indie, pop | active |
| Le Guess Who? | NL | November | small (6,000) | An adventurous November festival in Utrecht, built around the TivoliVredenburg music centre and curated by artists. | indie, folk | active |
| Zwarte Cross | NL | July | giant (60,000) | A wild Achterhoek mix of motocross racing, stunts, theatre and rock bands, started by a local rock band. | rock, pop | active |
| Dynamo Open Air | NL | May, June | giant (60,000) | The legendary Dutch metal festival of the 1990s, on a military airfield outside Eindhoven, once reported at 118,000 people. | metal, rock | defunct as a big open air (1986-2005); revived small as Dynamo Metal Fest from 2015 |
| Rock am Ring | DE | June | giant (85,000) | Germany's biggest rock festival, at the Nurburgring race circuit in the Eifel hills, twinned with Rock im Park. | rock, metal | active |
| Rock im Park | DE | June | giant (70,000) | Rock am Ring's southern twin, on the old Zeppelinfeld rally grounds in Nuremberg. | rock, metal | active |
| Hurricane Festival | DE | June | giant (78,000) | Northern Germany's big indie-rock camping festival on the Eichenring speedway, twinned with Southside. | indie, rock | active |
| Southside Festival | DE | June | giant (60,000) | Hurricane's southern twin on an old airfield near Lake Constance, same weekend, largely the same bands. | indie, rock | active |
| Wacken Open Air | DE | July, August | giant (85,000) | The holy ground of heavy metal: a farming village that fills with 85,000 metalheads from 80 countries every summer. | metal, rock | active |
| Summer Breeze Open Air | DE | August | large (40,000) | Southern Germany's big metal festival on an airfield near medieval Dinkelsbuhl. | metal, punk | active |
| Haldern Pop | DE | August | small (7,000) | A beloved village festival on the Lower Rhine, in an old riding arena, with shows in a mirror tent and the village church. | indie, folk | active |
| Party.San Metal Open Air | DE | August | mid (10,000) | A death, black and thrash metal festival on a Thuringian airfield, no frills and very heavy. | metal, punk | active |
| With Full Force | DE | June | large (25,000) | Metal, hardcore and punk among the giant excavators of Ferropolis, the 'city of iron'. | metal, punk | active |
| Lollapalooza Berlin | DE | September | giant (80,000) | The Berlin edition of the American brand, at the Olympic Stadium and park. | pop, indie | active |
| Burg Herzberg Festival | DE | July, August | mid (11,000) | Europe's oldest and 'freakiest' hippie festival, below a castle hill in Hesse. | prog, rock | active |
| Rudolstadt-Festival | DE | July | large (22,000) | Germany's biggest folk, roots and world music festival, filling a small Thuringian town, its castle and park. | folk, rock | active |
| Reeperbahn Festival | DE | September | mid (12,000) | Germany's big club showcase in St. | indie, pop | active |
| Melt | DE | July | large (20,000) | Indie and electronic music among giant open-cast mining excavators at Ferropolis, lit up at night by a lake. | indie, pop | defunct (1997-2024) |
| Night of the Prog | DE | July | small (4,000) | A prog rock weekend in the Loreley open-air amphitheatre high above the Rhine. | prog, rock | defunct (about 2006-2024) |
| Keep It True | DE | April | small (2,500) | An indoor festival for traditional heavy metal, in a small-town sports hall. | metal, rock | active |
| Nova Rock | AT | June | giant (55,000) | Austria's big rock festival on the flat Pannonian plain near the Hungarian border. | rock, metal | active |
| FM4 Frequency Festival | AT | August | large (45,000) | Austria's big alternative and pop festival, backed by radio FM4, by the Traisen river in St. | pop, indie | active |
| Donauinselfest | AT | June | giant (600,000) | A free open-air party on the island in the Danube, one of the biggest free festivals in Europe. | pop, rock | active |
| Paleo Festival | CH | July | large (45,000) | Switzerland's biggest open-air festival, on a plain above Lake Geneva with the Alps behind. | pop, rock | active |
| OpenAir St. Gallen | CH | June, July | large (30,000) | A festival in a steep wooded river gorge, the Sittertobel, famous for mud and a loyal Swiss-German crowd. | pop, rock | active |
| Gurtenfestival | CH | July | large (20,000) | A festival on Bern's own hill, reached by funicular, with views over the city and Alps. | indie, pop | active |
| Greenfield Festival | CH | June | large (25,000) | Switzerland's rock, punk and metal festival on an old airfield in Interlaken, with the Eiger, Monch and Jungfrau looking down. | rock, punk | active |
| Montreux Jazz Festival | CH | July | mid (15,000) | A legendary lakeside festival on Lake Geneva that grew from jazz into every genre, with a hall known for perfect sound. | pop, rock | active |
| Bad Bonn Kilbi | CH | September | small (2,500) | A tiny, fiercely independent festival in the fields around a small club near Fribourg, famous for adventurous booking. | indie, punk | active |
Size bands use typical daily attendance: giant 50,000+, large 20,000-50,000, mid 8,000-20,000, small under 8,000.

## Coverage

By size: 30 giant, 32 large, 13 mid, 16 small.

By country: GB 29, DE 16, NL 10, CH 6, DK 5, NO 5, FI 5, IE 4, SE 3, BE 3, AT 3, IS 2. Luxembourg: none.

By scene (a festival counts as "strong" if the scene has weight 0.30 or more):

| Scene | Top scene at | Strong at (by size) | Present (0.15+) at |
|---|---|---|---|
| pop | 10 | 17 (giant 8, large 8, mid 1) | 47 |
| rock | 19 | 20 (giant 12, large 5, mid 2, small 1) | 50 |
| indie | 36 | 36 (giant 8, large 17, mid 5, small 6) | 52 |
| folk | 5 | 7 (large 2, mid 2, small 3) | 15 |
| punk | 1 | 2 (large 1, small 1) | 10 |
| metal | 17 | 23 (giant 8, large 7, mid 1, small 7) | 25 |
| prog | 3 | 4 (mid 2, small 2) | 6 |

Specialist homes per scene:
- metal: Download, Bloodstock, Wacken, Graspop, Copenhell, Tuska, Tons of Rock, Summer Breeze, Party.San, Keep It True, Inferno, Damnation, Eistnaflug, Sweden Rock, plus historic Monsters of Rock, Sonisphere and Dynamo.
- punk: Rebellion (the big one), With Full Force (punk and hardcore), 2000trees and Reading/Leeds (The Pit), Greenfield.
- prog: ArcTanGent, Night of the Prog (defunct), Ramblin' Man (defunct), Burg Herzberg, Roadburn (heavy and experimental), Prog in the Park stage at Ramblin' Man.
- folk: Cambridge Folk, Celtic Connections, Cropredy, Tonder, Rudolstadt, Other Voices, Into the Great Wide Open, plus folk stages at Glastonbury, Green Man and End of the Road.
- discovery and showcase: The Great Escape, ESNS (Groningen), Reeperbahn, Iceland Airwaves, Haldern Pop, plus discovery stages at most big festivals.

## Gaps

- **Punk is thin.** Only Rebellion is a true punk festival. Not covered: Groezrock (Belgium), Punk Rock Holiday (Slovenia, south side), Ruhrpott Rodeo and Force Attack (Germany), Bearded Theory (UK). Worth a second pass.
- **Prog is thin and mostly defunct.** Night of the Prog ended in 2024 and Ramblin' Man in 2019. Living prog homes are ArcTanGent, Burg Herzberg and Roadburn. Not covered: ProgPower Europe and Midsummer Prog (NL), Euroblast (Cologne), Summer's End (UK).
- **Folk at scale.** No giant folk festival exists in the region; folk comes through specialist mid-size events and festival side stages. Not covered: Shrewsbury Folk Festival, Towersey and Sidmouth Folk Week (UK).
- **Countries.** Luxembourg has nothing (Rock-A-Field ran about 2006-2016, too little data). Sweden has only 3 entries; skipped for lack of checked lineups: Bravalla (2013-2017), Lollapalooza Stockholm (2019-2023, paused since 2024), Arvika, Peace & Love and Storsjoyran. Norway is missing Quart (1991-2008) and Hove (2007-2014), both well known but without checked headliners. Denmark is missing Tinderbox (Odense).
- **Mid-size Germany and Austria.** Skipped for thin data: Highfield, Deichbrand, Open Flair, Rockharz, Rock Hard Festival, Taubertal, Immergut, Fusion, Dockville, Poolbar, Picture On.
- **UK and Ireland.** Skipped: Boardmasters, Victorious, Belladrum, Steelhouse, V Festival (1996-2017), All Together Now, Longitude, Feile (1990s Thurles). All real, but I couldn't check headliners or stage names in time.
- **Empty headliner pools** (showcase or boutique, no headliner tradition, or no checked lineup): The Great Escape, ESNS, Reeperbahn, Le Guess Who?, Into the Great Wide Open, Traena, Bad Bonn Kilbi. They still have fit pools.
- **Thin headliner pools** (under 5 checked names): Hultsfred, OpenAir St. Gallen, Rudolstadt, Donauinselfest, Eistnaflug, Ramblin' Man, With Full Force, Lollapalooza Berlin, Party.San, Burg Herzberg, Inferno, Desertfest London, Other Voices, Y Not.

## Uncertain (check before shipping)

- **Stage names not confirmed** and written as "Main stage (name not confirmed)": NorthSide, Hultsfred, Bergenfest, Ruisrock, Provinssi, Ilosaarirock, Southside, Zwarte Cross, Into the Great Wide Open, Traena, Eistnaflug, Burg Herzberg, Melt, Frequency, Donauinselfest, OpenAir St. Gallen, Greenfield, Bad Bonn Kilbi, Party.San, With Full Force.
- **Stage names from memory**, marked "(from memory, check)" in the JSON: Kendal Calling's second stage, Tramlines' third, Y Not's Quarry and Giant Squid, 2000trees' Axiom/Cave/Forest, Rebellion's smaller rooms, Summer Breeze's T-Stage, Roadburn's side rooms, Gurten's three stages, Tonder's tents, Lollapalooza Berlin's stage names, Montreux's Lab and Club, Inferno's venues, Flow's The Other Sound.
- **Hurricane stage names**: Wikipedia gives Green/Blue/Red/White; recent listings mention Forest Stage and Hurricane Stage, so the names have likely changed.
- **Pinkpop second stage**: was the 3FM Stage 2007-2019; the current name wasn't found.
- **Reading/Leeds main stage** was reported as renamed "the Grid" for 2026, unconfirmed.
- **Founding years from memory**: Cropredy (1976), Southside (1999), Zwarte Cross (1997), Party.San (1996), With Full Force (1994), Keep It True (2003), Le Guess Who? (2007), Reeperbahn (2006), ESNS/Noorderslag (1986), Donauinselfest (1984), Traena (2004).
- **Attendance**: daily figures are estimates from capacity or total visitors divided by days. Shakiest: Rebellion, Celtic Connections, Traena, Eistnaflug, Iceland Airwaves, Donauinselfest (free event, organiser claims), Montreux, Lollapalooza Berlin, Frequency, Zwarte Cross.
- **Rock Werchter's start**: Wikipedia gives both 1974 (one-day event) and "since 1976". I used 1974.
- **Night of the Prog's start**: sources say 2005 or 2006. The last edition was July 2024.
- **ArcTanGent** moves from Fernhill Farm (Somerset) to Todenham Manor Farm (Gloucestershire) from 2027; coordinates are still Fernhill.
- **Cambridge Folk**: 2025 was cancelled; it came back in 2026 as a two-day core weekend plus city-wide events, with a full festival planned for 2027.
- **Glastonbury** 2026 was a fallow year (my memory, consistent with the five-yearly pattern; not re-checked).
- **Dynamo Open Air** moved site almost every year; the coordinates are its 1993-1997 airfield era near Eindhoven.
- **Pool entries marked "yes (year not checked)"** (115 of them) are acts I'm confident played but didn't confirm the year for, plus a few lower-confidence ones at Tonder, Smukfest, Celtic Connections, Rebellion, Cropredy, Roadburn and Keep It True. Treat those festivals' pools as softer.
