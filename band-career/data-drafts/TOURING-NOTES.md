# Touring notes (draft for the design grilling)

Status: data and design notes only. Nothing here is loaded by the game, and nothing in the Sim or in `Assets/StreamingAssets/BandCareer/` was changed. **Every number in this note and in the draft city files is a placeholder** until the grilling and CareerSim settle it.

Roadmap context: DECISIONS.md "Roadmap ideas" (touring beyond London comes soon after albums; S2 keeps release fans per scene as "elsewhere"), S2 spec (15% London / 85% elsewhere, world size per scene), S1-rules §3 to §4.5 (city data, attendance, booking).

## 1. What is in this folder

- `cities/*.json`: 17 draft city files in the london.json format: Manchester, Glasgow, Bristol, Dublin, Paris, Berlin, Amsterdam, Brussels, Copenhagen, Stockholm, Barcelona, Madrid, Milan, Prague, Warsaw, New York, Los Angeles.
- `validate_cities.py`: checks every draft file and prints a ladder report. Run `python3 band-career/data-drafts/validate_cities.py` from the repo root.

### Format

Same fields as london.json (`format`, `id`, `name`, `currency`, `note`, `sceneAudience`, `venues` with `id`, `name`, `area`, `capacity`, `scenes`), plus four new top-level fields for travel and grouping:

| Field | Example | Use |
|---|---|---|
| `country` | `"DE"` | ISO code; visas, work permits, language later |
| `region` | `"Central Europe"` | groups for fan reach (section 3) and tour routing |
| `lat`, `lon` | `52.52, 13.405` | distances between cities (section 4) |
| `currencyCode` | `"EUR"` | conversion if fees are shown in local money |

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

(T1 up to 150, T2 up to 400, T3 up to 1,000, T4 up to 2,500, T5 up to 5,000.)

Most gaps are real and at the top: in most cities the one or two 2,500 to 5,000 venues are generalist rock and pop halls, and the next step up is an arena. That matches the game: a folk or prog act's top is a concert hall at T4. The T1 gaps (pop in Amsterdam, Copenhagen, Warsaw; prog in Milan) mean a band starting there would begin at a T2 venue, which needs a forecast. Glasgow, Bristol, Dublin, Brussels and Madrid have no T5 venue under 5,000 in the data (Glasgow's next step is the OVO Hydro, Brussels' is Forest National, Dublin's is 3Arena).

Like the London metal fix, each city has small dedicated metal and punk venues where they exist (for example The Gryphon in Bristol, Ivory Blacks in Glasgow, Le Klub in Paris, Saint Vitus in New York, Slaughter Club and Legend Club in Milan, Klub 007 Strahov in Prague, VooDoo Club in Warsaw, Pub Anchor in Stockholm, Mayhem in Copenhagen), and folk and prog get their pub-sized venues too (The Cobblestone, Zimmer 16, The Baked Potato, Smalls, Glenn Miller Café, Reduta).

Left out on purpose: venues over 5,000 (Zénith Paris 6,300, AFAS Live 6,000, Forest National, Greek Theatre 5,900, Radio City, all arenas), O2 ABC Glasgow (closed since the 2018 fire), Debaser in Stockholm (closed).

## 2. sceneAudience: how the numbers were made

Placeholder formula, scaled from London (metro about 14 million, total about 352,000 scene gig-goers):

`sceneAudience[c][s] = London[s] x (metro[c] / 14m) x gigGoing[c] x strength[c][s]`, rounded to 500 (1,000 above 20,000).

- `gigGoing`: 1.0 for UK, Ireland, Berlin, Amsterdam, the Nordics; 0.9 Brussels, New York, LA; 0.85 Prague; 0.8 Paris, Spain; 0.75 Milan, Warsaw.
- `strength` per scene, relative to London's mix. The calls made: Glasgow and Manchester indie strong, Glasgow and Dublin folk strong, Bristol punk and folk strong, Berlin punk and indie strong (its electronic scene is out of our seven), Stockholm metal very strong (1.8) and pop and prog strong, Copenhagen and Warsaw and Prague metal strong, Amsterdam and Milan prog strong, Paris, Madrid and LA pop heavy, New York indie and punk strong.
- Metro sizes used (millions): Manchester 2.8, Glasgow 1.8, Bristol 1.0, Dublin 1.5, Paris 12, Berlin 4.5, Amsterdam 2.5, Brussels 2.1, Copenhagen 2.1, Stockholm 2.4, Barcelona 5.6, Madrid 6.8, Milan 4.3, Prague 2.7, Warsaw 3.1, New York 20, LA 13.

These set diminishing returns per city exactly as London's do (S1-rules §4.4). The open question is whether they should also cap a city's fans (section 6).

## 3. Spreading the elsewhere fans across cities

S2 keeps `elsewhere[s]` (devoted and casual) as one pool per scene. A tour needs to know how many of them live in, say, Berlin.

**Proposal (placeholder):** don't store a location for each fan. Work out a city's share when it's needed:

`share(c, s) = modelled x sceneAudience[c][s] x reach[region(c)] / sum over all draft cities of (sceneAudience x reach)`

`elsewhereIn(c, s) = elsewhere[s] x share(c, s)`

- `modelled` (0.4): the part of the elsewhere pool that lives in a city we model. The rest live in towns we don't have; they still listen, stream and buy, they just can't come to a gig.
- `reach` by region, for a London band (how far releases travel without touring): UK 1.0, Ireland 0.8, Western Europe and Nordics 0.5, Central and Southern Europe 0.35, North America 0.3.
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

Distances from London (km, straight line): Bristol 170, Manchester 262, Brussels 321, Paris 344, Amsterdam 358, Dublin 463, Glasgow 555, Berlin 932, Copenhagen 956, Milan 959, Prague 1,034, Barcelona 1,139, Madrid 1,263, Stockholm 1,433, Warsaw 1,449, New York 5,570, LA 8,756.

Example runs (straight-line legs, km):
- UK and Ireland: London 170 Bristol 227 Manchester 295 Glasgow 308 Dublin (sea). Five gigs in five or six days.
- Northern Europe: London 344 Paris 264 Brussels 173 Amsterdam 576 Berlin 355 Copenhagen 522 Stockholm. Amsterdam to Berlin is about 720 km by road (long drive); Copenhagen to Stockholm about 650.
- Central: Berlin 281 Prague 517 Warsaw.
- South: Paris 831 Barcelona 505 Madrid (Paris to Barcelona needs a travel day).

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

1. **Elsewhere fans by city:** computed share (3a), moved into the city on first booking (3b), or regional from the start (3c)?
2. **Reach:** does a London band's release reach Europe and the US at those placeholder strengths? Does language matter (English-language bands in Paris or Madrid)? Should touring a region raise its reach for later releases?
3. **Unlocking cities:** are all cities open from day one, or unlocked by elsewhere fans, an album, an agent or a label? UK cities first, then Europe, then the US?
4. **Tours as a unit, or free booking anywhere?** Can a band book one gig in Manchester on a Saturday and come home, or only whole tours?
5. **Money:** show fees in local currency (€, kr, zł, Kč, $) or keep everything in £? Should fees and costs scale by city (Stockholm dearer, Warsaw cheaper) or stay by tier?
6. **sceneAudience per city:** only diminishing returns, as in London, or also a cap on a city's fans?
7. **Fatigue:** per city (playing Berlin twice in a month tires Berlin, not Paris)? London's mild fatigue rules assume one city.
8. **Travel time:** does Continue run through travel days, and do long drives or jet lag cost anything on the night (execution, mastery) or only money?
9. **Support slots:** opening for a bigger band in a new city as the way in (ties to "an offer to open for a real band" in the random events idea)?
10. **Festivals:** separate from tours, later? Summer festivals are the other main way bands reach new cities.
11. **Starting city:** DECISIONS.md says the player will later choose a starting city. If so, "London / elsewhere" becomes "home / elsewhere" and these files are the choice list. Which cities can be a start?
12. **Venue ids:** unique across the whole world (as the drafts are now, checked against london.json too), or only within a city?
13. **Bad shows abroad:** does live reputation (S1 3-in-5 rule) work per city or across the whole band?
14. **Visas and paperwork:** US work visas, post-Brexit carnets for EU touring. Flavour and cost, or leave out?
15. **More cities:** Helsinki, Oslo, Gothenburg, Hamburg, Cologne, Vienna, Lisbon, Toronto, Chicago, Tokyo, Melbourne? Smaller UK cities (Leeds, Birmingham, Brighton, Nottingham)?
16. **Over 5,000:** a T6 for arenas and Zénith-size halls when bands get that big?
17. **3D venues (T37):** the same "named venue, then tier + main scene" lookup should work for every city as long as venue ids are unique.

## 7. Sources and confidence

Capacities and what each venue books come from the venues' official websites and their Wikipedia articles as I know them (for example Ancienne Belgique, Paradiso, Melkweg, Vega, Barrowland Ballroom, King Tut's, Vicar Street, Le Bataclan, L'Olympia, La Cigale, Columbiahalle, Tempodrom, SO36, Razzmatazz, La Riviera, Alcatraz, Fabrique, Lucerna, Forum Karlín, Progresja, Stodoła, Torwar, Bowery Ballroom, Brooklyn Steel, Terminal 5, Beacon Theatre, Hammerstein Ballroom, The Troubadour, Whisky a Go Go, The Wiltern, Hollywood Palladium). Figures are rounded standing capacities; halls and theatres use seated capacity. They were not all fetched live in this pass. Spot checks done online on 2026-12-15:

- K.B. Hallen (Copenhagen): about 4,500 for concerts, rebuilt and reopened December 2018 (Wikipedia, kbhallen.dk).
- Annexet (Stockholm): about 3,400 standing (Wikipedia); still booking concerts in 2026 (Songkick, Stereoboard).
- Fibber Magees (Dublin): rock and metal venue since 1979, gigs listed through 2025 and 2026 (Concert Archives, ma.to).
- VooDoo Club (Warsaw): active metal venue, shows listed into 2027 (ebilet.pl, last.fm, Shazam).
- Stockholm small metal venues: deathdoom.com's Stockholm metal guides (Pub Anchor, Fryshuset, Slaktkyrkan, Hus 7, Nalen and Nalen Klubb). A "Kraken" metal bar could not be confirmed, so it was left out.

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
- New York: Gold Sounds.
- Los Angeles: The Smell, Cafe NELA, Five Star Bar.

Scene weights are judgement calls from what each venue is known for, not measured booking data.
