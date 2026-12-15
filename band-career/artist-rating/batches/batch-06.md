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
| `indie` | Indie & alternative | slacker & lo-fi; jangle & indie pop; shoegaze & dream pop; alternative rock; post-punk; art rock; melancholic indie; garage revival; lo-fi songwriting |
| `rock` | Rock | classic hard rock; heartland; arena anthems; modern riff rock; grunge & 90s rock; classic rock songwriting; southern & boogie; glam |
| `pop` | Pop | disco & dance; synth pop; modern pop; soul & motown pop; power pop; big ballads; britpop; funk pop |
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
| `acclaim` | **Artistic reputation**: their standing among critics and other musicians, across all scenes and apart from sales. 0 little regard, 1 respected, 2 highly regarded, 3 among the most admired of their time. Silver Jews and Michael Jackson can both be 3; a big-selling act can be 0 or 1. | 0-3 |
| `cred_indie` ... `cred_prog` | **Credibility**, one column per scene: how much that scene's listeners trust the artist's taste, apart from fame. 0 their word means nothing there, 1 some respect, 2 well respected, 3 a trusted figure whose nod makes fans go and listen. A small artist can be 3 (Stephen Malkmus in indie); a huge star can be 1. Credibility can be high where affinity is low (prog fans can respect a metal guitarist). | 0-3 |
| `cross_scene` | Scene ids outside their own where a link would still be believable, separated by `;`. Surprising but believable matches are welcome (a metal guitarist praising a folk record). Can be empty. | scene ids |
| `openness` | How readily they reach outside their own music: championing, touring with or collaborating with artists unlike them. A game tendency, so base it on their real record and guess where you have to. 0 stays in their lane, 1 now and then, 2 often, 3 famously open (David Bowie, Dave Grohl). | 0-3 |
| `known_in` | Where they are especially well known, as lowercase two-letter country codes separated by `;` (`gb;ie`, `il`, `us;ca`), or `worldwide` for artists big everywhere. At least one value. | codes |
| `roles` | The events the artist could believably take, separated by `;`. See the list below. Most artists can `recommend`; leave a role out only when it really wouldn't fit. | role ids |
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

## Roles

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
artist_key,name,aff_indie,aff_rock,aff_pop,aff_punk,aff_metal,aff_folk,aff_prog,branches,sound_leaning,stature,acclaim,cred_indie,cred_rock,cred_pop,cred_punk,cred_metal,cred_folk,cred_prog,cross_scene,openness,known_in,roles,active_from,active_to,breaks,confidence,note
```

## Artists to rate (batch 6 of 6, 79 artists)

- `the beatles` The Beatles (draft: Rock; legendary; active 1960-1970)
- `pavement` Pavement (draft: Indie & alternative; established alternative; active 1989-now)
- `television` Television (draft: Punk; respected cult; active 1973-2023)
- `opeth` Opeth (draft: Metal; established alternative; active 1990-now)
- `big thief` Big Thief (draft: Folk & singer-songwriter; established alternative; active 2015-now)
- `van der graaf generator` Van der Graaf Generator (draft: Prog; respected cult; active 1967-now)
- `symphony x` Symphony X (draft: Metal; specialist; active 1994-now)
- `leprous` Leprous (draft: Prog; specialist; active 2001-now)
- `kyuss` Kyuss (draft: Metal; respected cult; active 1987-1995)
- `nick cave and the bad seeds` Nick Cave and the Bad Seeds (draft: Folk & singer-songwriter; established alternative; active 1983-now)
- `no point baby` No Point Baby (draft: Indie & alternative; smaller independent; Israeli indie rock band, albums Pro and 8 1/2 (2021))
- `depeche mode` Depeche Mode (draft: Pop; major international; active 1980-now)
- `nekrogoblikon` Nekrogoblikon (draft: Metal; smaller independent; active 2006-now)
- `plini` Plini (draft: Prog; smaller independent; still active; Sydney guitarist)
- `kikagaku moyo` Kikagaku Moyo (draft: Prog; smaller independent; active from 2012; Tokyo band)
- `girafot` Girafot (draft: Indie & alternative; smaller independent; Israeli alt-rock band (Hebrew for Giraffes), album Gag (2006))
- `at the gates` At the Gates (draft: Metal; specialist; active from 1990)
- `mannequin pussy` Mannequin Pussy (draft: Punk; smaller independent; active 2010-now)
- `the drums` The Drums (draft: Indie & alternative; smaller independent; active 2008-now)
- `cannibal corpse` Cannibal Corpse (draft: Metal; specialist; active 1988-now)
- `paul simon` Paul Simon (draft: Folk & singer-songwriter; major international; still active; solo)
- `buffalo springfield` Buffalo Springfield (draft: Folk & singer-songwriter; established alternative; active 1966-1968)
- `minor threat` Minor Threat (draft: Punk; specialist; active 1980-1983)
- `low` Low (draft: Indie & alternative; specialist; active 1993-2022; Duluth slowcore band)
- `pool kids` Pool Kids (draft: Punk; smaller independent; still active; Florida band)
- `gojira` Gojira (draft: Metal; established alternative; active 1996-now)
- `idles` IDLES (draft: Punk; established alternative; active 2009-now)
- `turnstile` Turnstile (draft: Punk; established alternative; active 2010-now)
- `wilco` Wilco (draft: Indie & alternative; established alternative; active 1994-now)
- `parliament` Parliament (draft: Pop; specialist; George Clinton's funk band)
- `phoebe bridgers` Phoebe Bridgers (draft: Folk & singer-songwriter; established alternative; active 2014-now)
- `muse` Muse (draft: Prog; major international; active 1994-now)
- `george harrison` George Harrison (draft: Rock; major international; active until 2001; solo, formerly of The Beatles)
- `avenged sevenfold` Avenged Sevenfold (draft: Metal; major international; active 1999-now)
- `michael jackson` Michael Jackson (draft: Pop; legendary)
- `madness` Madness (draft: Pop; established alternative; active 1976-now)
- `haunt` Haunt (draft: Metal; smaller independent; active 2015-now; Californian band)
- `grateful dead` Grateful Dead (draft: Folk & singer-songwriter; major international; active 1965-1995)
- `explosions in the sky` Explosions in the Sky (draft: Indie & alternative; specialist; active 1999-now)
- `the clash` The Clash (draft: Punk; legendary; active 1976-1986)
- `stephen malkmus` Stephen Malkmus (draft: Indie & alternative; respected cult; active 2000-now; solo, formerly of Pavement)
- `richard dawson` Richard Dawson (draft: Folk & singer-songwriter; smaller independent; still active; Newcastle singer-songwriter)
- `pacifica` Pacifica (draft: Indie & alternative; smaller independent; indie rock band, albums Freak Scene (2023), In Your Face! (2025))
- `the interrupters` The Interrupters (draft: Punk; respected cult; active 2011-now)
- `avril lavigne` Avril Lavigne (draft: Punk; major international; active 2002-now)
- `green day` Green Day (draft: Punk; major international; active 1987-now)
- `fleetwood mac` Fleetwood Mac (draft: Pop; major international; active from 1967)
- `death from above 1979` Death from Above 1979 (draft: Punk; respected cult; active 2001-now)
- `muddy waters` Muddy Waters (draft: Rock; specialist; active until 1983)
- `kraftwerk` Kraftwerk (draft: Pop; specialist; active 1970-now)
- `talk talk` Talk Talk (draft: Prog; respected cult; active 1981-1991)
- `emperor` Emperor (draft: Metal; specialist; Norwegian black metal)
- `squid` Squid (draft: Prog; respected cult; still active; Brighton band)
- `arctic monkeys` Arctic Monkeys (draft: Indie & alternative; major international; active 2002-now)
- `megadeth` Megadeth (draft: Metal; major international; active 1983-now)
- `sorry` Sorry (draft: Indie & alternative; smaller independent; active 2017-now; London band fronted by Asha Lorenz)
- `mgmt` MGMT (draft: Pop; established alternative; active 2002-now)
- `frankie cosmos` Frankie Cosmos (draft: Indie & alternative; smaller independent; still active; Greta Kline's New York band)
- `the walkmen` The Walkmen (draft: Indie & alternative; respected cult; active 2000-now)
- `alison krauss` Alison Krauss (draft: Folk & singer-songwriter; specialist; still active)
- `radiohead` Radiohead (draft: Indie & alternative; legendary; active 1985-now)
- `stevie wonder` Stevie Wonder (draft: Pop; legendary; active 1961-now)
- `iron maiden` Iron Maiden (draft: Metal; legendary; active 1975-now)
- `nick drake` Nick Drake (draft: Folk & singer-songwriter; respected cult; active 1968-1974)
- `helmet` Helmet (draft: Metal; respected cult; active 1989-now)
- `rammstein` Rammstein (draft: Metal; major international; German industrial metal)
- `johnny cash` Johnny Cash (draft: Folk & singer-songwriter; legendary; active 1954-2003)
- `sufjan stevens` Sufjan Stevens (draft: Folk & singer-songwriter; established alternative; active 1999-now)
- `origami angel` Origami Angel (draft: Punk; smaller independent; active 2016-now)
- `crosby stills nash young` Crosby, Stills, Nash & Young (draft: Folk & singer-songwriter; major international; active from 1968)
- `gregory alan isakov` Gregory Alan Isakov (draft: Folk & singer-songwriter; smaller independent; still active)
- `townes van zandt` Townes Van Zandt (draft: Folk & singer-songwriter; respected cult; active until 1997)
- `kadavar` Kadavar (draft: Rock; smaller independent; active 2010-now; Berlin band)
- `radio free alice` Radio Free Alice (draft: Indie & alternative; smaller independent; still active; Melbourne band)
- `tool` Tool (draft: Prog; major international; active 1990-now)
- `boris` Boris (draft: Metal; specialist; active 1992-now; Tokyo band)
- `napalm death` Napalm Death (draft: Metal; specialist; active 1981-now)
- `bill withers` Bill Withers (draft: Pop; specialist; active 1970-1985)
- `led zeppelin` Led Zeppelin (draft: Rock; legendary; active 1968-1980)
