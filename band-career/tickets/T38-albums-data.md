# T38 Albums: data, state and tuning

**Status:** todo · **Where:** Mac · **Depends on:** T26 · **Spec:** S3-albums "Data model"

Album projects; release kinds EP and Album with an ordered track list, project id and artwork reference; `Recording.AppearsOn` and `ProjectId`; album audience per scene (samplers, committed, core, pending) and weekly album listens on the release; publications.json (15-20 publications of many kinds) and publication memory; band identity (public profile, eras); lapsed fans per scene; album standing; `albumShape` and `changeTolerance` in scenes.json; `album` tuning section (code defaults = tuning.json).

**Done when:**
- [ ] A single that later goes on an album is one recording with one history; the album only points at recordings
- [ ] publications.json loads with 15-20 publications, every scene reached by at least two
- [ ] tuning.json has the `album` section, identical to the code defaults; save additions are sparse
