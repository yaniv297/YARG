# T51 Rated-songs playlist (Windows check)

**Status:** done · checked on the Windows laptop 12-17 with 16 test songs (all 16 found, opened from Quickplay, one played, no second copy after restarts). Still to see: the count with the full library, and Karaoke.

A YARG playlist, "Band Career: rated songs", holding every library song that has Band Career ratings, whether or not a band adopted it. In song select (any mode, Karaoke included) switch to the Playlists view and pick it. The rest of the library is untouched.

- `Assets/Script/BandCareer/RatedSongsPlaylist.cs`: reads `StreamingAssets/BandCareer/song_attributes.json`, matches library songs with `SongKeys.For` (the career's own keys), finds or creates the playlist by name and replaces its songs.
- One line in `Song/SongContainer.cs` `RunRefresh`, after `FillContainers`: it runs after every scan (startup quick scan, manual rescan). A new ratings import reaches it on the next launch or rescan.
- Anything added to it by hand is replaced on the next scan. Errors are logged and never break the scan.

**Check on the laptop:**
1. It compiles.
2. After startup, the log says `Band Career: rated-songs playlist has N songs`. N should be close to the number of rated songs you own (552 after batch 08). A big gap means keys don't match: note a few missing songs.
3. The playlist appears in the Playlists view, and the songs play in Quickplay and Karaoke.
4. A restart doesn't create a second copy.
