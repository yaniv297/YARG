import json, sys, re
sys.path.insert(0, ".")
from profiles import slots_for
import data1, data2, data3  # noqa: registers festivals
from data1 import FEST

OUT = "/Users/yanivbin/code/random/yarg/YARG/band-career/data-drafts/festivals/"
SCENES = ["pop", "rock", "indie", "folk", "punk", "metal", "prog"]

STATE = {"California": "CA", "Illinois": "IL", "Tennessee": "TN", "Texas": "TX", "New York": "NY", "Wisconsin": "WI",
         "Massachusetts": "MA", "Utah": "UT", "Georgia": "GA", "Kentucky": "KY", "Delaware": "DE", "Florida": "FL",
         "Ohio": "OH", "Nevada": "NV", "Maryland": "MD", "Alabama": "AL", "Rhode Island": "RI", "Idaho": "ID",
         "North Carolina": "NC", "Oregon": "OR", "Washington": "WA", "Colorado": "CO", "Pennsylvania": "PA", "Louisiana": "LA"}


def norm(mix):
    tot = sum(mix)
    vals = [round(m / tot, 2) for m in mix]
    diff = round(1 - sum(vals), 2)
    i = vals.index(max(vals))
    vals[i] = round(vals[i] + diff, 2)
    return dict(zip(SCENES, vals))


def size(att):
    return "giant" if att >= 60000 else "large" if att >= 20000 else "mid" if att >= 5000 else "small"


def mins(t):
    h, m = map(int, t.split(":"))
    return h * 60 + m


def band_of(t):
    h = int(t.split(":")[0])
    if h < 6 or h >= 23:
        return "late night"
    if h < 14:
        return "early afternoon"
    if h < 17:
        return "afternoon"
    if h < 19:
        return "early evening"
    if h < 21:
        return "evening"
    return "late evening"


def set_range(v):
    lo = max(20, int(round(v * 0.75 / 5.0)) * 5)
    return [lo, v] if lo < v else [v, v + 10]


def status_str(st, yrs, note):
    if st == "one-off":
        return "defunct (one-off, %s; %s)" % (yrs, note.rstrip("."))
    return "%s (%s; %s)" % (st, yrs, note.rstrip(".")) if note else "%s (%s)" % (st, yrs)


out = []
for f in FEST:
    stages = [{"name": n, "kind": k, "capacity": c, "books": b} for (n, k, c, b) in f["stages"]]
    raw = slots_for(stages, f["profile"])
    kind_of = {s["name"]: s["kind"] for s in stages}
    groups, per_stage = {}, {}
    for r in raw:
        k = kind_of[r["stage"]]
        n = 0
        for b in r["bands"]:
            dur = (mins(b["to"]) - mins(b["from"])) % 1440
            n += max(1, dur // (b["setMinutes"] + 15))
        per_stage[r["stage"]] = n
        g = groups.setdefault(k, {"stageKind": k, "stages": [], "slots": [
            {"slot": "headliner" if b["band"] == "headline" else b["band"], "timeBand": band_of(b["from"]),
             "clock": b["from"] + "-" + b["to"], "setMinutes": set_range(b["setMinutes"])} for b in r["bands"]]})
        g["stages"].append(r["stage"])
    st, yrs, note = f["status"]
    hpd, apd, bnote = f["bill"]
    out.append({
        "id": f["id"], "name": f["name"], "city": f["city"], "region": f["region"], "country": "US",
        "lat": f["lat"], "lon": f["lon"],
        "status": status_str(st, yrs, note),
        "founded": f["founded"], "months": f["months"], "days": f["days"],
        "dailyAttendance": f["att"], "camping": f["camping"],
        "identity": f["identity"], "vibeTags": f["vibe"], "sceneMix": norm(f["mix"]),
        "stages": stages, "slots": list(groups.values()),
        "billStructure": {"actsPerDay": [max(1, round(apd * 0.85)), max(2, round(apd * 1.15))], "perStage": per_stage, "note": bnote},
        "headlinerPool": [{"artist": a, "played": p if p else "yes (year not checked)"} for a, p in f["head"]],
        "fitPool": [{"artist": a, "label": "fits"} for a in f["fit"]],
        "sources": f["sources"],
        "_size": size(f["att"]), "_state": st, "_head_n": len(f["head"]),
    })

# checks
ids = [o["id"] for o in out]
assert len(ids) == len(set(ids)), "duplicate ids"
bad = []
for o in out:
    assert abs(sum(o["sceneMix"].values()) - 1) < 1e-9, o["id"]
    heads = {h["artist"] for h in o["headlinerPool"]}
    dup = heads & {x["artist"] for x in o["fitPool"]}
    if dup:
        bad.append((o["id"], "head/fit overlap", dup))
    if len(o["fitPool"]) < 10:
        bad.append((o["id"], "fitPool < 10", len(o["fitPool"])))
txt = json.dumps(out, ensure_ascii=False)
for pat in ["—", r"\bland\b", r"\blanded\b", r"\blands\b", "the room"]:
    for m in re.finditer(pat, txt, flags=re.I):
        ctx = txt[max(0, m.start() - 40):m.end() + 20]
        if "Outside Lands" in ctx or "Lands End" in ctx:
            continue
        bad.append(("text", pat, ctx))
for b in bad:
    print("WARN", b)

clean = [{k: v for k, v in o.items() if not k.startswith("_")} for o in out]
with open(OUT + "festivals-us.draft.json", "w") as fh:
    json.dump(clean, fh, ensure_ascii=False, indent=2)
    fh.write("\n")
json.dump(out, open("built.json", "w"), ensure_ascii=False)
print(len(out), "festivals written")
