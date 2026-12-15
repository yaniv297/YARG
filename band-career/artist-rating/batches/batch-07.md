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
| `cred_indie` ... `cred_prog` | **Credibility**, one column per scene: how much that scene's listeners trust the artist's taste, apart from fame. 0 their word means nothing there, 1 some respect, 2 well respected, 3 a trusted figure whose nod makes fans go and listen. A small artist can be 3 (Stephen Malkmus in indie); a huge star can be 1. Credibility can be high where affinity is low (prog fans can respect a metal guitarist). | 0-3 |
| `cross_scene` | Scene ids outside their own where a link would still be believable, separated by `;`. Surprising but believable matches are welcome (a metal guitarist praising a folk record). Can be empty. | scene ids |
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

## Answer format

Reply with **one CSV code block and nothing else**:

- the header line exactly as below;
- one row per artist, in the order given, with `artist_key` copied exactly;
- no blank numbers, no extra columns; quote any field that contains a comma.

```
artist_key,name,aff_indie,aff_rock,aff_pop,aff_punk,aff_metal,aff_folk,aff_prog,branches,sound_leaning,stature,cred_indie,cred_rock,cred_pop,cred_punk,cred_metal,cred_folk,cred_prog,cross_scene,roles,active_from,active_to,breaks,confidence,note
```

## Artists to rate (batch 7 of 16, 29 artists)

- `the beatles` The Beatles (draft: Rock; legendary; active 1960-1970)
- `pavement` Pavement (draft: Indie & alternative; established alternative; active 1989-now)
- `television` Television (draft: Punk; respected cult; active 1973-2023)
- `opeth` Opeth (draft: Metal; established alternative; active 1990-now)
- `procol harum` Procol Harum (draft: Prog; respected cult; active from 1967)
- `the dismemberment plan` The Dismemberment Plan (draft: Indie & alternative; respected cult; active from 1993)
- `at the gates` At the Gates (draft: Metal; specialist; active from 1990)
- `etta marcus` Etta Marcus (draft: Indie & alternative; smaller independent; still active; London singer-songwriter)
- `robbie williams` Robbie Williams (draft: Pop; major international; active 1996-now; solo)
- `nofx` NOFX (draft: Punk; specialist; active 1983-2024)
- `can` Can (draft: Prog; respected cult; active 1968-1979)
- `blues pills` Blues Pills (draft: Rock; smaller independent; active 2011-now)
- `the microphones` The Microphones (draft: Indie & alternative; specialist; active from 1996; Phil Elverum's project)
- `jake xerxes fussell` Jake Xerxes Fussell (draft: Folk & singer-songwriter; smaller independent; still active)
- `neutral milk hotel` Neutral Milk Hotel (draft: Folk & singer-songwriter; respected cult; active from 1989)
- `pool kids` Pool Kids (draft: Punk; smaller independent; still active; Florida band)
- `tool` Tool (draft: Prog; major international; active 1990-now)
- `echo the bunnymen` Echo & the Bunnymen (draft: Indie & alternative; respected cult; active 1978-now)
- `deftones` Deftones (draft: Metal; established alternative; active 1988-now)
- `arcade fire` Arcade Fire (draft: Indie & alternative; major international; active 2001-now)
- `conjurer` Conjurer (draft: Metal; smaller independent; active 2014-now; English band)
- `gorillaz` Gorillaz (draft: Pop; major international; active 1998-now)
- `van morrison` Van Morrison (draft: Folk & singer-songwriter; major international; still active)
- `steeleye span` Steeleye Span (draft: Folk & singer-songwriter; specialist; active 1969-now)
- `yngwie malmsteen` Yngwie Malmsteen (draft: Metal; specialist; still active)
- `phoebe bridgers` Phoebe Bridgers (draft: Folk & singer-songwriter; established alternative; active 2014-now)
- `the killers` The Killers (draft: Rock; major international; active 2001-now)
- `todd rundgren` Todd Rundgren (draft: Pop; respected cult; still active)
- `joe bonamassa` Joe Bonamassa (draft: Rock; specialist; still active)
