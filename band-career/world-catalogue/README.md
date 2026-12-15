# World catalogue

Real songs by real artists that are **not** in Yaniv's playable library. In the career's world,
these artists release them as singles, they chart, and an obscure deep cut can become a hit.
See "Real songs in the music world" in `../DECISIONS.md`.

- **Player catalogue:** the playable library (songs the band can adopt).
- **World catalogue:** this file, `world_catalogue.draft.json`. No song is in both.

## Files

| File | What |
|---|---|
| `build_world_catalogue.py` | builds the catalogue (python3, stdlib only) |
| `check_against_library.py` | drift check against the current library; can write a pruned file |
| `wc_common.py` | shared normalisation, library loading and library matching |
| `artist_aliases.json` | hand fixes for artist names Deezer spells differently, related library artists, skips (Bones Garage and the Hamilton cast are skipped there; remove the entry to bring one back) |
| `world_catalogue.draft.json` | the catalogue |
| `REPORT.md` | counts, exclusions, mismatches and examples from the last build |
| `review/` | `excluded_library_matches.csv`, `artist_review.csv`, `weak_title_collisions.csv` |
| `.cache/` | cached HTTP answers and the cleaning log (not committed) |

## Rebuild

```
cd band-career/world-catalogue
python3 build_world_catalogue.py
```

- **Artists:** library artists with 3+ songs, most songs first, up to 300 (`--min-songs`, `--max-artists`).
- **Tracks:** Deezer public API (no key): the artist's top tracks plus up to 20 studio albums/EPs
  (`--max-albums`). Deezer is paced to about 4.5 requests a second, with back-off on errors and quota answers.
- **Release years:** MusicBrainz release groups (albums, EPs, singles) at 1 request a second, with a
  plain User-Agent and no contact details. MusicBrainz often answers "busy" to anonymous clients:
  it is best-effort, failures aren't cached, and a rerun fills the gaps. Without it, the year falls
  back to the earliest Deezer album date, which is often a reissue date (`year_source` says which).
  `--no-musicbrainz` skips it.
- **Resumable:** every HTTP answer is cached in `.cache/http/`, so a rerun only fetches what's missing.
  `--offline` builds from the cache alone. Delete `.cache/` to refetch everything.
- **Test run:** `--artists "Pavement,Blur" --out-dir /some/scratch/dir`.

What the build does per artist:
1. Finds the Deezer artist whose normalised name equals the library name (or the alias). No match is
   logged to `review/artist_review.csv`, never guessed. A match whose catalogue shares no song with
   the library is treated as unverified (probably a same-name artist) and left out
   (`--keep-unverified` keeps it).
2. Cleans the tracks: drops live, demo, remix, acoustic, instrumental, takes, sessions, reprises,
   medleys/mashups, interludes, skits, tracks under 90 seconds, and live albums; remaster, mono,
   single-version and similar copies collapse into one canonical title.
3. Ranks the artist's songs by Deezer rank. `depth` comes from that rank: `popular`, `known`, `deep cut`.
4. Excludes library songs (below), then keeps up to 12: the 7 most popular left, plus 5 deeper cuts spread
   through the rest (`--per-artist`, `--n-popular`).

## Library exclusion

A world song is a library song when any of these hold (`wc_common.LibraryIndex`):
- **exact_key:** its `at:artist|title` key equals a library song's. Normalisation is the game's
  `SongKey.Normalize` (`Assets/Script/BandCareer/Sim/SongKey.cs`): lowercase letters and digits,
  single spaces, no punctuation.
- **same_artist:** loose titles match for the same artist, its library spellings, or a related library
  artist (a name containing the other, like "Bruce Springsteen" and "Bruce Springsteen & The E Street
  Band", or `related` in `artist_aliases.json`). Loose = bracketed parts, `- 2011 Remaster` style tails
  and `feat.` credits stripped, `&` = `and`, `w/` = `with`, no leading "the", accents folded, mojibake
  repaired; each part of a library medley (`Sirius/Eye in the Sky`) counts on its own.
- **other_artist:** the same distinctive loose title (3+ words, or 2 long ones) is in the library by
  another artist. The library has a cover, so it's the same song. Short titles like "Home" are only
  logged (`review/weak_title_collisions.csv`).

When in doubt the track is excluded, and every exclusion is in `review/excluded_library_matches.csv`.

Library sources: `~/code/random/rb-library-manager/library_cache.db` (opened read-only and
immutable, `file:...?mode=ro&immutable=1`; never written, rescanned or refreshed) plus
`../rating/sample_songs.csv`. Add more with `--library path` (.db, .csv or .json).

## Drift check after a library change

The library keeps growing, so world songs can become library songs.

```
python3 check_against_library.py                                   # default db + sample_songs.csv
python3 check_against_library.py --library export.csv              # the game's export (artist,title)
python3 check_against_library.py --library export.csv --write-pruned world_catalogue.draft.json
```

It prints every world song that now matches a library song and why, `--csv-out` saves the list,
and `--write-pruned` writes the catalogue without them. Exit code 1 means matches were found.
Library sources: a `library_cache.db`, a CSV with `artist` and `title` (or `name`) columns, or a
JSON list of `{artist, title}`; repeat `--library` to combine them. The game can write the CSV
or JSON from its song scan later.

## The game side (not built here)

- **Runtime exclusion, every time.** On load, the game must drop any world song that matches its
  scanned library: the song's `key` against library `at:` keys, and the song's `match_title` with
  the artist (`artist`, `library_names`, `related_library_artists`) against loose library titles.
  This file is a snapshot of an out-of-date library copy, so it can't be trusted on its own.
- **History is kept.** A world song released in a save before Yaniv charted it stays released in that
  save. That save keeps the release; the song is simply not adoptable there. It's free in a new career.
- Releases are recorded in the save by song `key`.

## Output format

`world_catalogue.draft.json`:
- `artists[]`: `name`, `deezer_id`, `fans`, `genre`/`genres` (Deezer, fan-weighted over albums),
  `library_names`, `related_library_artists`, `library_song_count`, `library_overlap`,
  `candidate_songs`, `world_song_count`.
- `songs[]`: `key` (`at:` style), `artist`, `title`, `album`, `year`, `year_source`, `duration` (s),
  `depth`, `popularity` (`deezer_rank`, `artist_rank` = rank within the artist, `artist_songs`),
  `match_title` (loose title), `source` (Deezer track, album and artist ids).
