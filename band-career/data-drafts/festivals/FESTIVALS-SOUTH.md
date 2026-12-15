# Festivals, south and east (draft)

Status: research draft for S5 (the road). Nothing here is loaded by the game. Data file: `festivals-south.draft.json` (88 festivals). The other agent's `festivals-north.draft.json` covers the UK, Ireland, Benelux (incl. Pukkelpop), DACH and the Nordics; Paléo (Switzerland) is left to that file.

Region covered: France, Belgium's French side (Dour), Spain, Portugal, Italy, Greece, Croatia, Serbia, Hungary, Czechia, Slovakia, Poland, the Baltics, Romania, Bulgaria, Slovenia, Turkey and Israel.

## How to read the JSON

- Top-level fields are the same as the north file: `id, name, city, region, country, lat, lon, status, founded, months, days, dailyAttendance, camping, identity, vibeTags, sceneMix, stages, slots, billStructure, headlinerPool, fitPool, sources`.
- `slots` and `billStructure.actsPerDay` use the north file's shapes (slots grouped by `stageKind`; actsPerDay as a [low, high] range).
- Two small differences from the north file, worth settling at merge time:
  - `region` here is a macro region that matches the city drafts (`Western Europe`, `Southern Europe`, `Central Europe`, `Southeast Europe`, `Baltics`, `Eastern Mediterranean`). The north file uses a descriptive local region (e.g. "Somerset, South West England").
  - `headlinerPool` entries carry an extra `check` field: `Wikipedia lineup table`, `press or festival site (see sources)`, or `from memory, check before shipping`. `played` is a year list, `yes (year not checked)` when a source lists the act without a year, or `unconfirmed` when it is from memory only.
- Time bands are profiles, not researched per festival: `std` (central Europe), `late` (Iberia, Greece, Turkey, summer nights: headliners around midnight to 02:00), `metal`, `boutique`, `series` (one bill per night, like Release Athens or I-Days), `city` (club and hall festivals), `desert` (Israel, plus a Masada sunrise slot for Tamar).
- `fitPool` is game fiction, always labelled "fits". Artists there are not claimed to have played.
- Artists I left out of all pools on purpose (to keep real artists in a positive or neutral light): a few acts with well-known controversies, even where they headlined (one 2016 Download Paris headliner, one 2026 Hills of Rock headliner and a few 1990s and 2000s names).
- Generator script (scratch, not part of the repo): `/private/tmp/claude-501/s/702978758508/scratchpad/fest-south/gen.py` plus its `data_*.py` modules.

## The festivals

| Festival | Country | Month | Size (per day) | Identity | Top scenes | Status |
|---|---|---|---|---|---|---|
| Hellfest | FR | June | giant (60,000) | France's metal capital: a vineyard town where the field becomes a gothic theme park with two alternating main stages and four genre tents. | metal, rock | active |
| Rock en Seine | FR | August | giant (40,000) | Paris's end-of-summer rock festival in the gardens of a former royal estate. | indie, rock | active |
| Les Eurockéennes de Belfort | FR | July | large (32,000) | A lakeside peninsula festival near the Swiss and German borders with over 35 years of history. | rock, indie | active |
| Main Square Festival | FR | July | giant (40,000) | A big-name festival inside a UNESCO-listed Vauban citadel in northern France. | pop, rock | active |
| Festival des Vieilles Charrues | FR | July | giant (70,000) | France's biggest festival: a Breton farm where three generations camp together and Breton pride runs through everything. | pop, rock | active |
| La Route du Rock | FR | August, February | mid (9,000) | A cult indie festival in an 18th-century fort outside Saint-Malo, with beach afternoons in town. | indie, rock | active |
| Le Cabaret Vert | FR | August | large (25,000) | A green, volunteer-built festival in Rimbaud's home town in the Ardennes, mixing rock, rap and electronic music with comics and street arts. | pop, rock | active |
| Motocultor Festival | FR | August | mid (15,000) | Brittany's own metal festival, smaller and scrappier than Hellfest. | metal, punk | active |
| Download Festival Paris | FR | June | giant (40,000) | The French edition of the UK's Download, held on the Longchamp racecourse. | metal, rock | defunct 2016-2018 |
| Lollapalooza Paris | FR | July | giant (60,000) | The Paris branch of the American brand on the Longchamp racecourse: a young, mainstream crowd and big pop, rap and rock names in the same day. | pop, rock | active |
| Le Printemps de Bourges | FR | April | mid (15,000) | A spring city festival spread across halls, clubs and tents in a cathedral town. | pop, rock | active |
| Les Rencontres Trans Musicales | FR | December | mid (12,000) | Rennes's winter festival built entirely on discovery: most acts are unknown when booked. | indie, pop | active |
| Les Nuits de Fourvière | FR | June, July | small (4,500) | A summer season in Lyon's Roman amphitheatre on the hill. | rock, folk | active |
| Les Francofolies de La Rochelle | FR | July | large (30,000) | The home of French-language song, on the harbour of La Rochelle. | pop, folk | active |
| Musilac | FR | July | large (25,000) | A lakeside summer festival on Lac du Bourget in the Alps. | pop, rock | active |
| Dour Festival | BE | July | giant (45,000) | A wild, muddy Walloon festival with a long alternative streak: punk, metal, rap and techno on a dozen stages. | indie, punk | active |
| Primavera Sound | ES | May, June | giant (70,000) | The indie world's big annual meeting on a concrete seafront park in Barcelona. | indie, pop | active |
| Mad Cool Festival | ES | July | giant (60,000) | Madrid's mega-festival of big rock and alternative headliners on a purpose-built site on the city edge. | rock, pop | active |
| Bilbao BBK Live | ES | July | giant (40,000) | A festival on Kobetamendi hill above Bilbao, reached by shuttle bus, often in Basque drizzle. | rock, indie | active |
| FIB (Festival Internacional de Benicàssim) | ES | July | giant (40,000) | A beach-town festival on the Valencian coast, famous for its British crowd: sunburn by day, guitar bands by night. | pop, indie | active |
| Sonorama Ribera | ES | August | large (25,000) | Spain's home of Spanish-language indie in a Ribera del Duero wine town. | indie, pop | active |
| Resurrection Fest | ES | June, July | giant (40,000) | Spain's biggest metal and hardcore festival, in a Galician fishing town on the Atlantic. | metal, punk | active |
| Azkena Rock Festival | ES | June | large (20,000) | A rock and roll purist's festival in the Basque capital: garage, Americana, punk and classic hard rock for an older crowd in leather jackets. | rock, punk | active |
| Doctor Music Festival | ES | July | large (30,000) | A legendary 1990s festival in a remote Pyrenees valley, where a Barcelona promoter brought the biggest rock names to a village meadow. | rock, indie | defunct 1996-1998 (2000 edition in Asturias; 2019 revival cancelled) |
| Vida Festival | ES | June, July | mid (8,000) | A boutique festival in the woods of a country estate south of Barcelona, with stages tucked among the trees and a strong folk and songwriter side. | indie, folk | active |
| NOS Alive | PT | July | giant (55,000) | Lisbon's biggest festival on the riverside at Algés: three huge days of rock headliners that often play nowhere else in Iberia that summer. | rock, pop | active |
| Primavera Sound Porto | PT | June | large (35,000) | Primavera's smaller Atlantic sibling in Porto's city park: grass, lakes and ocean wind instead of Barcelona concrete. | indie, pop | active |
| Vodafone Paredes de Coura | PT | August | large (25,000) | A green river-beach festival in northern Portugal's hills, with a natural amphitheatre and people swimming in the Taboão river between sets. | indie, rock | active |
| Super Bock Super Rock | PT | July | large (25,000) | One of Portugal's oldest big festivals, sponsored by a beer brand. | pop, rock | active |
| MEO Sudoeste | PT | August | giant (40,000) | A huge beach-camping festival on the Alentejo coast, mostly for Portuguese teenagers celebrating the end of school. | pop, rock | active |
| Rock in Rio Lisboa | PT | June | giant (80,000) | The European branch of the Brazilian mega-brand, every two years. | pop, rock | active |
| Vagos Metal Fest | PT | August | mid (7,000) | Portugal's main metal festival, in a small coastal town near Aveiro. | metal | active |
| SWR Barroselas Metalfest | PT | April, May | small (3,000) | A cult extreme-metal gathering in a northern Portuguese village: grind, black and death metal for the underground, in a sports field. | metal, punk | active |
| Ypsigrock | IT | August | small (4,000) | A tiny, much-loved indie festival in a medieval Sicilian hill town, with the main stage in the square under the castle. | indie, pop | active |
| I-Days Milano | IT | June, July | giant (60,000) | A run of single-headliner stadium-scale days in Milan's racecourse park (earlier at Monza park). | rock, pop | active |
| Firenze Rocks | IT | June | giant (60,000) | Big rock and metal headliners in the Visarno Arena park in Florence. | rock, metal | active |
| Heineken Jammin' Festival | IT | June, July | giant (50,000) | Italy's big rock festival of the 2000s, which moved from the Imola racetrack to Venice's San Giuliano park and finally to the Milan fairgrounds. | rock, pop | defunct 1998-2012 |
| Gods of Metal | IT | June | large (25,000) | Italy's flagship metal festival for fifteen years, held around Milan, Monza and Bologna. | metal, rock | defunct (1997-2012, one-off return 2016) |
| Beaches Brew | IT | June | small (3,000) | A free festival at a beach bar on the Adriatic, booking garage, post-punk and odd indie bands. | indie, punk | active |
| TOdays Festival | IT | August | mid (5,000) | A city indie festival in a former industrial area of Turin, with a sharp, critics' taste in guitar bands and songwriters. | indie, pop | active |
| Pistoia Blues | IT | July | small (4,000) | One of Europe's oldest blues and rock festivals, in a Tuscan cathedral square. | rock, folk | active |
| Rockwave Festival | GR | June, July | large (25,000) | Greece's longest-running big rock festival, at a dusty event park north of Athens. | rock, metal | active |
| Release Athens | GR | June, July | mid (12,000) | A summer series of single-day shows at Plateia Nerou on the Athens seafront. | pop, rock | active |
| INmusic Festival | HR | June | large (30,000) | Croatia's biggest open-air festival, on two islands in Zagreb's Jarun lake. | indie, rock | active |
| EXIT Festival | RS | July | giant (50,000) | Born as a student protest in 2000, held inside the Petrovaradin Fortress above the Danube. | pop, rock | active |
| Arsenal Fest | RS | June | mid (15,000) | A festival inside an old 19th-century weapons factory in central Serbia. | rock, pop | active |
| Sziget Festival | HU | August | giant (80,000) | A week-long city of its own on an island in the Danube, with a huge international crowd camping under the trees. | pop, rock | active |
| VOLT Fesztivál | HU | June, July | large (25,000) | A Hungarian summer festival in a town on the Austrian border, younger and more Hungarian-focused than Sziget. | pop, rock | defunct 1993-2022 (succeeded by SopronFest) |
| Fishing on Orfű | HU | June | mid (8,000) | A small Hungarian-language festival by a lake in the hills near Pécs, built around the country's indie and rock bands. | indie, rock | active |
| Brutal Assault | CZ | August | large (20,000) | An extreme metal festival inside an 18th-century star fortress, with two main stages that alternate against the brick walls. | metal, punk | active |
| Colours of Ostrava | CZ | July | large (30,000) | A festival inside a decommissioned ironworks, with blast furnaces and gas holders as the backdrop. | pop, indie | active |
| Rock for People | CZ | June | large (35,000) | The Czech Republic's biggest rock festival, on a former airfield park. | rock, punk | active |
| Masters of Rock | CZ | July | large (22,000) | A power and melodic metal festival on the grounds of a plum-brandy distillery in Moravia. | metal, rock | active |
| Obscene Extreme | CZ | July | small (4,000) | The world's best-known grindcore festival, with costumes, inflatables, crowd-surfing in any outfit and an all-vegetarian kitchen. | metal, punk | active |
| Trutnov Open Air (TrutnOFF) | CZ | August | mid (15,000) | The 'Czech Woodstock': an underground festival broken up by communist police in 1987 and later backed by Václav Havel. | rock, indie | active |
| Pohoda | SK | July | large (30,000) | Slovakia's big independent festival on Trenčín airfield, with 16 stages covering rock, electronic, theatre and debate. | indie, pop | active |
| Open'er Festival | PL | July | giant (50,000) | Poland's biggest festival, on a military airfield by the Baltic coast. | pop, rock | active |
| Pol'and'Rock Festival | PL | July, August | giant (200,000) | A free festival for hundreds of thousands, run by a charity as a thank-you to its volunteers. | rock, punk | active |
| OFF Festival | PL | August | mid (10,000) | A curated alternative festival in a Katowice park, run by a Polish indie musician. | indie, punk | active |
| Mystic Festival | PL | June | large (25,000) | A metal festival in the Gdańsk shipyard, the birthplace of Solidarity: cranes, rust and heavy riffs. | metal, rock | active |
| Jarocin Festival | PL | July | mid (15,000) | The legendary punk and rock festival of communist Poland, where a generation of bands first played under censorship. | punk, rock | active |
| Positivus Festival | LV | July, August | large (25,000) | The Baltics' main international festival, born in a seaside pine forest at Salacgrīva and moved to Riga's Lucavsala island park in 2022. | pop, indie | active |
| Kilkim Žaibu | LT | June | mid (5,000) | An 'ethnic culture and extreme music' festival by a Samogitian lake: black, folk and pagan metal next to living-history camps and medieval combat. | metal, folk | active |
| Hard Rock Laager | EE | July | small (3,000) | A small Estonian metal camp in a forest village, where a few thousand people gather around doom, black and gothic metal headliners. | metal, prog | active |
| Electric Castle | RO | July | giant (50,000) | A festival around a ruined Transylvanian castle, with a castle courtyard full of art and a huge camping village. | pop, rock | active |
| ARTmania Festival | RO | July | mid (8,000) | A rock and metal festival in the medieval main square of Sibiu, with a soft spot for prog, symphonic and gothic bands. | metal, rock | active |
| Rockstadt Extreme Fest | RO | July, August | mid (15,000) | A fan-built metal festival at the foot of the Râșnov citadel in Transylvania, moving to a larger site at Ghimbav in 2026. | metal | active |
| Hills of Rock | BG | July | large (20,000) | Bulgaria's biggest rock and metal festival, at the Plovdiv rowing canal. | metal, rock | active |
| Spirit of Burgas | BG | August | large (20,000) | A Black Sea beach festival with its main stage on the sand of Burgas's Sea Garden. | pop, rock | defunct 2008-2013, 2015 |
| MetalDays (formerly MetalCamp) | SI | July | mid (12,000) | A week of metal by the emerald Soča river in the Julian Alps, with swimming and river beaches between sets. | metal | uncertain |
| Rock'n Coke | TR | July, September | large (35,000) | Istanbul's big international rock festival of the 2000s, held on a small airfield on the city's European side. | rock, pop | defunct 2003-2013 |
| Zeytinli Rock Festivali | TR | August | large (30,000) | A beach rock festival on the Aegean coast among olive groves, mostly for Turkish rock and its young fans. | rock, pop | active |
| InDNegev | IL | October, November | mid (8,000) | Israel's independent music festival in the western Negev desert: three days, five stages and about a hundred acts, nearly all of them new Israeli bands. | indie, pop | active |
| Jacob's Ladder Festival | IL | May, December | small (3,000) | Israel's 'friendliest festival': a folk, bluegrass, Celtic and blues gathering on the shore of the Sea of Galilee, started by English-speaking immigrants. | folk, rock | active |
| Tamar Festival | IL | October | mid (6,000) | A Sukkot festival of Israeli rock and songwriters at the foot of Masada by the Dead Sea, ending each night with sunrise sets on top of the mountain. | pop, rock | active |
| Red Sea Jazz Festival | IL | August, February | mid (5,000) | Israel's international jazz festival in the Red Sea resort of Eilat, with nine concerts a night across harbour venues. | prog, pop | active |
| Arad Festival | IL | July, August | large (20,000) | Israel's longest-running music festival, in a desert town above the Dead Sea. | rock, pop | active |
| Boombamela | IL | April | large (30,000) | A Passover beach festival modelled on India's Kumbh Mela: music, gurus, workshops, a family beach and a separate nudist beach. | pop, rock | active |
| Ein Gev Festival | IL | April | small (2,500) | The 'granddaddy of Israeli music festivals', held each Passover on a kibbutz by the Sea of Galilee. | pop, folk | active |
| Hutzot Hayotzer | IL | August | mid (6,000) | An international arts and crafts fair in an ancient reservoir below the Old City walls, with an Israeli pop or rock concert most nights. | pop, rock | active |
| Titans of Metal | IL | December | small (1,500) | A one-night all-star metal show at Tel Aviv's Theatron club: famous singers and players from big metal bands fronting a house band of Israeli musicians. | metal, rock | defunct (one-off, 2015) |
| Psycho Ward Fest | IL | September, October | small (800) | A one-day club marathon for Israel's own metal and metalcore bands, 13 to 21 acts in a single long night. | metal, punk | active |
| Kineret Open Air | IL | October | small (2,000) | A first-of-its-kind camping weekend for Israeli rock and metal bands by the Sea of Galilee, about 20 bands from Friday morning to Saturday night. | metal, rock | defunct (one edition, 2021) |
| Be Prog! My Friend | ES | September | small (1,000) | A small single-stage prog festival in Barcelona's mock Spanish village: no clashes, prog legends next to modern bands and local discoveries. | prog, metal | active |
| 2Days Prog + 1 | IT | September | small (2,000) | A village-square prog rock festival in Piedmont, mixing Italian prog with the international neo-prog and prog metal circuit. | prog, rock | active |
| Punk Rock Holiday | SI | August | mid (5,000) | A punk rock summer camp on the Soča river beach in the Alps, capped at about 5,000 people and with no barrier in front of the stage. | punk | active |
| Festival Interceltique de Lorient | FR | August | giant (80,000) | Ten days of Celtic music filling a Breton port town: pipe bands, a huge parade, Breton and Irish folk, and Celtic rock in a big marquee. | folk, rock | active |
| Festival Internacional do Mundo Celta de Ortigueira | ES | July | large (30,000) | A free Celtic folk festival in a small Galician port, started by the town's bagpipe school. | folk, rock | active |

Size buckets by typical daily attendance: giant 40,000+, large 20,000 to 40,000, mid 5,000 to 20,000, small under 5,000.

## Coverage

88 festivals: 78 active or recently active, 10 defunct or one-off (Download Paris, Doctor Music, Heineken Jammin', Gods of Metal, VOLT, Spirit of Burgas, Rock'n Coke, Titans of Metal, Kineret Open Air, plus MetalDays with an unclear status).

By country: France 16, Israel 11, Spain 11, Portugal 8, Italy 9, Czechia 6, Poland 5, Hungary 3, Romania 3, Greece 2, Serbia 2, Bulgaria 2, Turkey 2, Slovenia 2, and one each for Belgium, Croatia, Slovakia, Latvia, Lithuania and Estonia.

By size: 24 giant, 28 large, 22 mid, 14 small.

Festivals where a scene has a weight of 0.2 or more, by size:

| Scene | Giant | Large | Mid | Small | Total | Top scene at |
|---|---|---|---|---|---|---|
| pop | 17 | 16 | 8 | 2 | 43 | 24 |
| rock | 18 | 17 | 9 | 4 | 48 | 19 |
| indie | 8 | 10 | 8 | 2 | 28 | 17 |
| metal | 4 | 6 | 6 | 7 | 23 | 20 |
| folk | 1 | 3 | 1 | 4 | 9 | 3 |
| punk | 3 | 1 | 2 | 2 | 8 | 2 |
| prog | 0 | 0 | 2 | 2 | 4 | 3 |

Headliner pools: 898 entries in total. 487 come from Wikipedia lineup tables, 245 from press or festival pages, 166 are from memory and flagged.

### What the coverage means for a career

- **Rock, pop and indie** have a full ladder in every country: small boutique shows (Ypsigrock, La Route du Rock, Beaches Brew, Vida), mid-size national festivals (Sonorama, Paredes de Coura, InDNegev, OFF), and the giants (Primavera, Mad Cool, NOS Alive, Open'er, Sziget, Rock en Seine, Vieilles Charrues).
- **Metal** is strong and evenly spread from tiny to huge: SWR, Obscene Extreme, Hard Rock Laager, Kilkim Žaibu, then Brutal Assault, Masters of Rock, Rockstadt, Mystic, Hills of Rock, Resurrection Fest and Hellfest. A metal band can tour this region on festivals alone.
- **Punk** works mostly as a stage inside bigger events (Hellfest's Warzone, Resurrection's Chaos Stage, Dour's La Caverne, EXIT's Explosive stage). Punk-led festivals: Punk Rock Holiday, Jarocin, Azkena (garage/classic), Pol'and'Rock.
- **Folk** has two big Celtic festivals (Lorient, Ortigueira) and the Israeli folk scene (Jacob's Ladder, Ein Gev); otherwise folk acts fit the songwriter slots at Vida, Nuits de Fourvière, Colours of Ostrava and Pohoda.

## Gaps

- **Prog** is thin: Be Prog! My Friend (1,000 people), 2Days Prog + 1 (about 2,000), ARTmania and Hard Rock Laager (prog-leaning metal), plus the Red Sea Jazz Festival as a fusion stretch. No mid or large prog festival exists in this region as far as I found; the big prog events are in the north (the other agent's file) and in the UK.
- **Big folk festivals** outside the Celtic world: none found in Spain, Italy or central Europe at large scale.
- **Punk at giant size**: only Pol'and'Rock, which is really a rock-and-everything free festival.
- **Countries with one entry or none**: Croatia (only INmusic; its other big festivals are electronic), Slovakia (only Pohoda), the Baltics (one per country), Slovenia (one punk, one metal), Greece (two). Cyprus, Malta, North Macedonia, Bosnia, Montenegro, Albania, Ukraine, Belarus and Moldova are not covered.
- **Israel**: no recurring "Zappa / Barby" club festival exists that I could find. The Barby club in Tel Aviv closed around January 2024. The city-scale Israeli entries are Hutzot Hayotzer (Jerusalem), Titans of Metal (Theatron, Tel Aviv, 2015) and Psycho Ward Fest (Tel Aviv clubs). A game-made "Tel Aviv club weekend" would be the honest way to fill that slot.
- **Electronic festivals were skipped on purpose** (Sónar, Untold, Neversea, Outlook, Dimensions, Balaton Sound, Lovefest): no live band slots that fit the seven scenes.

## Most characterful finds

1. **Ypsigrock** (Sicily): main stage in a medieval castle square, and the "Ypsi Once" rule means a band can only ever play it once. A ready-made one-time career milestone.
2. **Tamar Festival** (Dead Sea): night shows at the foot of Masada, then sunrise acoustic sets on top of the mountain.
3. **EXIT** (Novi Sad): born as a student protest in 2000, held in a fortress over the Danube; left Serbia for a 2026 world tour after government pressure and announced a return for 2027.
4. **Obscene Extreme** (Trutnov): the world's best-known grindcore festival, with fancy dress, inflatables and an all-vegetarian kitchen.
5. **Trans Musicales** (Rennes, December): a festival built entirely on discovery, famous for booking acts years before they broke. The ideal "you were here first" event.

Also worth a look: Kilkim Žaibu (pagan metal plus living-history camps by a Lithuanian lake), Doctor Music (the 1990s Pyrenees festival with Bowie, Dylan and Lou Reed in a village meadow), Brutal Assault (two alternating main stages inside an 18th-century star fortress), Colours of Ostrava (stages among blast furnaces), and Trutnov (the "Czech Woodstock" broken up by communist police in 1987 and backed by Václav Havel). And for Yaniv personally: Time Out Israel lists Bones Garage on the 2017 InDNegev lineup.

## Uncertain or unconfirmed

- **Stage names** marked "name unconfirmed" in the JSON are placeholders (Rock en Seine's smaller stages, Mad Cool, BBK Live, Cabaret Vert, Motocultor, Primavera Porto and others). Confirmed stage names: Hellfest, Rock en Seine's Grande Scène, Eurockéennes, Vieilles Charrues, Main Square (Main Stage, Greenroom), Dour, Resurrection, Open'er (2016 list), Arsenal, Brutal Assault.
- **Headliner years from memory** (flagged in `check`): Firenze Rocks, I-Days, Gods of Metal, Lollapalooza Paris, Trans Musicales, Printemps de Bourges, Francofolies, Musilac, Sonorama, Vida, Super Bock Super Rock, Vagos, SWR, Beaches Brew, TOdays, Pistoia Blues, OFF, Mystic, Jarocin, Arad, parts of Hellfest and Rock in Rio Lisboa. These need a check against the festivals' own archives before any of them is shown as history in game.
- **Fishing on Orfű** has no source at all; it is a placeholder from memory.
- **MetalDays**: moved from Tolmin to Velenje in 2023; one report says it ended in 2024, another lists a 2026 lineup. Status left as "uncertain".
- **Positivus**: one Wikipedia line says 2026 was a one-day show at Mežaparks; not confirmed elsewhere.
- **Founding years in dispute**: Jacob's Ladder (1976 or 1978), Arad (1982 or 1983), Ein Gev (1943 or 1990), Hutzot Hayotzer (1967 or 1976), Trutnov (1987 unofficial, 1989 or 1990 official), Tamar (2010 is a placeholder), 2Days Prog (2010 is the first edition found).
- **Attendance** numbers are rough per-day estimates for gameplay, not audited figures. Pol'and'Rock's crowd claims (up to 750,000) are the festival's own.
- **Coordinates** are approximate site points (Kineret Open Air's exact site is unknown; Heineken Jammin' points at Venice-Mestre though it also used Imola and Rho; Positivus points at Riga's Lucavsala, not the old Salacgrīva site).
- **Arad 1995**: organisers scaled the festival down after a fatal crowd accident at that edition. It is mentioned only as festival history; no artist is linked to it.
- **Red Sea Jazz** is jazz, which isn't one of the seven scenes. Its mix leans on prog (for fusion); it probably works best as a special invite rather than a normal booking.
