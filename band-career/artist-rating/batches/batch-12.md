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

## Artists to rate (batch 12 of 17, 29 artists)

- `the beatles` The Beatles (draft: Rock; legendary; active 1960-1970)
- `pavement` Pavement (draft: Indie & alternative; established alternative; active 1989-now)
- `television` Television (draft: Punk; respected cult; active 1973-2023)
- `opeth` Opeth (draft: Metal; established alternative; active 1990-now)
- `bauhaus` Bauhaus (draft: Punk; respected cult; active from 1978)
- `lou reed` Lou Reed (draft: Rock; established alternative; active 1970-2013; solo, formerly of The Velvet Underground)
- `beach bunny` Beach Bunny (draft: Indie & alternative; smaller independent; active 2015-now; Chicago band fronted by Lili Trifilio)
- `panic at the disco` Panic! at the Disco (draft: Punk; major international; active 2004-2023)
- `muse` Muse (draft: Prog; major international; active 1994-now)
- `duran duran` Duran Duran (draft: Pop; major international; active 1978-now)
- `big star` Big Star (draft: Indie & alternative; respected cult; active 1971-2010)
- `buffalo springfield` Buffalo Springfield (draft: Folk & singer-songwriter; established alternative; active 1966-1968)
- `kate bush` Kate Bush (draft: Prog; legendary; still active)
- `t rex` T. Rex (draft: Rock; established alternative; active 1967-1977)
- `the exploding hearts` The Exploding Hearts (draft: Punk; smaller independent; active 2001-2003)
- `hiss golden messenger` Hiss Golden Messenger (draft: Folk & singer-songwriter; smaller independent; still active)
- `agalloch` Agalloch (draft: Metal; respected cult; active 1995-2016)
- `the chats` The Chats (draft: Punk; smaller independent; active 2016-now; Sunshine Coast band)
- `kikagaku moyo` Kikagaku Moyo (draft: Prog; smaller independent; active from 2012; Tokyo band)
- `john prine` John Prine (draft: Folk & singer-songwriter; established alternative; active 1971-2020)
- `dexys midnight runners` Dexys Midnight Runners (draft: Pop; respected cult; active 1978-now)
- `new order` New Order (draft: Pop; established alternative; active 1980-now)
- `wolf alice` Wolf Alice (draft: Indie & alternative; established alternative; active 2010-now)
- `caravan` Caravan (draft: Prog; respected cult; active 1968-now)
- `the specials` The Specials (draft: Punk; specialist; active from 1977)
- `lamb of god` Lamb of God (draft: Metal; established alternative; active 1994-now)
- `voivod` Voivod (draft: Metal; respected cult; active 1982-now)
- `metallica` Metallica (draft: Metal; legendary; active 1981-now)
- `rage against the machine` Rage Against the Machine (draft: Metal; major international; active from 1991)
