# T38 Albums: data, state and tuning

**Status:** done · **Where:** Mac · **Depends on:** T26 · **Spec:** S3-albums "Data model"

Album projects; release kinds EP and Album with an ordered track list, project id and artwork reference; `Recording.AppearsOn` and `ProjectId`; album audience per scene (samplers, committed, core, pending) and weekly album listens on the release; publications.json (15-20 publications of many kinds) and publication memory; band identity (public profile, eras); lapsed fans per scene; album standing; `albumShape` and `changeTolerance` in scenes.json; `album` tuning section (code defaults = tuning.json).

**Done when:**
- [x] A single that later goes on an album is one recording with one history; the album only points at recordings
- [x] publications.json loads with 15-20 publications, every scene reached by at least two
- [x] tuning.json has the `album` section, identical to the code defaults; save additions are sparse

**Built 12-15 (with T39-T41):** `State/AlbumState.cs` (AlbumProject, AlbumListening, AlbumAudience), `ReleaseKind` EP/Album, `Release.Tracks/ProjectId/Artwork/Album`, `Recording.AppearsOn/ProjectId`, `CareerState.Projects`, `World/AlbumTuning.cs` + tuning.json `album`.
**Built 12-15 (rest, with T42/T43):** `StreamingAssets/BandCareer/publications.json` (18 made-up publications: broadsheet, monthlies, weeklies, blogs, zines, a webzine and a radio show page; every scene reached by at least two and listened to closely by at least two), `World/PublicationData.cs` + `WorldLoader.Publications` (`Load(..., publicationsJson)` optional, `World.Publications`/`Publication(id)`); publication memory `State/PressState.cs` (`CareerState.Press`: reviews, passed records, champion, soured, last impression); band identity `State/IdentityState.cs` (`CareerState.Identity`: public profile, eras with name and renamed flag); `SceneFans.Lapsed/ElsewhereLapsed` (not counted in `Total`/`Everywhere`); `AlbumStanding` on the release (reception, retrospective, checkpoints); scenes.json `changeTolerance` on every scene and `albumShape` (punk, prog, indie's shoegaze branch) with `AlbumShapeTaste` in code. All copied in `CareerState.Copy.cs` and null-guarded in `Save/StateJson.cs`.
**Tests:** `Albums/AlbumDataTests.cs` (publications load and reach, the tuning file spells out every album number, one tolerance field per scene, album shape taste, sparse save), Save `RoundTripTests.TheAlbumAdditionsSaveAndLoad`.

**Choices made:**
- `stylisticTolerance` and `changeTolerance` were one idea under two names. Kept one field, `changeTolerance` (spec's name), and removed `stylisticTolerance` from scenes.json and `SceneDef`. It reads like `devotion`: a tendency where 1 = typical. Every scene is at 1.0 for now. The spread inside a scene and how it maps to who drifts away is T46. Nothing read the old field, so no behaviour changed.
- Branch `albumShape` overrides the scene's for records whose main branch it is (by minutes), like branch attribute weights do.
- Publication memory is created for every publication that considers a record (reviewed or passed), so "passed on the last one" is a real memory.
- Identity, eras, lapsed fans and standing's retrospective are state only here; their rules are T44-T46.
- Publication numbers (reach, temperament, attention thresholds) are placeholders for CareerSim (T48); the file's note says so.
