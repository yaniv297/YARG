#!/usr/bin/env python3
"""Build the Band Career world catalogue: real songs by the library's artists that are NOT
in the playable library.

stdlib only. Every HTTP response is cached in .cache/http/, so a rerun (or a resumed run)
does not refetch. See README.md.

  python3 build_world_catalogue.py                         # full run
  python3 build_world_catalogue.py --artists "Pavement,Blur" --out-dir /tmp/x   # small test
  python3 build_world_catalogue.py --no-musicbrainz        # skip MusicBrainz release years
"""
import argparse
import csv
import datetime
import hashlib
import json
import os
import re
import sys
import time
import urllib.error
import urllib.parse
import urllib.request
from collections import Counter, defaultdict

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import wc_common as wc  # noqa: E402

HERE = wc.HERE
CACHE_DIR = os.path.join(HERE, ".cache")
HTTP_CACHE = os.path.join(CACHE_DIR, "http")
ALIASES_FILE = os.path.join(HERE, "artist_aliases.json")
USER_AGENT = "BandCareerWorldCatalogue/0.1 (game world data builder)"

DEEZER_MIN_INTERVAL = 0.22   # ~4.5 requests per second
MB_MIN_INTERVAL = 1.1        # MusicBrainz: max 1 request per second


# ---------------------------------------------------------------------------
# HTTP with an on-disk cache
# ---------------------------------------------------------------------------

class Http:
    def __init__(self, offline=False):
        os.makedirs(HTTP_CACHE, exist_ok=True)
        self.last = {}
        self.offline = offline
        self.fetched = 0
        self.cached = 0

    def _path(self, url):
        return os.path.join(HTTP_CACHE, hashlib.sha1(url.encode("utf-8")).hexdigest() + ".json")

    def get_json(self, url, host_key, min_interval, is_retryable_body=None, max_tries=8):
        path = self._path(url)
        if os.path.exists(path):
            self.cached += 1
            with open(path, encoding="utf-8") as f:
                return json.load(f)["body"]
        if self.offline:
            return None
        delay = 2.0
        for attempt in range(max_tries):
            wait = self.last.get(host_key, 0) + min_interval - time.time()
            if wait > 0:
                time.sleep(wait)
            self.last[host_key] = time.time()
            try:
                req = urllib.request.Request(url, headers={"User-Agent": USER_AGENT, "Accept": "application/json"})
                with urllib.request.urlopen(req, timeout=30) as resp:
                    body = json.loads(resp.read().decode("utf-8"))
            except urllib.error.HTTPError as e:
                if e.code in (429, 500, 502, 503, 504):
                    print(f"  HTTP {e.code}, backing off {delay:.0f}s: {url}", file=sys.stderr)
                    time.sleep(delay)
                    delay = min(delay * 2, 120)
                    continue
                if e.code == 404:
                    body = {"error": {"code": 404, "message": "not found"}}
                else:
                    print(f"  HTTP {e.code} (giving up): {url}", file=sys.stderr)
                    return None
            except (urllib.error.URLError, TimeoutError, ConnectionError, json.JSONDecodeError) as e:
                print(f"  network error {e!r}, backing off {delay:.0f}s", file=sys.stderr)
                time.sleep(delay)
                delay = min(delay * 2, 120)
                continue
            if is_retryable_body and is_retryable_body(body):
                print(f"  rate limited (body), backing off {delay:.0f}s", file=sys.stderr)
                time.sleep(delay)
                delay = min(delay * 2, 120)
                continue
            tmp = path + ".tmp"
            with open(tmp, "w", encoding="utf-8") as f:
                json.dump({"url": url, "fetched": time.time(), "body": body}, f)
            os.replace(tmp, path)
            self.fetched += 1
            return body
        print(f"  gave up after retries: {url}", file=sys.stderr)
        return None


def deezer_quota(body):
    err = isinstance(body, dict) and body.get("error")
    return bool(err) and err.get("code") in (4, 700)  # 4 = quota, 700 = service busy


class Deezer:
    BASE = "https://api.deezer.com"

    def __init__(self, http):
        self.http = http

    def get(self, path, **params):
        url = self.BASE + path
        if params:
            url += "?" + urllib.parse.urlencode(params)
        body = self.http.get_json(url, "deezer", DEEZER_MIN_INTERVAL, deezer_quota)
        if not isinstance(body, dict) or body.get("error"):
            return None
        return body

    def search_artist(self, name):
        b = self.get("/search/artist", q=name, limit=25)
        return (b or {}).get("data") or []

    def top(self, artist_id):
        b = self.get(f"/artist/{artist_id}/top", limit=100)
        return (b or {}).get("data") or []

    def albums(self, artist_id):
        out = []
        index = 0
        while index < 400:
            b = self.get(f"/artist/{artist_id}/albums", limit=100, index=index)
            data = (b or {}).get("data") or []
            out.extend(data)
            if not b or not b.get("next") or not data:
                break
            index += len(data)
        return out

    def album_tracks(self, album_id):
        b = self.get(f"/album/{album_id}/tracks", limit=200)
        return (b or {}).get("data") or []

    def genres(self):
        b = self.get("/genre")
        return {g["id"]: g["name"] for g in (b or {}).get("data") or []}


class MusicBrainz:
    """Release years from MusicBrainz release groups (albums, EPs, singles) with their
    first-release-date: one artist search plus a few browse pages per artist, not one request
    per song. Best-effort: MusicBrainz often answers 503 to anonymous clients; failures are
    not cached, so a rerun fills the gaps."""
    BASE = "https://musicbrainz.org/ws/2"

    def __init__(self, http):
        self.http = http
        self.failures = 0        # consecutive requests that failed every retry
        self.disabled = False

    def _get(self, path, **params):
        if self.disabled:
            return None
        params["fmt"] = "json"
        url = f"{self.BASE}{path}?" + urllib.parse.urlencode(params)
        body = self.http.get_json(url, "musicbrainz", MB_MIN_INTERVAL, max_tries=5)
        if not isinstance(body, dict) or body.get("error"):
            self.failures += 1
            if self.failures >= 8:
                self.disabled = True
                print("  MusicBrainz keeps refusing (busy/rate limit): skipping it for the rest of this run; "
                      "rerun later to fill in years (answers so far are cached)", file=sys.stderr)
            return None
        self.failures = 0
        return body

    def artist_ids(self, names):
        ids = []
        for name in names:
            g = wc.artist_group(name)
            body = self._get("/artist/", query='artist:"' + name.replace('"', " ") + '"', limit=10)
            for a in (body or {}).get("artists") or []:
                if (a.get("score") or 0) >= 90 and wc.artist_group(a.get("name", "")) == g:
                    if a["id"] not in ids:
                        ids.append(a["id"])
                    break
        return ids

    def release_years(self, names, max_pages=6):
        """{'albums': {loose title: year}, 'singles': {loose title: year}} over every MB artist
        matching one of the names. Live release groups are ignored."""
        albums, singles = {}, {}
        for mbid in self.artist_ids(names):
            offset = 0
            for _ in range(max_pages):
                body = self._get("/release-group", artist=mbid, type="album|ep|single", limit=100, offset=offset)
                groups = (body or {}).get("release-groups") or []
                for rg in groups:
                    sec = {t.lower() for t in rg.get("secondary-types") or []}
                    if sec & {"live", "dj-mix", "remix", "interview", "spokenword", "demo"}:
                        continue
                    d = rg.get("first-release-date") or ""
                    if not d[:4].isdigit():
                        continue
                    y = int(d[:4])
                    title = rg.get("title", "")
                    key = wc.loose(title)
                    if not key:
                        continue
                    is_single = (rg.get("primary-type") or "").lower() in ("single", "ep")
                    keys = {key}
                    if is_single:   # 'Lady Madonna / The Inner Light': each side is a song
                        keys |= {wc.loose(part) for part in re.split(r"\s+/\s+", title) if wc.loose(part)}
                    for k in keys:
                        target = singles if is_single else albums
                        if k not in target or y < target[k]:
                            target[k] = y
                    if is_single and (key not in albums or y < albums[key]):
                        albums[key] = y   # an EP or single name can also be the album a song is on
                offset += len(groups)
                if not body or offset >= (body.get("release-group-count") or 0) or not groups:
                    break
        return {"albums": albums, "singles": singles}


# ---------------------------------------------------------------------------
# Cleaning
# ---------------------------------------------------------------------------

# A different performance or a non-song: drop the track (the plain studio take is its own entry).
DROP_TAG = re.compile(
    r"\b(live|demo|demos|remix|remixed|re-?mix|rmx|acoustic|instrumental|karaoke|a ?cappella|acapella|"
    r"rehearsal|outtake|outtakes|take ?\d+|alternate|alt\.? (take|version|mix)|early (version|take|mix)|"
    r"rough (mix|version)|session|sessions|bbc|peel|unplugged|in concert|backing track|commentary|"
    r"interview|reprise|dub|extended|club mix|megamix|medley|orchestral|stripped|piano version|"
    r"re-?recorded|re-?recording|taylor'?s version|work ?tape|work in progress|home recording|"
    r"4[- ]track|radio session|tv (mix|version|track)|isolated|stems|spoken|soundcheck|jam|"
    r"rehearsals|sped up|slowed|8-?bit|cover)\b", re.I)

# The base title itself is not a song.
DROP_BASE = re.compile(
    r"^(intro|outro|interlude|prelude|skit|untitled|hidden track|silence|bonus track|"
    r"commentary|interview|(track|title|untitled) ?#? ?\d+)$|\binterlude\b|\bskit\b|\bintroduction\b|"
    r"\bcommentary\b|\binterview\b|\bspoken word\b|\bmedley\b", re.I)

LIVE_ALBUM = re.compile(
    r"(\(live|\[live|\blive (at|in|from|on|at the|and|&)\b|\blive\s*$|\blive!|^live\b(?! through| forever)|"
    r"unplugged|in concert|bbc sessions|peel sessions|\bon stage\b|\bconcert\b|karaoke|tribute|"
    r"\bremixes\b|\bremixed\b|instrumentals|home jam|\bjams\b|\bdemos\b|outtakes|rehearsals)", re.I)

COMPILATION_ALBUM = re.compile(
    r"(greatest hits|best of|the best|\bhits\b|collection|anthology|essential|\bgold\b|"
    r"\bsingles\b|b-sides|rarities|\bdemos\b|box set|complete|retrospective|definitive|"
    r"years|chronicles|\bvery best\b|ultimate|playlist|\bmix(tape)?\b|soundtrack|motion picture)", re.I)


def tags_of(track):
    """Lowercased text of every qualifier on the title: version field, brackets, dash tail."""
    title = track.get("title") or ""
    parts = [track.get("title_version") or ""]
    parts += re.findall(r"[\(\[\{]([^\)\]\}]*)[\)\]\}]", title)
    m = re.search(r"\s[-–—]\s(.*)$", title)
    if m:
        parts.append(m.group(1))
    return " | ".join(p for p in parts if p).lower()


def clean_reason(track, album_title):
    """None if the track is a usable song, else a short reason."""
    tags = tags_of(track)
    m = DROP_TAG.search(tags)
    if m:
        return "variant:" + m.group(1).lower()
    base = wc.strip_title(track.get("title_short") or track.get("title") or "")
    if not wc.norm(base):
        return "empty_title"
    if DROP_BASE.search(base):
        return "not_a_song"
    if re.search(r"\b(live|demo|remix)\b", base, re.I) and re.search(r"\b(live|demo|remix)\s*$", base, re.I):
        return "variant:tail"
    if re.search(r"[A-Za-z'\"\)]\s*/\s*[A-Za-z'\"\(]", track.get("title_short") or track.get("title") or ""):
        return "variant:medley"   # 'Blackbird / Yesterday' mashups, '"Heroes" / "Helden"'
    if (track.get("duration") or 0) < 90:
        return "short"
    if album_title and LIVE_ALBUM.search(album_title):
        return "live_album"
    return None


VERSIONISH = re.compile(
    r"\b(feat\.?|ft\.?|featuring|with|remaster(ed)?|mono|stereo|version|edit|mix|single|b-side|bonus|"
    r"from|soundtrack|theme|original|explicit|clean|deluxe|v\d|\d{4})\b", re.I)


def canonical_title(track):
    """Deezer's title_short, minus trailing version qualifiers. Leading or meaningful brackets
    such as '(Are You) The One...' or '(This Bird Has Flown)' stay."""
    t = (track.get("title_short") or track.get("title") or "").strip()
    for _ in range(4):
        m = re.search(r"\s*[\(\[]([^\(\)\[\]]*)[\)\]]\s*$", t)
        if m and m.start() > 0 and VERSIONISH.search(m.group(1)):
            t = t[:m.start()].rstrip()
            continue
        m = re.search(r"\s+[-\u2013\u2014]\s+(.*)$", t)
        if m and m.start() > 0 and VERSIONISH.search(m.group(1)):
            t = t[:m.start()].rstrip()
            continue
        break
    return t


ALBUM_QUALIFIER = re.compile(
    r"\s*[\(\[][^\(\)\[\]]*\b(remaster(ed)?|deluxe|edition|expanded|anniversary|bonus|version|mono|stereo|"
    r"reissue|special|super)\b[^\(\)\[\]]*[\)\]]", re.I)


def clean_album(title):
    t = ALBUM_QUALIFIER.sub("", title or "").strip()
    return t or (title or "")


# ---------------------------------------------------------------------------
# Library + artists
# ---------------------------------------------------------------------------

def load_aliases():
    if not os.path.exists(ALIASES_FILE):
        return {}
    with open(ALIASES_FILE, encoding="utf-8") as f:
        data = json.load(f)
    return {wc.artist_group(k): v for k, v in data.items() if not k.startswith("_")}


def library_artists(rows):
    """artist_group -> {names: Counter, titles: set(loose)}"""
    groups = defaultdict(lambda: {"names": Counter(), "titles": set()})
    for r in rows:
        g = wc.artist_group(r["artist"])
        if not g:
            continue
        groups[g]["names"][r["artist"].strip()] += 1
        groups[g]["titles"].add(wc.loose(r["title"]))
    return groups


def related_groups(own_groups, all_groups):
    """Library artist groups that contain one of this artist's names as whole words, or the
    reverse ('Bruce Springsteen' ~ 'Bruce Springsteen and the E Street Band'). Their titles
    count as this artist's library songs. The shorter name needs 2+ words."""
    out = set()
    for h in all_groups:
        if h in own_groups:
            continue
        for g in own_groups:
            short, long_ = (g, h) if len(g) <= len(h) else (h, g)
            if len(short.split()) >= 2 and f" {short} " in f" {long_} ":
                out.add(h)
                break
    return out


def choose_deezer_artist(dz, display, group, alias):
    """Returns (artist_obj or None, note, candidates)."""
    if alias and alias.get("deezer_id"):
        b = dz.get(f"/artist/{alias['deezer_id']}")
        if b:
            return {"id": b["id"], "name": b["name"], "nb_fan": b.get("nb_fan")}, "alias_id", []
        return None, "alias_id_not_found", []
    query = (alias or {}).get("search") or display
    results = dz.search_artist(query)
    accept = {group}
    if alias:
        accept |= {wc.artist_group(n) for n in alias.get("names", [])}
        if alias.get("search"):
            accept.add(wc.artist_group(alias["search"]))
    exact = [a for a in results if wc.artist_group(a.get("name", "")) in accept]
    cands = [f"{a.get('name')} (id {a.get('id')}, fans {a.get('nb_fan')})" for a in results[:5]]
    if not exact:
        return None, "no_name_match", cands
    exact.sort(key=lambda a: -(a.get("nb_fan") or 0))
    note = "search" if not alias else "alias_search"
    if len(exact) > 1:
        note += f"+{len(exact) - 1}_same_name"
    return exact[0], note, cands


# ---------------------------------------------------------------------------
# Per-artist processing
# ---------------------------------------------------------------------------

def depth_label(pos, total):
    if pos <= 15 and pos <= max(3, round(total * 0.25)):
        return "popular"
    if pos <= 50 and pos <= max(8, round(total * 0.6)):
        return "known"
    return "deep cut"


def pick_world_songs(remaining, per_artist, n_popular):
    """Most popular remaining songs, then deeper cuts spread across the rest."""
    chosen = remaining[:n_popular]
    rest = remaining[n_popular:]
    n_deep = per_artist - len(chosen)
    if n_deep > 0 and rest:
        # spread over the first ~85% of the rest (the very bottom is mostly bonus-track noise)
        span = max(1, int(len(rest) * 0.85))
        if len(rest) <= n_deep:
            chosen += rest
        else:
            step = span / n_deep
            idx = sorted({min(len(rest) - 1, int(i * step + step / 2)) for i in range(n_deep)})
            chosen += [rest[i] for i in idx]
    return chosen


def process_artist(dz, art, lib, args, logs):
    aid = art["deezer_id"]
    lib_names = art["library_names"]
    match_names = [art["name"]] + lib_names + art.get("related_library_artists", [])

    albums = dz.albums(aid)
    album_info = {a["id"]: a for a in albums}
    crawl = [a for a in albums
             if a.get("record_type") in ("album", "ep")
             and not LIVE_ALBUM.search(a.get("title", ""))
             and not COMPILATION_ALBUM.search(a.get("title", ""))]
    crawl.sort(key=lambda a: -(a.get("fans") or 0))
    crawl = crawl[:args.max_albums]

    raw = []  # (track, album_id, album_title, origin)
    for t in dz.top(aid):
        al = t.get("album") or {}
        raw.append((t, al.get("id"), al.get("title", ""), "top"))
    for a in crawl:
        for t in dz.album_tracks(a["id"]):
            raw.append((t, a["id"], a.get("title", ""), "album"))

    # genre: fan-weighted over the albums
    gcount = Counter()
    for a in albums:
        if a.get("genre_id") and a["genre_id"] > 0:
            gcount[a["genre_id"]] += (a.get("fans") or 0) + 1
    art["genre_ids"] = [g for g, _ in gcount.most_common(3)]

    # clean + collapse versions to one canonical song per loose title
    songs = {}
    for t, album_id, album_title, origin in raw:
        if (t.get("artist") or {}).get("id") != aid:
            logs["dropped"].append((art["name"], t.get("title"), album_title, "other_main_artist"))
            continue
        reason = clean_reason(t, album_title)
        if reason:
            logs["dropped"].append((art["name"], t.get("title"), album_title, reason))
            continue
        title = canonical_title(t)
        lt = wc.loose(title)
        if not lt:
            continue
        rank = t.get("rank") or 0
        is_comp = bool(COMPILATION_ALBUM.search(album_title or "")) or \
            (album_info.get(album_id) or {}).get("record_type") == "compile"
        contributors = [c.get("name") for c in (t.get("contributors") or []) if c.get("name")]
        s = songs.get(lt)
        if s is None:
            songs[lt] = s = {"title": title, "rank": rank, "track_id": t.get("id"), "album": album_title,
                             "album_id": album_id, "album_is_comp": is_comp, "duration": t.get("duration"),
                             "contributors": set(contributors), "album_ids": set(), "album_titles": set(),
                             "variants": 0}
        else:
            s["variants"] += 1
            s["contributors"].update(contributors)
            if rank > s["rank"]:
                s["rank"] = rank
                s["track_id"] = t.get("id")
                s["duration"] = t.get("duration")
            # prefer a plain title and a non-compilation album
            if not (t.get("title_version") or "").strip() and s["title"] != title and \
                    len(title) <= len(s["title"]):
                s["title"] = title
            if s["album_is_comp"] and not is_comp:
                s["album"], s["album_id"], s["album_is_comp"] = album_title, album_id, False
        s["album_ids"].add(album_id)
        s["album_titles"].add(album_title)

    ordered = sorted(songs.values(), key=lambda s: -s["rank"])
    total = len(ordered)
    remaining = []
    n_lib = 0
    for pos, s in enumerate(ordered, 1):
        s["artist_rank"] = pos
        s["depth"] = depth_label(pos, total)
        hit = lib.match(match_names + sorted(s["contributors"]), s["title"])
        if hit:
            reason, row = hit
            n_lib += 1
            logs["excluded"].append((art["name"], s["title"], pos, reason, row["artist"], row["title"], row["source"]))
            continue
        weak = lib.weak_match(s["title"])
        if weak:
            logs["weak"].append((art["name"], s["title"], weak["artist"], weak["title"]))
        remaining.append(s)

    art["library_overlap"] = n_lib
    art["candidate_songs"] = total
    chosen = pick_world_songs(remaining, args.per_artist, args.n_popular)

    # Deezer fallback year: earliest release date among this artist's albums holding the song
    for s in chosen:
        years = []
        for al_id in s["album_ids"]:
            d = (album_info.get(al_id) or {}).get("release_date") or ""
            if d[:4].isdigit():
                years.append(int(d[:4]))
        s["deezer_year"] = min(years) if years else None
    return chosen


# ---------------------------------------------------------------------------
# Main
# ---------------------------------------------------------------------------

def write_csv(path, header, rows):
    with open(path, "w", newline="", encoding="utf-8") as f:
        w = csv.writer(f)
        w.writerow(header)
        w.writerows(rows)


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--db", default=wc.DEFAULT_DB, help="library_cache.db (opened read-only)")
    ap.add_argument("--sample-csv", default=wc.DEFAULT_SAMPLE_CSV, help="extra library songs (artist,title)")
    ap.add_argument("--library", action="append", default=[], help="more library sources (.db/.csv/.json)")
    ap.add_argument("--min-songs", type=int, default=3)
    ap.add_argument("--max-artists", type=int, default=300)
    ap.add_argument("--artists", help="comma list of library artists to process (test runs)")
    ap.add_argument("--per-artist", type=int, default=12)
    ap.add_argument("--n-popular", type=int, default=7, help="of the per-artist songs, how many are the most popular")
    ap.add_argument("--max-albums", type=int, default=20, help="studio albums/EPs crawled per artist")
    ap.add_argument("--keep-unverified", action="store_true",
                    help="keep artists whose Deezer catalogue shares no song with the library")
    ap.add_argument("--no-musicbrainz", action="store_true",
                    help="skip MusicBrainz release years (1 request/s, often throttled for anonymous "
                         "clients; best-effort, cached, a rerun fills gaps)")
    ap.add_argument("--offline", action="store_true", help="use the cache only")
    ap.add_argument("--out-dir", default=HERE)
    args = ap.parse_args()

    os.makedirs(args.out_dir, exist_ok=True)
    review_dir = os.path.join(args.out_dir, "review")
    os.makedirs(review_dir, exist_ok=True)

    sources = [p for p in [args.db, args.sample_csv] + args.library if p]
    for p in sources:
        if not os.path.exists(p):
            sys.exit(f"library source not found: {p}")
    lib_rows = wc.load_libraries(sources)
    lib = wc.LibraryIndex(lib_rows)
    src_counts = Counter(r["source"] for r in lib_rows)
    print(f"library rows: {len(lib_rows)} {dict(src_counts)}")

    groups = library_artists(lib_rows)
    aliases = load_aliases()
    ranked = sorted(groups.items(), key=lambda kv: (-len(kv[1]["titles"]), kv[0]))
    if args.artists:
        want = {wc.artist_group(a) for a in args.artists.split(",")}
        ranked = [kv for kv in ranked if kv[0] in want]
    else:
        ranked = [kv for kv in ranked if len(kv[1]["titles"]) >= args.min_songs]
        ranked = [kv for kv in ranked if not (aliases.get(kv[0]) or {}).get("skip")]
        ranked = ranked[:args.max_artists]
    print(f"artists to process: {len(ranked)}")

    http = Http(offline=args.offline)
    dz = Deezer(http)
    mb = None if args.no_musicbrainz else MusicBrainz(http)
    genre_names = dz.genres()

    logs = {"dropped": [], "excluded": [], "weak": [], "artist_review": []}
    artists = {}   # deezer id -> artist block
    songs_by_artist = {}
    for i, (g, info) in enumerate(ranked, 1):
        display = info["names"].most_common(1)[0][0]
        alias = aliases.get(g)
        if alias and alias.get("skip"):
            logs["artist_review"].append((display, len(info["titles"]), "skipped_by_alias", "", "", ""))
            continue
        obj, note, cands = choose_deezer_artist(dz, display, g, alias)
        if not obj:
            logs["artist_review"].append((display, len(info["titles"]), note, "", "", " ; ".join(cands)))
            print(f"[{i}/{len(ranked)}] {display}: NO MATCH ({note})")
            continue
        aid = obj["id"]
        if aid in artists:   # two library spellings resolve to one Deezer artist: merge
            artists[aid]["library_names"] = sorted(set(artists[aid]["library_names"]) | set(info["names"]))
            artists[aid]["library_song_count"] += len(info["titles"])
            logs["artist_review"].append((display, len(info["titles"]), "merged_into", obj["name"], aid, ""))
            continue
        own = {g, wc.artist_group(obj["name"])}
        rel = related_groups(own, groups.keys())
        rel |= {wc.artist_group(n) for n in (alias or {}).get("related", [])}
        rel -= own
        art = {"name": obj["name"], "deezer_id": aid, "fans": obj.get("nb_fan"),
               "library_names": sorted(info["names"]), "library_song_count": len(info["titles"]),
               "related_library_artists": sorted(groups[h]["names"].most_common(1)[0][0] if h in groups else h
                                                 for h in rel),
               "match_note": note}
        chosen = process_artist(dz, art, lib, args, logs)
        if art["library_overlap"] == 0 and not (alias and alias.get("deezer_id")):
            logs["artist_review"].append((display, len(info["titles"]), "unverified_no_library_overlap",
                                          obj["name"], aid, " ; ".join(cands)))
            if not args.keep_unverified:
                print(f"[{i}/{len(ranked)}] {display}: unverified (no library song on Deezer), skipped")
                continue
        if note != "search":
            logs["artist_review"].append((display, len(info["titles"]), note, obj["name"], aid, " ; ".join(cands)))
        art["genres"] = [genre_names.get(gid, str(gid)) for gid in art.pop("genre_ids")]
        art["genre"] = art["genres"][0] if art["genres"] else None
        artists[aid] = art
        songs_by_artist[aid] = chosen
        print(f"[{i}/{len(ranked)}] {display} -> {obj['name']} ({aid}): {art['candidate_songs']} songs, "
              f"{art['library_overlap']} library, kept {len(chosen)}")

    # Release years
    if mb:
        for n, (aid, chosen) in enumerate(songs_by_artist.items(), 1):
            art = artists[aid]
            names = []
            for nm in [art["name"]] + art["library_names"] + art.get("related_library_artists", []):
                if wc.artist_group(nm) not in {wc.artist_group(x) for x in names}:
                    names.append(nm)
            ry = mb.release_years(names)
            for s in chosen:
                cands = [ry["singles"].get(wc.loose(s["title"]))]
                cands += [ry["albums"].get(wc.loose(clean_album(t))) for t in s["album_titles"]]
                cands = [y for y in cands if y]
                s["mb_year"] = min(cands) if cands else None
            if n % 25 == 0:
                print(f"  musicbrainz years: {n}/{len(songs_by_artist)} artists"
                      + (" (MusicBrainz disabled for this run)" if mb.disabled else ""))

    # Assemble
    out_songs = []
    seen_keys = set()
    seen_family = set()   # (artist group, loose title): one copy across related artists (Wings / Paul McCartney)
    for aid, chosen in sorted(songs_by_artist.items(), key=lambda kv: -artists[kv[0]]["library_song_count"]):
        art = artists[aid]
        family = {wc.artist_group(n) for n in [art["name"]] + art["library_names"] +
                  art.get("related_library_artists", [])}
        kept = 0
        for s in chosen:
            key = wc.at_key(art["name"], s["title"])
            lt = wc.loose(s["title"])
            if key in seen_keys or any((g, lt) in seen_family for g in family):
                logs["artist_review"].append((art["name"], "", "duplicate_song_across_related_artists",
                                              s["title"], aid, ""))
                continue
            seen_keys.add(key)
            seen_family.update((g, lt) for g in family)
            mb_y, dz_y = s.get("mb_year"), s.get("deezer_year")
            if mb_y:
                year, ysrc = mb_y, "musicbrainz"
            elif dz_y:
                year, ysrc = dz_y, "deezer_album"
            else:
                year, ysrc = None, None
            out_songs.append({
                "key": key,
                "artist": art["name"],
                "title": s["title"],
                "album": clean_album(s["album"]),
                "year": year,
                "year_source": ysrc,
                "duration": s["duration"],
                "depth": s["depth"],
                "popularity": {"deezer_rank": s["rank"], "artist_rank": s["artist_rank"],
                               "artist_songs": art["candidate_songs"]},
                "match_title": wc.loose(s["title"]),
                "source": {"deezer_track_id": s["track_id"], "deezer_album_id": s["album_id"],
                           "deezer_artist_id": aid},
            })
            kept += 1
        art["world_song_count"] = kept

    artist_list = sorted(artists.values(), key=lambda a: -a["library_song_count"])
    excluded_reasons = Counter(e[3] for e in logs["excluded"])
    drop_reasons = Counter(d[3].split(":")[0] if not d[3].startswith("variant") else d[3] for d in logs["dropped"])
    catalogue = {
        "format": "band-career-world-catalogue",
        "version": "draft-1",
        "generated": datetime.date.today().isoformat(),
        "notes": "Real songs by real artists that are NOT in the playable library. The game must still "
                 "exclude at runtime against its scanned library (key or match_title + artist).",
        "sources": {"tracks": "Deezer public API", "years": "MusicBrainz release-group first-release dates (song's single or albums); "
                          "fallback: earliest Deezer album date (often a reissue date)"},
        "library_snapshot": {"sources": [os.path.basename(p) for p in sources], "rows": len(lib_rows)},
        "counts": {"artists": len(artist_list), "songs": len(out_songs),
                   "excluded_as_library": len(logs["excluded"]),
                   "excluded_by_reason": dict(excluded_reasons)},
        "artists": artist_list,
        "songs": out_songs,
    }
    out_json = os.path.join(args.out_dir, "world_catalogue.draft.json")
    with open(out_json, "w", encoding="utf-8") as f:
        json.dump(catalogue, f, ensure_ascii=False, indent=1)

    write_csv(os.path.join(review_dir, "excluded_library_matches.csv"),
              ["world_artist", "world_title", "artist_rank", "reason", "library_artist", "library_title", "library_source"],
              logs["excluded"])
    write_csv(os.path.join(review_dir, "artist_review.csv"),
              ["library_artist", "library_songs", "issue", "deezer_name", "deezer_id", "deezer_candidates"],
              logs["artist_review"])
    write_csv(os.path.join(review_dir, "weak_title_collisions.csv"),
              ["world_artist", "world_title", "library_artist", "library_title"], logs["weak"])
    os.makedirs(CACHE_DIR, exist_ok=True)
    write_csv(os.path.join(args.out_dir if args.out_dir != HERE else CACHE_DIR, "cleaning_dropped.csv"),
              ["artist", "title", "album", "reason"], logs["dropped"])

    write_report(args, catalogue, artist_list, out_songs, logs, drop_reasons, src_counts, len(ranked))
    print(f"\nwrote {out_json}: {len(artist_list)} artists, {len(out_songs)} songs, "
          f"{len(logs['excluded'])} excluded as library; http fetched {http.fetched}, cached {http.cached}")


def write_report(args, cat, artist_list, songs, logs, drop_reasons, src_counts, n_ranked):
    by_artist = defaultdict(list)
    for s in songs:
        by_artist[s["artist"]].append(s)
    exc_by_artist = defaultdict(list)
    for e in logs["excluded"]:
        exc_by_artist[e[0]].append(e)
    depth = Counter(s["depth"] for s in songs)
    years = sum(1 for s in songs if s["year"])
    ysrc = Counter(s["year_source"] for s in songs if s["year_source"])
    issues = Counter(r[2].split("+")[0] for r in logs["artist_review"])
    L = []
    L.append("# World catalogue draft: report\n")
    L.append(f"Generated {cat['generated']} by `build_world_catalogue.py`.\n")
    L.append("## Counts\n")
    L.append(f"- Library rows read: {sum(src_counts.values())} ({', '.join(f'{k}: {v}' for k, v in src_counts.items())})")
    L.append(f"- Library artists considered ({args.min_songs}+ songs, top {args.max_artists}): {n_ranked}")
    L.append(f"- Artists in the catalogue: **{len(artist_list)}**")
    L.append(f"- World songs: **{len(songs)}** (popular {depth['popular']}, known {depth['known']}, deep cut {depth['deep cut']})")
    L.append(f"- Songs with a year: {years} ({', '.join(f'{k} {v}' for k, v in ysrc.items())})")
    L.append(f"- Excluded as library songs: **{len(logs['excluded'])}** "
             f"({', '.join(f'{k} {v}' for k, v in cat['counts']['excluded_by_reason'].items())})")
    L.append(f"- Short generic titles shared with a library song by another artist (kept, logged): {len(logs['weak'])}")
    L.append(f"- Tracks dropped by cleaning: {len(logs['dropped'])}")
    top_drop = ", ".join(f"{k} {v}" for k, v in drop_reasons.most_common(12))
    L.append(f"  - {top_drop}")
    L.append(f"- Artist review entries: {len(logs['artist_review'])} "
             f"({', '.join(f'{k} {v}' for k, v in issues.items())}); see `review/artist_review.csv`\n")

    L.append("## Artist mismatches and review\n")
    L.append("Not matched or not verified, so not in the catalogue (fix with `artist_aliases.json`):\n")
    miss = [r for r in logs["artist_review"] if r[2] in ("no_name_match", "unverified_no_library_overlap", "alias_id_not_found")]
    for r in miss[:60]:
        L.append(f"- {r[0]} ({r[1]} songs): {r[2]}" + (f" -> {r[3]}" if r[3] else "") +
                 (f"; Deezer offered: {r[5][:160]}" if r[5] else ""))
    if len(miss) > 60:
        L.append(f"- ... {len(miss) - 60} more in review/artist_review.csv")
    L.append("")

    L.append("## Examples\n")
    picks = [a for a in artist_list if a["library_song_count"] >= 20][:4] + \
            [a for a in artist_list if 5 <= a["library_song_count"] < 10][:2] + \
            [a for a in artist_list if a["library_song_count"] < 5][:2]
    for a in picks:
        L.append(f"### {a['name']} (library {a['library_song_count']}, Deezer songs {a['candidate_songs']}, "
                 f"genre {a.get('genre')}, fans {a.get('fans')})\n")
        kept = by_artist.get(a["name"], [])
        L.append("Kept: " + "; ".join(f"{s['title']} ({s['depth']}, {s['year'] or '?'})" for s in kept))
        ex = exc_by_artist.get(a["name"], [])
        L.append("")
        L.append(f"Excluded as library ({len(ex)}): " + "; ".join(f"{e[1]} [{e[3]}]" for e in ex[:15]) +
                 (" ..." if len(ex) > 15 else ""))
        L.append("")

    L.append("## Files\n")
    L.append("- `world_catalogue.draft.json`: the catalogue")
    L.append("- `review/excluded_library_matches.csv`: every track excluded as a library song, with the library row it matched")
    L.append("- `review/artist_review.csv`: artist name mismatches, unverified artists, merges")
    L.append("- `review/weak_title_collisions.csv`: short titles shared with another artist's library song (kept)")
    L.append("- `.cache/cleaning_dropped.csv`: every track the cleaning dropped and why (not committed)")
    with open(os.path.join(args.out_dir, "REPORT.md"), "w", encoding="utf-8") as f:
        f.write("\n".join(L) + "\n")


if __name__ == "__main__":
    main()
