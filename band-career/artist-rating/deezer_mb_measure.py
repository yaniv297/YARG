#!/usr/bin/env python3
"""Deezer fan counts and MusicBrainz home countries for the real artists (2026-12-16).

Last.fm leans toward internet indie (Cults 2.6M listeners vs Aretha Franklin 3.0M), so stature blends Last.fm
listeners with Deezer fans, which lean mainstream. MusicBrainz gives each artist's home country, the base of
known_in (Last.fm's country charts can't measure it).

Reuses the world catalogue's HTTP cache and clients (no keys needed; generic User-Agent; MusicBrainz at
1 request a second). Writes measured_deezer_mb.json.

    python3 band-career/artist-rating/deezer_mb_measure.py [--offline]
"""
import argparse
import csv
import json
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parent / "world-catalogue"))
import build_world_catalogue as bwc  # noqa: E402
import wc_common as wc  # noqa: E402

DRAFT = HERE / "artists_draft.csv"
LASTFM = HERE / "measured_lastfm.json"
OUT = HERE / "measured_deezer_mb.json"


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--offline", action="store_true")
    ap.add_argument("--no-mb", action="store_true", help="Deezer only (MusicBrainz is often busy and slow)")
    args = ap.parse_args()
    http = bwc.Http(offline=args.offline)
    dz, mb = bwc.Deezer(http), bwc.MusicBrainz(http)
    lfm = json.loads(LASTFM.read_text())["artists"] if LASTFM.exists() else {}
    with DRAFT.open(newline="", encoding="utf-8") as f:
        draft = [r for r in csv.DictReader(f) if r["keep"].strip().lower() in ("yes", "y", "1")]

    out = {}
    for n, row in enumerate(draft, 1):
        key, name = row["artist_key"], row["name"]
        rec = {"name": name}
        art, note, cands = bwc.choose_deezer_artist(dz, name, wc.artist_group(name), None)
        if art:
            rec.update(deezerId=art["id"], deezerName=art["name"], fans=art.get("nb_fan") or 0, deezerNote=note)
        else:
            rec.update(fans=None, deezerNote=note, deezerCandidates=cands[:3])
        mbid = (lfm.get(key) or {}).get("mbid")
        body = mb._get(f"/artist/{mbid}") if mbid and not args.no_mb else None
        if not body and not args.no_mb:  # no Last.fm mbid, or a dead one: search by name
            found = mb._get("/artist/", query='artist:"' + name.replace('"', " ") + '"', limit=5)
            for a in (found or {}).get("artists") or []:
                if (a.get("score") or 0) >= 90 and wc.artist_group(a.get("name", "")) == wc.artist_group(name):
                    body = a
                    break
        if body:
            area = body.get("area") or {}
            codes = (area.get("iso-3166-1-codes") or [])
            rec.update(mbid=body.get("id"), country=(body.get("country") or (codes[0] if codes else "") or "").lower() or None,
                       area=area.get("name"), mbType=body.get("type"), disambiguation=body.get("disambiguation") or None)
        out[key] = rec
        if n % 50 == 0:
            print(f"{n}/{len(draft)} ({http.fetched} fetched, {http.cached} cached)", file=sys.stderr)

    OUT.write_text(json.dumps({"source": "Deezer + MusicBrainz", "artists": out}, indent=1, ensure_ascii=False) + "\n")
    nofans = [r["name"] for r in out.values() if r.get("fans") is None]
    nocountry = [r["name"] for r in out.values() if not r.get("country")]
    print(f"wrote {OUT}: {len(out)} artists; no Deezer match {len(nofans)}: {', '.join(nofans)}")
    print(f"no MusicBrainz country {len(nocountry)}: {', '.join(nocountry)}")


if __name__ == "__main__":
    main()
