#!/usr/bin/env python3
"""Measure the real artists from Last.fm instead of asking ChatGPT (2026-12-16).

For every kept artist in artists_draft.csv:
- listeners and playcount (artist.getInfo) -> a measured stature 1-5;
- top tags with weights (artist.getTopTags) -> scene affinities 0-3 and up to three branches, via TAG_MAP;
- rank in each country's top-artist chart (geo.getTopArtists) -> where they are *disproportionately* big
  (known_in), compared with their rank among the same artists worldwide.

Writes measured_lastfm.json (no key inside) and prints a comparison with real_artists.json.
Responses are cached in .cache/lastfm/ (gitignored), so a re-run fetches nothing twice.
The API key is read at runtime from LASTFM_API_KEY or from Yaniv's trackflow backend .env; it is never
printed or written anywhere.

    python3 band-career/artist-rating/lastfm_measure.py            # fetch what's missing, then measure
    python3 band-career/artist-rating/lastfm_measure.py --offline  # cache only
"""
import argparse
import csv
import hashlib
import json
import math
import os
import sys
import time
import urllib.error
import urllib.parse
import urllib.request
from collections import Counter, defaultdict
from pathlib import Path

HERE = Path(__file__).resolve().parent
REPO = HERE.parent.parent
DRAFT = HERE / "artists_draft.csv"
IMPORTED = REPO / "Assets/StreamingAssets/BandCareer/real_artists.json"
SCENES = REPO / "Assets/StreamingAssets/BandCareer/scenes.json"
OUT = HERE / "measured_lastfm.json"
CACHE = HERE / ".cache" / "lastfm"
TRACKFLOW_ENV = Path.home() / "code/random/trackflow/backend/.env"
API = "https://ws.audioscrobbler.com/2.0/"
PAUSE = 0.3  # seconds between calls: well under Last.fm's limit

# ISO code -> Last.fm country name (geo.getTopArtists wants ISO 3166-1 names)
COUNTRIES = {
    "us": "United States", "gb": "United Kingdom", "ca": "Canada", "au": "Australia", "nz": "New Zealand",
    "ie": "Ireland", "de": "Germany", "fr": "France", "nl": "Netherlands", "be": "Belgium", "se": "Sweden",
    "no": "Norway", "dk": "Denmark", "fi": "Finland", "es": "Spain", "it": "Italy", "pt": "Portugal",
    "pl": "Poland", "cz": "Czech Republic", "ch": "Switzerland", "at": "Austria", "br": "Brazil",
    "ar": "Argentina", "mx": "Mexico", "cl": "Chile", "jp": "Japan", "il": "Israel", "gr": "Greece",
    "hu": "Hungary", "tr": "Turkey",
}
CHART_PAGES = 3       # x 1000 artists per country chart (France has ~2,300)
DISTINCT = 2.5        # country rank this many times better than the global rank among our artists = known there
WORLDWIDE_SHARE = 0.8  # in the top 1000 of this share of countries, and stature 5 -> worldwide

# Stature from Last.fm listeners (log scale). Last.fm leans young, western and indie/rock: older soul and pop
# legends read lower than their fame, so the comparison report flags big disagreements rather than trusting
# these blindly.
STATURE_LISTENERS = [(3_000_000, 5), (1_000_000, 4), (300_000, 3), (60_000, 2), (0, 1)]

# Last.fm tag -> [(scene, branch or None, weight)]. Branch names must match scenes.json exactly.
TAG_MAP = {
    # indie
    "indie": [("indie", None, 1)], "indie rock": [("indie", "alternative rock", 1)],
    "alternative": [("indie", "alternative rock", 0.7), ("rock", None, 0.3)],
    "alternative rock": [("indie", "alternative rock", 0.7), ("rock", None, 0.3)],
    "lo-fi": [("indie", "slacker & lo-fi", 1)], "slacker rock": [("indie", "slacker & lo-fi", 1)],
    "indie pop": [("indie", "jangle & indie pop", 0.8), ("pop", None, 0.2)], "jangle pop": [("indie", "jangle & indie pop", 1)],
    "twee": [("indie", "jangle & indie pop", 1)], "c86": [("indie", "jangle & indie pop", 1)],
    "shoegaze": [("indie", "shoegaze & dream pop", 1)], "dream pop": [("indie", "shoegaze & dream pop", 1)],
    "post-punk": [("indie", "post-punk", 0.6), ("punk", "goth & post-punk", 0.4)],
    "post-punk revival": [("indie", "post-punk", 0.7), ("indie", "garage revival", 0.3)],
    "art rock": [("indie", "art rock", 0.7), ("prog", None, 0.3)], "experimental rock": [("indie", "art rock", 0.7), ("prog", "avant & fusion", 0.3)],
    "experimental": [("indie", "art rock", 0.5), ("prog", "avant & fusion", 0.5)],
    "slowcore": [("indie", "melancholic indie", 1)], "sadcore": [("indie", "melancholic indie", 1)],
    "garage rock revival": [("indie", "garage revival", 1)], "garage rock": [("indie", "garage revival", 0.5), ("punk", "proto-punk & garage", 0.5)],
    "noise rock": [("indie", "alternative rock", 0.6), ("punk", "us underground", 0.4)],
    "post-rock": [("indie", "art rock", 0.6), ("prog", "space rock", 0.4)],
    "math rock": [("indie", "alternative rock", 0.5), ("prog", "prog rock", 0.5)],
    "britpop": [("pop", "britpop", 0.6), ("indie", None, 0.4)],
    "madchester": [("indie", None, 0.6), ("pop", "disco & dance", 0.4)],
    # rock
    "rock": [("rock", None, 1)], "classic rock": [("rock", "classic rock songwriting", 1)],
    "hard rock": [("rock", "classic hard rock", 1)], "heartland rock": [("rock", "heartland", 1)],
    "arena rock": [("rock", "arena anthems", 1)], "stadium rock": [("rock", "arena anthems", 1)],
    "stoner rock": [("rock", "modern riff rock", 0.6), ("metal", "groove & sludge", 0.4)],
    "desert rock": [("rock", "modern riff rock", 0.6), ("metal", "groove & sludge", 0.4)],
    "grunge": [("rock", "grunge & 90s rock", 1)], "post-grunge": [("rock", "grunge & 90s rock", 1)],
    "southern rock": [("rock", "southern & boogie", 1)], "blues rock": [("rock", "southern & boogie", 0.6), ("rock", "classic hard rock", 0.4)],
    "blues": [("rock", "southern & boogie", 0.7), ("folk", None, 0.3)], "boogie": [("rock", "southern & boogie", 1)],
    "glam rock": [("rock", "glam", 1)], "glam": [("rock", "glam", 1)],
    "rock n roll": [("rock", "classic rock songwriting", 1)], "rock and roll": [("rock", "classic rock songwriting", 1)],
    "rockabilly": [("rock", "classic rock songwriting", 0.7), ("folk", "country & americana", 0.3)],
    "psychedelic rock": [("rock", None, 0.5), ("prog", "space rock", 0.5)], "psychedelic": [("rock", None, 0.5), ("prog", "space rock", 0.5)],
    "garage": [("punk", "proto-punk & garage", 1)], "surf": [("rock", "classic rock songwriting", 1)],
    "surf rock": [("rock", "classic rock songwriting", 1)], "modern rock": [("rock", "modern riff rock", 1)],
    "heavy psych": [("rock", "modern riff rock", 0.5), ("prog", "space rock", 0.5)],
    # pop
    "pop": [("pop", "modern pop", 1)], "disco": [("pop", "disco & dance", 1)], "dance": [("pop", "disco & dance", 1)],
    "synthpop": [("pop", "synth pop", 1)], "synth-pop": [("pop", "synth pop", 1)], "new wave": [("pop", "synth pop", 0.6), ("indie", "post-punk", 0.4)],
    "electronic": [("pop", "synth pop", 1)], "electropop": [("pop", "synth pop", 1)],
    "soul": [("pop", "soul & motown pop", 1)], "motown": [("pop", "soul & motown pop", 1)],
    "rnb": [("pop", "soul & motown pop", 1)], "r&b": [("pop", "soul & motown pop", 1)],
    "power pop": [("indie", "power pop", 0.8), ("pop", None, 0.2)],  # Yaniv 12-16: power pop is an indie branch now
    "funk": [("pop", "funk pop", 1)],
    "pop rock": [("pop", "modern pop", 0.5), ("rock", None, 0.5)], "soft rock": [("pop", "big ballads", 0.5), ("rock", "classic rock songwriting", 0.5)],
    "ska": [("pop", None, 0.4), ("punk", "college & modern punk", 0.6)], "2 tone": [("pop", None, 0.4), ("punk", "77 punk", 0.6)],
    "hip-hop": [("pop", "modern pop", 1)], "hip hop": [("pop", "modern pop", 1)], "rap": [("pop", "modern pop", 1)],
    "baroque pop": [("folk", "chamber folk", 0.5), ("pop", None, 0.5)], "chamber pop": [("folk", "chamber folk", 0.5), ("indie", None, 0.5)],
    "art pop": [("pop", None, 0.5), ("indie", "art rock", 0.5)], "sophisti-pop": [("pop", "synth pop", 1)],
    "yacht rock": [("pop", "big ballads", 0.5), ("rock", "classic rock songwriting", 0.5)],
    # punk
    "punk": [("punk", "77 punk", 1)], "punk rock": [("punk", "77 punk", 1)],
    "pop punk": [("punk", "pop punk", 1)], "pop-punk": [("punk", "pop punk", 1)],
    "hardcore": [("punk", "us underground", 1)], "hardcore punk": [("punk", "us underground", 1)],
    "post-hardcore": [("punk", "us underground", 0.7), ("metal", "modern heavy", 0.3)],
    "emo": [("punk", "college & modern punk", 1)], "midwest emo": [("punk", "college & modern punk", 1)],
    "proto-punk": [("punk", "proto-punk & garage", 1)], "gothic rock": [("punk", "goth & post-punk", 1)],
    "goth": [("punk", "goth & post-punk", 1)], "darkwave": [("punk", "goth & post-punk", 1)],
    "deathrock": [("punk", "goth & post-punk", 1)], "ska punk": [("punk", "college & modern punk", 1)],
    "skate punk": [("punk", "pop punk", 1)], "melodic hardcore": [("punk", "us underground", 1)],
    "riot grrrl": [("punk", "us underground", 1)], "uk punk": [("punk", "77 punk", 1)],
    "power violence": [("punk", "us underground", 1)], "crust": [("punk", "us underground", 0.5), ("metal", "extreme & progressive", 0.5)],
    # metal
    "metal": [("metal", "modern heavy", 1)], "heavy metal": [("metal", "classic heavy metal", 1)],
    "nwobhm": [("metal", "classic heavy metal", 1)], "power metal": [("metal", "classic heavy metal", 1)],
    "symphonic metal": [("metal", "classic heavy metal", 1)], "thrash metal": [("metal", "thrash & speed", 1)],
    "speed metal": [("metal", "thrash & speed", 1)], "doom metal": [("metal", "groove & sludge", 1)],
    "sludge": [("metal", "groove & sludge", 1)], "sludge metal": [("metal", "groove & sludge", 1)],
    "stoner metal": [("metal", "groove & sludge", 1)], "groove metal": [("metal", "groove & sludge", 1)],
    "nu metal": [("metal", "nu & alt metal", 1)], "alternative metal": [("metal", "nu & alt metal", 1)],
    "industrial metal": [("metal", "nu & alt metal", 1)], "industrial": [("metal", "nu & alt metal", 1)],
    "metalcore": [("metal", "modern heavy", 1)], "death metal": [("metal", "extreme & progressive", 1)],
    "black metal": [("metal", "extreme & progressive", 1)], "grindcore": [("metal", "extreme & progressive", 1)],
    "melodic death metal": [("metal", "extreme & progressive", 1)], "progressive metal": [("metal", "extreme & progressive", 0.5), ("prog", "prog metal", 0.5)],
    "djent": [("metal", "modern heavy", 0.5), ("prog", "prog metal", 0.5)], "post-metal": [("metal", "groove & sludge", 1)],
    "avant-garde metal": [("metal", "weird metal", 1)], "experimental metal": [("metal", "weird metal", 1)],
    "gothic metal": [("metal", "classic heavy metal", 0.5), ("punk", "goth & post-punk", 0.5)],
    "blackgaze": [("metal", "extreme & progressive", 0.5), ("indie", "shoegaze & dream pop", 0.5)],
    "mathcore": [("metal", "extreme & progressive", 1)], "atmospheric black metal": [("metal", "extreme & progressive", 1)],
    # folk
    "folk": [("folk", "troubadours", 1)], "singer-songwriter": [("folk", "troubadours", 0.5), ("pop", None, 0.25), ("rock", None, 0.25)],
    "folk rock": [("folk", "troubadours", 0.6), ("rock", None, 0.4)], "country": [("folk", "country & americana", 1)],
    "americana": [("folk", "country & americana", 1)], "alt-country": [("folk", "country & americana", 1)],
    "bluegrass": [("folk", "country & americana", 1)], "outlaw country": [("folk", "country & americana", 1)],
    "country rock": [("folk", "country & americana", 0.6), ("rock", "southern & boogie", 0.4)],
    "indie folk": [("folk", "modern indie folk", 1)], "folk pop": [("folk", "modern indie folk", 1)],
    "freak folk": [("folk", "modern indie folk", 1)], "anti-folk": [("folk", "wry storytellers", 1)],
    "british folk": [("folk", "troubadours", 1)], "traditional folk": [("folk", "troubadours", 1)],
    "irish": [("folk", "troubadours", 1)], "celtic": [("folk", "troubadours", 1)], "irish folk": [("folk", "troubadours", 1)],
    "folk-rock": [("folk", "troubadours", 0.6), ("rock", None, 0.4)], "psychedelic folk": [("folk", "cosmic 70s songwriters", 1)],
    "acoustic": [("folk", "troubadours", 1)], "gothic country": [("folk", "dark songwriters", 1)],
    # prog
    "progressive rock": [("prog", "prog rock", 1)], "prog rock": [("prog", "prog rock", 1)], "progressive": [("prog", "prog rock", 1)],
    "symphonic prog": [("prog", "symphonic prog", 1)], "symphonic rock": [("prog", "symphonic prog", 1)],
    "krautrock": [("prog", "avant & fusion", 0.6), ("indie", "art rock", 0.4)], "space rock": [("prog", "space rock", 1)],
    "jazz fusion": [("prog", "avant & fusion", 1)], "fusion": [("prog", "avant & fusion", 1)], "jazz": [("prog", "avant & fusion", 1)],
    "canterbury scene": [("prog", "avant & fusion", 1)], "zeuhl": [("prog", "avant & fusion", 1)],
    "avant-garde": [("prog", "avant & fusion", 1)], "neo-prog": [("prog", "symphonic prog", 1)],
    "progressive pop": [("prog", "prog pop", 1)], "art-rock": [("indie", "art rock", 0.7), ("prog", None, 0.3)],
}


def api_key():
    key = os.environ.get("LASTFM_API_KEY", "").strip()
    if not key and TRACKFLOW_ENV.exists():
        for line in TRACKFLOW_ENV.read_text().splitlines():
            if line.startswith("LASTFM_API_KEY"):
                key = line.split("=", 1)[1].strip().strip('"\'')
    if not key:
        sys.exit("no Last.fm key: set LASTFM_API_KEY")
    return key


class LastFm:
    def __init__(self, offline):
        self.offline = offline
        self.key = None if offline else api_key()
        CACHE.mkdir(parents=True, exist_ok=True)
        self.fetched = 0

    def call(self, **params):
        name = hashlib.sha1(json.dumps(params, sort_keys=True).encode()).hexdigest()
        path = CACHE / f"{name}.json"
        if path.exists():
            return json.loads(path.read_text())
        if self.offline:
            return None
        q = dict(params, api_key=self.key, format="json")
        for attempt in range(4):
            try:
                time.sleep(PAUSE)
                with urllib.request.urlopen(API + "?" + urllib.parse.urlencode(q), timeout=30) as r:
                    data = json.load(r)
                break
            except urllib.error.HTTPError as e:
                if e.code in (429, 500, 502, 503):
                    time.sleep(5 * (attempt + 1))
                    continue
                data = {"error": e.code}
                break
            except (urllib.error.URLError, TimeoutError):
                time.sleep(5 * (attempt + 1))
        else:
            data = {"error": "unreachable"}
        path.write_text(json.dumps(data))
        self.fetched += 1
        return data


def stature(listeners):
    return next(s for floor, s in STATURE_LISTENERS if listeners >= floor)


def scenes_from_tags(tags, scene_ids):
    score, branch = Counter(), Counter()
    for t in tags:
        weights = TAG_MAP.get(t["name"].strip().lower())
        if not weights:
            continue
        w = int(t.get("count", 0) or 0)
        for scene, br, part in weights:
            score[scene] += w * part
            if br:
                branch[br] += w * part
    if not score:
        return None
    top = max(score.values())
    aff = {}
    for s in scene_ids:
        r = score[s] / top
        aff[s] = 3 if r >= 0.999 else 2 if r >= 0.45 else 1 if r >= 0.15 else 0
    return {"affinities": aff, "branches": [b for b, _ in branch.most_common(3)],
            "tagsUsed": [t["name"].lower() for t in tags if t["name"].strip().lower() in TAG_MAP][:8]}


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--offline", action="store_true", help="use the cache only")
    args = ap.parse_args()
    fm = LastFm(args.offline)
    scene_ids = [s["id"] for s in json.loads(SCENES.read_text())["scenes"]]
    with DRAFT.open(newline="", encoding="utf-8") as f:
        draft = [r for r in csv.DictReader(f) if r["keep"].strip().lower() in ("yes", "y", "1")]
    rated = {a["key"]: a for a in json.loads(IMPORTED.read_text())["artists"]} if IMPORTED.exists() else {}

    # country charts: lowercase Last.fm name -> rank (1 = top)
    charts = {}
    for code, country in COUNTRIES.items():
        ranks = {}
        for page in range(1, CHART_PAGES + 1):
            d = fm.call(method="geo.gettopartists", country=country, limit=1000, page=page) or {}
            for i, a in enumerate(d.get("topartists", {}).get("artist", [])):
                ranks.setdefault(a["name"].lower(), (page - 1) * 1000 + i + 1)
        charts[code] = ranks
        print(f"chart {code}: {len(ranks)} artists", file=sys.stderr)

    out = {}
    for n, row in enumerate(draft, 1):
        name = row["name"]
        info = (fm.call(method="artist.getinfo", artist=name, autocorrect=1) or {}).get("artist")
        tags = ((fm.call(method="artist.gettoptags", artist=name, autocorrect=1) or {}).get("toptags") or {}).get("tag", [])
        if n % 50 == 0:
            print(f"{n}/{len(draft)} artists ({fm.fetched} fetched)", file=sys.stderr)
        if not info:
            out[row["artist_key"]] = {"name": name, "found": False}
            continue
        listeners = int(info["stats"]["listeners"])
        rec = {"name": name, "found": True, "lastfmName": info["name"], "mbid": info.get("mbid") or None,
               "listeners": listeners, "playcount": int(info["stats"]["playcount"]),
               "stature": stature(listeners)}
        sc = scenes_from_tags(tags if isinstance(tags, list) else [tags], scene_ids)
        if sc:
            rec.update(sc)
        lname = info["name"].lower()
        rec["countryRanks"] = {c: charts[c][lname] for c in charts if lname in charts[c]}
        out[row["artist_key"]] = rec

    # known_in: rank among our artists in each country vs rank among our artists worldwide (by listeners)
    found = [k for k, r in out.items() if r["found"]]
    global_rank = {k: i + 1 for i, k in enumerate(sorted(found, key=lambda k: -out[k]["listeners"]))}
    for code in charts:
        present = sorted((k for k in found if code in out[k]["countryRanks"]), key=lambda k: out[k]["countryRanks"][code])
        for i, k in enumerate(present):
            out[k].setdefault("localRank", {})[code] = i + 1
    for k in found:
        r = out[k]
        local = r.get("localRank", {})
        n_countries = len(local)
        if r["stature"] == 5 and n_countries >= WORLDWIDE_SHARE * len(charts):
            r["knownIn"] = ["worldwide"]
            continue
        g = global_rank[k]
        strength = sorted(((g / lr, c) for c, lr in local.items()), reverse=True)
        r["knownIn"] = [c for ratio, c in strength if ratio >= DISTINCT][:3]

    OUT.write_text(json.dumps({"source": "Last.fm", "fetchedAt": time.strftime("%Y-%m-%d"),
                               "countries": list(COUNTRIES), "statureListeners": STATURE_LISTENERS,
                               "artists": out}, indent=1, ensure_ascii=False) + "\n")
    print(f"wrote {OUT} ({len(found)}/{len(out)} found, {fm.fetched} calls made)")

    # comparison with the ChatGPT ratings
    miss = [r["name"] for r in out.values() if not r["found"]]
    if miss:
        print(f"not on Last.fm ({len(miss)}): {', '.join(miss)}")
    st = Counter((rated[k]["stature"], out[k]["stature"]) for k in found if k in rated)
    print("stature, ChatGPT (rows) vs Last.fm (cols 1-5):")
    for s in range(1, 6):
        print(f"  {s}: {[st[(s, m)] for m in range(1, 6)]}")
    big = [(out[k]["name"], rated[k]["stature"], out[k]["stature"], out[k]["listeners"]) for k in found
           if k in rated and abs(rated[k]["stature"] - out[k]["stature"]) >= 2]
    print(f"stature off by 2+ ({len(big)}):")
    for name, a, b, lis in sorted(big, key=lambda x: -x[3]):
        print(f"  {name}: ChatGPT {a}, Last.fm {b} ({lis:,} listeners)")
    scene_change = [(out[k]["name"], rated[k]["scene"], max(out[k]["affinities"], key=out[k]["affinities"].get), out[k].get("tagsUsed"))
                    for k in found if k in rated and "affinities" in out[k] and out[k]["affinities"].get(rated[k]["scene"], 0) < 2]
    print(f"draft scene weak in the tags ({len(scene_change)}), worth a look (possible wrong artist on Last.fm):")
    for name, was, now, tags in scene_change:
        print(f"  {name}: draft {was}, tags say {now} {tags}")
    ki = Counter(c for k in found for c in out[k].get("knownIn", []))
    print("known_in counts:", ki.most_common(15))
    print("known_in empty:", sum(1 for k in found if not out[k].get("knownIn")))


if __name__ == "__main__":
    main()
