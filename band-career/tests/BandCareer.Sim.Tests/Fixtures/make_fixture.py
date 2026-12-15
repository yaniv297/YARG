"""Builds the real_artists fixture for the Sim tests through import_artists.py itself (fake replies, the test's fake_row)."""
import random, subprocess, sys, tempfile, json
from pathlib import Path
HERE = Path('/Users/yanivbin/code/random/yarg/YARG/band-career/artist-rating')
sys.path.insert(0, str(HERE))
import test_import_artists as t
KEYS = ["the beatles", "pavement", "television", "opeth", "david bowie", "paul mccartney", "jimi hendrix", "radiohead",
        "stephen malkmus", "patti smith", "joni mitchell", "pink floyd", "abba", "iron maiden"]
out = Path(sys.argv[1])
with tempfile.TemporaryDirectory() as d:
    tmp = Path(d); (tmp / "replies").mkdir()
    rnd = random.Random(7)
    t.write_reply(tmp / "replies" / "fixture-01.csv", [t.fake_row(k, rnd) for k in KEYS])
    # keep only these artists: the draft's other rows are unrated, so the importer leaves them out
    ov = tmp / "overrides.csv"
    ov.write_text("artist_key,field,value\npavement,roles,recommend;curate;cite\ntelevision,roles,headline;recommend\n")
    p = subprocess.run([sys.executable, str(HERE / "import_artists.py"), "--replies", str(tmp / "replies"), "--out", str(out), "--overrides", str(ov)], capture_output=True, text=True)
    print(p.stdout[-600:], p.stderr[-600:])
d = json.loads(out.read_text())
print(len(d["artists"]), [ (a["key"], a["aliases"]) for a in d["artists"] if a["aliases"]])
