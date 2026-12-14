# Rating the sample songs (ChatGPT)

1. **Edit the list:** `sample_songs.csv`. Set `keep` to `no` to drop a song. To add one, add a row with artist and title; Claude fills in the rest.
2. **Make the batches:** `python3 band-career/rating/make_batches.py`. It writes `batches/batch-01.md` … and `RATING_GUIDE.md`.
3. **Rate:** paste each batch file, whole, into a **new** ChatGPT chat. Every batch also contains the guide and three calibration songs.
4. **Save the answer:** put ChatGPT's reply in `replies/batch-01.csv` (and so on). The ``` fences can stay. Or paste it to Claude.
5. **Import:** `python3 band-career/rating/import_ratings.py`. It checks every reply and writes `Assets/StreamingAssets/BandCareer/song_attributes.json`. It prints errors, calibration drift and low-confidence songs.

To fix a value by hand, add a row to `overrides.csv` (`song_key,attribute,value`) and import again.
