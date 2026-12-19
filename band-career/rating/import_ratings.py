#!/usr/bin/env python3
"""Check ChatGPT's rating replies and build the game's song attribute file.

Reads every replies/*.csv (one ChatGPT answer per file) and overrides.csv, then writes
Assets/StreamingAssets/BandCareer/song_attributes.json. Nothing is written if a reply has errors.

    python3 band-career/rating/import_ratings.py
"""
import csv
import io
import json
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
REPO = HERE.parent.parent
ATTRIBUTES = REPO / "Assets/StreamingAssets/BandCareer/attributes.json"
OUT = REPO / "Assets/StreamingAssets/BandCareer/song_attributes.json"
SONGS = HERE / "sample_songs.csv"
REPLIES = HERE / "replies"
OVERRIDES = HERE / "overrides.csv"  # song_key,attribute,value
DEMANDS = "recording_demands"  # MONEY T126: optional 1-5 column (blank = unrated = a standard band, 2 in the game)
CONFIDENCE = {"high", "medium", "low"}
DRIFT_WARN = 3  # calibration song rated this far from its first rating
# Reply files that only add one attribute to songs rated elsewhere (romantic, 2026-12-18). Read after every other reply so
# they only fill in that attribute and never become a song's source, confidence or note.
ADD_ON_SUFFIXES = ("-romantic",)


def read_reply(path):
    """Tolerates a reply pasted with its ``` fences."""
    lines = [l for l in path.read_text().splitlines() if not l.strip().startswith("```") and l.strip()]
    return list(csv.reader(io.StringIO("\n".join(lines))))


def minutes(length):
    try:
        m, sec = length.strip().split(":")
        return int(m) + int(sec) / 60
    except ValueError:
        return 4.0


def derived_epicness(v, length):
    """0-10 from the build, intensity, atmosphere and complexity. Not the length: a three-minute song can be a 9 and a
    ten-minute jam a 4 (Yaniv's review, 2026-12-17). Most songs come out low."""
    raw = 0.35 * v["dynamics"] + 0.30 * v["emotional_intensity"] + 0.25 * v["atmosphere"] + 0.10 * v["complexity"]
    return int(min(10, max(0, round((raw - 5.2) * 1.9 + 1))))


def main():
    attr_ids = [a["id"] for a in json.loads(ATTRIBUTES.read_text())["attributes"]]
    expected = ["song_key"] + attr_ids + ["confidence", "note"]
    songs = {r["song_key"]: r for r in csv.DictReader(SONGS.open())}
    errors, warnings = [], []
    rated = {}

    aliases = {"sing_along_potential": "sing_along", "recording_note": "note"}
    extras = {"artist", "title", "confidence", "note", DEMANDS, "tags", "tags_confidence"}
    for path in sorted(REPLIES.glob("*.csv"), key=lambda p: (p.stem.endswith(ADD_ON_SUFFIXES), p.name)):
        table = read_reply(path)
        head = [aliases.get(h.strip(), h.strip()) for h in table[0]] if table else []
        unknown = [h for h in head if h != "song_key" and h not in attr_ids and h not in extras]
        cols = [h for h in head if h in attr_ids]
        if "song_key" not in head or unknown or not cols or len(set(head)) != len(head):
            errors.append(f"{path.name}: header doesn't match the guide (unknown: {unknown})")
            continue
        lacking = [a for a in attr_ids if a not in cols]
        if lacking:  # an older or partial batch: keep its values, report what's still to rate
            warnings.append(f"{path.name}: rated without {', '.join(lacking)}")
        if "confidence" not in head:
            warnings.append(f"{path.name}: no confidence column (recorded as 'unspecified')")
        for n, raw in enumerate(table[1:], 2):
            where = f"{path.name} line {n}"
            if len(raw) != len(head):
                errors.append(f"{where}: {len(raw)} columns, expected {len(head)}")
                continue
            row = {h: v.strip() for h, v in zip(head, raw)}
            key = row["song_key"]
            if key not in songs:
                errors.append(f"{where}: unknown song_key {key!r}")
                continue
            if all(row[c] == "" for c in cols):
                warnings.append(f"{where}: {songs[key]['title']} left unrated ({row.get('note', '')[:80]})")
                continue
            try:
                values = {c: int(row[c]) for c in cols}
            except ValueError:
                errors.append(f"{where}: a rating isn't a whole number")
                continue
            bad = [c for c, v in values.items() if not 0 <= v <= 10]
            if bad:
                errors.append(f"{where}: out of range: {bad}")
            demands = row.get(DEMANDS, "")
            if demands:
                if not demands.isdigit() or not 1 <= int(demands) <= 5:
                    errors.append(f"{where}: {DEMANDS} {demands!r} (1-5 or blank)")
                    continue
            conf = row.get("confidence", "unspecified").lower() or "unspecified"
            if conf not in CONFIDENCE | {"unspecified"}:
                errors.append(f"{where}: confidence {conf!r}")
            if key in rated:  # seen again (calibration): compare, keep the first, fill gaps
                first = rated[key]["values"]
                drift = {c: values[c] - first[c] for c in values if c in first and abs(values[c] - first[c]) >= DRIFT_WARN}
                if drift:
                    warnings.append(f"{where}: calibration drift on {songs[key]['title']}: {drift}")
                for c in values:
                    first.setdefault(c, values[c])
                if demands:
                    rated[key].setdefault("recordingDemands", int(demands))
                continue
            rated[key] = {"values": values, "confidence": conf, "note": row.get("note", ""), "source": path.stem}
            if demands:
                rated[key]["recordingDemands"] = int(demands)

    # Epicness (2026-12-17): worked out from the other ratings and the length until a batch rates it; Yaniv corrects it
    # in overrides.csv, which comes after this and wins.
    if "epicness" in attr_ids:
        for key, r in rated.items():
            v = r["values"]
            if "epicness" in v or not all(c in v for c in ("dynamics", "emotional_intensity", "atmosphere", "complexity")):
                continue
            v["epicness"] = derived_epicness(v, songs[key].get("length", ""))
            r["derived"] = ["epicness"]

    if OVERRIDES.exists():
        for r in csv.DictReader(OVERRIDES.open()):
            key, attr = r["song_key"].strip(), r["attribute"].strip()
            if key in rated and attr == DEMANDS and r["value"].strip() in ("1", "2", "3", "4", "5"):
                rated[key]["recordingDemands"] = int(r["value"])
                continue
            if key not in rated or attr not in attr_ids:
                errors.append(f"overrides.csv: can't apply {key} {attr}")
                continue
            rated[key]["values"][attr] = int(r["value"])
            rated[key]["overridden"] = sorted(set(rated[key].get("overridden", [])) | {attr})

    for w in warnings:
        print("warning:", w)
    if errors:
        for e in errors:
            print("error:", e)
        sys.exit(f"{len(errors)} errors; nothing written")

    wanted = [k for k, r in songs.items() if r["keep"].strip().lower() in ("yes", "y", "1")]
    partial = [songs[k]["title"] for k in wanted if k in rated and len(rated[k]["values"]) < len(attr_ids)]
    if partial:
        print(f"missing some attributes ({len(partial)}), rate them again with a new batch: {', '.join(partial[:20])}{' ...' if len(partial) > 20 else ''}")
    unrated = [songs[k]["title"] for k in wanted if k not in rated]
    low = [songs[k]["title"] for k in rated if rated[k]["confidence"] == "low"]
    out = {
        "format": 1,
        "attributes": attr_ids,
        "songs": [
            {"key": k, "artist": songs[k]["artist"], "title": songs[k]["title"], "genre": songs[k].get("genre", ""), **rated[k]}
            for k in wanted if k in rated
        ],
    }
    OUT.write_text(json.dumps(out, indent=1, ensure_ascii=False) + "\n")
    # The style tags, keyed "artist|title", for the band-sound page.
    with (HERE / "style_tags.csv").open(encoding="utf-8-sig", newline="") as f:
        tags = {f"{r['artist']}|{r['title']}": [t.strip() for t in r["tags"].split(";") if t.strip()] for r in csv.DictReader(f)}
    OUT.with_name("song_tags.json").write_text(json.dumps(tags, ensure_ascii=False) + "\n", encoding="utf-8")
    print(f"{len(out['songs'])} songs written to {OUT.relative_to(REPO)}")
    if unrated:
        print(f"not rated yet ({len(unrated)}): {', '.join(unrated)}")
    if low:
        print(f"low confidence, worth a look ({len(low)}): {', '.join(low)}")


if __name__ == "__main__":
    main()
