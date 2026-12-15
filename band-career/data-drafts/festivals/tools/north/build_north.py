#!/usr/bin/env python3
"""Builds festivals-north.draft.json from the data modules in this folder. Run: python3 -I build_north.py <outdir>"""
import json, sys, os, importlib.util

HERE = os.path.dirname(os.path.abspath(__file__))
SCENES = ["pop", "rock", "indie", "folk", "punk", "metal", "prog"]

CLOCK = {
    "uk":     {"early afternoon": "12:00-14:30", "afternoon": "14:30-17:30", "early evening": "17:30-19:30", "evening": "19:30-21:15", "late evening": "21:15-23:00", "late night": "23:00-01:00"},
    "eu":     {"early afternoon": "13:00-15:30", "afternoon": "15:30-18:30", "early evening": "18:30-20:30", "evening": "20:30-22:15", "late evening": "22:15-00:15", "late night": "00:15-02:00"},
    "nordic": {"early afternoon": "14:00-16:30", "afternoon": "16:30-19:00", "early evening": "19:00-21:00", "evening": "21:00-23:00", "late evening": "23:00-01:00", "late night": "01:00-02:30"},
    "metal":  {"early afternoon": "11:00-14:00", "afternoon": "14:00-17:30", "early evening": "17:30-20:00", "evening": "20:00-22:00", "late evening": "22:00-00:30", "late night": "00:30-02:30"},
    "park":   {"early afternoon": "13:00-15:00", "afternoon": "15:00-17:30", "early evening": "17:30-19:30", "evening": "19:30-20:45", "late evening": "20:45-22:30", "late night": "none (22:30 curfew)"},
    "city":   {"early afternoon": "13:00-17:00", "afternoon": "17:00-19:00", "early evening": "19:00-21:00", "evening": "21:00-23:00", "late evening": "23:00-00:30", "late night": "00:30-02:30"},
}

TEMPLATES = {
    "main": [("opener", "early afternoon", [30, 40]), ("afternoon", "afternoon", [45, 60]), ("early evening", "early evening", [50, 70]),
             ("sub-headliner", "evening", [70, 90]), ("headliner", "late evening", [90, 120])],
    "second": [("opener", "early afternoon", [30, 40]), ("afternoon", "afternoon", [40, 50]), ("early evening", "early evening", [45, 60]),
               ("evening", "evening", [60, 75]), ("headliner", "late evening", [75, 90])],
    "specialist": [("afternoon", "afternoon", [35, 45]), ("early evening", "early evening", [45, 50]), ("evening", "evening", [50, 60]),
                   ("top of stage", "late evening", [60, 75])],
    "tent": [("afternoon", "afternoon", [35, 45]), ("early evening", "early evening", [40, 50]), ("evening", "evening", [50, 60]),
             ("late night", "late night", [45, 60])],
    "discovery": [("opener", "early afternoon", [20, 30]), ("afternoon", "afternoon", [25, 35]), ("top of stage", "early evening", [30, 40])],
    "club": [("early evening", "early evening", [30, 40]), ("evening", "evening", [40, 50]), ("late night", "late night", [45, 60])],
}
ACTS_PER_DAY = {"main": 5, "second": 5, "specialist": 5, "tent": 5, "discovery": 6, "club": 4}


def norm_mix(mix):
    w = {s: float(mix.get(s, 0)) for s in SCENES}
    t = sum(w.values())
    out = {s: round(w[s] / t, 2) for s in SCENES}
    diff = round(1.0 - sum(out.values()), 2)
    top = max(out, key=out.get)
    out[top] = round(out[top] + diff, 2)
    return out


def build_one(f):
    clock = CLOCK[f.get("profile", "eu")]
    stages = [{"name": n, "kind": k, "capacity": c, "books": b} for (n, k, c, b) in f["stages"]]
    kinds = []
    for s in stages:
        if s["kind"] not in kinds:
            kinds.append(s["kind"])
    if "slots" in f:
        slots = f["slots"]
    else:
        slots = [{"stageKind": k, "stages": [s["name"] for s in stages if s["kind"] == k],
                  "slots": [{"slot": sn, "timeBand": tb, "clock": clock[tb], "setMinutes": ml} for (sn, tb, ml) in TEMPLATES[k]]}
                 for k in kinds]
    extra = f.get("bill", {})
    if extra.get("override"):
        bill = {k: v for k, v in extra.items() if k != "override"}
    else:
        per = {s["name"]: ACTS_PER_DAY[s["kind"]] for s in stages}
        per.update(extra.get("perStage", {}))
        tot = sum(per.values())
        bill = {"actsPerDay": [int(round(tot * 0.85)), int(round(tot * 1.15))], "perStage": per}
        if extra.get("note"):
            bill["note"] = extra["note"]
    return {
        "id": f["id"], "name": f["name"], "city": f["city"], "region": f["region"], "country": f["country"],
        "lat": f["lat"], "lon": f["lon"],
        "status": f["status"], "founded": f["founded"], "months": f["months"],
        "days": f["days"], "dailyAttendance": f["daily"], "camping": f["camping"],
        "identity": f["identity"], "vibeTags": f["tags"],
        "sceneMix": norm_mix(f["mix"]),
        "stages": stages, "slots": slots, "billStructure": bill,
        "headlinerPool": [{"artist": a, "played": p} for (a, p) in f.get("hp", [])],
        "fitPool": [{"artist": a, "label": "fits"} for a in f.get("fit", []) if a not in {h for (h, _) in f.get("hp", [])}],
        "sources": f["src"],
    }


def load(mod):
    spec = importlib.util.spec_from_file_location("north_" + mod, os.path.join(HERE, mod + ".py"))
    m = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(m)
    return m.FESTIVALS


def main():
    outdir = sys.argv[1]
    allf = []
    for mod in ["data_uk_ie", "data_nordic", "data_benelux", "data_dach"]:
        allf += load(mod)
    built = [build_one(f) for f in allf]
    ids = [b["id"] for b in built]
    dup = {i for i in ids if ids.count(i) > 1}
    assert not dup, dup
    bad = []
    for b in built:
        blob = json.dumps(b, ensure_ascii=False)
        for word in ["—", " landed", " lands ", " the room"]:
            if word in blob:
                bad.append((b["id"], word))
        hp = {h["artist"] for h in b["headlinerPool"]}
        ov = hp & {x["artist"] for x in b["fitPool"]}
        if ov:
            print("note: in both pools", b["id"], ov)
    assert not bad, bad
    with open(os.path.join(outdir, "festivals-north.draft.json"), "w", encoding="utf-8") as fh:
        json.dump(built, fh, ensure_ascii=False, indent=1)
    print(len(built), "festivals written to festivals-north.draft.json")


if __name__ == "__main__":
    main()
