"""Validate the draft city files (band-career/data-drafts/cities/*.json).

Checks: JSON parses, required fields, venue ids unique (per city and across all
cities including the live london.json), scene weights sum to 1 (+-0.01), only
the 7 scene ids from scenes.json, capacities 30..5000, venue status values
(if present: "open", "closed, historic" with a "closed" year, "unconfirmed"),
and a ladder report:
for each scene, the best booking weight it gets in each size tier.

Run: python3 band-career/data-drafts/validate_cities.py
"""
import json
import glob
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", ".."))
LIVE = os.path.join(ROOT, "Assets", "StreamingAssets", "BandCareer")

scenes = [s["id"] for s in json.load(open(os.path.join(LIVE, "scenes.json"), encoding="utf-8"))["scenes"]]
tiers = json.load(open(os.path.join(LIVE, "tuning.json"), encoding="utf-8"))["tiers"]["maxCapacity"]


def tier_of(cap):
    for i, m in enumerate(tiers):
        if cap <= m:
            return i + 1
    return len(tiers) + 1


REQUIRED = ["format", "id", "name", "country", "region", "lat", "lon", "currency", "sceneAudience", "venues"]
STATUSES = {"open", "closed, historic", "unconfirmed"}
errors, warnings = [], []
seen_global = {}
london = json.load(open(os.path.join(LIVE, "cities", "london.json"), encoding="utf-8"))
for v in london["venues"]:
    seen_global[v["id"]] = "london"

files = sorted(glob.glob(os.path.join(HERE, "cities", "*.json")))
for path in files:
    name = os.path.basename(path)
    try:
        city = json.load(open(path, encoding="utf-8"))
    except Exception as e:  # noqa: BLE001
        errors.append(f"{name}: JSON does not parse: {e}")
        continue
    for k in REQUIRED:
        if k not in city:
            errors.append(f"{name}: missing '{k}'")
    if set(city.get("sceneAudience", {})) != set(scenes):
        errors.append(f"{name}: sceneAudience scenes {sorted(city.get('sceneAudience', {}))} != {sorted(scenes)}")
    ids = set()
    ladder = {s: {} for s in scenes}
    for v in city.get("venues", []):
        vid = v.get("id")
        if vid in ids:
            errors.append(f"{name}: duplicate venue id {vid}")
        ids.add(vid)
        if vid in seen_global:
            errors.append(f"{name}: venue id {vid} also used in {seen_global[vid]}")
        seen_global[vid] = city["id"]
        cap = v.get("capacity", 0)
        if not (30 <= cap <= tiers[-1]):
            errors.append(f"{name}: {vid} capacity {cap} outside 30..{tiers[-1]}")
        sc = v.get("scenes", {})
        bad = [s for s in sc if s not in scenes]
        if bad:
            errors.append(f"{name}: {vid} unknown scenes {bad}")
        total = sum(sc.values())
        if abs(total - 1.0) > 0.01:
            errors.append(f"{name}: {vid} scene weights sum to {total:.3f}")
        t = tier_of(cap)
        for s, w in sc.items():
            ladder.setdefault(s, {})
            ladder[s][t] = max(ladder[s].get(t, 0), w)
        status = v.get("status")
        if status is not None and status not in STATUSES:
            errors.append(f"{name}: {vid} unknown status {status!r}")
        if status == "closed, historic" and not v.get("closed"):
            errors.append(f"{name}: {vid} is 'closed, historic' but has no 'closed' year")
    n = len(city.get("venues", []))
    if not (8 <= n <= 30):
        warnings.append(f"{name}: {n} venues (target 15-30, small cities 8-12)")
    top = max((tier_of(v["capacity"]) for v in city.get("venues", [])), default=0)
    gaps = []
    for s in scenes:
        missing = [t for t in range(1, top + 1) if ladder[s].get(t, 0) < 0.2]
        if missing:
            gaps.append(f"{s}: T{',T'.join(map(str, missing))}")
    tier_counts = {}
    for v in city.get("venues", []):
        t = tier_of(v["capacity"])
        tier_counts[t] = tier_counts.get(t, 0) + 1
    counts = " ".join(f"T{t}:{tier_counts.get(t, 0)}" for t in range(1, len(tiers) + 1))
    print(f"{city.get('id', name):12} {n:2} venues  {counts}  top T{top}")
    if gaps:
        print(f"{'':12} ladder gaps (no venue with weight >= 0.2): " + "; ".join(gaps))

print()
for w in warnings:
    print("WARN", w)
for e in errors:
    print("ERROR", e)
print(f"{len(files)} files, {len(errors)} errors, {len(warnings)} warnings")
sys.exit(1 if errors else 0)
