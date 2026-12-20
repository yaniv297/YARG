# Rating real artists for a band-career game

You are rating real musicians for the career mode of a rhythm game. The player runs a made-up band in a
made-up music world, and real artists can turn up in its story: recommending the band, headlining a show
the band opens, naming the band as an influence, picking it for something they curate, or covering one of
its songs. Your numbers decide which artists fit which of those events and how much their word counts with
each audience. The player never sees the numbers.

- **Only positive or neutral events.** Nothing here is about anyone's private life.
- **All-time world.** Artists from every era are active at once, so rate each artist at their best-known
  lineup and sound, as if they were working today.
- **Never name songs or albums,** in the note or anywhere else.

## The seven scenes

A scene is an audience with its own taste. Each has branches, the musical directions inside it.

| Scene id | Scene | Branches |
|---|---|---|
| `indie` | Indie & alternative | slacker & lo-fi; jangle & indie pop; power pop; shoegaze & dream pop; alternative rock; post-punk; art rock; melancholic indie; garage revival; lo-fi songwriting; epics & slow builds |
| `rock` | Rock | classic hard rock; heartland; arena anthems; modern riff rock; grunge & 90s rock; classic rock songwriting; southern & boogie; glam; epics & long jams |
| `pop` | Pop | disco & dance; synth pop; modern pop; soul & motown pop; big ballads; britpop; funk pop |
| `punk` | Punk | 77 punk; pop punk; us underground; proto-punk & garage; goth & post-punk; modern uk punk; college & modern punk |
| `metal` | Metal | classic heavy metal; thrash & speed; groove & sludge; nu & alt metal; modern heavy; extreme & progressive; weird metal |
| `folk` | Folk & singer-songwriter | troubadours; country & americana; cosmic 70s songwriters; dark songwriters; wry storytellers; modern indie folk; chamber folk |
| `prog` | Prog | symphonic prog; dark 70s prog; space rock; prog pop; prog metal; avant & fusion; prog rock |

## Columns (in order)

| Column | What it means | Values |
|---|---|---|
| `artist_key` | Copy it exactly from the list. | text |
| `name` | Copy it from the list. Put it in double quotes if it has a comma. | text |
| `aff_indie` ... `aff_prog` | **Affinity**, one column per scene: how much the artist's music belongs to that scene. 0 none, 1 an occasional crossover, 2 clearly part of it, 3 the core of it. Most artists have one 3, a 2 or two, and 0 or 1 elsewhere. | 0-3 |
| `branches` | Up to three branch names from the table above, the ones the artist's music sits closest to, copied exactly and separated by `;`. | names |
| `sound_leaning` | How experimental or conventional their music is, across the career. 0 very experimental, 10 very conventional. Captain Beefheart and His Magic Band about 1, Bon Jovi about 9. | 0-10 |
| `stature` | **Reach**: their real commercial size at their peak. See the scale below. | 1-5 |
| `acclaim` | **Artistic reputation**: broad standing among critics and other musicians, across all scenes and apart from sales. A measurement, not a compliment: 0 doesn't mean bad music, only that their reputation carries no special artistic authority. **0** limited broader critical or artistic recognition (Dirty Honey, Vaudeville Smash). **1** respected but not especially celebrated artistically (Royal Blood, The Sheepdogs, Joe Bonamassa). **2** substantial critical recognition or artistic influence (Suede, The National, The Breeders). **3** exceptional artistic standing or historically significant influence (David Bowie, Bob Dylan, Television, Kate Bush, Fugazi). Keep 3 genuinely prestigious, even though this list is full of acclaimed artists. Not scene credibility: a specialist trusted inside one community without broad critical recognition stays 0 or 1 here. Size doesn't matter either way: Silver Jews can be 3. | 0-3 |
| `cred_indie` ... `cred_prog` | **Credibility**, one column per scene: how much that scene's listeners trust the artist's taste, apart from fame. 0 their word means nothing there, 1 some respect, 2 well respected, 3 a trusted figure whose nod makes fans go and listen. A small artist can be 3 (Stephen Malkmus in indie); a huge star can be 1. Credibility can be high where affinity is low (prog fans can respect a metal guitarist). | 0-3 |
| `cross_scene` | Scene ids outside their own where a link would still be believable, separated by `;`. Surprising but believable matches are welcome (a metal guitarist praising a folk record). Can be empty. | scene ids |
| `openness` | How readily they reach outside their own music: championing, touring with or collaborating with artists unlike them. A game tendency, so base it on their real record and guess where you have to. 0 stays in their lane, 1 now and then, 2 often, 3 famously open (David Bowie, Dave Grohl). | 0-3 |
| `known_in` | **Distinctive geographic strength**: where they are *disproportionately* popular compared with elsewhere, usually their home market or a country that took to them unusually strongly. Not every country where they tour or have a following. Pulp `gb`, The Tragically Hip `ca`, Rammstein `de`, The Chills `nz`, Manic Street Preachers `gb`, Aviv Guedj `il`. Lowercase two-letter country codes separated by `;`, usually one, at most three. `worldwide` only for artists equally huge everywhere (The Beatles), and then alone. | codes |
| `active_from` | First year the artist was active. | year |
| `active_to` | Last year active, or `active` if still going. | year or `active` |
| `breaks` | Splits and returns as `split-return` year pairs separated by `;`, e.g. `1996-2014`. Empty if none. | year pairs |
| `confidence` | `high` if you know the artist well, `medium` if somewhat, `low` if you don't really know them. For `low`, rate from what you know of their scene and era, and still fill every number. | high, medium, low |
| `note` | Optional, at most 12 words: what drove an unusual rating, or a correction to the draft. | text |

If the list gives a scene, tier or years for an artist, that's a draft to help you tell who is meant. Rate what
you know, and say so in the note if the draft looks wrong.

## Stature scale

- **1 cult**: a small, devoted following; mostly known to people who dig deep.
- **2 underground**: known across their scene, club and small-festival level.
- **3 established**: a steady international following, theatres and big festival stages.
- **4 major**: arena level, big hits, known well beyond their scene.
- **5 legend**: a household name across generations.

## The events (for context; not a column)

The game works out how likely each artist is to do each of these from your other numbers.

- `recommend`: praises the band's record in an interview, a post or on the radio.
- `headline`: headlines a show or tour the band opens for.
- `cite`: names the band as an influence or a favourite.
- `curate`: picks the band for a festival, playlist or compilation they put together.
- `cover`: plays one of the band's songs live or records it.
- `support`: opens a show the band headlines (mostly small acts, or a big one doing a favour).

## Answer format

Reply with **one CSV code block and nothing else**:

- the header line exactly as below;
- one row per artist, in the order given, with `artist_key` copied exactly;
- no blank numbers, no extra columns; quote any field that contains a comma.

```
artist_key,name,aff_indie,aff_rock,aff_pop,aff_punk,aff_metal,aff_folk,aff_prog,branches,sound_leaning,stature,acclaim,cred_indie,cred_rock,cred_pop,cred_punk,cred_metal,cred_folk,cred_prog,cross_scene,openness,known_in,active_from,active_to,breaks,confidence,note,scene,tier,vibes
```

## Vibe tags

One short list of tags, shared by artists and festivals, so the game can match them. Use only these, copied exactly:

| Tag | Means |
|---|---|
| `party` | dancing, a good time, drinks in hand |
| `singalong` | big choruses, anthems, the whole crowd singing |
| `heritage` | legends and veterans, nostalgic crowds |
| `connoisseur` | serious music fans, critics' favourites, deep cuts |
| `heavy` | loud, mosh pits, metal and hardcore |
| `rowdy` | sweaty, chaotic, punk spirit, DIY |
| `roots` | folk, country, americana, trad, acoustic |
| `late_night` | after dark, atmospheric, hypnotic, dreamy |
| `experimental` | art, avant-garde, odd and adventurous |
| `family` | all ages, gentle, picnic blankets |
| `buzz` | new and hyped, trend-setting, the cool crowd |
| `mainstream` | radio hits, chart pop, casual crowds |
| `chilled` | laid-back, sunny, mellow |

## Three extra columns, at the end of every row

These artists are new to the game, so give each one also:
- `scene`: their primary scene id (indie, rock, pop, punk, metal, folk, prog). Must be the scene where their affinity is highest.
- `tier`: one of legendary, major_international, established_alternative, respected_cult, specialist, smaller_independent.
- `vibes`: one to three vibe tags from the table above, separated by `;`, for what their shows feel like.

Each hint says which festivals they play, to help you tell who is meant.

## Artists to rate (batch 2 of 2, 365 artists)

- `the beatles` The Beatles (draft: Rock; legendary; active 1960-1970)
- `pavement` Pavement (draft: Indie & alternative; established alternative; active 1989-now)
- `television` Television (draft: Punk; respected cult; active 1973-2023)
- `opeth` Opeth (draft: Metal; established alternative; active 1990-now)
- `the bouncing souls` The Bouncing Souls (draft: ; ; plays Punk Rock Holiday, Riot Fest, The Fest)
- `bellowhead` Bellowhead (draft: ; ; plays Cambridge Folk Festival, Fairport's Cropredy Convention, Rudolstadt-Festival)
- `king gizzard the lizard wizard` King Gizzard & the Lizard Wizard (draft: ; ; plays Burg Herzberg Festival, Vodafone Paredes de Coura, Beaches Brew)
- `pierce the veil` Pierce the Veil (draft: ; ; plays Shaky Knees Music Festival, Riot Fest, Aftershock Festival)
- `accept` Accept (draft: ; ; plays Sweden Rock Festival, Gods of Metal, Rockwave Festival)
- `kings of leon` Kings of Leon (draft: ; ; plays Glastonbury Festival, Reading Festival, Leeds Festival)
- `capercaillie` Capercaillie (draft: ; ; plays Celtic Connections, Tonder Festival, Festival Interceltique de Lorient)
- `paradise lost` Paradise Lost (draft: ; ; plays Damnation Festival, Dynamo Open Air, Vagos Metal Fest)
- `enter shikari` Enter Shikari (draft: ; ; plays Reading Festival, Leeds Festival, Download Festival)
- `provinz` Provinz (draft: ; ; plays Hurricane Festival, Southside Festival, Lollapalooza Berlin)
- `rival sons` Rival Sons (draft: ; ; plays Ramblin' Man Fair, Azkena Rock Festival, Pistoia Blues)
- `rotting christ` Rotting Christ (draft: ; ; plays Vagos Metal Fest, SWR Barroselas Metalfest, Rockwave Festival)
- `cult of luna` Cult of Luna (draft: ; ; plays ArcTanGent, Damnation Festival, Eistnaflug)
- `placebo` Placebo (draft: ; ; plays Provinssi, Ilosaarirock, Pukkelpop)
- `the hives` The Hives (draft: ; ; plays Way Out West, Hultsfred Festival, Oya Festival)
- `feist` Feist (draft: ; ; plays Green Man, Les Nuits de Fourvière, Pitchfork Music Festival (Chicago))
- `mashina` Mashina (draft: ; ; plays Tamar Festival, Arad Festival, Hutzot Hayotzer)
- `def leppard` Def Leppard (draft: ; ; plays Download Festival, Monsters of Rock, Copenhell)
- `paolo nutini` Paolo Nutini (draft: ; ; plays Isle of Wight Festival, TRNSMT, T in the Park)
- `heart` Heart (draft: ; ; plays Lilith Fair, California Jam, Day on the Green)
- `tame impala` Tame Impala (draft: ; ; plays Flow Festival, Lowlands, Rock en Seine)
- `the 1975` The 1975 (draft: ; ; plays Reading Festival, Leeds Festival, Electric Picnic)
- `babymetal` Babymetal (draft: ; ; plays Rock am Ring, Rock im Park, Aftershock Festival)
- `dua lipa` Dua Lipa (draft: ; ; plays Glastonbury Festival, Mad Cool Festival, Sziget Festival)
- `bullet for my valentine` Bullet for My Valentine (draft: ; ; plays Download Festival, Sonisphere UK, 2000trees)
- `sleep token` Sleep Token (draft: ; ; plays Reading Festival, Download Festival, ArcTanGent)
- `keane` Keane (draft: ; ; plays Isle of Wight Festival, Latitude Festival, FIB (Festival Internacional de Benicàssim))
- `supergrass` Supergrass (draft: ; ; plays Truck Festival, Kendal Calling, Tramlines)
- `the avett brothers` The Avett Brothers (draft: ; ; plays Tonder Festival, Forecastle Festival, Newport Folk Festival)
- `kendrick lamar` Kendrick Lamar (draft: ; ; plays Roskilde Festival, Way Out West, Oya Festival)
- `hadag nahash` Hadag Nahash (draft: ; ; plays Tamar Festival, Arad Festival, Boombamela)
- `architects` Architects (draft: ; ; plays Download Festival, Bloodstock Open Air, Copenhell)
- `spock s beard` Spock's Beard (draft: ; ; plays Night of the Prog, NEARfest (North East Art Rock Festival), RoSfest (Rites of Spring Festival))
- `noel gallagher s high flying birds` Noel Gallagher's High Flying Birds (draft: ; ; plays Isle of Wight Festival, Latitude Festival, T in the Park)
- `shame` Shame (draft: ; ; plays Green Man, La Route du Rock, Les Rencontres Trans Musicales)
- `journey` Journey (draft: ; ; plays US Festival, California Jam, Day on the Green)
- `moonspell` Moonspell (draft: ; ; plays Vagos Metal Fest, SWR Barroselas Metalfest, Hard Rock Laager)
- `susanne sundfor` Susanne Sundfor (draft: ; ; plays Oya Festival, Bergenfest, Traena Festival)
- `lorna shore` Lorna Shore (draft: ; ; plays Bloodstock Open Air, Tuska, Wacken Open Air)
- `bad religion` Bad Religion (draft: ; ; plays Rebellion Festival, Ilosaarirock, Hurricane Festival)
- `obituary` Obituary (draft: ; ; plays Party.San Metal Open Air, Rockstadt Extreme Fest, Maryland Deathfest)
- `paramore` Paramore (draft: ; ; plays Reading Festival, Ruisrock, Rock for People)
- `punch brothers` Punch Brothers (draft: ; ; plays Jacob's Ladder Festival, Hardly Strictly Bluegrass, Telluride Bluegrass Festival)
- `twin atlantic` Twin Atlantic (draft: ; ; plays TRNSMT, T in the Park, 2000trees)
- `blossoms` Blossoms (draft: ; ; plays Isle of Wight Festival, Truck Festival, TRNSMT)
- `airbourne` Airbourne (draft: ; ; plays Ramblin' Man Fair, Sweden Rock Festival, Zwarte Cross)
- `steven wilson` Steven Wilson (draft: ; ; plays Night of the Prog, Montreux Jazz Festival, ARTmania Festival)
- `mj lenderman` MJ Lenderman (draft: ; ; plays Kilby Block Party, Pitchfork Music Festival (Chicago), Hopscotch Music Festival)
- `within temptation` Within Temptation (draft: ; ; plays Graspop Metal Meeting, Pinkpop, Zwarte Cross)
- `bon jovi` Bon Jovi (draft: ; ; plays Monsters of Rock, Slane Castle Concert, Rock am Ring)
- `amyl and the sniffers` Amyl and the Sniffers (draft: ; ; plays Rebellion Festival, Dour Festival, Beaches Brew)
- `kreator` Kreator (draft: ; ; plays Bloodstock Open Air, Damnation Festival, Zwarte Cross)
- `sea girls` Sea Girls (draft: ; ; plays Kendal Calling, Tramlines, Y Not Festival)
- `geese` Geese (draft: ; ; plays Outside Lands, Kilby Block Party, Shaky Knees Music Festival)
- `heilung` Heilung (draft: ; ; plays ArcTanGent, Copenhell, Tuska)
- `old crow medicine show` Old Crow Medicine Show (draft: ; ; plays Tonder Festival, Jacob's Ladder Festival, Stagecoach: California's Country Music Festival)
- `portishead` Portishead (draft: ; ; plays Latitude Festival, Ilosaarirock, Best Kept Secret)
- `kamasi washington` Kamasi Washington (draft: ; ; plays Red Sea Jazz Festival, Newport Jazz Festival, Big Ears Festival)
- `transatlantic` Transatlantic (draft: ; ; plays Night of the Prog, ARTmania Festival, NEARfest (North East Art Rock Festival))
- `stam1na` Stam1na (draft: ; ; plays Provinssi, Tuska, Ilosaarirock)
- `bjork` Bjork (draft: ; ; plays Electric Picnic, Roskilde Festival, Oya Festival)
- `chelsea wolfe` Chelsea Wolfe (draft: ; ; plays ArcTanGent, Roadburn, Psycho Las Vegas)
- `lúnasa` Lúnasa (draft: ; ; plays Jacob's Ladder Festival, Festival Interceltique de Lorient, Festival Internacional do Mundo Celta de Ortigueira)
- `hey` Hey (draft: ; ; plays Open'er Festival, Pol'and'Rock Festival, Jarocin Festival)
- `chalk` Chalk (draft: ; ; plays The Great Escape, Eurosonic Noorderslag (ESNS), Reeperbahn Festival)
- `powerwolf` Powerwolf (draft: ; ; plays Bloodstock Open Air, Tuska, Graspop Metal Meeting)
- `built to spill` Built to Spill (draft: ; ; plays Kilby Block Party, Pitchfork Music Festival (Chicago), Treefort Music Fest)
- `cage the elephant` Cage the Elephant (draft: ; ; plays Lollapalooza, Outside Lands, Summerfest)
- `brandi carlile` Brandi Carlile (draft: ; ; plays Stagecoach: California's Country Music Festival, Newport Folk Festival, Telluride Bluegrass Festival)
- `damien rice` Damien Rice (draft: ; ; plays Other Voices, Best Kept Secret, Down the Rabbit Hole)
- `orphaned land` Orphaned Land (draft: ; ; plays Titans of Metal, Psycho Ward Fest, Kineret Open Air)
- `måneskin` Måneskin (draft: ; ; plays Main Square Festival, Lollapalooza Paris, Musilac)
- `cate le bon` Cate Le Bon (draft: ; ; plays End of the Road, Green Man, La Route du Rock)
- `shredhead` Shredhead (draft: ; ; plays Titans of Metal, Psycho Ward Fest, Kineret Open Air)
- `korn` Korn (draft: ; ; plays Download Festival, Sonisphere UK, Copenhell)
- `gogol bordello` Gogol Bordello (draft: ; ; plays EXIT Festival, Arsenal Fest, Sziget Festival)
- `primordial` Primordial (draft: ; ; plays Damnation Festival, Vagos Metal Fest, SWR Barroselas Metalfest)
- `skunk anansie` Skunk Anansie (draft: ; ; plays Hurricane Festival, Southside Festival, Arsenal Fest)
- `kraftklub` Kraftklub (draft: ; ; plays Rock am Ring, Rock im Park, Hurricane Festival)
- `primus` Primus (draft: ; ; plays ArcTanGent, Lollapalooza, Aftershock Festival)
- `black pumas` Black Pumas (draft: ; ; plays Down the Rabbit Hole, Montreux Jazz Festival, Les Eurockéennes de Belfort)
- `social distortion` Social Distortion (draft: ; ; plays Azkena Rock Festival, Riot Fest, Punk Rock Bowling and Music Festival)
- `car seat headrest` Car Seat Headrest (draft: ; ; plays Primavera Sound, TOdays Festival, Pitchfork Music Festival (Chicago))
- `bad omens` Bad Omens (draft: ; ; plays Download Festival, Rock am Ring, Rock im Park)
- `billy talent` Billy Talent (draft: ; ; plays Bergenfest, Provinssi, Rock am Ring)
- `self esteem` Self Esteem (draft: ; ; plays Glastonbury Festival, Latitude Festival, Green Man)
- `scorpions` Scorpions (draft: ; ; plays Monsters of Rock, Bloodstock Open Air, Copenhell)
- `snow patrol` Snow Patrol (draft: ; ; plays Isle of Wight Festival, T in the Park, Tramlines)
- `alice cooper` Alice Cooper (draft: ; ; plays Bloodstock Open Air, Sonisphere UK, Sweden Rock Festival)
- `tom petty and the heartbreakers` Tom Petty and the Heartbreakers (draft: ; ; plays Bonnaroo Music and Arts Festival, Austin City Limits Music Festival, Outside Lands)
- `eric clapton` Eric Clapton (draft: ; ; plays BST Hyde Park, Smukfest, Summerfest)
- `the prodigy` The Prodigy (draft: ; ; plays Pukkelpop, Doctor Music Festival, Super Bock Super Rock)
- `thee oh sees` Thee Oh Sees (draft: ; ; plays Dour Festival, Beaches Brew, Outside Lands)
- `ty segall` Ty Segall (draft: ; ; plays La Route du Rock, Beaches Brew, Treefort Music Fest)
- `amenra` Amenra (draft: ; ; plays Damnation Festival, Eistnaflug, Graspop Metal Meeting)
- `sigur rós` Sigur Rós (draft: ; ; plays FIB (Festival Internacional de Benicàssim), Colours of Ostrava, Pohoda)
- `lankum` Lankum (draft: ; ; plays Green Man, Cambridge Folk Festival, Celtic Connections)
- `parkway drive` Parkway Drive (draft: ; ; plays Download Festival, Bloodstock Open Air, Copenhell)
- `tinariwen` Tinariwen (draft: ; ; plays Tamar Festival, Boombamela, Pickathon)
- `björk` Björk (draft: ; ; plays Rock en Seine, Les Eurockéennes de Belfort, Les Rencontres Trans Musicales)
- `sevendust` Sevendust (draft: ; ; plays Welcome to Rockville, Louder Than Life, Sick New World)
- `robert glasper` Robert Glasper (draft: ; ; plays Red Sea Jazz Festival, Newport Jazz Festival, Monterey Jazz Festival)
- `motorhead` Motorhead (draft: ; ; plays Monsters of Rock, Graspop Metal Meeting, Wacken Open Air)
- `death cab for cutie` Death Cab for Cutie (draft: ; ; plays Outside Lands, Summerfest, Boston Calling Music Festival)
- `amon amarth` Amon Amarth (draft: ; ; plays Bloodstock Open Air, Copenhell, Sweden Rock Festival)
- `the libertines` The Libertines (draft: ; ; plays T in the Park, Kendal Calling, Tramlines)
- `die toten hosen` Die Toten Hosen (draft: ; ; plays Rock am Ring, Rock im Park, Hurricane Festival)
- `xutos pontapés` Xutos & Pontapés (draft: ; ; plays NOS Alive, Super Bock Super Rock, MEO Sudoeste)
- `iceage` Iceage (draft: ; ; plays Roskilde Festival, NorthSide, Le Guess Who?)
- `van halen` Van Halen (draft: ; ; plays Monsters of Rock, Rock am Ring, Rock im Park)
- `my morning jacket` My Morning Jacket (draft: ; ; plays Bonnaroo Music and Arts Festival, Outside Lands, Forecastle Festival)
- `nine inch nails` Nine Inch Nails (draft: ; ; plays Roskilde Festival, Hultsfred Festival, Lowlands)
- `noah kahan` Noah Kahan (draft: ; ; plays Glastonbury Festival, BST Hyde Park, Electric Picnic)
- `sprints` Sprints (draft: ; ; plays The Great Escape, Eurosonic Noorderslag (ESNS), Reeperbahn Festival)
- `pain of salvation` Pain of Salvation (draft: ; ; plays Night of the Prog, ARTmania Festival, Be Prog! My Friend)
- `the lumineers` The Lumineers (draft: ; ; plays Colours of Ostrava, Boston Calling Music Festival, Firefly Music Festival)
- `ghost` Ghost (draft: ; ; plays Download Festival, Bloodstock Open Air, Roskilde Festival)
- `belle and sebastian` Belle and Sebastian (draft: ; ; plays Latitude Festival, Vida Festival, Vodafone Paredes de Coura)
- `the offspring` The Offspring (draft: ; ; plays Tons of Rock, Ruisrock, Lowlands)
- `anthrax` Anthrax (draft: ; ; plays Sonisphere UK, Sweden Rock Festival, Dynamo Open Air)
- `billie eilish` Billie Eilish (draft: ; ; plays Glastonbury Festival, Reading Festival, Electric Picnic)
- `disturbed` Disturbed (draft: ; ; plays Hills of Rock, Sonic Temple Art + Music Festival, Ozzfest)
- `the flower kings` The Flower Kings (draft: ; ; plays Night of the Prog, 2Days Prog + 1, NEARfest (North East Art Rock Festival))
- `kansas` Kansas (draft: ; ; plays NEARfest (North East Art Rock Festival), RoSfest (Rites of Spring Festival), California Jam)
- `kneecap` Kneecap (draft: ; ; plays The Great Escape, 2000trees, Electric Picnic)
- `kurt vile` Kurt Vile (draft: ; ; plays End of the Road, Green Man, La Route du Rock)
- `electric callboy` Electric Callboy (draft: ; ; plays Download Festival, Bloodstock Open Air, Copenhell)
- `the war on drugs` The War on Drugs (draft: ; ; plays End of the Road, Green Man, Roskilde Festival)
- `sam fender` Sam Fender (draft: ; ; plays Glastonbury Festival, Reading Festival, TRNSMT)
- `thin lizzy` Thin Lizzy (draft: ; ; plays Monsters of Rock, Slane Castle Concert, Ruisrock)
- `ehud banai` Ehud Banai (draft: ; ; plays Tamar Festival, Ein Gev Festival, Hutzot Hayotzer)
- `sturgill simpson` Sturgill Simpson (draft: ; ; plays Tonder Festival, Bonnaroo Music and Arts Festival, Forecastle Festival)
- `spiritbox` Spiritbox (draft: ; ; plays Download Festival, Copenhell, Tons of Rock)
- `jason isbell and the 400 unit` Jason Isbell and the 400 Unit (draft: ; ; plays Bergenfest, Austin City Limits Music Festival, Stagecoach: California's Country Music Festival)
- `highasakite` Highasakite (draft: ; ; plays Oya Festival, Bergenfest, Traena Festival)
- `earthless` Earthless (draft: ; ; plays Desertfest London, Psycho Las Vegas, Desert Daze)
- `the kooks` The Kooks (draft: ; ; plays Isle of Wight Festival, TRNSMT, Kendal Calling)
- `pennywise` Pennywise (draft: ; ; plays Rebellion Festival, Punk Rock Holiday, Punk Rock Bowling and Music Festival)
- `biffy clyro` Biffy Clyro (draft: ; ; plays Reading Festival, Leeds Festival, Download Festival)
- `turbonegro` Turbonegro (draft: ; ; plays Tons of Rock, Bergenfest, Azkena Rock Festival)
- `zz top` ZZ Top (draft: ; ; plays Monsters of Rock, Festival des Vieilles Charrues, Bilbao BBK Live)
- `cheap trick` Cheap Trick (draft: ; ; plays Azkena Rock Festival, Summerfest, California Jam)
- `vader` Vader (draft: ; ; plays Party.San Metal Open Air, Mystic Festival, Hard Rock Laager)
- `the doors` The Doors (draft: ; ; plays Isle of Wight Festival, Woodstock Music & Art Fair, Monterey International Pop Festival)
- `marillion` Marillion (draft: ; ; plays Ramblin' Man Fair, Rock am Ring, Rock im Park)
- `courteeners` Courteeners (draft: ; ; plays Leeds Festival, Isle of Wight Festival, TRNSMT)
- `arlo guthrie` Arlo Guthrie (draft: ; ; plays Tonder Festival, Philadelphia Folk Festival, Woodstock Music & Art Fair)
- `wednesday` Wednesday (draft: ; ; plays Kilby Block Party, Pitchfork Music Festival (Chicago), SXSW Music Festival)
- `first aid kit` First Aid Kit (draft: ; ; plays Cambridge Folk Festival, Tonder Festival, Way Out West)
- `behemoth` Behemoth (draft: ; ; plays Bloodstock Open Air, Damnation Festival, Inferno Metal Festival)
- `godspeed you black emperor` Godspeed You! Black Emperor (draft: ; ; plays ArcTanGent, Le Guess Who?, La Route du Rock)
- `jimmy eat world` Jimmy Eat World (draft: ; ; plays 2000trees, Greenfield Festival, Riot Fest)
- `katatonia` Katatonia (draft: ; ; plays Motocultor Festival, Hard Rock Laager, ARTmania Festival)
- `fleet foxes` Fleet Foxes (draft: ; ; plays End of the Road, Green Man, Way Out West)
- `lambrini girls` Lambrini Girls (draft: ; ; plays The Great Escape, Eurosonic Noorderslag (ESNS), Reeperbahn Festival)
- `balthazar` Balthazar (draft: ; ; plays Pukkelpop, Rock Werchter, Lowlands)
- `elbow` Elbow (draft: ; ; plays Glastonbury Festival, Latitude Festival, Kendal Calling)
- `bloc party` Bloc Party (draft: ; ; plays Latitude Festival, All Points East, Oxegen)
- `devin townsend` Devin Townsend (draft: ; ; plays Bloodstock Open Air, ArcTanGent, Brutal Assault)
- `rise against` Rise Against (draft: ; ; plays Nova Rock, Greenfield Festival, Punk Rock Holiday)
- `sophie hunger` Sophie Hunger (draft: ; ; plays Haldern Pop, Rudolstadt-Festival, Gurtenfestival)
- `interpol` Interpol (draft: ; ; plays Latitude Festival, All Points East, Oxegen)
- `alanis morissette` Alanis Morissette (draft: ; ; plays Bergenfest, Festival des Vieilles Charrues, Colours of Ostrava)
- `billy strings` Billy Strings (draft: ; ; plays Tonder Festival, Jacob's Ladder Festival, Bonnaroo Music and Arts Festival)
- `volbeat` Volbeat (draft: ; ; plays Download Festival, Roskilde Festival, Smukfest)
- `slipknot` Slipknot (draft: ; ; plays Download Festival, Sonisphere UK, Copenhell)
- `gary clark jr` Gary Clark Jr. (draft: ; ; plays Pistoia Blues, Austin City Limits Music Festival, BottleRock Napa Valley)
- `editors` Editors (draft: ; ; plays Oxegen, Pukkelpop, Rock Werchter)
- `sepultura` Sepultura (draft: ; ; plays Dynamo Open Air, Vagos Metal Fest, EXIT Festival)
- `stereophonics` Stereophonics (draft: ; ; plays Isle of Wight Festival, T in the Park, BST Hyde Park)
- `margo price` Margo Price (draft: ; ; plays Tonder Festival, Stagecoach: California's Country Music Festival, Newport Folk Festival)
- `rancid` Rancid (draft: ; ; plays Rebellion Festival, Punk Rock Bowling and Music Festival, Vans Warped Tour)
- `massive attack` Massive Attack (draft: ; ; plays All Points East, Oya Festival, Down the Rabbit Hole)
- `sigur ros` Sigur Ros (draft: ; ; plays Latitude Festival, Electric Picnic, Way Out West)
- `beastie boys` Beastie Boys (draft: ; ; plays Hurricane Festival, Southside Festival, EXIT Festival)
- `gazpacho` Gazpacho (draft: ; ; plays Night of the Prog, Be Prog! My Friend, NEARfest (North East Art Rock Festival))
- `michael kiwanuka` Michael Kiwanuka (draft: ; ; plays Glastonbury Festival, Green Man, Best Kept Secret)
- `matmatah` Matmatah (draft: ; ; plays Festival des Vieilles Charrues, Les Francofolies de La Rochelle, Festival Interceltique de Lorient)
- `thursday` Thursday (draft: ; ; plays 2000trees, Riot Fest, Furnace Fest)
- `aerosmith` Aerosmith (draft: ; ; plays Download Festival, Monsters of Rock, Sweden Rock Festival)
- `stevie nicks` Stevie Nicks (draft: ; ; plays BST Hyde Park, BottleRock Napa Valley, US Festival)
- `shaka ponk` Shaka Ponk (draft: ; ; plays Paleo Festival, Les Eurockéennes de Belfort, Main Square Festival)
- `pomme` Pomme (draft: ; ; plays Paleo Festival, Le Printemps de Bourges, Les Francofolies de La Rochelle)
- `thirty seconds to mars` Thirty Seconds to Mars (draft: ; ; plays Greenfield Festival, Main Square Festival, Heineken Jammin' Festival)
- `knocked loose` Knocked Loose (draft: ; ; plays With Full Force, Resurrection Fest, Riot Fest)
- `the head and the heart` The Head and the Heart (draft: ; ; plays Austin City Limits Music Festival, BottleRock Napa Valley, Firefly Music Festival)
- `robyn` Robyn (draft: ; ; plays Way Out West, Oya Festival, Flow Festival)
- `vampire weekend` Vampire Weekend (draft: ; ; plays Latitude Festival, Flow Festival, Primavera Sound)
- `europe` Europe (draft: ; ; plays Ramblin' Man Fair, Sweden Rock Festival, Rockwave Festival)
- `robert plant` Robert Plant (draft: ; ; plays Electric Picnic, Festival des Vieilles Charrues, Colours of Ostrava)
- `haim` Haim (draft: ; ; plays Glastonbury Festival, Latitude Festival, All Points East)
- `swans` Swans (draft: ; ; plays Le Guess Who?, Bad Bonn Kilbi, OFF Festival)
- `two door cinema club` Two Door Cinema Club (draft: ; ; plays Latitude Festival, Truck Festival, Kendal Calling)
- `frank turner` Frank Turner (draft: ; ; plays Cambridge Folk Festival, 2000trees, Punk Rock Holiday)
- `mono` Mono (draft: ; ; plays ArcTanGent, Eistnaflug, Roadburn)
- `in flames` In Flames (draft: ; ; plays Tons of Rock, Tuska, Wacken Open Air)
- `los planetas` Los Planetas (draft: ; ; plays Primavera Sound, Sonorama Ribera, Doctor Music Festival)
- `vetusta morla` Vetusta Morla (draft: ; ; plays Mad Cool Festival, Bilbao BBK Live, Sonorama Ribera)
- `the black crowes` The Black Crowes (draft: ; ; plays Azkena Rock Festival, Pistoia Blues, BottleRock Napa Valley)
- `heaven shall burn` Heaven Shall Burn (draft: ; ; plays Bloodstock Open Air, Graspop Metal Meeting, Wacken Open Air)
- `shlomo artzi` Shlomo Artzi (draft: ; ; plays Arad Festival, Ein Gev Festival, Hutzot Hayotzer)
- `mgła` Mgła (draft: ; ; plays SWR Barroselas Metalfest, Mystic Festival, Kilkim Žaibu)
- `phoenix` Phoenix (draft: ; ; plays Paleo Festival, Rock en Seine, Les Eurockéennes de Belfort)
- `dark funeral` Dark Funeral (draft: ; ; plays Party.San Metal Open Air, Vagos Metal Fest, SWR Barroselas Metalfest)
- `arlo parks` Arlo Parks (draft: ; ; plays Latitude Festival, All Points East, Down the Rabbit Hole)
- `capitão fausto` Capitão Fausto (draft: ; ; plays NOS Alive, Primavera Sound Porto, Vodafone Paredes de Coura)
- `jinjer` Jinjer (draft: ; ; plays Bloodstock Open Air, Brutal Assault, Rockstadt Extreme Fest)
- `band of horses` Band of Horses (draft: ; ; plays Bergenfest, Forecastle Festival, Sasquatch! Music Festival)
- `kult` Kult (draft: ; ; plays Open'er Festival, Pol'and'Rock Festival, Jarocin Festival)
- `franz ferdinand` Franz Ferdinand (draft: ; ; plays Latitude Festival, T in the Park, Oxegen)
- `animal collective` Animal Collective (draft: ; ; plays La Route du Rock, Pitchfork Music Festival (Chicago), Big Ears Festival)
- `sabaton` Sabaton (draft: ; ; plays Bloodstock Open Air, Sweden Rock Festival, Tuska)
- `florence and the machine` Florence and the Machine (draft: ; ; plays Reading Festival, Leeds Festival, Latitude Festival)
- `monica sex` Monica Sex (draft: ; ; plays Tamar Festival, Arad Festival, Kineret Open Air)
- `scardust` Scardust (draft: ; ; plays Titans of Metal, Psycho Ward Fest, Kineret Open Air)
- `inxs` INXS (draft: ; ; plays Rock am Ring, Rock im Park, Hurricane Festival)
- `dropkick murphys` Dropkick Murphys (draft: ; ; plays Rebellion Festival, Zwarte Cross, Greenfield Festival)
- `molly tuttle` Molly Tuttle (draft: ; ; plays Tonder Festival, Hardly Strictly Bluegrass, MerleFest)
- `the reytons` The Reytons (draft: ; ; plays Leeds Festival, TRNSMT, Kendal Calling)
- `ozric tentacles` Ozric Tentacles (draft: ; ; plays Burg Herzberg Festival, 2Days Prog + 1, ProgDay)
- `sick of it all` Sick of It All (draft: ; ; plays Dynamo Open Air, With Full Force, Resurrection Fest)
- `fontaines d c` Fontaines D.C. (draft: ; ; plays Glastonbury Festival, Reading Festival, End of the Road)
- `imagine dragons` Imagine Dragons (draft: ; ; plays Ruisrock, Ilosaarirock, Pinkpop)
- `bring me the horizon` Bring Me the Horizon (draft: ; ; plays Reading Festival, Leeds Festival, Download Festival)
- `taking back sunday` Taking Back Sunday (draft: ; ; plays Riot Fest, Furnace Fest, When We Were Young)
- `beach house` Beach House (draft: ; ; plays End of the Road, Haldern Pop, La Route du Rock)
- `indochine` Indochine (draft: ; ; plays Paleo Festival, Main Square Festival, Festival des Vieilles Charrues)
- `king diamond` King Diamond (draft: ; ; plays Copenhell, Tuska, Resurrection Fest)
- `pet shop boys` Pet Shop Boys (draft: ; ; plays Latitude Festival, Smukfest, Way Out West)
- `machine head` Machine Head (draft: ; ; plays Bloodstock Open Air, Sonisphere UK, Tuska)
- `nick cave the bad seeds` Nick Cave & The Bad Seeds (draft: ; ; plays Lowlands, Best Kept Secret, Paleo Festival)
- `saxon` Saxon (draft: ; ; plays Monsters of Rock, Bloodstock Open Air, Wacken Open Air)
- `mdou moctar` Mdou Moctar (draft: ; ; plays Le Guess Who?, Beaches Brew, OFF Festival)
- `louise attaque` Louise Attaque (draft: ; ; plays Festival des Vieilles Charrues, Le Printemps de Bourges, Les Francofolies de La Rochelle)
- `hozier` Hozier (draft: ; ; plays Electric Picnic, Slane Castle Concert, Other Voices)
- `clutch` Clutch (draft: ; ; plays Hellfest, Azkena Rock Festival, Louder Than Life)
- `charli xcx` Charli XCX (draft: ; ; plays Flow Festival, Lollapalooza, Outside Lands)
- `mosh ben ari` Mosh Ben-Ari (draft: ; ; plays Arad Festival, Boombamela, Hutzot Hayotzer)
- `eluveitie` Eluveitie (draft: ; ; plays Greenfield Festival, Kilkim Žaibu, MetalDays (formerly MetalCamp))
- `haloo helsinki` Haloo Helsinki! (draft: ; ; plays Ruisrock, Provinssi, Ilosaarirock)
- `spoon` Spoon (draft: ; ; plays Bonnaroo Music and Arts Festival, Austin City Limits Music Festival, BottleRock Napa Valley)
- `bilderbuch` Bilderbuch (draft: ; ; plays FM4 Frequency Festival, Donauinselfest, Gurtenfestival)
- `sum 41` Sum 41 (draft: ; ; plays Greenfield Festival, Rock for People, When We Were Young)
- `dimmu borgir` Dimmu Borgir (draft: ; ; plays Bloodstock Open Air, Inferno Metal Festival, Tuska)
- `sigrid` Sigrid (draft: ; ; plays Oya Festival, Bergenfest, Eurosonic Noorderslag (ESNS))
- `santana` Santana (draft: ; ; plays Montreux Jazz Festival, Pistoia Blues, Woodstock Music & Art Fair)
- `emmylou harris` Emmylou Harris (draft: ; ; plays Cambridge Folk Festival, Tonder Festival, Bergenfest)
- `watchhouse` Watchhouse (draft: ; ; plays Newport Folk Festival, Pickathon, MerleFest)
- `lake street dive` Lake Street Dive (draft: ; ; plays Bonnaroo Music and Arts Festival, Summerfest, Boston Calling Music Festival)
- `halestorm` Halestorm (draft: ; ; plays Download Festival, Summerfest, Welcome to Rockville)
- `boygenius` boygenius (draft: ; ; plays Oya Festival, Coachella Valley Music and Arts Festival, Governors Ball Music Festival)
- `jungle` Jungle (draft: ; ; plays All Points East, Flow Festival, Down the Rabbit Hole)
- `subterranean masquerade` Subterranean Masquerade (draft: ; ; plays Titans of Metal, Psycho Ward Fest, Kineret Open Air)
- `thrice` Thrice (draft: ; ; plays 2000trees, Furnace Fest, Vans Warped Tour)
- `wardruna` Wardruna (draft: ; ; plays Bloodstock Open Air, ArcTanGent, Tons of Rock)
- `steve hackett` Steve Hackett (draft: ; ; plays Ramblin' Man Fair, Night of the Prog, Be Prog! My Friend)
- `mumford sons` Mumford & Sons (draft: ; ; plays Cambridge Folk Festival, T in the Park, BST Hyde Park)
- `flogging molly` Flogging Molly (draft: ; ; plays Zwarte Cross, Pol'and'Rock Festival, Festival Interceltique de Lorient)
- `bill callahan` Bill Callahan (draft: ; ; plays End of the Road, Into the Great Wide Open, Le Guess Who?)
- `godsmack` Godsmack (draft: ; ; plays Pol'and'Rock Festival, Hills of Rock, Sonic Temple Art + Music Festival)
- `bob vylan` Bob Vylan (draft: ; ; plays Reading Festival, Leeds Festival, Rebellion Festival)
- `yeah yeah yeahs` Yeah Yeah Yeahs (draft: ; ; plays Rock en Seine, Primavera Sound, Lollapalooza)
- `black midi` Black Midi (draft: ; ; plays All Points East, Haldern Pop, Les Rencontres Trans Musicales)
- `the last dinner party` The Last Dinner Party (draft: ; ; plays Glastonbury Festival, Reading Festival, Latitude Festival)
- `thunder` Thunder (draft: ; ; plays Monsters of Rock, Ramblin' Man Fair, Sweden Rock Festival)
- `snail mail` Snail Mail (draft: ; ; plays Kilby Block Party, Pitchfork Music Festival (Chicago), Treefort Music Fest)
- `japanese breakfast` Japanese Breakfast (draft: ; ; plays Coachella Valley Music and Arts Festival, Austin City Limits Music Festival, Governors Ball Music Festival)
- `kasabian` Kasabian (draft: ; ; plays Isle of Wight Festival, TRNSMT, T in the Park)
- `florence the machine` Florence + the Machine (draft: ; ; plays Glastonbury Festival, BST Hyde Park, Slane Castle Concert)
- `yungblud` Yungblud (draft: ; ; plays Reading Festival, Leeds Festival, Pinkpop)
- `olivia rodrigo` Olivia Rodrigo (draft: ; ; plays BST Hyde Park, Roskilde Festival, Lollapalooza Berlin)
- `amorphis` Amorphis (draft: ; ; plays Sweden Rock Festival, Provinssi, Tuska)
- `stromae` Stromae (draft: ; ; plays Pukkelpop, Festival des Vieilles Charrues, Le Printemps de Bourges)
- `cmat` CMAT (draft: ; ; plays The Great Escape, Electric Picnic, Other Voices)
- `prophets of rage` Prophets of Rage (draft: ; ; plays Le Cabaret Vert, Download Festival Paris, Pol'and'Rock Festival)
- `aldous harding` Aldous Harding (draft: ; ; plays End of the Road, Into the Great Wide Open, Haldern Pop)
- `die arzte` Die Arzte (draft: ; ; plays Rock am Ring, Rock im Park, Hurricane Festival)
- `the snuts` The Snuts (draft: ; ; plays TRNSMT, Kendal Calling, Tramlines)
- `makaya mccraven` Makaya McCraven (draft: ; ; plays Newport Jazz Festival, Big Ears Festival, Monterey Jazz Festival)
- `mudhoney` Mudhoney (draft: ; ; plays Azkena Rock Festival, Ypsigrock, Bumbershoot)
- `altın gün` Altın Gün (draft: ; ; plays Les Rencontres Trans Musicales, Ypsigrock, Zeytinli Rock Festivali)
- `liam gallagher` Liam Gallagher (draft: ; ; plays Reading Festival, Leeds Festival, TRNSMT)
- `bombay bicycle club` Bombay Bicycle Club (draft: ; ; plays Latitude Festival, Truck Festival, All Points East)
- `courtney barnett` Courtney Barnett (draft: ; ; plays Newport Folk Festival, SXSW Music Festival, Pickathon)
- `lacuna coil` Lacuna Coil (draft: ; ; plays Motocultor Festival, Gods of Metal, Ozzfest)
- `teapacks` Teapacks (draft: ; ; plays Tamar Festival, Arad Festival, Boombamela)
- `insomnium` Insomnium (draft: ; ; plays Tuska, Vagos Metal Fest, Hard Rock Laager)
- `herbie hancock` Herbie Hancock (draft: ; ; plays Newport Jazz Festival, New Orleans Jazz & Heritage Festival, Monterey Jazz Festival)
- `eminem` Eminem (draft: ; ; plays T in the Park, Slane Castle Concert, Vans Warped Tour)
- `black country new road` Black Country, New Road (draft: ; ; plays End of the Road, Green Man, Lowlands)
- `the flaming lips` The Flaming Lips (draft: ; ; plays End of the Road, Way Out West, Oya Festival)
- `a day to remember` A Day to Remember (draft: ; ; plays Aftershock Festival, Furnace Fest, Vans Warped Tour)
- `rita` Rita (draft: ; ; plays Arad Festival, Ein Gev Festival, Hutzot Hayotzer)
- `catfish and the bottlemen` Catfish and the Bottlemen (draft: ; ; plays TRNSMT, Kendal Calling, FIB (Festival Internacional de Benicàssim))
- `epica` Epica (draft: ; ; plays Masters of Rock, ARTmania Festival, Hills of Rock)
- `waxahatchee` Waxahatchee (draft: ; ; plays Pitchfork Music Festival (Chicago), Newport Folk Festival, Hopscotch Music Festival)
- `avantasia` Avantasia (draft: ; ; plays Sweden Rock Festival, Gods of Metal, Masters of Rock)
- `iq` IQ (draft: ; ; plays 2Days Prog + 1, NEARfest (North East Art Rock Festival), RoSfest (Rites of Spring Festival))
- `mötley crüe` Mötley Crüe (draft: ; ; plays Hellfest, Gods of Metal, Welcome to Rockville)
- `foreigner` Foreigner (draft: ; ; plays Ramblin' Man Fair, California Jam, Day on the Green)
- `rockfour` Rockfour (draft: ; ; plays InDNegev, Arad Festival, Kineret Open Air)
- `berry sakharof` Berry Sakharof (draft: ; ; plays Tamar Festival, Arad Festival, Hutzot Hayotzer)
- `alcest` Alcest (draft: ; ; plays ArcTanGent, Roadburn, Motocultor Festival)
- `chappell roan` Chappell Roan (draft: ; ; plays Oya Festival, Lowlands, Lollapalooza)
- `arch enemy` Arch Enemy (draft: ; ; plays Bloodstock Open Air, Sweden Rock Festival, Wacken Open Air)
- `sharon van etten` Sharon Van Etten (draft: ; ; plays End of the Road, Into the Great Wide Open, Haldern Pop)
- `pallbearer` Pallbearer (draft: ; ; plays Desertfest London, Damnation Festival, Roadburn)
- `goldband` Goldband (draft: ; ; plays Lowlands, Down the Rabbit Hole, Eurosonic Noorderslag (ESNS))
- `the mary wallopers` The Mary Wallopers (draft: ; ; plays Celtic Connections, Electric Picnic, Tonder Festival)
- `bastille` Bastille (draft: ; ; plays OpenAir St. Gallen, Main Square Festival, Lollapalooza Paris)
- `aurora` Aurora (draft: ; ; plays Oya Festival, Bergenfest, Traena Festival)
- `asian dub foundation` Asian Dub Foundation (draft: ; ; plays Arsenal Fest, Trutnov Open Air (TrutnOFF), Spirit of Burgas)
- `english teacher` English Teacher (draft: ; ; plays Leeds Festival, Truck Festival, The Great Escape)
- `mercyful fate` Mercyful Fate (draft: ; ; plays Bloodstock Open Air, Tuska, Dynamo Open Air)
- `bon iver` Bon Iver (draft: ; ; plays Glastonbury Festival, Latitude Festival, Way Out West)
- `annenmaykantereit` AnnenMayKantereit (draft: ; ; plays Hurricane Festival, Southside Festival, Lollapalooza Berlin)
- `kings of convenience` Kings of Convenience (draft: ; ; plays Bergenfest, Traena Festival, Vida Festival)
- `papa roach` Papa Roach (draft: ; ; plays Rock am Ring, Rock im Park, Nova Rock)
- `phish` Phish (draft: ; ; plays Doctor Music Festival, Bonnaroo Music and Arts Festival, Outside Lands)
- `aviv geffen` Aviv Geffen (draft: ; ; plays Tamar Festival, Arad Festival, Hutzot Hayotzer)
- `limp bizkit` Limp Bizkit (draft: ; ; plays Sonisphere UK, Graspop Metal Meeting, Greenfield Festival)
- `fat dog` Fat Dog (draft: ; ; plays The Great Escape, Eurosonic Noorderslag (ESNS), Reeperbahn Festival)
- `lukas graham` Lukas Graham (draft: ; ; plays Roskilde Festival, NorthSide, Smukfest)
- `khruangbin` Khruangbin (draft: ; ; plays Green Man, Down the Rabbit Hole, Montreux Jazz Festival)
- `tedeschi trucks band` Tedeschi Trucks Band (draft: ; ; plays Pistoia Blues, Bonnaroo Music and Arts Festival, MerleFest)
- `kiss` Kiss (draft: ; ; plays Download Festival, Monsters of Rock, Copenhell)
- `quimby` Quimby (draft: ; ; plays Sziget Festival, VOLT Fesztivál, Fishing on Orfű)
- `leftover salmon` Leftover Salmon (draft: ; ; plays Treefort Music Fest, Telluride Bluegrass Festival, Philadelphia Folk Festival)
- `alt j` alt-J (draft: ; ; plays Latitude Festival, Best Kept Secret, Pohoda)
- `tyler childers` Tyler Childers (draft: ; ; plays Forecastle Festival, Stagecoach: California's Country Music Festival, Newport Folk Festival)
- `dave matthews band` Dave Matthews Band (draft: ; ; plays Outside Lands, Boston Calling Music Festival, BottleRock Napa Valley)
- `wanda` Wanda (draft: ; ; plays Hurricane Festival, Southside Festival, Nova Rock)
- `talisk` Talisk (draft: ; ; plays Celtic Connections, Tonder Festival, Festival Interceltique de Lorient)
- `alvvays` Alvvays (draft: ; ; plays Primavera Sound, Primavera Sound Porto, Ypsigrock)
- `blind guardian` Blind Guardian (draft: ; ; plays Wacken Open Air, Gods of Metal, Release Athens)
- `walkways` Walkways (draft: ; ; plays Titans of Metal, Psycho Ward Fest, Kineret Open Air)
- `wet leg` Wet Leg (draft: ; ; plays Glastonbury Festival, Reading Festival, Isle of Wight Festival)
- `sting` Sting (draft: ; ; plays Main Square Festival, Rock in Rio Lisboa, Colours of Ostrava)
- `foals` Foals (draft: ; ; plays Latitude Festival, Truck Festival, Lowlands)
- `primal scream` Primal Scream (draft: ; ; plays T in the Park, Kendal Calling, Tramlines)
- `lana del rey` Lana Del Rey (draft: ; ; plays Glastonbury Festival, Electric Picnic, Way Out West)
- `trivium` Trivium (draft: ; ; plays Download Festival, Bloodstock Open Air, Sonisphere UK)
- `tryo` Tryo (draft: ; ; plays Festival des Vieilles Charrues, Le Printemps de Bourges, Les Francofolies de La Rochelle)
- `foo fighters` Foo Fighters (draft: ; ; plays Glastonbury Festival, Reading Festival, Leeds Festival)
- `kvelertak` Kvelertak (draft: ; ; plays Copenhell, Oya Festival, Tons of Rock)
- `beatsteaks` Beatsteaks (draft: ; ; plays Rock am Ring, Rock im Park, Hurricane Festival)
- `altin gun` Altin Gun (draft: ; ; plays Eurosonic Noorderslag (ESNS), Le Guess Who?, Rudolstadt-Festival)
- `bloodywood` Bloodywood (draft: ; ; plays Bloodstock Open Air, Wacken Open Air, Summer Breeze Open Air)
- `the lathums` The Lathums (draft: ; ; plays Kendal Calling, Tramlines, Y Not Festival)
- `kaizers orchestra` Kaizers Orchestra (draft: ; ; plays Oya Festival, Tons of Rock, Bergenfest)
- `black label society` Black Label Society (draft: ; ; plays Sweden Rock Festival, Pol'and'Rock Festival, Louder Than Life)
- `girl in red` girl in red (draft: ; ; plays Roskilde Festival, Oya Festival, Eurosonic Noorderslag (ESNS))
- `public enemy` Public Enemy (draft: ; ; plays Dour Festival, Pitchfork Music Festival (Chicago), Hopscotch Music Festival)
- `anathema` Anathema (draft: ; ; plays Night of the Prog, ARTmania Festival, Be Prog! My Friend)
- `testament` Testament (draft: ; ; plays Bloodstock Open Air, Dynamo Open Air, Gods of Metal)
- `the xx` The xx (draft: ; ; plays All Points East, Electric Picnic, Down the Rabbit Hole)
- `lola marsh` Lola Marsh (draft: ; ; plays InDNegev, Tamar Festival, Ein Gev Festival)
- `joan baez` Joan Baez (draft: ; ; plays Cambridge Folk Festival, Newport Folk Festival, Woodstock Music & Art Fair)
- `the vaccines` The Vaccines (draft: ; ; plays Truck Festival, Y Not Festival, FIB (Festival Internacional de Benicàssim))
- `hatebreed` Hatebreed (draft: ; ; plays With Full Force, Resurrection Fest, Brutal Assault)
- `kaiser chiefs` Kaiser Chiefs (draft: ; ; plays Kendal Calling, Tramlines, Oxegen)
