#!/usr/bin/env python3
"""Turn the Last.fm and Deezer measurements into measured_overrides.csv (2026-12-16).

Yaniv: "it doesn't really matter that much as long as it's not crazy off". So the rules are light:
- stature: ChatGPT's rating stays, moved one step only where Last.fm listeners AND Deezer fans both put the
  artist 2+ steps away (by rank among our artists, matched to ChatGPT's own spread). Never moved down for
  artists who started before 1995: scrobblers and streamers under-count older audiences.
- affinities: the average of ChatGPT's and the Last.fm tags' (rounded half up), where Last.fm has 3+ mapped
  tags and isn't a known wrong-artist match; branches from the tags there.
The importer applies measured_overrides.csv after the replies and fix passes and before overrides.csv.

    python3 band-career/artist-rating/apply_measured.py
"""
import csv
import json
import math
import subprocess
import sys
import tempfile
from collections import Counter
from pathlib import Path

HERE = Path(__file__).resolve().parent
REPO = HERE.parent.parent
LASTFM = HERE / "measured_lastfm.json"
DEEZER = HERE / "measured_deezer_mb.json"
OUT = HERE / "measured_overrides.csv"

# Last.fm found a different act with the same name (its tags don't fit): keep ChatGPT's genres.
WRONG_ARTIST = {"grey", "men an tol"}
MIN_TAGS = 3
OLD_BEFORE = 1995
BRANCH_SCENE = {b["name"]: sc["id"] for sc in json.loads((REPO / "Assets/StreamingAssets/BandCareer/scenes.json").read_text())["scenes"]
                for b in sc["branches"]}


def implied_stature(values, ratings):
    """Rank artists by a measured number and hand out ChatGPT's own stature counts in that order."""
    keys = sorted(values, key=lambda k: -values[k])
    counts = Counter(ratings[k] for k in keys)
    out, i = {}, 0
    for s in (5, 4, 3, 2, 1):
        for k in keys[i:i + counts[s]]:
            out[k] = s
        i += counts[s]
    return out


def chatgpt_only():
    """The ratings as ChatGPT gave them (replies, fix passes, Yaniv's overrides), without any measured change,
    so running this twice never moves an artist twice."""
    with tempfile.TemporaryDirectory() as t:
        out = Path(t) / "plain.json"
        p = subprocess.run([sys.executable, str(HERE / "import_artists.py"), "--out", str(out),
                            "--measured", str(Path(t) / "none.csv")], capture_output=True, text=True)
        if p.returncode:
            sys.exit(p.stdout + p.stderr)
        return {a["key"]: a for a in json.loads(out.read_text())["artists"]}


def main():
    rated = chatgpt_only()
    lfm = json.loads(LASTFM.read_text())["artists"]
    dz = json.loads(DEEZER.read_text())["artists"]
    base = {k: a["stature"] for k, a in rated.items()}
    both = [k for k in rated if (lfm.get(k) or {}).get("found") and (dz.get(k) or {}).get("fans") is not None]
    by_lfm = implied_stature({k: lfm[k]["listeners"] for k in both}, base)
    by_dz = implied_stature({k: dz[k]["fans"] for k in both}, base)

    rows, moved = [], []
    for k in both:
        a, l, d = base[k], by_lfm[k], by_dz[k]
        start = rated[k]["era"].get("activeFrom") or 0
        if l - a >= 2 and d - a >= 2:
            new = a + 1
        elif a - l >= 2 and a - d >= 2 and start >= OLD_BEFORE:
            new = a - 1
        else:
            continue
        rows.append((k, "stature", new))
        moved.append(f"{rated[k]['name']}: {a} -> {new} (Last.fm says {l}, Deezer {d})")

    genre_changes = 0
    for k, a in rated.items():
        m = lfm.get(k) or {}
        if k in WRONG_ARTIST or not m.get("found") or len(m.get("tagsUsed") or []) < MIN_TAGS or "affinities" not in m:
            continue
        final = {}
        for s, chat in a["affinities"].items():
            tag = m["affinities"].get(s, 0)
            final[s] = math.floor((chat + tag) / 2 + 0.5)
            if final[s] != chat:
                rows.append((k, f"aff_{s}", final[s]))
                genre_changes += 1
        # only branches in scenes the artist still belongs to
        keep = [b for b in m.get("branches") or [] if final.get(BRANCH_SCENE.get(b), 0) >= 1]
        if keep:
            rows.append((k, "branches", ";".join(keep)))

    with OUT.open("w", newline="", encoding="utf-8") as f:
        w = csv.writer(f)
        w.writerow(["artist_key", "field", "value"])
        w.writerows(rows)
    print(f"wrote {OUT}: {len(moved)} stature moves, {genre_changes} affinity changes, "
          f"{sum(1 for r in rows if r[1] == 'branches')} branch sets")
    for line in moved:
        print("  " + line)


if __name__ == "__main__":
    main()
