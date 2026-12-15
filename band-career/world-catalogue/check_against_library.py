#!/usr/bin/env python3
"""Drift check: which world-catalogue songs are now library songs?

Run it after the library grows. It lists every world song that matches a library song
(exact `at:` key, the same loose title by the same artist or an alias, or a distinctive
loose title by another artist, i.e. a cover) and can write a pruned catalogue.

Library sources are pluggable and can be combined (repeat --library):
  - a library_cache.db (opened read-only, immutable; title column `name`)
  - a CSV with artist + title (or name) columns
  - a JSON list of {artist, title} objects (or {"songs": [...]})
With no --library, it reads the default library_cache.db plus band-career/rating/sample_songs.csv.

  python3 check_against_library.py
  python3 check_against_library.py --library ~/exports/yarg_library.csv --write-pruned world_catalogue.draft.json
Exit code: 0 = no matches, 1 = matches found, 2 = error.
"""
import argparse
import csv
import json
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import wc_common as wc  # noqa: E402


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--catalogue", default=os.path.join(wc.HERE, "world_catalogue.draft.json"))
    ap.add_argument("--library", action="append", default=[], help="library source (.db/.csv/.json); repeatable")
    ap.add_argument("--csv-out", help="write the matches to this CSV")
    ap.add_argument("--write-pruned", metavar="PATH", help="write the catalogue without the matched songs "
                                                           "(may be the same path as --catalogue)")
    ap.add_argument("--show-weak", action="store_true", help="also list short generic titles shared with "
                                                             "another artist's library song (not removed)")
    args = ap.parse_args()

    sources = args.library or [wc.DEFAULT_DB, wc.DEFAULT_SAMPLE_CSV]
    for p in sources:
        if not os.path.exists(p):
            print(f"library source not found: {p}", file=sys.stderr)
            return 2
    rows = wc.load_libraries(sources)
    lib = wc.LibraryIndex(rows)
    with open(args.catalogue, encoding="utf-8") as f:
        cat = json.load(f)

    names_by_artist = {}
    for a in cat.get("artists", []):
        names_by_artist[a["deezer_id"]] = ([a["name"]] + list(a.get("library_names") or [])
                                           + list(a.get("related_library_artists") or []))

    matches, weak, keep = [], [], []
    for s in cat.get("songs", []):
        aid = (s.get("source") or {}).get("deezer_artist_id")
        names = names_by_artist.get(aid) or [s["artist"]]
        hit = lib.match(names, s["title"])
        if hit:
            reason, row = hit
            matches.append((s["key"], s["artist"], s["title"], reason, row["artist"], row["title"], row["source"]))
            continue
        w = lib.weak_match(s["title"])
        if w:
            weak.append((s["artist"], s["title"], w["artist"], w["title"]))
        keep.append(s)

    print(f"library rows: {len(rows)} from {', '.join(os.path.basename(p) for p in sources)}")
    print(f"world songs: {len(cat.get('songs', []))}, now matching the library: {len(matches)}")
    for m in matches:
        print(f"  {m[1]} - {m[2]}  [{m[3]}]  ~ library: {m[4]} - {m[5]} ({m[6]})")
    if args.show_weak and weak:
        print(f"short generic titles shared with another artist (kept): {len(weak)}")
        for w in weak:
            print(f"  {w[0]} - {w[1]}  ~ {w[2]} - {w[3]}")

    if args.csv_out:
        with open(args.csv_out, "w", newline="", encoding="utf-8") as f:
            wr = csv.writer(f)
            wr.writerow(["key", "world_artist", "world_title", "reason", "library_artist", "library_title", "library_source"])
            wr.writerows(matches)

    if args.write_pruned:
        cat["songs"] = keep
        counts = cat.setdefault("counts", {})
        counts["songs"] = len(keep)
        counts["pruned_by_drift_check"] = counts.get("pruned_by_drift_check", 0) + len(matches)
        per = {}
        for s in keep:
            aid = (s.get("source") or {}).get("deezer_artist_id")
            per[aid] = per.get(aid, 0) + 1
        for a in cat.get("artists", []):
            a["world_song_count"] = per.get(a["deezer_id"], 0)
        tmp = args.write_pruned + ".tmp"
        with open(tmp, "w", encoding="utf-8") as f:
            json.dump(cat, f, ensure_ascii=False, indent=1)
        os.replace(tmp, args.write_pruned)
        print(f"wrote {args.write_pruned}: {len(keep)} songs ({len(matches)} removed)")

    return 1 if matches else 0


if __name__ == "__main__":
    sys.exit(main())
