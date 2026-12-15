#!/usr/bin/env python3
"""Fill the computed columns of artists_draft.csv: artist_key, library and library_songs.

library_songs counts the distinct song titles in the library under the artist's name or any of its
aliases: the rb-library-manager library_cache.db (opened read-only and immutable, never written)
plus rating/sample_songs.csv. Run it after adding rows by hand (name, scene and tier are enough).

    python3 band-career/artist-rating/refresh_draft.py
    python3 band-career/artist-rating/refresh_draft.py --missing 3
        also lists library artists with 3+ songs that aren't in the draft
"""
import argparse
import collections
import csv
import os
import sqlite3
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parent / "world-catalogue"))
from wc_common import DEFAULT_DB, DEFAULT_SAMPLE_CSV, artist_group, fix_mojibake, norm  # noqa: E402

DRAFT = HERE / "artists_draft.csv"
COLUMNS = ["keep", "name", "artist_key", "scene", "tier", "library", "library_songs",
           "active_from", "active_to", "breaks", "aliases", "hint", "note"]


def library_titles(db_path):
    """artist group -> set of normalised titles. The db is opened read-only and immutable."""
    titles = collections.defaultdict(set)
    spelling = collections.defaultdict(collections.Counter)
    if os.path.exists(db_path):
        con = sqlite3.connect("file:" + os.path.abspath(db_path) + "?mode=ro&immutable=1", uri=True)
        try:
            for artist, title in con.execute("SELECT artist, name FROM songs"):
                artist = fix_mojibake(artist or "").strip()
                if artist:
                    titles[artist_group(artist)].add(norm(fix_mojibake(title or "")))
                    spelling[artist_group(artist)][artist] += 1
        finally:
            con.close()
    else:
        print(f"warning: no library db at {db_path}; counting sample_songs.csv only")
    with open(DEFAULT_SAMPLE_CSV, newline="", encoding="utf-8") as f:
        for r in csv.DictReader(f):
            titles[artist_group(r["artist"])].add(norm(r["title"]))
            spelling[artist_group(r["artist"])][r["artist"]] += 1
    return titles, spelling


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--db", default=DEFAULT_DB)
    ap.add_argument("--missing", type=int, metavar="N", help="list library artists with N+ songs not in the draft")
    args = ap.parse_args()
    titles, spelling = library_titles(args.db)
    with DRAFT.open(newline="", encoding="utf-8") as f:
        rows = list(csv.DictReader(f))
    covered = set()
    for r in rows:
        names = [r["name"]] + [a.strip() for a in r.get("aliases", "").split(";") if a.strip()]
        groups = {artist_group(n) for n in names}
        covered |= groups
        songs = set().union(*(titles.get(g, set()) for g in groups))
        r["artist_key"] = norm(r["name"])
        r["library"] = "yes" if songs else "no"
        r["library_songs"] = str(len(songs))
        r["keep"] = r.get("keep") or "yes"
    with DRAFT.open("w", newline="", encoding="utf-8") as f:
        w = csv.DictWriter(f, fieldnames=COLUMNS, extrasaction="ignore")
        w.writeheader()
        w.writerows(rows)
    kept = [r for r in rows if r["keep"].strip().lower() in ("yes", "y", "1")]
    print(f"{len(kept)} artists kept, {sum(r['library'] == 'yes' for r in kept)} with library songs")
    dupes = [k for k, n in collections.Counter(r["artist_key"] for r in rows).items() if n > 1]
    if dupes:
        print("warning: duplicate artist_key:", ", ".join(dupes))
    if args.missing:
        gaps = sorted(((len(t), spelling[g].most_common(1)[0][0]) for g, t in titles.items()
                       if g not in covered and len(t) >= args.missing), reverse=True)
        print(f"library artists with {args.missing}+ songs not in the draft ({len(gaps)}):")
        for n, name in gaps:
            print(f"  {n:3d}  {name}")


if __name__ == "__main__":
    main()
