#!/usr/bin/env python3
"""Check ChatGPT's artist replies and build the game's real-artist file.

Reads every replies/*.csv (one ChatGPT answer per file), artists_draft.csv and overrides.csv, then writes
Assets/StreamingAssets/BandCareer/real_artists.json. Nothing is written if a reply or override has errors.

    python3 band-career/artist-rating/import_artists.py
    python3 band-career/artist-rating/import_artists.py --check
        validate and report only, write nothing
    python3 band-career/artist-rating/import_artists.py --replies DIR --out FILE
        other reply folder / output file (tests use this)
"""
import argparse
import csv
import io
import json
import re
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
from make_batches import CALIBRATION, DRAFT, IMPORTED, ROLES, TIER_WORDS, header, load_scenes  # noqa: E402

REPLIES = HERE / "replies"
OVERRIDES = HERE / "overrides.csv"  # artist_key,field,value
CONFIDENCE = {"high", "medium", "low"}
ROLE_IDS = [r for r, _ in ROLES]
LEGACY_COLUMNS = {"roles"}
FIRST_YEAR, LAST_YEAR = 1900, 2030
DRIFT_WARN = {"small": 2, "sound_leaning": 3, "stature": 2}  # calibration drift worth a look


def norm(text):
    """Same as SongKey.Normalize (Assets/Script/BandCareer/Sim/SongKey.cs): lowercase letters and digits,
    single spaces between words, no punctuation."""
    out, pending = [], False
    for c in (text or "").lower():
        if c.isalnum():
            if pending and out:
                out.append(" ")
            out.append(c)
            pending = False
        else:
            pending = True
    return "".join(out)


def read_reply(path):
    """Tolerates a reply pasted with its ``` fences."""
    lines = [l for l in path.read_text().splitlines() if not l.strip().startswith("```") and l.strip()]
    return list(csv.reader(io.StringIO("\n".join(lines))))


def split_list(value):
    return [x.strip() for x in (value or "").replace(",", ";").split(";") if x.strip()]


class Fields:
    """Parses and checks one value per column; raises ValueError with a plain message."""

    def __init__(self, scenes):
        self.scene_ids = [s["id"] for s in scenes]
        self.branches = {b["name"].lower(): (b["name"], s["id"]) for s in scenes for b in s["branches"]}
        self.columns = header(scenes).split(",")
        self.ranges = {f"aff_{i}": (0, 3) for i in self.scene_ids}
        self.ranges.update({f"cred_{i}": (0, 3) for i in self.scene_ids})
        self.ranges.update({"sound_leaning": (0, 10), "stature": (1, 5), "acclaim": (0, 3), "openness": (0, 3)})

    def parse(self, col, raw):
        raw = (raw or "").strip()
        if col in self.ranges:
            lo, hi = self.ranges[col]
            if not re.fullmatch(r"-?\d+", raw):
                raise ValueError(f"{col} {raw!r} isn't a whole number")
            v = int(raw)
            if not lo <= v <= hi:
                raise ValueError(f"{col} {v} out of range {lo}-{hi}")
            return v
        if col == "branches":
            names = split_list(raw)
            unknown = [n for n in names if n.lower() not in self.branches]
            if unknown:
                raise ValueError(f"unknown branch {unknown}")
            if len(names) > 3:
                raise ValueError(f"{len(names)} branches, at most 3")
            return [self.branches[n.lower()][0] for n in names]
        if col == "cross_scene":
            ids = [x.lower() for x in split_list(raw)]
            unknown = [x for x in ids if x not in self.scene_ids]
            if unknown:
                raise ValueError(f"unknown scene {unknown}")
            return sorted(set(ids), key=self.scene_ids.index)
        if col == "known_in":
            vals = [x.lower() for x in split_list(raw)]
            bad = [x for x in vals if x != "worldwide" and not re.fullmatch(r"[a-z]{2}", x)]
            if bad:
                raise ValueError(f"known_in {bad} isn't two-letter country codes or worldwide")
            if not vals:
                raise ValueError("known_in is empty")
            if "worldwide" in vals and len(vals) > 1:
                raise ValueError("known_in: worldwide stands alone")
            return list(dict.fromkeys(vals))
        if col == "roles":
            ids = [x.lower() for x in split_list(raw)]
            unknown = [x for x in ids if x not in ROLE_IDS]
            if unknown:
                raise ValueError(f"unknown role {unknown}")
            if not ids:
                raise ValueError("no roles")
            return sorted(set(ids), key=ROLE_IDS.index)
        if col == "active_from":
            return self.year(col, raw, blank_ok=True)
        if col == "active_to":
            if raw.lower() in ("active", "now", "present"):
                return "active"
            return self.year(col, raw, blank_ok=True)
        if col == "breaks":
            pairs = []
            for part in split_list(raw):
                m = re.fullmatch(r"(\d{4})\s*-\s*(\d{4})", part)
                if not m:
                    raise ValueError(f"break {part!r} isn't split-return years")
                a, b = int(m.group(1)), int(m.group(2))
                if not FIRST_YEAR <= a <= b <= LAST_YEAR:
                    raise ValueError(f"break {part!r} out of order or range")
                pairs.append((a, b))
            return pairs
        if col == "confidence":
            if raw.lower() not in CONFIDENCE:
                raise ValueError(f"confidence {raw!r}")
            return raw.lower()
        return raw  # artist_key, name, note

    @staticmethod
    def year(col, raw, blank_ok):
        if not raw and blank_ok:
            return None
        if not re.fullmatch(r"\d{4}", raw) or not FIRST_YEAR <= int(raw) <= LAST_YEAR:
            raise ValueError(f"{col} {raw!r} isn't a year")
        return int(raw)


def era_problems(v):
    start, end = v.get("active_from"), v.get("active_to")
    out = []
    if isinstance(start, int) and isinstance(end, int) and end < start:
        out.append(f"active_to {end} before active_from {start}")
    for a, b in v.get("breaks", []):
        if isinstance(start, int) and a < start:
            out.append(f"break {a}-{b} before active_from {start}")
        if isinstance(end, int) and b > end:
            out.append(f"break {a}-{b} after active_to {end}")
    return out


def drift(first, again, fields):
    out = {}
    for c in fields:
        if isinstance(first.get(c), int) and isinstance(again.get(c), int):
            limit = DRIFT_WARN.get(c, DRIFT_WARN["small"])
            if abs(again[c] - first[c]) >= limit:
                out[c] = again[c] - first[c]
    return out


def draft_era(row, fields, where, warnings):
    """The draft's own years (Yaniv's list wins over the reply when filled)."""
    era = {}
    for col in ("active_from", "active_to", "breaks"):
        if row.get(col, "").strip():
            try:
                era[col] = fields.parse(col, row[col])
            except ValueError as e:
                warnings.append(f"artists_draft.csv {where}: {e} (ignored)")
    return era


# Vibe tags (2026-12-20): what an artist's shows feel like, matched against festivals' tags. From vibes.csv.
VIBES = {}
if (HERE / "vibes.csv").exists():
    with (HERE / "vibes.csv").open(newline="", encoding="utf-8") as _f:
        VIBES = {r["artist_key"]: [t.strip() for t in r["vibes"].split(";") if t.strip()] for r in csv.DictReader(_f)}


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--replies", type=Path, default=REPLIES)
    ap.add_argument("--out", type=Path, default=IMPORTED)
    ap.add_argument("--overrides", type=Path, default=OVERRIDES)
    ap.add_argument("--measured", type=Path, default=HERE / "measured_overrides.csv")
    ap.add_argument("--check", action="store_true", help="validate only, write nothing")
    args = ap.parse_args()

    scenes = load_scenes()
    fields = Fields(scenes)
    cols = fields.columns
    numeric = [c for c in cols if c in fields.ranges]
    with DRAFT.open(newline="", encoding="utf-8") as f:
        draft = {r["artist_key"]: r for r in csv.DictReader(f)}
    wanted = [k for k, r in draft.items() if r["keep"].strip().lower() in ("yes", "y", "1")]
    errors, warnings, rated = [], [], {}

    for path in sorted(args.replies.glob("*.csv")):
        if path.name.startswith("fix-"):
            continue  # correction passes, applied below
        table = read_reply(path)
        head = [h.strip().lower() for h in table[0]] if table else []
        # `roles` was a column until 2026-12-16; old replies keep it and it's ignored (the game derives event chances)
        unknown = [h for h in head if h not in cols and h not in LEGACY_COLUMNS]
        lacking = [c for c in cols if c not in head]
        if unknown or lacking or len(set(head)) != len(head):
            errors.append(f"{path.name}: header doesn't match the guide (unknown: {unknown}, missing: {lacking})")
            continue
        for n, raw in enumerate(table[1:], 2):
            where = f"{path.name} line {n}"
            if len(raw) != len(head):
                errors.append(f"{where}: {len(raw)} columns, expected {len(head)}")
                continue
            row = dict(zip(head, raw))
            key = row["artist_key"].strip()
            if key not in draft:
                errors.append(f"{where}: unknown artist_key {key!r}")
                continue
            values, bad = {}, []
            for c in cols:
                try:
                    values[c] = fields.parse(c, row[c])
                except ValueError as e:
                    bad.append(str(e))
            if bad:
                errors.append(f"{where} ({key}): " + "; ".join(bad))
                continue
            if norm(values["name"]) != key:
                warnings.append(f"{where}: name {values['name']!r} doesn't match {draft[key]['name']!r}")
            if key in rated:  # seen again (calibration): compare, keep the first
                d = drift(rated[key]["values"], values, numeric)
                if d:
                    warnings.append(f"{where}: calibration drift on {draft[key]['name']}: {d}")
                continue
            rated[key] = {"values": values, "source": path.stem, "overridden": []}

    # Correction passes (replies/fix-*.csv): artist_key, optional name, and some rated columns. They replace
    # those columns after the full replies and before overrides.csv.
    for path in sorted(args.replies.glob("fix-*.csv")):
        table = read_reply(path)
        head = [h.strip().lower() for h in table[0]] if table else []
        fixed = [h for h in head if h not in ("artist_key", "name")]
        unknown = [h for h in fixed if h not in cols]
        if "artist_key" not in head or not fixed or unknown or len(set(head)) != len(head):
            errors.append(f"{path.name}: a fix header needs artist_key and rated columns (unknown: {unknown})")
            continue
        seen = set()
        for n, raw in enumerate(table[1:], 2):
            where = f"{path.name} line {n}"
            if len(raw) != len(head):
                errors.append(f"{where}: {len(raw)} columns, expected {len(head)}")
                continue
            row = dict(zip(head, raw))
            key = row["artist_key"].strip()
            if key not in rated:
                errors.append(f"{where}: {key!r} isn't rated (or isn't in the draft)")
                continue
            if key in seen:
                continue
            seen.add(key)
            for c in fixed:
                try:
                    rated[key]["values"][c] = fields.parse(c, row[c])
                except ValueError as e:
                    errors.append(f"{where} ({key}): {e}")
        missed = [draft[k]["name"] for k in rated if k in wanted and k not in seen]
        if missed:
            warnings.append(f"{path.name}: {len(missed)} rated artists not in this fix, they keep their old "
                            f"{', '.join(fixed)}: {', '.join(missed[:20])}{' ...' if len(missed) > 20 else ''}")

    # measured_overrides.csv (apply_measured.py: Last.fm tags, Last.fm + Deezer stature) first, then Yaniv's
    # overrides.csv, which wins. Same format: artist_key,field,value.
    for path, tag in ((args.measured, "measured"), (args.overrides, "overridden")):
        if not path.exists():
            continue
        with path.open(newline="", encoding="utf-8") as f:
            for n, r in enumerate(csv.DictReader(f), 2):
                key, col = (r.get("artist_key") or "").strip(), (r.get("field") or "").strip().lower()
                where = f"{path.name} line {n}"
                if key not in rated:
                    errors.append(f"{where}: {key!r} isn't rated (or isn't in the draft)")
                    continue
                if col not in cols or col in ("artist_key", "name"):
                    errors.append(f"{where}: unknown field {col!r}")
                    continue
                try:
                    rated[key]["values"][col] = fields.parse(col, r.get("value", ""))
                except ValueError as e:
                    errors.append(f"{where}: {e}")
                    continue
                rated[key].setdefault(tag, [])
                rated[key][tag] = sorted(set(rated[key][tag]) | {col})

    artists = []
    for key in wanted:
        if key not in rated:
            continue
        d, v = draft[key], rated[key]["values"]
        where = f"{d['name']}"
        era = {c: v[c] for c in ("active_from", "active_to", "breaks")}
        mine = draft_era(d, fields, where, warnings)
        for c, mv in mine.items():
            if c in rated[key]["overridden"]:
                continue
            if era[c] not in (None, [], mv):
                if not (c == "active_from" and isinstance(era[c], int) and abs(era[c] - mv) <= 1):
                    warnings.append(f"{where}: draft {c} {mv} kept, reply said {era[c]}")
            era[c] = mv
        for p in era_problems(era):
            errors.append(f"{where}: {p}")
        if era["active_from"] is None:
            warnings.append(f"{where}: no active_from")
        if v[f"aff_{d['scene']}"] < 2:
            warnings.append(f"{where}: affinity {v['aff_' + d['scene']]} for its own scene {d['scene']}")
        for b in v["branches"]:
            sid = fields.branches[b.lower()][1]
            if v[f"aff_{sid}"] == 0:
                warnings.append(f"{where}: branch {b!r} is in {sid}, where its affinity is 0")
        if d["scene"] in v["cross_scene"]:
            warnings.append(f"{where}: cross_scene lists its own scene {d['scene']}")
        artists.append({
            "key": key,
            "name": d["name"],
            "aliases": sorted({norm(a) for a in d["aliases"].split(";") if a.strip()} - {key}),
            "scene": d["scene"],
            "tier": d["tier"],
            "affinities": {s: v[f"aff_{s}"] for s in fields.scene_ids},
            "branches": v["branches"],
            "soundLeaning": v["sound_leaning"],
            "stature": v["stature"],
            "acclaim": v["acclaim"],
            "credibility": {s: v[f"cred_{s}"] for s in fields.scene_ids},
            "crossScene": v["cross_scene"],
            "openness": v["openness"],
            "vibes": VIBES.get(key, []),
            "knownIn": v["known_in"],
            "era": {
                "activeFrom": era["active_from"],
                "activeTo": None if era["active_to"] == "active" else era["active_to"],
                "stillActive": era["active_to"] == "active",
                "breaks": [{"split": a, "return": b} for a, b in era["breaks"]],
                "reunions": [b for _, b in era["breaks"]],
            },
            "confidence": v["confidence"],
            "notes": v["note"],
            "source": rated[key]["source"],
            **({"measured": rated[key]["measured"]} if rated[key].get("measured") else {}),
            **({"overridden": rated[key]["overridden"]} if rated[key]["overridden"] else {}),
        })
    dropped = [draft[k]["name"] for k in rated if k not in wanted]
    if dropped:
        warnings.append(f"rated but keep=no in the draft, left out: {', '.join(dropped)}")

    for w in warnings:
        print("warning:", w)
    if errors:
        for e in errors:
            print("error:", e)
        sys.exit(f"{len(errors)} errors; nothing written")

    unrated = [draft[k]["name"] for k in wanted if k not in rated]
    low = [a["name"] for a in artists if a["confidence"] == "low"]
    out = {
        "format": 1,
        "scenes": fields.scene_ids,
        "tiers": list(TIER_WORDS),
        "roles": ROLE_IDS,
        "artists": artists,
    }
    if args.check:
        print(f"{len(artists)} artists check out (nothing written: --check)")
    else:
        args.out.parent.mkdir(parents=True, exist_ok=True)
        args.out.write_text(json.dumps(out, indent=1, ensure_ascii=False) + "\n")
        print(f"{len(artists)} artists written to {args.out}")
    if unrated:
        print(f"not rated yet ({len(unrated)}): {', '.join(unrated[:30])}{' ...' if len(unrated) > 30 else ''}")
    if low:
        print(f"low confidence, worth a look ({len(low)}): {', '.join(low)}")


if __name__ == "__main__":
    main()
