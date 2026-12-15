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

## Artists to rate (batch 4 of 6, 84 artists)

- `the beatles` The Beatles (draft: Rock; legendary; active 1960-1970)
- `pavement` Pavement (draft: Indie & alternative; established alternative; active 1989-now)
- `television` Television (draft: Punk; respected cult; active 1973-2023)
- `opeth` Opeth (draft: Metal; established alternative; active 1990-now)
- `mogwai` Mogwai (draft: Indie & alternative; specialist; active 1995-now)
- `refused` Refused (draft: Punk; specialist; active from 1991)
- `arcade fire` Arcade Fire (draft: Indie & alternative; major international; active 2001-now)
- `judee sill` Judee Sill (draft: Folk & singer-songwriter; respected cult; active until 1979)
- `the cars` The Cars (draft: Pop; established alternative; active 1976-2011)
- `the mountain goats` The Mountain Goats (draft: Folk & singer-songwriter; respected cult; active 1991-now)
- `dream theater` Dream Theater (draft: Prog; major international; active 1985-now)
- `pup` PUP (draft: Punk; smaller independent; active 2010-now)
- `purple mountains` Purple Mountains (draft: Folk & singer-songwriter; respected cult; active 2018-2019; David Berman's last project)
- `cream` Cream (draft: Rock; established alternative; active 1966-2005)
- `chic` Chic (draft: Pop; specialist; still active)
- `starcrawler` Starcrawler (draft: Rock; smaller independent; active 2015-now; Los Angeles band)
- `the chieftains` The Chieftains (draft: Folk & singer-songwriter; specialist; active from 1962)
- `bauhaus` Bauhaus (draft: Punk; respected cult; active from 1978)
- `prefab sprout` Prefab Sprout (draft: Pop; respected cult; active from 1978)
- `rage against the machine` Rage Against the Machine (draft: Metal; major international; active from 1991)
- `echo the bunnymen` Echo & the Bunnymen (draft: Indie & alternative; respected cult; active 1978-now)
- `type o negative` Type O Negative (draft: Metal; respected cult; active 1989-2010)
- `garbage` Garbage (draft: Pop; established alternative; active 1993-now)
- `abba` ABBA (draft: Pop; legendary; active from 1972)
- `marvin gaye` Marvin Gaye (draft: Pop; legendary; active 1961-1984)
- `big star` Big Star (draft: Indie & alternative; respected cult; active 1971-2010)
- `the alan parsons project` The Alan Parsons Project (draft: Prog; established alternative; active 1975-1990)
- `graveyard` Graveyard (draft: Rock; smaller independent; active 2006-now; Gothenburg band)
- `queens of the stone age` Queens of the Stone Age (draft: Rock; major international; active 1996-now)
- `mahavishnu orchestra` Mahavishnu Orchestra (draft: Prog; specialist; active from 1971)
- `dire straits` Dire Straits (draft: Rock; major international; active 1977-1995)
- `jeff buckley` Jeff Buckley (draft: Folk & singer-songwriter; established alternative; active 1991-1997)
- `robbie williams` Robbie Williams (draft: Pop; major international; active 1996-now; solo)
- `violent femmes` Violent Femmes (draft: Punk; established alternative; active 1980-now)
- `the strokes` The Strokes (draft: Indie & alternative; major international; active 1998-now)
- `the gaslight anthem` The Gaslight Anthem (draft: Rock; established alternative; active 2005-now)
- `vaudeville smash` Vaudeville Smash (draft: Pop; smaller independent; still active; Melbourne disco-funk band)
- `t rex` T. Rex (draft: Rock; established alternative; active 1967-1977)
- `modest mouse` Modest Mouse (draft: Indie & alternative; established alternative; active 1992-now)
- `sonic youth` Sonic Youth (draft: Indie & alternative; established alternative; active 1981-2011)
- `aviv guedj` Aviv Guedj (draft: Indie & alternative; smaller independent; Israeli alt-rock singer-songwriter, albums Tfila Leyachid (2009), Yeladim Shel Meagrim (2013))
- `joy division` Joy Division (draft: Indie & alternative; established alternative; active 1976-1980)
- `the smiths` The Smiths (draft: Indie & alternative; legendary; active 1982-1987)
- `mott the hoople` Mott the Hoople (draft: Rock; respected cult; active 1969-1974)
- `voivod` Voivod (draft: Metal; respected cult; active 1982-now)
- `magma` Magma (draft: Prog; specialist; active 1969-now)
- `my bloody valentine` My Bloody Valentine (draft: Indie & alternative; respected cult; active 1983-now)
- `bonny light horseman` Bonny Light Horseman (draft: Folk & singer-songwriter; smaller independent; active 2018-now)
- `jeff beck` Jeff Beck (draft: Rock; specialist; active until 2023)
- `the moody blues` The Moody Blues (draft: Prog; established alternative; active from 1964)
- `the white stripes` The White Stripes (draft: Rock; major international; active 1997-2011)
- `motörhead` Motörhead (draft: Metal; legendary; active 1975-2015)
- `american football` American Football (draft: Punk; specialist; active 1997-now)
- `fugazi` Fugazi (draft: Punk; respected cult; active 1987-2003)
- `hellripper` Hellripper (draft: Metal; smaller independent; active 2014-now)
- `parquet courts` Parquet Courts (draft: Indie & alternative; respected cult; active 2010-now)
- `deftones` Deftones (draft: Metal; established alternative; active 1988-now)
- `joe bonamassa` Joe Bonamassa (draft: Rock; specialist; still active)
- `faye webster` Faye Webster (draft: Folk & singer-songwriter; smaller independent; still active)
- `enslaved` Enslaved (draft: Metal; specialist; active 1991-now)
- `billy joel` Billy Joel (draft: Pop; major international; still active)
- `patti smith` Patti Smith (draft: Punk; legendary; active 1974-now)
- `the zombies` The Zombies (draft: Pop; respected cult; active 1961-now)
- `teenage fanclub` Teenage Fanclub (draft: Indie & alternative; respected cult; active 1989-now)
- `can` Can (draft: Prog; respected cult; active 1968-1979)
- `prince` Prince (draft: Pop; legendary; active until 2016)
- `good flying birds` Good Flying Birds (draft: Indie & alternative; smaller independent; still active)
- `deafheaven` Deafheaven (draft: Metal; established alternative; active 2010-now)
- `the dismemberment plan` The Dismemberment Plan (draft: Indie & alternative; respected cult; active from 1993)
- `van morrison` Van Morrison (draft: Folk & singer-songwriter; major international; still active)
- `iggy pop` Iggy Pop (draft: Punk; legendary; active 1977-now; solo, formerly of The Stooges)
- `aretha franklin` Aretha Franklin (draft: Pop; legendary; active 1956-2018)
- `the exploding hearts` The Exploding Hearts (draft: Punk; smaller independent; active 2001-2003)
- `gang of four` Gang of Four (draft: Punk; respected cult; active 1977-now)
- `moon safari` Moon Safari (draft: Prog; smaller independent; still active; Swedish band)
- `procol harum` Procol Harum (draft: Prog; respected cult; active from 1967)
- `hatchie` Hatchie (draft: Pop; smaller independent; still active; Brisbane singer Harriette Pilbeam)
- `guns n roses` Guns N' Roses (draft: Rock; major international; active 1985-now)
- `brand new` Brand New (draft: Punk; established alternative; Long Island emo / post-hardcore)
- `riverside` Riverside (draft: Prog; specialist; active 2001-now; Polish band)
- `manic street preachers` Manic Street Preachers (draft: Rock; established alternative; active 1986-now)
- `frozen soul` Frozen Soul (draft: Metal; smaller independent; active 2018-now)
- `the replacements` The Replacements (draft: Punk; respected cult; active from 1979)
- `superorganism` Superorganism (draft: Pop; smaller independent; active 2017-now)
