# T40 Album profile and its sound in words

**Status:** done · **Where:** Mac · **Depends on:** T38 · **Spec:** S3-albums "Album profile"

Per attribute (all 22): average (length-weighted, extra weight on opener, singles and closer), variation and development through the running order. Sound descriptions from all three (a sad record, a restless one, a build from quiet to overwhelming; range as a sound for eclectic records), never as a fault.

**Done when:**
- [x] Ten medium songs, five quiet + five explosive, and a quiet-to-loud build get different profiles and different words
- [x] A record of sad songs is described as a sad record, with no negative wording

Code: `Rules/Albums/AlbumProfile.cs`, `AlbumWords.cs`, `Rules/Words/AlbumWordTemplates.cs`; tests `Albums/AlbumProfileTests.cs`, `AlbumLiveTests.cs` (real rated songs).
