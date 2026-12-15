#!/usr/bin/env python3
"""Builds festivals-south.draft.json from the data modules next to this file."""
import json, os, re, sys

SCENES = ["pop", "rock", "indie", "folk", "punk", "metal", "prog"]

# Time bands per profile and stage kind: (band label, clock window, [min,max] set minutes)
PROFILES = {
    "std": {
        "main": [("afternoon", "14:00-18:00", [40, 50]), ("evening", "18:30-21:30", [60, 75]), ("headline", "22:00-00:00", [90, 120])],
        "second": [("afternoon", "13:30-17:30", [40, 45]), ("evening", "18:00-22:00", [50, 60]), ("headline", "22:30-00:30", [75, 90])],
        "tent": [("afternoon", "13:00-17:00", [35, 45]), ("evening", "17:30-22:00", [45, 60]), ("late night", "23:00-02:00", [60, 75])],
        "specialist": [("afternoon", "13:00-17:00", [35, 45]), ("evening", "17:30-22:00", [45, 60]), ("late night", "23:00-02:00", [60, 75])],
        "discovery": [("afternoon discovery", "12:00-17:00", [25, 35]), ("evening", "17:30-20:00", [35, 40])],
        "club": [("late night", "00:00-04:00", [60, 90])],
    },
    "late": {
        "main": [("afternoon", "18:00-20:30", [45, 50]), ("evening", "20:30-23:30", [60, 75]), ("headline", "00:00-02:00", [90, 120])],
        "second": [("afternoon", "17:30-20:30", [40, 45]), ("evening", "21:00-00:00", [50, 60]), ("headline", "00:30-02:30", [75, 90])],
        "tent": [("afternoon", "17:00-20:00", [35, 45]), ("evening", "20:30-00:30", [45, 60]), ("late night", "01:00-04:00", [60, 75])],
        "specialist": [("afternoon", "17:00-20:00", [35, 45]), ("evening", "20:30-00:30", [45, 60]), ("late night", "01:00-04:00", [60, 75])],
        "discovery": [("afternoon discovery", "17:00-20:00", [25, 35]), ("evening", "20:00-22:00", [35, 40])],
        "club": [("late night", "02:00-06:00", [60, 90])],
    },
    "metal": {
        "main": [("afternoon", "11:00-17:00", [30, 45]), ("evening", "17:00-21:30", [60, 75]), ("headline", "22:00-00:30", [90, 120])],
        "second": [("afternoon", "10:30-16:00", [30, 40]), ("evening", "16:00-22:00", [45, 60]), ("late night", "22:30-01:30", [60, 75])],
        "tent": [("afternoon", "10:30-16:00", [30, 40]), ("evening", "16:00-22:00", [40, 60]), ("late night", "22:30-02:00", [60, 75])],
        "specialist": [("afternoon", "10:30-16:00", [30, 40]), ("evening", "16:00-22:00", [40, 60]), ("late night", "22:30-02:00", [60, 75])],
        "discovery": [("afternoon discovery", "10:30-14:00", [25, 30])],
        "club": [("late night", "01:00-04:00", [45, 60])],
    },
    "boutique": {
        "main": [("early evening", "17:00-20:00", [40, 45]), ("evening", "20:00-22:30", [55, 60]), ("headline", "22:45-00:30", [75, 90])],
        "second": [("afternoon", "14:00-18:00", [30, 40]), ("late night", "00:30-02:30", [45, 60])],
        "tent": [("afternoon", "14:00-18:00", [30, 40]), ("late night", "00:30-02:30", [45, 60])],
        "specialist": [("afternoon", "14:00-18:00", [30, 40]), ("late night", "00:30-02:30", [45, 60])],
        "discovery": [("afternoon discovery", "12:00-17:00", [25, 35])],
        "club": [("late night", "00:30-03:00", [45, 60])],
    },
    "series": {
        "main": [("opener", "19:00-20:15", [40, 45]), ("special guest", "20:30-21:30", [60, 60]), ("headline", "21:45-23:45", [100, 120])],
        "second": [("early support", "18:30-20:00", [30, 40])],
        "tent": [("early support", "18:30-20:00", [30, 40])],
        "specialist": [("early support", "18:30-20:00", [30, 40])],
        "discovery": [("afternoon discovery", "17:30-19:00", [25, 30])],
        "club": [("late night", "00:00-03:00", [60, 90])],
    },
    "city": {
        "main": [("evening", "20:00-22:00", [45, 60]), ("headline", "22:00-00:30", [60, 75])],
        "second": [("evening", "20:00-23:00", [40, 50]), ("late night", "23:00-01:30", [50, 60])],
        "tent": [("evening", "20:00-23:00", [40, 50]), ("late night", "23:00-01:30", [50, 60])],
        "specialist": [("evening", "20:00-23:00", [40, 50]), ("late night", "23:00-01:30", [50, 60])],
        "discovery": [("afternoon discovery", "16:00-20:00", [25, 30])],
        "club": [("evening", "20:00-23:00", [35, 45]), ("late night", "23:00-04:00", [45, 60])],
    },
    "desert": {
        "main": [("evening", "20:00-23:00", [60, 75]), ("headline", "23:00-01:00", [75, 90])],
        "second": [("afternoon", "15:00-19:00", [35, 45]), ("evening", "19:00-23:00", [45, 60]), ("late night", "01:00-04:00", [60, 75])],
        "tent": [("afternoon", "15:00-19:00", [35, 45]), ("late night", "00:00-04:00", [60, 75])],
        "specialist": [("evening", "19:00-23:00", [45, 60]), ("late night", "00:00-03:00", [60, 75])],
        "discovery": [("afternoon discovery", "13:00-18:00", [25, 35])],
        "club": [("late night", "01:00-06:00", [60, 90])],
        "sunrise": [("sunrise", "04:30-06:30", [45, 60])],
    },
}

SRC_NOTE = {
    "wiki": "Wikipedia lineup table",
    "press": "press or festival site (see sources)",
    "memory": "from memory, check before shipping",
}


def H(artist, played="unconfirmed", src="memory"):
    return (artist, played, src)


def build_slots(profile, stages, extra_slots=None):
    """Grouped by stage kind, same shape as festivals-north: {stageKind, stages, slots:[{slot,timeBand,clock,setMinutes}]}."""
    prof = PROFILES[profile]
    groups = []
    seen = {}
    for name, kind, cap, books, acts in stages:
        if kind in seen:
            groups[seen[kind]]["stages"].append(name)
            continue
        key = kind.split(":")[-1]
        seen[kind] = len(groups)
        groups.append({
            "stageKind": kind.split(":")[0],
            "stages": [name],
            "slots": [{"slot": band, "timeBand": band, "clock": window, "setMinutes": mins} for band, window, mins in prof[key]],
        })
    groups.extend(extra_slots or [])
    return groups


ALL = []
IDS = set()


def F(id, name, city, region, country, lat, lon, status, founded, months, days, daily, camping,
      identity, tags, mix, profile, stages, heads, fits, sources, extra_slots=None, bill_note=None):
    assert id not in IDS, id
    IDS.add(id)
    assert len(mix) == 7 and sum(mix) == 100, (id, mix, sum(mix))
    per_stage = {s[0]: s[4] for s in stages}
    tot = sum(per_stage.values())
    bill = {"actsPerDay": [int(round(tot * 0.85)), int(round(tot * 1.15))], "perStage": per_stage}
    if bill_note:
        bill["note"] = bill_note
    ALL.append({
        "id": id,
        "name": name,
        "city": city,
        "region": region,
        "country": country,
        "lat": lat,
        "lon": lon,
        "status": status,
        "founded": founded,
        "months": months,
        "days": days,
        "dailyAttendance": daily,
        "camping": camping,
        "identity": identity,
        "vibeTags": tags,
        "sceneMix": {k: round(v / 100, 2) for k, v in zip(SCENES, mix)},
        "stages": [{"name": n, "kind": k.split(":")[0], "capacity": c, "books": b} for n, k, c, b, a in stages],
        "slots": build_slots(profile, stages, extra_slots),
        "billStructure": bill,
        "headlinerPool": [{"artist": a, "played": ("yes (year not checked)" if (p == "unconfirmed" and s != "memory") else p), "check": SRC_NOTE[s]} for a, p, s in heads],
        "fitPool": [{"artist": a, "label": "fits"} for a in fits],
        "sources": sources,
    })


