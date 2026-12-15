# Rating the real artists (ChatGPT)

The real musicians who can turn up in a career's events (S4 "Real artists"): recommending the band, headlining a show it opens, citing it as an influence, curating, covering a song. Positive and neutral roles only. No song or album fields: real songs belong to the S8 world catalogue.

1. **Edit the list:** `artists_draft.csv`. Set `keep` to `no` to drop an artist. To add one, add a row with `name`, `scene` and `tier`, then run `python3 band-career/artist-rating/refresh_draft.py` to fill `artist_key`, `library` and `library_songs` (`--missing 3` also lists library artists with 3+ songs that aren't in the list). Years and `hint` are optional.
2. **Make the batches:** `python3 band-career/artist-rating/make_batches.py`. It writes `batches/batch-01.md` … and `RATING_GUIDE.md`, all 424 artists in one batch (`--size 1000`, Yaniv 12-16), plus 4 calibration artists that every later batch repeats (The Beatles, Pavement, Television, Opeth). That rewrites every batch; once batches have been rated, use `--new-only`, which keeps the old files and numbers on from the last batch.
3. **Rate:** paste each batch file, whole, into a **new** ChatGPT chat.
4. **Save the answer:** put ChatGPT's reply in `replies/batch-01.csv` (and so on). The ``` fences can stay. Or paste it to Claude.
5. **Import:** `python3 band-career/artist-rating/import_artists.py`. It checks every reply and writes `Assets/StreamingAssets/BandCareer/real_artists.json`. It prints errors, calibration drift, years that disagree with the draft and low-confidence artists. `--check` validates without writing.

**Correction pass** (re-rate a few columns for everyone): `python3 band-career/artist-rating/make_batches.py --fix acclaim,known_in` writes `batches/fix-acclaim-known-in.md`. Put ChatGPT's reply in `replies/fix-<anything>.csv` (header `artist_key,name,<columns>`). The import applies it after the full replies and before `overrides.csv`, and warns about any artist it left out. `roles` stopped being a column on 2026-12-16 (the game derives event chances, T80); old replies keep it and it's ignored.

To fix a value by hand, add a row to `overrides.csv` (`artist_key,field,value`, where field is any reply column, e.g. `pavement,stature,3` or `pavement,roles,recommend;curate`) and import again.

Test: `python3 band-career/artist-rating/test_import_artists.py` imports fake replies into a temp folder and checks that bad headers, unknown names, out-of-range values, unknown roles and branches, bad years and bad overrides are rejected. It never touches `real_artists.json`.

## The draft list

| Column | What |
|---|---|
| `keep` | `yes` or `no` |
| `name` | as the artist is usually written |
| `artist_key` | the name normalised like a song key's artist part (filled by `refresh_draft.py`) |
| `scene` | primary scene id from `scenes.json` |
| `tier` | `legendary`, `major_international`, `established_alternative`, `respected_cult`, `specialist`, `smaller_independent` |
| `library`, `library_songs` | whether the artist has songs in the library, and how many distinct titles (library_cache.db, read-only, plus `rating/sample_songs.csv`), counting the aliases |
| `active_from`, `active_to` | first year; last year or `active`. Blank where Claude wasn't sure: the rating pass fills them |
| `breaks` | splits and returns, `split-return;split-return` |
| `aliases` | other names the library uses for the same artist (`Wings` for Paul McCartney, `The Jimi Hendrix Experience`). They go into `real_artists.json` so "never the original artist" catches them |
| `hint` | a few words that tell ChatGPT who is meant (shown in the batch) |
| `note` | for Yaniv only, never shown to ChatGPT |

When a draft row has years, they win over the reply's; the import warns where the two disagree.

**Tiers** are the draft's own sorting, so the spread can be checked; `stature` (1-5) is the rated value the game reads.
- **legendary:** household names across generations.
- **major international:** arena-size acts with big hits.
- **established alternative:** well known and respected, theatres and big festival stages.
- **respected cult:** smaller following, outsized influence and credibility.
- **specialist:** big inside one corner of a scene (death metal, power metal, Irish trad, jazz fusion, blues guitar).
- **smaller independent:** today's small acts, many from the library.

## Spread (400 artists, 2026-12-15; 424 after the 12-16 additions, see the end of artists_draft.csv)

| Tier | indie | rock | pop | punk | metal | folk | prog | Total | Share |
|---|---|---|---|---|---|---|---|---|---|
| legendary | 5 | 12 | 8 | 5 | 5 | 6 | 3 | 44 | 11% |
| major international | 8 | 16 | 13 | 6 | 9 | 5 | 7 | 64 | 16% |
| established alternative | 18 | 9 | 10 | 10 | 8 | 13 | 9 | 77 | 19% |
| respected cult | 15 | 6 | 9 | 14 | 9 | 12 | 9 | 74 | 19% |
| specialist | 4 | 8 | 6 | 10 | 16 | 9 | 8 | 61 | 15% |
| smaller independent | 15 | 10 | 9 | 13 | 10 | 12 | 11 | 80 | 20% |
| **total** | 65 | 61 | 55 | 58 | 57 | 57 | 47 | 400 | |
| in the library | 62 | 51 | 48 | 44 | 24 | 43 | 25 | 297 | |

297 of the 400 have library songs (216 have 3 or more). Library artists with more songs were picked first; the rest fill the gaps, mostly metal and prog specialists and small independents.

## No exclusions for controversy (2026-12-16)

The artists first left out over crimes or allegations (Michael Jackson, Marilyn Manson, Brand New, Neurosis, Lostprophets, Burzum, Mayhem, Emperor, Rammstein, Ryan Adams, Kanye West) are back in: a private fantasy simulation isn't an endorsement. Each player can exclude any artist in the career settings (T77). Set `keep` to `no` here only to drop someone from everyone's game.

## Library artists not in the list

- **Not real artists for this list:** the Hamilton cast, SpongeBob, The Lonely Island and other novelty or soundtrack entries; hip hop with no scene here (Eminem, Kendrick Lamar, Outkast).
- **Identified from their library albums (2026-12-16) and added:** Bones Garage (an easter egg, a tiny Israeli act; its songs stay out of the world catalogue), Grey, No Point Baby, Aviv Guedj, Yehu Yaron, Girafot, Algier, Metutelet Fuko, Yoni Deutsch, Angine de Poitrine, Pacifica, Men An Tol, Station Model Violence. The hint gives albums and years so ChatGPT rates the right act.
- **Cut for space** (famous acts the tiers had no room for): Bee Gees (12), Bon Jovi (11), The Last Shadow Puppets (9), Van Halen, The Allman Brothers Band, Chicago, Bruno Mars, The Doors, Sam Cooke, Lynyrd Skynyrd, Gorky's Zygotic Mynci, Bob Seger, Aerosmith, Spoon, Death Cab for Cutie, Foo Fighters, KISS, Eric Clapton, Foreigner, Boston, Men at Work and more. `refresh_draft.py --missing 3` lists them all.
