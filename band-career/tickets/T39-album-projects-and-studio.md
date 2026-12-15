# T39 Album projects and the studio

**Status:** done · **Where:** Mac · **Depends on:** T38, T27 · **Spec:** S3-albums "Formats", "Album projects", "Track picking"

Start a project (EP or album, title); studio sessions at about one day per track around gigs; mastery as in S2; replace the take of an unreleased recording; add released singles as the same recording; add, drop and reorder until finalised; advance singles from the project; unused recordings kept for good; format check on count and duration together (double album allowed); finalise and release date ≥ 14 days after the last session; artist cap (`album.maxTracksPerArtist`, default 3, original artist, `Career.CheckArtistCap`): **it shapes suggestions, not the album (Yaniv, 12-15)**: a fourth song by one artist goes on with a plain note; `album.enforceArtistCap` (default false) turns it into the plain refusal; studio sessions follow the singles rule (start today, consecutive days, never over a booked gig: refused saying when the band is next free; shared `Studio.Check`); fixed prices (£200 a track).

**Done when:**
- [x] Five 10-minute tracks and sixteen 2-minute tracks are valid albums; three 3-minute tracks is an EP
- [x] By default a fourth track by one original artist goes on with a note; with `album.enforceArtistCap` on it is refused with the plain message and three are fine; the limit comes from tuning
- [x] A released recording can't be replaced; an unreleased one can; unused recordings survive the release
- [x] An advance single can go out while the project is still editable
- [x] A studio session never overwrites a booked gig and says when the band is next free

Code: `Rules/Albums/Career.Albums.cs`, `Rules/Records/Studio.cs`; tests `Albums/AlbumProjectTests.cs`. Later singles from a released album: built 12-15 with T44-T46 (see T42 "Later singles").
