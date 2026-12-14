# Venue looks survey (T37), 2026-12-15

What YARG 3D venues exist, what each looks like, which of our gigs each can stand in for, and what the laptop build needs so a gig can load one. Draft data file: `band-career/data-drafts/venue-looks.draft.json`.

## Short version

- **20 venues found.** Only **8 have a stage you could call a gig**, and only 5 of those are official and verified (all from YARG's own artists Axel and Agentevil). The rest are visualizers, desk scenes, a studio and a cartoon lobby.
- Today's set already passes the T37 test: a metal gig and a folk gig of the same size load different stages (Magia Alliance HQ vs Church Rave). But they are stand-ins, not real clubs.
- **Nothing exists for small indoor gigs**: no pub back room with a band, no black-walled metal club, no folk/acoustic room, no seated jazz club, no theatre or ballroom (KOKO, Shepherd's Bush Empire, Brixton Academy). That is the biggest gap, and it covers most of our London venues.
- One real look-alike: **Church Rave looks like Union Chapel** (a church nave with balconies and stained glass), and fits Cadogan Hall (a former church) too.

## 1. Where YARG gets venues

Four sources, checked in this order by `BackgroundManager.ResolveVenueAsync`: career hint, per-song background, per-song venue hint, pinned venue, random rotation, built-in default.

| Source | Where | How it is found |
|---|---|---|
| Remote Addressables catalog | `https://yarg-assets-{dev,nightly,release}.ulna.net/unity-assets/<platform>/catalog_0.1.0.json` (`Assets/Script/Persistent/RemoteCatalogLoader.cs`) | Merged at startup if `AllowRemoteContent` is on (default on) and not offline. Venues carry the label `venue`, metadata assets the label `venue-meta` (`VenueMetadata`: address, display name, author, description, preview sprite, exclude-from-random). |
| YARC Launcher downloads | `<launcher download_location>/Venues/*.yarground`, path read from `in.yarg.launcher/settings.json` (`PathHelper.FindLauncherPaths`) | Source `LauncherFile`. The launcher's Marketplace index is `https://releases.yarg.in/profiles/` (type `venue`), files are 7z releases on GitHub `YARC-Official/Venue-Releases`. |
| Your own folder | `<persistentDataPath>/<dev or nightly or release>/venue/*.yarground` (`VenueLoader.VenueFolder`) | Source `LocalFile`. Metadata is read from inside the package, or from a same-named `.json` and `.png` next to it (`LocalVenueMetadataReader`). |
| Built-in default | `Assets/StreamingAssets/venue/default.yarground` | Always last. It is a ShaderToy background, no stage. |

Catalog facts as fetched today (read-only GETs):

- **nightly** and **dev** catalogs both hold the same 5 venues: Church, Festival, MagiaAlliance, OutdoorConcert, TunnelTrip (plus 4 characters and 3 instruments).
- **release** host (`yarg-assets-release.ulna.net`) does not exist (DNS NXDOMAIN). A build of type "release" therefore gets no remote venues at all. An Editor or `YARG_DEV_BUILD` build uses the dev catalog.
- The launcher Marketplace lists 11 venues (index updated 2026-12-05): the same 5 band venues, Vibe House Xmas, and 5 audio visualizers. So every official band venue is also available as a plain `.yarground` file through the launcher, which works offline.

## 2. Every venue found

Preview links: the launcher screenshots below are public. The remote catalog previews live inside the metadata bundle (no URL); I extracted them to check the looks.

### Official, with a band on stage (launcher + remote catalog)

| Venue | Author | Addressable key | Description (theirs) | Previews | Size | Look | Resembles |
|---|---|---|---|---|---|---|---|
| Outdoor Concert | Axel | `Venue/OutdoorConcert` | A small outdoor concert with a stage. | [1](https://releases.yarg.in/profiles/70d94db8-6e3b-4a05-9219-09430f9dcc69/OutdoorConcert-1.jpg) [2](https://releases.yarg.in/profiles/70d94db8-6e3b-4a05-9219-09430f9dcc69/OutdoorConcert-2.jpg) [3](https://releases.yarg.in/profiles/70d94db8-6e3b-4a05-9219-09430f9dcc69/OutdoorConcert-3.jpg) | T1 to T2 (a hundred or so on grass) | other: small open-air stage, truss, patterned backdrop, PA stacks, night | a pub garden or park stage; no London match |
| Church Rave | Axel | `Venue/Church` | I don't know how you got the vicar to let you party here, but somehow it's happening. | [1](https://releases.yarg.in/profiles/4cad4f7c-8f42-4e50-a5e5-ffcefba96232/AXL_Church1.jpg) [2](https://releases.yarg.in/profiles/4cad4f7c-8f42-4e50-a5e5-ffcefba96232/AXL_Church2.jpg) [3](https://releases.yarg.in/profiles/4cad4f7c-8f42-4e50-a5e5-ffcefba96232/AXL_Church3.jpg) | T3 (nave plus balconies) | folk/acoustic or theatre: church nave, stained glass, balconies, neon wings, chequered floor | **Union Chapel**, Cadogan Hall |
| Magia Alliance HQ | Agentevil (base model Jerry Cheng) | `Venue/MagiaAlliance` | A full band fantasy venue. If you've ever wanted to play in a realm of fire and stone, this one's for you! | [1](https://releases.yarg.in/profiles/e7f52abe-50c7-4218-8c8c-92c409953ee6/Magica0.jpg) [2](https://releases.yarg.in/profiles/e7f52abe-50c7-4218-8c8c-92c409953ee6/Magica1.jpg) [3](https://releases.yarg.in/profiles/e7f52abe-50c7-4218-8c8c-92c409953ee6/Magica2.jpg) | T4 to T5 (open fantasy space) | metal: red sky, fire, stone towers, glowing round stage | none (fantasy); its project folder is literally "Hell Venue" |
| Tunnel Trip | Axel | `Venue/TunnelTrip` | This is why you shouldn't eat the gems. You wouldn't want to be stuck here, would you? | [1](https://releases.yarg.in/profiles/af4cf02a-1e1f-4768-a57b-9907613594c4/AXL_TunnelTrip1.jpg) [2](https://releases.yarg.in/profiles/af4cf02a-1e1f-4768-a57b-9907613594c4/AXL_TunnelTrip2.jpg) [3](https://releases.yarg.in/profiles/af4cf02a-1e1f-4768-a57b-9907613594c4/AXL_TunnelTrip3.jpg) | any (no crowd) | other: psychedelic swirl, band only | none; suits prog and psych |
| Outdoor Festival | Axel | `Venue/Festival` | A giant stage where you can wow your fans! | [1](https://releases.yarg.in/profiles/7bebb8c1-40c4-4f19-acba-aed1f6ad3e66/OutdoorFestival-1.jpg) [2](https://releases.yarg.in/profiles/7bebb8c1-40c4-4f19-acba-aed1f6ad3e66/OutdoorFestival-2.jpg) [3](https://releases.yarg.in/profiles/7bebb8c1-40c4-4f19-acba-aed1f6ad3e66/OutdoorFestival-3.jpg) | T5 | festival stage: huge rig, green and purple lights, big crowd | a festival main stage; stands in for arenas |

YARG's own career preset already hints all five: Tunnel Tripping, Cathedral Concert (Church), Devil's Work (MagiaAlliance), Festival Frenzy (OutdoorConcert), Pinnacle (Festival).

### Official, no band (launcher only)

| Venue | Author | What it is | Preview |
|---|---|---|---|
| Vibe House Xmas | Agentevil | A desk with records, lava lamp, CRT, spectrum display | [1](https://releases.yarg.in/profiles/c5174b5b-32b6-40f9-97f5-a3b4465953ea/ChillVibeDesk-1.jpg) |
| Chill Vibe Desk, Spooky Vibe Desk, Vibe House Thanksgiving | Agentevil | Same desk, other seasons; on GitHub `Venue-Releases` but not in the current Marketplace | none |
| Basic Audio Visualizer | Anton | Bar-graph visualizer | [1](https://releases.yarg.in/profiles/e0417a45-a946-4ca9-b1b8-9b0cb5ff729f/BasicAudioVisualizer.jpg) |
| Starfield Visualizer | wyrdough | Audio-reactive star field | [1](https://releases.yarg.in/profiles/0ad6fb22-a488-4b16-bd0b-905d3d3416ff/StarfieldVisualizer.jpg) |
| Synthwave Sunset | wyrdough | Audio-reactive synthwave scene | [1](https://releases.yarg.in/profiles/6c72766d-05a7-4fdf-ab04-2b9acf8778dc/SynthwaveSunset.jpg) |
| Soundshader Lines | wyrdough | Colourful shader lines | [1](https://releases.yarg.in/profiles/63a60b24-a080-4684-aead-0a2f6cbf6e3a/SoundshaderLines.jpg) |
| Radial Glow | MrRedSlime | Visualizer built from the song's album art | [1](https://releases.yarg.in/profiles/c3782593-d3bb-4b32-9257-ab66c9d377d3/RadialGlow1.jpg) [2](https://releases.yarg.in/profiles/c3782593-d3bb-4b32-9257-ab66c9d377d3/RadialGlow2.jpg) |
| default (built in) | YARG | ShaderToy background | none |

None of these should be picked for a gig. Fine for the player's normal rotation.

### Community (Nexus Mods, about 6 mods in the YARG section)

Nexus blocks automated reading, so these are from search results only: no previews checked, and I could not confirm whether they have band characters.

| Venue | Author | Link | Size | Look | Notes |
|---|---|---|---|---|---|
| GH2 Arena | gonakillya (port of Guitar Hero II) | nexusmods.com/yarg/mods/1 | T5 | arena | Most endorsed YARG venue |
| Guitar Hero World Tour - Recording Studio | JeremyDoesSS | nexusmods.com/yarg/mods/2 | n/a | studio, 2 minute camera loop | Not a gig; could suit studio sessions (T27) |
| The Simpsons Hit and Run - Moe's Tavern | unknown | nexusmods.com/yarg/mods/3 | T1 | punk pub (cartoon) | The only bar of any kind; jokey |
| Mario Kart 8 - Electrodrome | JeremyDoesSS | nexusmods.com/yarg/mods/4 | T4 | neon nightclub, non-reactive lights | Pop club stand-in (KOKO, Heaven) |
| Sonic Adventure 2 Chao Lobby | FruityJays | Nexus YARG section | n/a | cartoon lobby | Not useful |

Searched and found nothing more: YARG wiki (Venues, Venue Credits, Venue Creation), YARC-Official GitHub, "yarground" on GitHub and the web. The YARG Discord venue channels are the one place left unchecked (not readable from here); more community venues may live there.

## 3. Coverage

Tiers from `tuning.json`: T1 up to 150, T2 up to 400, T3 up to 1000, T4 up to 2500, T5 up to 5000. Cells show what the draft picks; **bold** means a real fit, plain means a stand-in, "gap" means nothing fits even loosely.

| Tier | indie | rock | pop | punk | metal | folk | prog |
|---|---|---|---|---|---|---|---|
| T1 pub | Outdoor Concert | Moe's Tavern, Outdoor Concert | Outdoor Concert | Moe's Tavern | Magia (far too big) | Church Rave (too big) | Tunnel Trip |
| T2 club | Outdoor Concert | Outdoor Concert | Outdoor Concert | Outdoor Concert | Magia (too big) | Church Rave | Tunnel Trip |
| T3 | Church Rave, Outdoor Concert | Outdoor Concert | Outdoor Concert | Outdoor Concert | Magia | **Church Rave** | Tunnel Trip |
| T4 | Outdoor Festival | Outdoor Festival, GH2 Arena | Electrodrome | Outdoor Festival | Magia | Church Rave | Tunnel Trip |
| T5 | Outdoor Festival | **GH2 Arena**, Outdoor Festival | Electrodrome, Outdoor Festival | Outdoor Festival | **Magia**, GH2 Arena | Outdoor Festival | Tunnel Trip |

Gaps, in order of how many London gigs they hit:

1. **Small indoor club (T1 to T2), any scene.** 15 of our 49 London venues fall back to the open-air Outdoor Concert. Wanted: a black-box back room with a low ceiling and a small stage (Dublin Castle, Windmill, Lexington, MOTH).
2. **Small metal club.** 9 metal venues (Black Heart, Underworld, Boston Music Room...) all get the fantasy Magia stage. Wanted: a dark sweaty club, red light, low ceiling.
3. **Folk/acoustic room and seated jazz club.** Green Note, Servant Jazz Quarters, Pizza Express, Jazz Cafe. Church Rave and Tunnel Trip are a stretch here.
4. **Theatre, ballroom, academy (T3 to T5).** KOKO, Electric Ballroom, Shepherd's Bush Empire, Forum, Brixton Academy, Apollo, Scala: nothing indoor with a balcony and a proscenium.
5. **Concert hall.** Barbican, Royal Festival Hall, Cadogan Hall (Church Rave covers that one).

What already works: metal vs folk at the same size give clearly different stages, arenas and festivals are covered, and Union Chapel has a real look-alike.

## 4. Data file format

Draft: `band-career/data-drafts/venue-looks.draft.json`. Shape:

- `yargVenues`: our id for each YARG venue, with `match` strings (Addressable key, file name, display name), source, tiers it suits, a one-line look, and `resembles` (our London venue ids).
- `notForGigs`: names to keep out of gig picks (desks, visualizers, studio, default).
- `byVenue`: our London venue id to a list of look-alikes. Today only `union-chapel` and `cadogan-hall`.
- `byTierScene`: tier (1 to 5) to scene to a list of candidates.
- `byTier`: tier to a list of candidates.

Resolution: `byVenue`, then `byTierScene[tier][main scene]` (main scene = highest weight in the venue's `scenes`), then `byTier`, then normal rotation. Each list keeps only installed venues; an empty list falls through to the next level. Among installed candidates the pick is a stable hash of our venue id, so a given London venue always looks the same. A missing venue costs nothing: it just drops out of the list.

## 5. YARG code facts for the laptop build

**How a hint resolves today.** `BackgroundManager.ResolveVenueAsync` step 1 calls `TryLoadHintedVenueAsync(GlobalVariables.State.CurrentCareer?.VenueHint)`. That calls `VenueRegistry.FindAddressableVenueKeyAsync(hint)`, which:

- returns null if offline or `AllowRemoteContent` is off;
- waits for the remote catalog and compares the hint, case-insensitive, only against Addressable keys labelled `venue` (for example `Venue/Church`);
- never looks at display names, so "Church Rave" does not match `Venue/Church`;
- never looks at `.yarground` files in the launcher or local folder.

A release-type build has no remote catalog (the host does not exist), so there the hint can never match anything today.

**Do not reuse `CurrentCareer` for gigs.** Setting a `CareerContext` has side effects: `DifficultySelectMenu` forces bots to sit out and opens the overshell in career mode, and `ScoreContainer.CommitCareerCompletion` tries to commit a YARG career completion (it fails and logs an error, since the career id is unknown). Add a separate field instead, e.g. `PersistentState.GigVenue` (a `VenueSelectionInfo`), set by our gig flow next to `SetPlaybackSong` and cleared by it.

**Smallest change that lets it match custom venues.**

1. Split the body of `TryLoadPinnedVenueAsync` into `TryLoadSelectionAsync(VenueSelectionInfo info)`. It already handles both cases: Addressable via `FindAddressableVenueKeyAsync` + `LoadAddressableYarground`, and local or launcher files via `VenueRegistry.ResolveLocalFilePath` + `VenueLoader.OpenLocalCandidate` + `TryLoadLocalBackgroundAsync`.
2. In `ResolveVenueAsync` step 1, after the career hint, call `TryLoadSelectionAsync(State.GigVenue)` when it is set (skip if `VenueRegistry.IsHidden`), and set `_mostRecentGlobal = null` on success.
3. Our gig code resolves the data file into a `VenueSelectionInfo` before the song starts: `VenueRegistry.LoadBrowserSessionAsync()` lists every installed venue (Addressable with metadata names, plus launcher and local files with their names); match each candidate's `match` strings against the descriptor's `DisplayName`, its `Info.Identifier`, and the file name stem; drop hidden ones; prefer a local or launcher file over the Addressable copy of the same venue (works offline, no download wait); dispose the session.
4. Nothing found: leave `GigVenue` unset, and YARG's normal rotation runs as before.

Vocal gender still works on the local path: `LoadYarground` reads `GameManager.Song.VocalGender` itself.

## What Yaniv should download

1. From the YARC Launcher Marketplace (Windows): **Outdoor Concert, Church Rave, Magia Alliance HQ, Tunnel Trip, Outdoor Festival.** These are the backbone and are verified.
2. From Nexus Mods: **GH2 Arena** (arena), **Electrodrome** (pop club), **Moe's Tavern** (pub, if the cartoon look is acceptable). Check each has band characters before tagging it for gigs.
3. Optional for studio sessions later: GHWT Recording Studio. Skip the visualizers and desks for gigs.
4. Ask in the YARG Discord venue channels for small indoor clubs, bars, metal clubs, theatres and ballrooms. If none exist, the gap list above is the brief for commissioning or building one (YARG wiki: Venue Creation).
