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

## Artists to rate (batch 15 of 16, 29 artists)

- `the beatles` The Beatles (draft: Rock; legendary; active 1960-1970)
- `pavement` Pavement (draft: Indie & alternative; established alternative; active 1989-now)
- `television` Television (draft: Punk; respected cult; active 1973-2023)
- `opeth` Opeth (draft: Metal; established alternative; active 1990-now)
- `the linda lindas` The Linda Lindas (draft: Punk; smaller independent; active 2018-now)
- `hawkwind` Hawkwind (draft: Prog; respected cult; active 1969-now)
- `lily allen` Lily Allen (draft: Pop; established alternative; active 2005-now)
- `candlemass` Candlemass (draft: Metal; specialist; active 1984-now)
- `khemmis` Khemmis (draft: Metal; smaller independent; active 2012-now; Denver band)
- `mogwai` Mogwai (draft: Indie & alternative; specialist; active 1995-now)
- `magdalena bay` Magdalena Bay (draft: Pop; smaller independent; active 2016-now)
- `my bloody valentine` My Bloody Valentine (draft: Indie & alternative; respected cult; active 1983-now)
- `the handsome family` The Handsome Family (draft: Folk & singer-songwriter; respected cult; active 1993-now)
- `moon safari` Moon Safari (draft: Prog; smaller independent; still active; Swedish band)
- `idles` IDLES (draft: Punk; established alternative; active 2009-now)
- `iggy pop` Iggy Pop (draft: Punk; legendary; active 1977-now; solo, formerly of The Stooges)
- `cults` Cults (draft: Pop; smaller independent; active 2010-now)
- `the beach boys` The Beach Boys (draft: Pop; legendary; active 1961-now)
- `wire` Wire (draft: Punk; respected cult; active 1976-now)
- `stevie ray vaughan` Stevie Ray Vaughan (draft: Rock; specialist; active until 1990)
- `nilsson` Nilsson (draft: Pop; respected cult; active until 1994)
- `faye webster` Faye Webster (draft: Folk & singer-songwriter; smaller independent; still active)
- `haken` Haken (draft: Prog; specialist; active 2007-now)
- `rush` Rush (draft: Prog; legendary; active 1968-now)
- `arctic monkeys` Arctic Monkeys (draft: Indie & alternative; major international; active 2002-now)
- `chris farren` Chris Farren (draft: Punk; smaller independent; still active)
- `summer salt` Summer Salt (draft: Indie & alternative; smaller independent; active 2014-now; Austin, Texas band)
- `elvis costello` Elvis Costello (draft: Pop; established alternative; active 1977-now)
- `dressed like boys` Dressed Like Boys (draft: Indie & alternative; smaller independent; still active; Belgian singer-songwriter Jelle Denturck's project)
