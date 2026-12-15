# T38 Albums: data, state and tuning

**Status:** doing · **Where:** Mac · **Depends on:** T26 · **Spec:** S3-albums "Data model"

Album projects; release kinds EP and Album with an ordered track list, project id and artwork reference; `Recording.AppearsOn` and `ProjectId`; album audience per scene (samplers, committed, core, pending) and weekly album listens on the release; publications.json (15-20 publications of many kinds) and publication memory; band identity (public profile, eras); lapsed fans per scene; album standing; `albumShape` and `changeTolerance` in scenes.json; `album` tuning section (code defaults = tuning.json).

**Done when:**
- [x] A single that later goes on an album is one recording with one history; the album only points at recordings
- [ ] publications.json loads with 15-20 publications, every scene reached by at least two
- [x] tuning.json has the `album` section, identical to the code defaults; save additions are sparse

**Built 12-15 (with T39-T41):** `State/AlbumState.cs` (AlbumProject, AlbumListening, AlbumAudience), `ReleaseKind` EP/Album, `Release.Tracks/ProjectId/Artwork/Album`, `Recording.AppearsOn/ProjectId`, `CareerState.Projects`, `World/AlbumTuning.cs` + tuning.json `album`.
**Left (best moved to the tickets that use them):** publications.json and publication memory (T43), album standing (T44), band identity and eras (T45), lapsed fans and `changeTolerance` in scenes.json (T46), `albumShape` in scenes.json (T42). Scene data was being edited by another agent on 12-15, so scenes.json wasn't touched.
