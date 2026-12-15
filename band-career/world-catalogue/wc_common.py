"""Shared helpers for the world catalogue: normalisation, library loading, library matching.

stdlib only. Used by build_world_catalogue.py and check_against_library.py.
"""
import csv
import json
import os
import re
import sqlite3
import unicodedata

HERE = os.path.dirname(os.path.abspath(__file__))
BAND_CAREER = os.path.dirname(HERE)
DEFAULT_DB = os.path.expanduser("~/code/random/rb-library-manager/library_cache.db")
DEFAULT_SAMPLE_CSV = os.path.join(BAND_CAREER, "rating", "sample_songs.csv")


# ---------------------------------------------------------------------------
# Normalisation
# ---------------------------------------------------------------------------

def norm(text):
    """Same as SongKey.Normalize in Assets/Script/BandCareer/Sim/SongKey.cs:
    lowercase letters and digits, single spaces between words, no punctuation."""
    if not text:
        return ""
    out = []
    pending_space = False
    for c in text.lower():
        if c.isalnum():
            if pending_space and out:
                out.append(" ")
            out.append(c)
            pending_space = False
        else:
            pending_space = True
    return "".join(out)


def at_key(artist, title):
    """The game's fallback song key (SongKey.From with no rb id and no guid)."""
    return "at:" + norm(artist) + "|" + norm(title)


_BRACKETS = re.compile(r"\([^()]*\)|\[[^\[\]]*\]|\{[^{}]*\}")
# " - 2011 Remaster", " - Live", " - Single Version", " - From 'X'" ... (a spaced dash tail)
_DASH_TAIL = re.compile(r"\s+[-–—]\s+.*$")
_FEAT = re.compile(r"\s(feat\.?|ft\.?|featuring)\s.*$", re.I)


def strip_title(title):
    """Title without bracketed parts, ' - ...' tails and 'feat.' credits (case kept)."""
    t = title or ""
    for _ in range(3):
        t2 = _BRACKETS.sub(" ", t)
        if t2 == t:
            break
        t = t2
    t = _DASH_TAIL.sub("", t)
    t = _FEAT.sub("", " " + t).strip()
    t = re.sub(r"\s+", " ", t).strip()
    return t or (title or "").strip()


def fix_mojibake(text):
    """Repair UTF-8 read as Latin-1 ('ZÃ¼rich' -> 'Zürich'), common in the library db."""
    if text and ("\u00c3" in text or "\u00c2" in text or "\u00e2\u0080" in text):
        try:
            return text.encode("latin-1").decode("utf-8")
        except (UnicodeEncodeError, UnicodeDecodeError):
            try:
                return text.encode("cp1252").decode("utf-8")
            except (UnicodeEncodeError, UnicodeDecodeError):
                return text
    return text


def fold_accents(text):
    return "".join(c for c in unicodedata.normalize("NFKD", text) if not unicodedata.combining(c))


def loose(text):
    """Loose form for matching: stripped title, mojibake repaired, accents folded,
    & -> and, w/ -> with, no leading 'the'."""
    t = fold_accents(fix_mojibake(strip_title(text)))
    t = re.sub(r"\bw/\s*", "with ", t, flags=re.I).replace("&", " and ")
    t = norm(t)
    if t.startswith("the "):
        t = t[4:]
    return t


def loose_title_forms(title):
    """All loose forms a title can match on: the whole title plus each part of a
    'A/B' medley (library charts often join songs, e.g. 'Sirius/Eye in the Sky')."""
    forms = set()
    full = loose(title)
    if full:
        forms.add(full)
    raw = strip_title(title)
    if "/" in raw:
        for part in raw.split("/"):
            p = loose(part)
            if len(p) >= 3:
                forms.add(p)
    # the un-stripped norm too, so "(I've Had) The Time of My Life" style keys still meet
    n = norm(fold_accents(fix_mojibake(title or "")))
    if n:
        forms.add(n[4:] if n.startswith("the ") else n)
    return forms


def artist_group(name):
    """Artist identity for grouping and matching: '&' = 'and', no leading 'the', accents folded."""
    a = norm(fold_accents(fix_mojibake(name or "")).replace("&", " and ").replace("+", " and "))
    if a.startswith("the "):
        a = a[4:]
    return a


# ---------------------------------------------------------------------------
# Library loading (pluggable)
# ---------------------------------------------------------------------------

def load_library_db(path):
    """rb-library-manager library_cache.db, opened READ-ONLY and immutable. Title column is `name`.
    song_overrides display names are added as extra rows (both spellings count as library)."""
    uri = "file:" + os.path.abspath(path) + "?mode=ro&immutable=1"
    con = sqlite3.connect(uri, uri=True)
    try:
        rows = [{"artist": a or "", "title": t or "", "source": "db"}
                for a, t in con.execute("SELECT artist, name FROM songs")]
        try:
            for a, t, da, dt in con.execute(
                    "SELECT s.artist, s.name, o.display_artist, o.display_name "
                    "FROM song_overrides o JOIN songs s ON s.shortname = o.shortname"):
                if da or dt:
                    rows.append({"artist": da or a or "", "title": dt or t or "", "source": "db-override"})
        except sqlite3.Error:
            pass
    finally:
        con.close()
    return rows


def load_library_csv(path):
    """Any CSV with artist + title columns (header names: artist, title|name|song)."""
    rows = []
    with open(path, newline="", encoding="utf-8-sig") as f:
        reader = csv.DictReader(f)
        cols = {c.lower().strip(): c for c in (reader.fieldnames or [])}
        acol = cols.get("artist")
        tcol = cols.get("title") or cols.get("name") or cols.get("song")
        if not acol or not tcol:
            raise SystemExit(f"{path}: needs 'artist' and 'title' (or 'name') columns, got {reader.fieldnames}")
        for r in reader:
            if (r.get(acol) or "").strip() and (r.get(tcol) or "").strip():
                rows.append({"artist": r[acol], "title": r[tcol], "source": os.path.basename(path)})
    return rows


def load_library_json(path):
    """JSON: a list of {artist, title|name} objects, or {"songs": [...]}."""
    with open(path, encoding="utf-8") as f:
        data = json.load(f)
    if isinstance(data, dict):
        data = data.get("songs") or data.get("library") or []
    rows = []
    for r in data:
        if isinstance(r, dict):
            a, t = r.get("artist"), r.get("title") or r.get("name")
        elif isinstance(r, (list, tuple)) and len(r) >= 2:
            a, t = r[0], r[1]
        else:
            continue
        if a and t:
            rows.append({"artist": a, "title": t, "source": os.path.basename(path)})
    return rows


def load_library(path):
    ext = os.path.splitext(path)[1].lower()
    if ext in (".db", ".sqlite", ".sqlite3"):
        return load_library_db(path)
    if ext == ".csv":
        return load_library_csv(path)
    if ext == ".json":
        return load_library_json(path)
    raise SystemExit(f"Unknown library source type: {path} (use .db, .csv or .json)")


def load_libraries(paths):
    rows = []
    for p in paths:
        rows.extend(load_library(p))
    return rows


# ---------------------------------------------------------------------------
# Matching
# ---------------------------------------------------------------------------

def distinctive(loose_title):
    """A title distinctive enough that the same title by another artist is treated as the
    same song (a cover). Short generic titles ('Home', 'Without You', 'Bang Bang') are only
    logged: different songs share them too often."""
    words = len(loose_title.split())
    return words >= 3 or (words == 2 and len(loose_title) >= 14)


class LibraryIndex:
    """Answers: is this artist+title a library song?

    match() returns (reason, library_row) or None. Reasons, strongest first:
      exact_key        at:artist|title equal to a library song's at: key
      same_artist      loose title equal to a library title by the same artist group
                       (artist aliases included)
      same_artist_prefix  one loose title starts with the other (3+ words or 12+ chars),
                       same artist group ('...Crazy Diamond' vs '...Crazy Diamond Parts6-9')
      other_artist     loose, distinctive title equal to a library title by another
                       artist (a cover in the library = the same song)
    weak_match() reports short generic titles shared with another artist (kept, logged).
    """

    def __init__(self, rows):
        self.rows = rows
        self.keys = {}
        self.by_artist = {}   # artist_group -> {loose form -> row}
        self.by_title = {}    # loose form -> [rows]
        for r in rows:
            self.keys.setdefault(at_key(r["artist"], r["title"]), r)
            g = artist_group(r["artist"])
            for form in loose_title_forms(r["title"]):
                self.by_artist.setdefault(g, {}).setdefault(form, r)
                self.by_title.setdefault(form, []).append(r)

    def artist_groups(self):
        return self.by_artist

    def match(self, artist_names, title):
        artist_names = [a for a in artist_names if a]
        for a in artist_names:
            r = self.keys.get(at_key(a, title))
            if r:
                return "exact_key", r
        forms = loose_title_forms(title)
        groups = {artist_group(a) for a in artist_names}
        for g in groups:
            titles = self.by_artist.get(g)
            if not titles:
                continue
            for form in forms:
                if form in titles:
                    return "same_artist", titles[form]
        # prefix: 'Shine On You Crazy Diamond' vs library 'Shine On You Crazy Diamond Parts6-9'
        for g in groups:
            for lt, row in (self.by_artist.get(g) or {}).items():
                for form in forms:
                    short, long_ = (form, lt) if len(form) <= len(lt) else (lt, form)
                    if short != long_ and long_.startswith(short + " ") and \
                            (len(short.split()) >= 3 or len(short) >= 12):
                        return "same_artist_prefix", row
        main = loose(title)
        if main and distinctive(main):
            hits = self.by_title.get(main)
            if hits:
                return "other_artist", hits[0]
        return None

    def weak_match(self, title):
        main = loose(title)
        if main and not distinctive(main):
            hits = self.by_title.get(main)
            if hits:
                return hits[0]
        return None
