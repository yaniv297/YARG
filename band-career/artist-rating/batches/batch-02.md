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

## Artists to rate (batch 2 of 6, 84 artists)

- `the beatles` The Beatles (draft: Rock; legendary; active 1960-1970)
- `pavement` Pavement (draft: Indie & alternative; established alternative; active 1989-now)
- `television` Television (draft: Punk; respected cult; active 1973-2023)
- `opeth` Opeth (draft: Metal; established alternative; active 1990-now)
- `tom waits` Tom Waits (draft: Folk & singer-songwriter; established alternative; active 1971-now)
- `the stone roses` The Stone Roses (draft: Indie & alternative; established alternative; active 1983-2017)
- `sex pistols` Sex Pistols (draft: Punk; legendary; active from 1975)
- `fall out boy` Fall Out Boy (draft: Punk; major international; active 2001-now)
- `fiona apple` Fiona Apple (draft: Indie & alternative; established alternative; still active)
- `wire` Wire (draft: Punk; respected cult; active 1976-now)
- `judas priest` Judas Priest (draft: Metal; legendary; active 1969-now)
- `jake xerxes fussell` Jake Xerxes Fussell (draft: Folk & singer-songwriter; smaller independent; still active)
- `wytch hazel` Wytch Hazel (draft: Metal; smaller independent; active 2011-now)
- `kate bush` Kate Bush (draft: Prog; legendary; still active)
- `magazine` Magazine (draft: Punk; respected cult; active 1977-2011)
- `al green` Al Green (draft: Pop; specialist; still active)
- `men i trust` Men I Trust (draft: Pop; smaller independent; active 2014-now; Montreal band)
- `mike oldfield` Mike Oldfield (draft: Prog; established alternative)
- `dressed like boys` Dressed Like Boys (draft: Indie & alternative; smaller independent; still active; Belgian singer-songwriter Jelle Denturck's project)
- `faith no more` Faith No More (draft: Metal; established alternative; active from 1979)
- `chon` Chon (draft: Prog; smaller independent; still active)
- `nilsson` Nilsson (draft: Pop; respected cult; active until 1994)
- `pixies` Pixies (draft: Indie & alternative; major international; active 1986-now)
- `roy orbison` Roy Orbison (draft: Pop; major international; active until 1988)
- `etta marcus` Etta Marcus (draft: Indie & alternative; smaller independent; still active; London singer-songwriter)
- `buzzcocks` Buzzcocks (draft: Punk; established alternative; active 1976-now)
- `agalloch` Agalloch (draft: Metal; respected cult; active 1995-2016)
- `paul mccartney` Paul McCartney (draft: Pop; legendary; active 1970-now; solo and with Wings)
- `nofx` NOFX (draft: Punk; specialist; active 1983-2024)
- `blur` Blur (draft: Indie & alternative; major international; active 1988-now)
- `weezer` Weezer (draft: Pop; major international; active 1992-now)
- `elton john` Elton John (draft: Pop; legendary; still active)
- `john prine` John Prine (draft: Folk & singer-songwriter; established alternative; active 1971-2020)
- `little barrie` Little Barrie (draft: Rock; smaller independent; London trio)
- `fairport convention` Fairport Convention (draft: Folk & singer-songwriter; specialist; active 1967-now)
- `oasis` Oasis (draft: Rock; major international; active 1991-now)
- `the crane wives` The Crane Wives (draft: Folk & singer-songwriter; smaller independent; active 2008-now; Grand Rapids band)
- `free` Free (draft: Rock; respected cult; active 1968-1973)
- `neil young` Neil Young (draft: Rock; legendary; still active)
- `the lemon twigs` The Lemon Twigs (draft: Rock; smaller independent; active 2014-now)
- `peter gabriel` Peter Gabriel (draft: Prog; major international; still active; solo, formerly of Genesis)
- `steeleye span` Steeleye Span (draft: Folk & singer-songwriter; specialist; active 1969-now)
- `r e m` R.E.M. (draft: Indie & alternative; legendary; active 1980-2011)
- `yard act` Yard Act (draft: Punk; respected cult; active 2019-now; Leeds band)
- `the sheepdogs` The Sheepdogs (draft: Rock; smaller independent; still active; Saskatoon band)
- `elvis presley` Elvis Presley (draft: Rock; legendary; active 1954-1977)
- `mitski` Mitski (draft: Indie & alternative; established alternative; active 2012-now)
- `camera obscura` Camera Obscura (draft: Indie & alternative; respected cult; active 1996-now)
- `screaming trees` Screaming Trees (draft: Rock; respected cult; active 1985-2000)
- `metallica` Metallica (draft: Metal; legendary; active 1981-now)
- `kiwi jr` Kiwi Jr. (draft: Indie & alternative; smaller independent; still active; Toronto band)
- `haken` Haken (draft: Prog; specialist; active 2007-now)
- `dinosaur jr` Dinosaur Jr. (draft: Indie & alternative; established alternative; active 1984-now)
- `spirit adrift` Spirit Adrift (draft: Metal; smaller independent; active 2015-now)
- `todd rundgren` Todd Rundgren (draft: Pop; respected cult; still active)
- `nightwish` Nightwish (draft: Metal; specialist; active 1996-now)
- `men an tol` Men An Tol (draft: Indie & alternative; smaller independent; alternative band, album This Land (2025))
- `station model violence` Station Model Violence (draft: Punk; smaller independent; small band, song Falling Down (a Yaniv V2 upgrade))
- `getdown services` Getdown Services (draft: Pop; smaller independent; still active; English duo)
- `the handsome family` The Handsome Family (draft: Folk & singer-songwriter; respected cult; active 1993-now)
- `conjurer` Conjurer (draft: Metal; smaller independent; active 2014-now; English band)
- `gram parsons` Gram Parsons (draft: Folk & singer-songwriter; respected cult; active until 1973)
- `lostprophets` Lostprophets (draft: Rock; established alternative; Welsh alt rock)
- `talking heads` Talking Heads (draft: Indie & alternative; established alternative; active 1975-1991)
- `black pistol fire` Black Pistol Fire (draft: Rock; smaller independent; still active; Austin duo)
- `grey` Grey (draft: Prog; smaller independent; Israeli prog-rock band, album Ish Katan Sovel (2011))
- `the killers` The Killers (draft: Rock; major international; active 2001-now)
- `jack white` Jack White (draft: Rock; established alternative; active 2011-now; solo, formerly of The White Stripes)
- `camel` Camel (draft: Prog; established alternative; active 1971-now)
- `duran duran` Duran Duran (draft: Pop; major international; active 1978-now)
- `magdalena bay` Magdalena Bay (draft: Pop; smaller independent; active 2016-now)
- `alice in chains` Alice in Chains (draft: Metal; established alternative; active 1987-now)
- `sublime` Sublime (draft: Punk; established alternative; active 1988-1996)
- `the specials` The Specials (draft: Punk; specialist; active from 1977)
- `bruce springsteen` Bruce Springsteen (draft: Rock; legendary; active 1972-now)
- `red hot chili peppers` Red Hot Chili Peppers (draft: Rock; major international; active 1983-now)
- `andrew bird` Andrew Bird (draft: Folk & singer-songwriter; established alternative; still active)
- `crowded house` Crowded House (draft: Pop; established alternative; active 1985-now)
- `carcass` Carcass (draft: Metal; specialist; active 1985-now)
- `minutemen` Minutemen (draft: Punk; respected cult; active 1980-1985)
- `elder` Elder (draft: Prog; smaller independent; active 2006-now)
- `converge` Converge (draft: Punk; specialist; active 1990-now)
- `warren zevon` Warren Zevon (draft: Folk & singer-songwriter; respected cult; active until 2003)
- `fountains of wayne` Fountains of Wayne (draft: Pop; respected cult; active 1995-2013)
