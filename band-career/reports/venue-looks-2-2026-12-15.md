# Venue looks, round 2 (T37), 2026-12-15

Round 1 (`venue-looks-survey-2026-12-15.md`) found 8 venues with a stage. This round searched wider for 3D venues, checked whether YARG's plain video/image backgrounds can carry the look instead, and matched all 49 London venues. The draft data file `band-career/data-drafts/venue-looks.draft.json` is updated: it now has the new venue, the corrections, a `studio` entry, a `backdrops` section and a `londonVenues` map with a 3D pick and a backdrop pick for every venue.

## Short version

- **One new 3D venue with a band: GH2 Rat Cellar** (Axel, released 2026-12-11). A dingy basement rock club, exactly the small-club look we were missing. It is a game-asset port, so it lives on Axel's MediaFire, not on the launcher.
- **Round 1 overcounted.** Electrodrome is a race track, Moe's Tavern has no band, GH2 Arena shows only a logo and predates YARG's band characters. Real gig stages: **6** (5 official + Rat Cellar), not 8.
- **The backdrop route works with almost no new code.** YARG already plays a looping video or shows an image from any file path; a gig just needs to hand it the file. Free footage exists for every look except the pub back room, where Yaniv's own photos and clips are the best source.
- **Coverage, 49 London venues:** round 1 had 2 good fits. 3D with Rat Cellar: 18 good, 21 stand-in, 10 poor. 3D plus backdrops: **38 good, 11 stand-in, 0 poor**.
- **Catch:** Rat Cellar becomes the stage for 26 venues. Variety in the small clubs still needs more 3D venues; the brief at the end asks for them.

## 1. The wider search

| Where | What I found |
|---|---|
| GitHub (`yarground`, `yarg venue`, `yarg-venue`, topic `yarg`) | `YARC-Official/Venue-Releases` (round 1's launcher files), `wyrdough/Venue-Releases` (test builds of desks and visualizers, plus `cyber_fuji_2020`, a 37 KB shader visualizer), `theli-ua/YARG-Venues` (one desk venue). `MetricCepheid/HL1YARGROUND` (Half-Life venue) is gone (404). No band venue on GitHub. |
| YouTube showcases (descriptions read) | **Axel ("Mekkabit") posted "[YARG] GH2 - Rat Cellar" on 2026-12-11** with a download folder. Also: his "New band, all with lipsync!" (2026-12-10) linking all his work; MetricCepheid's GH3 "Z_SoundCheck" showcase (2024, no download link) and Half-Life venue (2025, link dead); jnack's GH2 Xbox Arena demo (2023, never released: "these venues will not be included within YARG"). |
| MediaFire (from those descriptions) | `mediafire.com/folder/szynkdk0qhcgb` (Axel, "everything I've made"): Church, Festival, Outdoor, TunnelTrip `.yarground` rebuilt 2026-12-12 (newer than the launcher's July builds, with the new lipsync band), 5 characters, 3 instruments, Unity source packages. `mediafire.com/folder/sqwxgkbnad4rn/Venues` (Axel, ports kept apart): `AXL_GH2_RatCellar.yarground`, 16 MB. |
| Google Drive / MEGA | Nothing indexed for YARG venues. |
| Reddit (r/YARG, r/CloneHero) | Reddit refuses automated reads; web search surfaced no venue posts. Not checked directly. |
| YARG wiki and news | Backgrounds and Venues pages (formats, folders); the venue launch post names no venues and points to the Discord channels **#venue-artists** and **#venue-dev**. |
| YARG Discord | Only the public "topics" pages of #general are readable without login. One thread ("Pairing venues with chart videos") confirms `venue_hint` only finds remote venues. No public venue index. |
| Nexus Mods | Six items, as Yaniv saw (not re-checked). |

### Every candidate, round 1 and round 2

| Venue | Band? | Size | Look | Gig use |
|---|---|---|---|---|
| Outdoor Concert (Axel) | yes | T1 to T3 | small open-air stage | stand-in for small indie/pop |
| Church Rave (Axel) | yes | T2 to T4 | church nave, balconies, neon | Union Chapel, Cadogan Hall; stand-in for halls and theatres |
| Magia Alliance HQ (Agentevil) | yes | T4 to T5 | fantasy fire and stone | big metal nights only |
| Tunnel Trip (Axel) | yes | any | psychedelic tunnel, no room | prog fallback |
| Outdoor Festival (Axel) | yes | T4 to T5 | festival main stage | stand-in for academies |
| **GH2 Rat Cellar (Axel, NEW)** | **yes** | **T1 to T3** | **basement rock club** | **pubs and small clubs: rock, punk, metal** |
| GH2 Arena (Nexus) | unlikely | T5 | arena | unverified; preview is a logo, uploaded 2023 before YARG had band characters |
| Moe's Tavern (Nexus) | no | T1 | cartoon bar | jokey last resort for the smallest pubs, Yaniv's call |
| Mario Kart 8 Electrodrome (Nexus) | no | n/a | race track | not for gigs (round 1's "neon club" label was wrong) |
| GHWT Recording Studio (Nexus) | n/a | n/a | studio, 2-minute camera loop | **studio sessions** (recording singles and album tracks), never gigs |
| Chao Lobby, desks, visualizers, cyber_fuji, Half-Life | no | n/a | non-stage | not for gigs |

Lead worth chasing: Guitar Hero II's other venues fit our gaps almost one for one: **Blackout Bar** (dark punk bar), **RedOctane Club** (club), **Rock City Theater** (theatre), plus Nilbog High School, Warped Tour, Harmonix Arena and Stonehenge. Axel says the Rat Cellar models and rat animations came from Punapple's earlier rip, so the same pipeline could produce the rest. Like Rat Cellar these are game assets: fine for Yaniv's own install, never shipped in the fork, and not linkable on the main YARG Discord (its rule 1).

Also noted: `MetricCepheid/milo-venue-library` (Rock Band 3 custom venues, not YARG) has a Blender `base_small_club` with and without a crowd. It is a possible starting mesh for anyone building a small club for YARG (check its licence first).

## 2. The backdrop route: YARG's video and image backgrounds

### What the code supports

Read in `Assets/Script/Gameplay/BackgroundManager.cs` (`ResolveVenueAsync`, `TryLoadLocalBackgroundAsync`, `LoadVideoBackground`), `Assets/Script/Venue/VenueLoader.cs`, `BackgroundVideoController.cs`, `YargVideoPlayer.cs`, and YARG.Core's `SongEntry*.LoadBackground`.

| Thing | What YARG does |
|---|---|
| Pick order | 1 career `VenueHint` (remote catalog only), 2 the song folder's own background, 3 the song's `venue_hint`, 4 pinned venue, 5 random rotation of everything global, 6 built-in default. Settings can turn off per-song backgrounds (2) and global backgrounds (4 and 5). |
| Per-song files | `bg.yarground` first; then song.ini `video=`; then `bg`, `background` or `video` (+ `_clean`/`_explicit`) with `.mp4 .mov .webm .mkv`; then song.ini `background=` or a random `bg.*`/`background*` image (`.png .jpg .jpeg .tga .bmp .psd .gif .pic`). A per-song video follows the song's clock (`video_start_time`, `video_end_time`, `video_loop`). |
| Global folder | `<persistentDataPath>/<dev, nightly or release>/venue/`, opened from Settings > General > Venues. Takes `.yarground`, `.mp4 .mov .webm`, `.png .jpg .jpeg`. **Scanned recursively.** An image named like a `.yarground` beside it is treated as that venue's preview, not a background. Global videos and images go into the random rotation only. |
| Pinning | A pinned local entry is always opened as a `.yarground`, so you cannot pin a video or image today. The venue browser lists only `.yarground` files. |
| Video playback | libVLC first (Windows, Mac, Linux), Unity's VideoPlayer as fallback. H.264 `.mp4` and VP8/VP9 `.webm` are safe. A global video simply loops on its own clock; a curtain fades it in. |
| Image | Shown full-screen behind the highway. |
| Shared by both | The Background opacity slider dims them. Crowd noise and claps still run (`CrowdEventHandler` starts for video and image too). |

### How a gig would point YARG at a backdrop

Round 1 planned a `PersistentState.GigVenue` (a `VenueSelectionInfo`) checked at step 1, loaded through a new `TryLoadSelectionAsync` split out of `TryLoadPinnedVenueAsync`. The backdrop needs one more branch there:

1. Our gig code resolves the venue's backdrop file: `<persistentDataPath>/<build>/bandcareer/backdrops/<venue-id>.<ext>`, else `<kind>.<ext>` (kind from `londonVenues[id].backdrop.kind`).
2. Build `new LocalGlobalVenueCandidate(path, type)` with `type` from the extension (`.mp4/.webm/.mov` = Video, `.jpg/.jpeg/.png` = Image) instead of the hard-coded `Yarground`.
3. `VenueLoader.OpenLocalCandidate(candidate)` then `TryLoadLocalBackgroundAsync(result, VenueSource.Global)`. Both already handle video and image; `VenueSource.Global` makes the video loop instead of chasing the song.
4. Nothing found: fall through, normal rotation runs.

Keep the backdrops **outside** YARG's `venue` folder: that folder is scanned recursively, so anything under it joins the random rotation for every song. Keep the media out of the fork's git too.

Which route wins per venue is in `londonVenues[id].prefer` (`3d` when the 3D fit is at least as good, so a band shows whenever it fits as well).

Quick test with no code at all: drop a clip into one song's folder as `bg.mp4` (or an image as `bg.jpg`) and play that song. It shows exactly how a backdrop will look behind the highway.

### Where footage can come from

| Source | Licence | Notes |
|---|---|---|
| Yaniv's own clips and photos | his | Best for pub back rooms and small clubs, where stock is thin. A phone clip from the stage looking out, 60 s, steady, is ideal. |
| Wikimedia Commons | per file; mostly **CC BY-SA 4.0** or **CC BY 4.0** | Has real photos of 41 of the 49 London venues (category per venue in the json). Credit author, licence and link (keep a CREDITS list); edits of a BY-SA file stay BY-SA. Many are concert shots from WikiPortraits; pick interiors or long shots where the band is small. |
| Pexels | Pexels License: free, no credit needed, edits allowed; no reselling unaltered copies, no implying endorsement, no re-uploading to other stock sites | Good video for crowds, clubs, theatres, concert halls, churches. |
| Pixabay | Pixabay Content License: free, no credit; no standalone sale or distribution; care with logos and recognisable people | Some metal-gig and crowd clips. |
| Mixkit | Mixkit License: free, no credit | Strong moshing-crowd and stage-light clips. |

Concrete clips (titles from the sites): Pexels `34059094` "energetic concert crowd under vibrant red lights", `34059053` "energetic nightclub crowd under purple lights", `34059087` "crowd gathering at indoor music concert venue", `28833086` "vibrant theater concert with engaged audience", `7984191` "a tracking shot of an empty theater", `35122004` "elegant empty concert hall interior view", `34405189` "gothic church interior with stained glass", `34478295` "live acoustic session in cozy pub setting", `9419425` "person drinking liquor while watching a live band"; Mixkit `48507` "slow motion moshing crowd at live music show", `11942` "lights on a music stage"; Pixabay `13785` "heavy metal live concert".

### How it looks next to a 3D venue

- **What you lose:** no band, no camera cuts, no lighting cues from the chart's VENUE track, nothing reacts to the song. A video moves but not in time; a photo is still. Next to Rat Cellar or Church Rave it reads as "a picture of the place", not "a show in the place".
- **What you gain:** it looks like the actual venue. A photo of KOKO's red-and-gold tiers or the Roundhouse roof is instantly that venue, which no stand-in 3D stage can do.
- **Make it work:** crowd seen from the stage suits the player's point of view (the highway is the band). Avoid close-ups of another band playing. Loop clips of 30 to 90 s with no hard cut. Dim it with the opacity slider so the highway stays readable. For photos, a slow zoom baked into an `.mp4` with ffmpeg makes a still feel alive (fine on the Mac; no Unity needed).
- **Grading below:** "good" means it clearly looks like that kind of place; it says nothing about how lively it is.

## 3. All 49 London venues

`Use` is which route the json prefers. Backdrop sources: Commons category for the real venue where one exists, otherwise a stock clip of that kind (full lists per kind in the json's `backdrops`).

### Pub back room (18)

| Venue | Cap | Best 3D | 3D fit | Backdrop (kind, source) | Backdrop fit | Use | Why |
|---|---|---|---|---|---|---|---|
| Green Note | 70 | Church Rave | poor | folk-cafe: Pexels 34478295 | good | backdrop | 70-seat folk cafe; no 3D room is that small or that quiet, a warm seated-pub clip fits far better |
| Servant Jazz Quarters | 90 | Church Rave | poor | jazz-club: Pexels 9419425 | good | backdrop | 90-cap basement cocktail bar, folk and indie; nothing 3D is that intimate |
| The Dublin Castle | 120 | Rat Cellar | good | pub-backroom: Commons 'Dublin Castle, Camden', or own clip/photo | stand-in | 3D | scruffy back room with a low stage; Rat Cellar's basement club is the same idea |
| Hope & Anchor | 120 | Rat Cellar | good | dark-club: Commons 'The Hope & Anchor, Islington', or Mixkit 48507 / Pexels 34059094 | stand-in | 3D | famous punk basement under a pub; Rat Cellar is a punk basement |
| The Fiddler's Elbow | 120 | Rat Cellar | good | dark-club: Commons 'The Fiddler's Elbow', or Mixkit 48507 / Pexels 34059094 | stand-in | 3D | small Camden metal pub |
| The Sound Lounge | 120 | Rat Cellar | good | dark-club: Commons 'The Sound Lounge, London', or Mixkit 48507 / Pexels 34059094 | stand-in | 3D | small Sutton venue, metal and rock nights |
| Sebright Arms | 150 | Rat Cellar | stand-in | pub-backroom: Commons 'Sebright Arms, Bethnal Green', or own clip/photo | stand-in | 3D | tidy indie-pop basement; Rat Cellar is grimier than this crowd; a real photo or Yaniv's own shot would beat both |
| The Windmill | 150 | Rat Cellar | good | pub-backroom: Commons 'The Windmill, Brixton', or own clip/photo | stand-in | 3D | Brixton's scruffy punk/indie pub stage; Rat Cellar fits the mess |
| The Black Heart | 150 | Rat Cellar | good | dark-club: Mixkit 48507 / Pexels 34059094 | stand-in | 3D | metal room above a Camden pub, black walls, red light |
| The Old Blue Last | 150 | Rat Cellar | good | pub-backroom: Commons 'Old Blue Last Pub', or own clip/photo | stand-in | 3D | sweaty Shoreditch upstairs pub room |
| The Grosvenor | 150 | Rat Cellar | good | dark-club: Mixkit 48507 / Pexels 34059094 | stand-in | 3D | Stockwell punk pub back room |
| The Fighting Cocks | 150 | Rat Cellar | good | dark-club: Commons 'The Fighting Cocks', or Mixkit 48507 / Pexels 34059094 | stand-in | 3D | Kingston metal/punk pub |
| New Cross Inn | 180 | Rat Cellar | good | dark-club: Commons 'New Cross Inn, London', or Mixkit 48507 / Pexels 34059094 | stand-in | 3D | south London punk/metal pub |
| The Water Rats | 200 | Rat Cellar | good | pub-backroom: Commons 'The Water Rats, Gray's Inn Road', or own clip/photo | stand-in | 3D | back room of a King's Cross pub, rock and indie |
| The Lexington | 200 | Rat Cellar | stand-in | pub-backroom: Commons 'The Lexington, Islington', or own clip/photo | stand-in | 3D | upstairs room of an American-style bar; indie/folk crowd, softer than Rat Cellar |
| The Half Moon | 200 | Rat Cellar | stand-in | pub-backroom: Commons 'Half Moon, Putney', or own clip/photo | stand-in | 3D | classic blues/folk pub back room; Rat Cellar too punk |
| Nambucca | 200 | Rat Cellar | good | dark-club: Commons 'Nambucca, London', or Mixkit 48507 / Pexels 34059094 | stand-in | 3D | Holloway Road punk/rock pub venue |
| The Unicorn | 200 | Rat Cellar | good | dark-club: Mixkit 48507 / Pexels 34059094 | stand-in | 3D | Camden metal pub |

### Small club (10)

| Venue | Cap | Best 3D | 3D fit | Backdrop (kind, source) | Backdrop fit | Use | Why |
|---|---|---|---|---|---|---|---|
| Pizza Express Jazz Club | 120 | Tunnel Trip | poor | jazz-club: Commons 'PizzaExpress Jazz Club', or Pexels 9419425 | good | backdrop | seated basement jazz club; prog bands only get Tunnel Trip in 3D |
| The Social | 150 | Rat Cellar | stand-in | nightclub: Pexels 34059053 | good | backdrop | DJ bar with a basement stage; pop/indie, a small club-lights clip fits |
| Boston Music Room | 200 | Rat Cellar | good | dark-club: Commons 'Boston Music Room', or Mixkit 48507 / Pexels 34059094 | stand-in | 3D | Tufnell Park metal club |
| Camden Assembly | 250 | Rat Cellar | stand-in | dark-club: Mixkit 48507 / Pexels 34059094 | stand-in | 3D | upstairs Camden club, indie and rock |
| MOTH Club | 300 | Rat Cellar | stand-in | pub-backroom: Commons 'Moth Club', or own clip/photo | stand-in | 3D | old servicemen's hall with a gold tinsel ceiling; nothing matches the tinsel, best is Yaniv's own photo |
| The Borderline | 300 | Rat Cellar | stand-in | dark-club: Commons 'Borderline, London', or Mixkit 48507 / Pexels 34059094 | stand-in | 3D | Soho basement club, Americana and rock |
| Pizza Express Live | 300 | Tunnel Trip | poor | jazz-club: Pexels 9419425 | good | backdrop | seated supper club |
| Omeara | 320 | Rat Cellar | stand-in | nightclub: Commons 'Omeara London', or Pexels 34059053 | good | backdrop | railway arch club, pop/indie; dressier than Rat Cellar |
| The 100 Club | 350 | Rat Cellar | good | dark-club: Commons '100 Club', or Mixkit 48507 / Pexels 34059094 | stand-in | 3D | red-walled basement, low ceiling, punk history; Rat Cellar is close |
| Jazz Cafe | 440 | Rat Cellar | poor | jazz-club: Commons 'Jazz Cafe (London)', or Pexels 9419425 | stand-in | backdrop | club floor with a balcony restaurant, soul/funk/pop; neither 3D venue is close |

### Mid club (6)

| Venue | Cap | Best 3D | 3D fit | Backdrop (kind, source) | Backdrop fit | Use | Why |
|---|---|---|---|---|---|---|---|
| The Underworld | 500 | Rat Cellar | good | dark-club: Commons 'Camden Underworld', or Mixkit 48507 / Pexels 34059094 | stand-in | 3D | Camden's metal basement; Rat Cellar is smaller but the same kind of place |
| The Dome | 500 | Rat Cellar | stand-in | dark-club: Commons 'Tufnell Park Dome', or Mixkit 48507 / Pexels 34059094 | stand-in | 3D | Tufnell Park hall above a pub, metal/rock |
| The Garage | 600 | Rat Cellar | stand-in | dark-club: Commons 'The Garage, London', or Mixkit 48507 / Pexels 34059094 | stand-in | 3D | 600-cap black-box rock club |
| The 229 | 620 | Rat Cellar | stand-in | dark-club: Commons 'IQ at 229 Great Portland Street, December 2021', or Mixkit 48507 / Pexels 34059094 | stand-in | 3D | 620-cap black box |
| O2 Academy Islington | 800 | Rat Cellar | stand-in | academy: Commons 'O2 Academy Islington' / Pexels 34059087 | stand-in | 3D | 800-cap black box in a shopping centre |
| Heaven | 1600 | Outdoor Festival | poor | nightclub: Commons 'Heaven (nightclub)', or Pexels 34059053 | good | backdrop | big pop nightclub under railway arches; a nightclub-lights clip is the right look |

### Ballroom / theatre (7)

| Venue | Cap | Best 3D | 3D fit | Backdrop (kind, source) | Backdrop fit | Use | Why |
|---|---|---|---|---|---|---|---|
| Bush Hall | 350 | Church Rave | stand-in | ballroom: Commons 'Bush Hall' | good | backdrop | Edwardian dance hall with chandeliers; real-photo route fits better |
| Cecil Sharp House | 450 | Church Rave | stand-in | ballroom: Commons 'Cecil Sharp House' | good | backdrop | folk society's wooden-floored hall |
| Islington Assembly Hall | 800 | Church Rave | stand-in | ballroom: Commons 'Islington Assembly Hall' | good | backdrop | Victorian town-hall ballroom with a balcony |
| Scala | 800 | Church Rave | poor | theatre: Commons 'Scala, Pentonville Road' / Pexels 28833086 | good | backdrop | former cinema on several levels |
| KOKO | 1500 | Church Rave | stand-in | theatre: Commons 'Camden Palace' / Pexels 28833086 | good | backdrop | Victorian theatre with stacked red-and-gold tiers; Church Rave has balconies and neon |
| Electric Ballroom | 1500 | Rat Cellar | poor | academy: Commons 'Events at Electric Ballroom' / Pexels 34059087 | good | backdrop | big dark single-floor hall; Rat Cellar is far too small |
| O2 Shepherd's Bush Empire | 2000 | Church Rave | stand-in | theatre: Commons 'Events at Shepherd's Bush Empire' / Pexels 28833086 | good | backdrop | Edwardian theatre with tiers |

### Academy (4)

| Venue | Cap | Best 3D | 3D fit | Backdrop (kind, source) | Backdrop fit | Use | Why |
|---|---|---|---|---|---|---|---|
| O2 Forum Kentish Town | 2300 | Outdoor Festival | stand-in | academy: Commons 'The Forum, London' / Pexels 34059087 | good | backdrop | art deco ex-cinema with a balcony |
| Roundhouse | 3300 | Outdoor Festival | stand-in | academy: Commons 'The Roundhouse' / Pexels 34059087 | good | backdrop | round Victorian engine shed; a photo of the real roof ring is unmistakable |
| O2 Academy Brixton | 4900 | Outdoor Festival | stand-in | academy: Commons 'Brixton Academy' / Pexels 34059087 | good | backdrop | sloped floor, proscenium, 4900 standing |
| Eventim Apollo | 5000 | Outdoor Festival | stand-in | theatre: Commons 'Hammersmith Apollo' / Pexels 28833086 | good | backdrop | art deco theatre, 5000 |

### Concert hall (3)

| Venue | Cap | Best 3D | 3D fit | Backdrop (kind, source) | Backdrop fit | Use | Why |
|---|---|---|---|---|---|---|---|
| Cadogan Hall | 900 | Church Rave | good | church: Commons 'Interior of Cadogan Hall' / Pexels 34405189 | good | 3D | concert hall inside a former church |
| Barbican Hall | 1900 | Church Rave | poor | concert-hall: Commons 'Barbican Hall' / Pexels 35122004 | good | backdrop | modern wood-panelled concert hall, seated |
| Royal Festival Hall | 2700 | Church Rave | poor | concert-hall: Commons 'Royal Festival Hall' / Pexels 35122004 | good | backdrop | 1950s concert hall, seated, organ pipes |

### Church (1)

| Venue | Cap | Best 3D | 3D fit | Backdrop (kind, source) | Backdrop fit | Use | Why |
|---|---|---|---|---|---|---|---|
| Union Chapel | 900 | Church Rave | good | church: Commons 'Interior of Union Chapel, Islington' / Pexels 34405189 | good | 3D | a working chapel with balconies and stained glass; Church Rave is a near match |

### Outdoor (0)

None of the 49 London venues is outdoor. Outdoor Concert and Outdoor Festival stay for festival slots and park gigs if other cities or events add them.
## Coverage by look, before and after

Counts are good / stand-in / poor. "Round 1" is round 1's picks with the Nexus corrections applied (Electrodrome and Moe's no longer count).

| Look | Venues | Round 1 | 3D now (with Rat Cellar) | 3D + backdrops |
|---|---|---|---|---|
| Pub back room | 18 | 0 / 0 / 18 | 13 / 3 / 2 | 15 / 3 / 0 |
| Small club | 10 | 0 / 0 / 10 | 2 / 5 / 3 | 6 / 4 / 0 |
| Mid club | 6 | 0 / 0 / 6 | 1 / 4 / 1 | 2 / 4 / 0 |
| Ballroom / theatre | 7 | 0 / 3 / 4 | 0 / 5 / 2 | 7 / 0 / 0 |
| Academy | 4 | 0 / 4 / 0 | 0 / 4 / 0 | 4 / 0 / 0 |
| Concert hall | 3 | 1 / 0 / 2 | 1 / 0 / 2 | 3 / 0 / 0 |
| Church | 1 | 1 / 0 / 0 | 1 / 0 / 0 | 1 / 0 / 0 |
| Outdoor | 0 | n/a | n/a | n/a |
| **Total** | **49** | **2 / 7 / 40** | **18 / 21 / 10** | **38 / 11 / 0** |

## 4. Still missing

1. **Variety in small venues.** Rat Cellar carries 26 venues. Every metal and punk pub in London looks the same. Wanted: two or three more small 3D rooms (a dark punk bar, a tidier indie club, a black-walled metal club).
2. **A small indoor club for indie and pop with a band.** Sebright Arms, The Lexington, Camden Assembly, MOTH Club, The Borderline and the mid clubs are all stand-ins: Rat Cellar is too grimy, and the stock footage for pub back rooms is thin.
3. **A 3D theatre or ballroom with tiers.** Seven venues use a backdrop because the only indoor hall in 3D is a church.
4. **A seated room (jazz club, folk cafe, concert hall) in 3D.** Five venues have no 3D option better than poor.
5. **An indoor academy-size hall.** Outdoor Festival stands in for Brixton, the Forum, the Roundhouse and the Apollo.
6. **Pub back-room footage.** Stock sites have performers in close-up, not the view from a pub stage. Yaniv's own phone clips from Bones Garage gigs would fill this best.

## Brief for the YARG Discord (#venue-artists)

> Hi all. I'm building a band career mode in my YARG fork where your band gigs its way up through real-world venues (London first: pubs, small clubs, theatres). I'd love venues with a band on stage for the small end of that, which YARG doesn't have yet:
>
> - a small pub back room or bar (50 to 150 people, low ceiling, tiny stage, brick or black walls)
> - a dark metal/punk club (black walls, red light, haze, 200 to 500)
> - a tidier indie club (300 to 600, black box, simple rig)
> - a theatre or old ballroom with balconies (1,500 to 2,000)
> - a seated jazz or folk room (tables, candles, 100 to 300)
>
> They don't need to be fancy; even one fixed camera with a few lights is great. If any of these already exist somewhere, a link would make my day. Happy to test and give feedback. Axel, if more GH2 ports are on your list, Blackout Bar, RedOctane Club and Rock City Theater would fit perfectly.

## What Yaniv should download or ask for

1. **Download GH2 Rat Cellar** from Axel's MediaFire (`mediafire.com/folder/sqwxgkbnad4rn/Venues`, `AXL_GH2_RatCellar.yarground`, 16 MB) and drop it in YARG's venue folder on the PC. It alone takes the pubs and small clubs from poor to good for rock, punk and metal. While there, take Axel's newer builds of the official four (`mediafire.com/folder/szynkdk0qhcgb`, Venues, dated 2026-12-12) if the launcher still has the July ones.
2. **Ask Axel (and #venue-artists) for the GH2 Blackout Bar, RedOctane Club and Rock City Theater**, or anything in the brief above. These are the gaps one for one.
3. **Build the backdrop folder**: a few phone clips from his own gigs (pub back rooms), the Commons photos for KOKO, Roundhouse, Brixton Academy, Union Chapel, Royal Festival Hall and Barbican Hall, and one stock clip per kind from the list above. Test one with a song's `bg.mp4` before any code.

Recording Studio (Nexus) stays as the look for studio sessions, not gigs. Moe's Tavern is in the json only as an optional joke fallback for the smallest pubs; Yaniv decides.
