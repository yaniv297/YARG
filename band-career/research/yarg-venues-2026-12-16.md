# YARG custom venues: what they are, and can we make them fit the career

Question from Yaniv: "What are actually YARG custom venues? What do they include? Can we maybe generate them to our needs?"

Read-only research, written on the Mac (no Unity here). Tags: **[V]** = I checked it in code or a primary source. **[I]** = my inference, not tested.

This builds on two reports from earlier today. I don't repeat them:
- `band-career/reports/venue-looks-survey-2026-12-15.md`: every venue that exists, and the career-hint code path.
- `band-career/reports/venue-looks-2-2026-12-15.md`: GH2 Rat Cellar, the video/photo backdrop route, and a pick for all 49 London venues.

## Short version

- A venue is **a Unity prefab packed as an AssetBundle**, in a `.yarground` file. It holds the whole show: room, stage, band slots, crowd, cameras, lights, post-processing and its own light/camera managers. It can't carry new code. It can only use script types already in the game. **[V]**
- Venues are built **inside the YARG Unity project itself** (Unity 6000.3.5f2). There is no separate SDK. You start from a small template scene and export with a right-click. **[V]**
- A venue reacts to the chart's Rock Band VENUE track: lighting cues, camera cuts, post-procs, fog and bonus FX, spotlights, crowd states. Your own V2 venue charts drive this directly. Charts with no VENUE track get lighting and fog auto-generated. **[V]**
- How the game picks a venue: career hint, then the song's own `bg.yarground`, then the song's `venue_hint`, then pinned, then random, then default. Nothing picks by place or size today. **[V]**
- **Generate to our needs: yes, in a middle form.** Build one or a few "career shell" venues in Unity on the laptop. Each has a band, cameras and lights, plus room sets and crowd groups we can switch. At runtime, career code picks the set and crowd size from the gig and writes the venue name on a sign. Building whole bundles by script is possible, but only through Unity in batch mode, and the art is the hard part, not the code.
- Nothing here touches gameplay or scoring. It's all in the background scene.

## 1. What a venue is

### File format [V]

- A `.yarground` is one venue. It is either a bare Unity AssetBundle (older exports, and what the launcher ships) or a package with three entries: `JSON` metadata (format, name, author, description), an optional `PREV` preview image, and `BUND`, the bundle itself (`docs/venue-packages.md:7-24`).
- Inside the bundle the game loads one asset: `Assets/_Background.prefab` (`Assets/Script/Helpers/BackgroundHelper.cs:28`). Its root must carry `BundleBackgroundManager`. If it doesn't, the load fails (`Assets/Script/Gameplay/BackgroundManager.cs:556-569`).
- Audio files next to the venue are packed in automatically. They play as venue SFX through `CustomSFX`, which can also switch off YARG's built-in crowd sounds (`Assets/Script/Venue/CustomSFX.cs:14-18`, `docs/venue-packages.md:42-43`).
- The exporter builds the main bundle for Windows, plus an embedded macOS (Metal) shader bundle (`BackgroundHelper.cs:537-546, 639-644`).
- Sister formats from the same system: `.yargchar` for a character and `.yarginst` for an instrument (`BackgroundHelper.cs:448-459`, `docs/character-packages.md`).

### No code inside [V, with one I]

- An AssetBundle can't carry compiled C#. A venue can only use MonoBehaviours already compiled into YARG (`YARG.Venue.*`, `YARG.Helpers.Authoring.*`) and Unity's built-in components: Animator, ParticleSystem, Light, Volume, Cinemachine. Shaders and materials *are* assets, so custom shaders can ship. **[I]** This is standard Unity behaviour, and it fits the exporter, which only bundles the prefab, materials, shaders and audio.
- The game passes live data to venue shaders through global textures and material properties: the song's album art, FFT/waveform, the song video, and a "game state" texture. The game-state texture includes song progress, beat phase, star power and **crowd intensity** (`Assets/Script/Gameplay/TextureManager.cs:48-84, 202-245`). This is how visualizer venues react without any code.

### Where the game loads venues from [V]

| Source | Where |
|---|---|
| Your venue folder | `<persistentDataPath>/venue/`, scanned recursively. It takes `.yarground`, plus `.mp4/.mov/.webm` and `.png/.jpg/.jpeg` as plain backdrops (`Assets/Script/Venue/VenueLoader.cs:41-147`). |
| YARC Launcher downloads | The launcher's `Venues` folder (`VenueLoader.cs:107-123`) |
| Remote Addressables catalog | The official 5, when online (`VenueRegistry.cs:82-156`) |
| A song folder | `bg.yarground` next to the chart, or inside a `.sng` (YARG.Core `SongEntry.cs:62`, `SongEntry.UnpackedIni.cs:221`, `SongEntry.Sng.cs:110-112`, CON: `SongEntry.UnpackedConsolePackage.cs:44`) |
| Built in | `Assets/StreamingAssets/venue/default.yarground`: a ShaderToy background with no stage |

### How the game picks one [V]

`BackgroundManager.ResolveVenueAsync` (`BackgroundManager.cs:185-259`) tries these in order:

1. `CurrentCareer.VenueHint`. This is YARG's own career, not ours. It matches **Addressable keys only** (`:261-275`, `VenueRegistry.FindAddressableVenueKeyAsync` `:132`).
2. The song's own background: `bg.yarground`, else a video, else an image.
3. The song.ini `venue_hint` (Addressables only again).
4. The pinned venue from the venue-select menu, then a random pick from everything global. A setting can turn both off.
5. The default.

So **a song can ship its own venue** (`bg.yarground`), and per-song venues stay out of venue select (`docs/venue-packages.md:64-65`). Nothing in the pick order looks at a place or a size. A gig hook has to be added. The earlier survey designed one: `PersistentState.GigVenue`, checked at step 1 and loaded through a `TryLoadSelectionAsync` split out of `TryLoadPinnedVenueAsync` (`:277-312`). See survey §5.

### Load sequence (it matters for runtime changes) [V]

`LoadYargroundPrefab` (`BackgroundManager.cs:611-672`) runs these steps:

1. Song textures go into the prefab's materials.
2. `Instantiate(bg)` (`:634`).
3. Camera and light layer setup.
4. Move the venue near the origin (`:650`).
5. **Swap each band slot for the player's custom character** (`:661`, `LoadCharacters` `:1048-1105`).
6. `CharacterManager.Initialize` (`:668`).

The managers inside the venue are `GameplayBehaviour`s. They read the chart the moment they wake, because `ChartLoaded` fires at once if the chart is already loaded (`GameManager.Loading.cs:63-74`, `GameplayBehaviour.cs:24-46`). And `CameraManager` collects **every** camera in the venue, inactive ones included (`CameraManager.cs:133`). **[I]** So any switching of room sets or cameras has to happen *before* the venue wakes up. The clean way: instantiate the venue under an inactive parent, dress it, then activate it. That's a few lines in `LoadYargroundPrefab`.

## 2. What a venue contains

All of these components live **inside the venue prefab**. None of them are in the gameplay scene: Gameplay.unity has none of their script GUIDs, and the template has `LightManager` + `BundleBackgroundManager` + 6 `VenueLight`s. I checked this against upstream `Assets/Scenes/Gameplay.unity` and `Assets/Authoring/Venue/VenueCreation.unity`. **[V]**

| Part | Component (fork path) | Reacts to |
|---|---|---|
| Root | `BundleBackgroundManager` (`Venue/BundleBackgroundManager.cs`) | Moves the venue 10,000 units away from the highway and limits venue lights to the `Venue` layer (`:35-66`) |
| Lights | `LightManager` + `VenueLight` on Unity lights, each tagged Left/Right/Front/Back/Center/Crowd/Generic, or as a spotlight for bass/drums/guitar/vocals (`Venue/Lights/VenueLight.cs:11-31`, `LightManager.cs`) | VENUE lighting cues: verse, chorus, manual warm/cool, dischord, stomp, strobes, blackouts, flare, frenzy, silhouettes, searchlights, sweep, big rock ending, keyframes (YARG.Core `Chart/Venue/LightingEvent.cs:32-74`); spotlight performer events |
| Cameras | `CameraManager` + `VenueCamera` per Unity camera, each tagged with a location (stage, guitar, bass closeup, behind, crowd...), near/far, front/behind, and the cut subjects it serves (`Venue/VenueCamera/CameraManager.cs:19-88, 128-200`) | VENUE camera cuts. Directed cuts are parsed (`MiloVenue.cs:200`), but I found no special handling for them in the fork's venue code. **[I]** They play like normal cuts. |
| Post-processing | URP Volume, driven by `CameraManager.PostProcessing.cs` | All RB post-procs: bloom, bright, contrast, posterize, negative, mirror, B&W, sepia, silver, choppy, polarized, desaturated, grainy film/chromatic, scanlines/security, trails (`PostProcessingEvent.cs:38-82`) |
| Stage FX | `StageManager` + `StageElement` (a ParticleSystem tagged Pyro or Fog) (`Venue/Stage/*.cs`) | `bonusfx`, `FogOn`, `FogOff` |
| Band | `CharacterManager` + `VenueCharacter` slots: Bass, Guitar, Drums, Vocals, Keys (`VenueCharacter.cs:28-35`) | Note-driven animation for every instrument, lipsync, genre animation maps. Each slot can be replaced by a profile's custom `.yargchar` (`BackgroundManager.cs:1162-1205`). |
| Crowd | Whatever the author modelled, driven by a crowd `Animator` from `VenueAnimator` → `CrowdChannel` | Crowd mellow/normal/intense/realtime, clap on/off, and **band happiness** (how well you play) (`Venue/Animator/Channels/CrowdChannel.cs:35-80`). YARG has no crowd system of its own: no density setting, no crowd spawner. **[V]** grep found none. |
| Everything else | `VenueAnimator` with optional Animators for lighting, post, stage, crowd, camera, beatline, happiness and each instrument's notes (`Venue/Animator/VenueAnimator.cs:9-48`); authoring helpers `EffectGroup`, `EffectLight`, `EffectParticle`, `Spin` (`Helpers/Authoring/`) | Lets an artist key Unity animations to chart notes and beats without code |

**No VENUE track in the chart?** Lighting and fog are generated from section names by `StreamingAssets/DefaultVenuePreset.json` (`GameManager.Loading.cs:375-397`). RB CONs fall back to the milo venue. **[V]** Camera cuts are not generated. With no cuts, the camera manager runs its own timer of random cuts. **[I]** I read the timer fields but didn't trace the whole path.

**Tie-in with your own work:** the camera cuts, lighting and post-procs you author in V2 venues are what a band venue plays in YARG. But a cut only works if the venue has a camera tagged for that subject.

## 3. How custom venues are made today

- **Tooling [V]:** the YARG game project itself. Clone YARG, open it in **Unity 6000.3.5f2** (`README.md:142`; upstream `ProjectSettings/ProjectVersion.txt` = `6000.3.5f2`), and duplicate `Assets/Authoring/Venue/VenueCreation.unity`. Put your stuff under `Venue/Stage`, add `VenueLight` to lights, and export with right-click on `BundleBackgroundManager` → **Export Background**, or **YARG ▸ Tools ▸ Export Background** (`docs/venue-packages.md:28-55`). The export window lives in `Assets/Editor/BackgroundExportWindow.cs` upstream. The Mac clone is sparse and has no `Assets/Editor` or `Assets/Authoring` (`.git/info/sparse-checkout`).
- You need the **macOS build support module** in the editor, because every export also builds Metal shaders (`docs/venue-packages.md:54-55`). There's also a **YARG ▸ Venue ▸ Select Venue Scene** override to test a venue scene live in Play mode without exporting (upstream `Assets/Editor/VenueOverride.cs`, fork `Venue/VenueEditorHelper.cs`, `BackgroundManager.cs:93-173`).
- **The template is bare [V]:** one camera, a light manager, 6 lights, a global volume, example cubes, and labels "PUT THINGS HERE!". It has no band slots, no camera manager and no crowd. A full band venue like Axel's adds all of those by hand.
- **The official docs are stale [V]:** https://github.com/YARC-Official/docs/blob/main/src/content/docs/backgrounds/index.mdx still says Unity 2021.3.21f1 and covers only lights and export. It links a tutorial video by EliteAsian123 for v0.10.40 (https://www.youtube.com/watch?v=TkynDF4lYpc). The real know-how lives in the Discord channels **#venue-artists** and **#venue-dev** (https://github.com/YARC-Official/News/blob/main/articles/0033_venue-release.md).
- **What exists and how big [V, from the earlier reports]:** 6 real band stages. Outdoor Concert (about 100 on grass), Church Rave (church nave with balconies), Magia Alliance HQ (fantasy), Tunnel Trip (no room), Outdoor Festival (main stage), GH2 Rat Cellar (basement club, a game-asset port). The rest are desks and visualizers. Official releases: https://github.com/YARC-Official/Venue-Releases/releases (no licence file). Others: `theli-ua/YARG-Venues` (one desk venue, no licence).
- **Upstream is active:** venue packages, custom characters and instruments, and lipsync all landed in the last months. Your fork has `docs/venue-packages.md` and `docs/character-packages.md` from upstream.

## 4. Can we generate them to our needs?

### Data we have per gig [V]

City files have `id, name, area, capacity, scenes{genre: weight}`, sometimes `status`/`closed`. **There is no venue `type` field** (744 venues across `band-career/data-drafts/cities/*.json`, capacity 60 to 5000, median 450). Size tier comes from `tuning.json` (T1 ≤150 ... T5 ≤5000). The look ("pub back room", "theatre") is only in `venue-looks.draft.json`. Attendance is computed by `Sim/Rules/Audience/Attendance.cs`, with a forecast before the gig and the actual result after it.

### (a) A small set of venues per size class, picked by the gig

- **Feasible: yes. This is T37/T125.** Picking is pure career code plus the hook from survey §5 (`PersistentState.GigVenue` → `TryLoadSelectionAsync` in `BackgroundManager.ResolveVenueAsync`). About 1 day of C# written on the Mac, then tested on Windows. **[I]**
- **The catch is content.** The pub, club, theatre and arena slots are the empty ones (see the reports). Filling them means **building or getting venues in Unity**: 2 to 5 days for a first simple venue with band slots, about 8 cameras and lights; 1 to 2 days for each after that. **[I]** Those numbers assume CC0 kit art and someone learning the tool. Getting the band in: slots with placeholder models. Real band looks come from `.yargchar` characters set per profile, for example Axel's.
- A cheaper bridge already exists: the photo/video backdrop route (round 2 report). It has no Unity and no band.

### (b) Vary one venue at runtime from the gig

What can change at runtime, in C#, in the fork, with no Unity asset work:

| Change | On third-party venues | On a venue we author for it |
|---|---|---|
| Crowd size from attendance / capacity | Only if their crowd is separate objects (unknown, open check) | **Yes:** author crowd groups (e.g. `CareerCrowd_25/_50/_100`) and switch them on by fill ratio |
| Room size / look (pub vs club vs theatre) | No | **Yes:** author several room sets inside one venue and keep one. Cameras must sit per set or be shared, because `CameraManager` grabs inactive cameras too |
| Venue name on a sign or banner | No | **Yes:** a world-space TextMeshPro at a named anchor, or render the name into a texture and set a global shader texture that our sign material reads (same trick as `_Yarg_AlbumCover`) |
| Light colour palette (warm pub vs cold club) | Maybe, by changing `LightManager`'s colour arrays | Yes |
| Crowd noise volume from attendance | Yes (audio only) | Yes |

- **Needs Unity?** The C# doesn't. The venue we dress does: authored once on the laptop.
- **Fork changes [I]:**
  1. A "dress before wake" step in `BackgroundManager.LoadYargroundPrefab`: instantiate under an inactive parent, call a career dresser, then activate.
  2. A `CareerVenueDresser` that reads the gig (capacity, fill, look, name) and applies the table above by **naming convention**. A new marker component would work only in our fork, and would show as a missing script in upstream YARG.
  3. Crowd noise: scale only the crowd SFX. `CrowdEventHandler` is presentation, not scoring.

  About 2 to 3 days of C# plus a Windows test. This doesn't touch gameplay. The engine's happiness still drives the crowd animation as before.

### (c) Fully generating venue bundles by script

- **Not from the Mac.** **[I]** AssetBundles that point at YARG's scripts and URP shaders can only be built by Unity's `BuildPipeline` with the YARG project open. Patching existing bundles with a tool like UnityPy could re-skin a texture or string. But that's fragile, needs an install, and redistributes someone else's venue.
- **Yes on the laptop, in Unity batch mode.** An editor script (`-batchmode -executeMethod`) could build N venues from a parameter table: room width/depth/ceiling, stage size, crowd count, palette, sign text. It would place CC0 kit pieces, band slots, a standard camera rig and lights, then call the existing `BackgroundHelper.ExportBackground(root, path, name, author, description, preview, legacy)`. That method takes a path, so no file dialog is needed (`BackgroundHelper.cs:408-441`). About 1 to 2 weeks for a decent generator. **[I]** The look can only be as good as the kit.
- **Is it worth it?** (b) gets most of the value with one hand-made venue. (c) only pays off if you want a different room for every real venue.

## 5. Licensing

- **YARG code:** LGPL-3.0 (`LICENSE`, `README.md:195-197`). The template scene and authoring materials are in the repo. The PolyHaven textures in it are CC0 (`README.md` External Licenses).
- **Official venues (Axel, Agentevil):** **no licence file** on `YARC-Official/Venue-Releases`. **[V]** Fine to use in your own install. Don't ship them in the fork, and don't modify and redistribute them without asking the author.
- **YARG's asset rules** (asset sourcing guideline linked from the venue launch post, https://docs.google.com/document/d/143t_h-MzHxfdUkum2ljxljt8gbM44kawK5bhC2qT0jE): community-made assets are OK, and so is Creative Commons except no-derivatives, with credit. Anything else goes case by case through the team. **[V]** These rules are for *official* inclusion. A private fork only needs the asset licences themselves.
- **Game-asset ports** (Rat Cellar, the GH2 leads, Moe's Tavern): ripped. Personal use only. Never in the fork's repo. Not linkable on the YARG Discord (round 2 report).
- **Unity Asset Store (Standard EULA):** OK when "incorporated and embedded" in a product with substantial original content. Raw redistribution is not allowed. The EULA doesn't say whether an AssetBundle counts as embedded (https://unity.com/legal/as-terms §2.2.1, §5.1). **[V]** Safer for us: **CC0 kits** (Kenney, Quaternius, Poly Haven). **[I]** Check each kit's page.
- `MetricCepheid/milo-venue-library` is MIT, but its `base_small_club` is RB3 `.milo` only (no `.blend`), and parts of the repo are other games' assets. **[V]** It's not a clean source.

## What I'd do

1. **Now, no Unity:** finish T37 picking with the venues that exist, plus the photo/video backdrops for the gaps (round 2 plan). Add the `GigVenue` hook (survey §5). Small, safe, and useful straight away.
2. **Then, one laptop session:** build **one "career shell" venue** in Unity. It has a band, a standard camera rig, lights, 3 or 4 room sets (pub back room, black-box club, theatre with balcony, big hall/arena), crowd density groups and a sign anchor. Add the "dress before wake" hook and `CareerVenueDresser` (4b) so every gig gets the right room, a crowd that matches attendance, and its own name on the wall. This gives the most for the effort.
3. **Later, only if you want more:** more sets in the same shell, or the batch-mode generator (4c) for per-venue rooms.
4. **In parallel, free:** ask #venue-artists for small clubs and theatres (brief in round 2 report). Any that come in drop into option 1's mapping.

## Open questions for Yaniv

1. Is a band on stage a must for small gigs, or is a good photo/video of the place OK there (backdrops for pubs, 3D for bigger rooms)?
2. Do you want to do the Unity part yourself on the laptop (I'd write the scripts and a step list), or should we look for a venue artist?
3. Crowd by **forecast** attendance (known before you play) or **actual** (computed after the gig)? The visual needs a number before the song starts.
4. One shell venue with switchable rooms, or separate venues per size class? The shell is less art and easier to keep consistent.
5. Should the fork's venues stay compatible with upstream YARG (naming conventions only, no new components)? I'd say yes.
6. Open check for the laptop: open Outdoor Festival / Church Rave in AssetStudio or in Unity and see whether their crowds are separate objects we could thin.
