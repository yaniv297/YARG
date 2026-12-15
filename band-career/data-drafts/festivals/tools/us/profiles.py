# Slot templates by festival format. Each band: (label, from, to, typical set minutes).
P = {
    "city_park": {
        "main": [("early afternoon", "13:00", "15:30", 45), ("late afternoon", "15:30", "18:00", 60), ("evening", "18:00", "20:15", 75), ("headline", "20:15", "22:00", 105)],
        "second": [("afternoon", "12:30", "16:00", 45), ("early evening", "16:00", "19:00", 60), ("headline", "19:30", "21:45", 90)],
        "tent": [("afternoon", "12:00", "17:00", 40), ("evening", "17:00", "21:45", 60)],
        "specialist": [("afternoon", "12:00", "17:00", 45), ("evening", "17:00", "21:45", 60)],
        "discovery": [("midday", "12:00", "15:00", 30), ("afternoon", "15:00", "19:00", 40), ("evening", "19:00", "21:30", 45)],
        "club": [("aftershow", "22:30", "01:30", 60)],
    },
    "desert_late": {
        "main": [("afternoon", "13:00", "17:00", 45), ("sunset", "17:00", "20:00", 60), ("prime", "20:00", "22:00", 75), ("headline", "22:00", "00:30", 120)],
        "second": [("afternoon", "13:00", "17:00", 45), ("sunset", "17:00", "20:30", 60), ("night", "20:30", "00:00", 75)],
        "tent": [("afternoon", "12:30", "17:00", 40), ("evening", "17:00", "20:30", 50), ("late", "20:30", "00:30", 60)],
        "specialist": [("afternoon", "12:30", "17:00", 40), ("evening", "17:00", "00:00", 50)],
        "discovery": [("afternoon", "12:00", "17:00", 30), ("evening", "17:00", "23:00", 40)],
    },
    "farm_late": {
        "main": [("afternoon", "14:00", "18:00", 60), ("evening", "18:00", "21:00", 75), ("headline", "21:15", "23:30", 120)],
        "second": [("afternoon", "13:00", "17:00", 60), ("evening", "17:00", "21:00", 75), ("headline", "21:00", "23:00", 90)],
        "tent": [("afternoon", "12:30", "18:00", 50), ("evening", "18:00", "23:00", 60), ("late night", "00:00", "03:30", 90)],
        "specialist": [("afternoon", "12:30", "18:00", 50), ("late night", "23:30", "03:00", 90)],
        "discovery": [("daytime", "12:00", "19:00", 30)],
    },
    "rockfest": {
        "main": [("opener", "12:00", "15:00", 30), ("afternoon", "15:00", "18:00", 45), ("evening", "18:00", "20:30", 60), ("headline", "21:00", "23:00", 90)],
        "second": [("afternoon", "12:30", "17:00", 30), ("evening", "17:00", "22:30", 50)],
        "tent": [("afternoon", "12:30", "17:00", 30), ("evening", "17:00", "22:00", 45)],
        "specialist": [("afternoon", "12:30", "17:00", 30), ("evening", "17:00", "22:00", 45)],
        "discovery": [("daytime", "11:30", "20:00", 25)],
    },
    "one_day": {
        "main": [("opener", "12:00", "15:30", 30), ("afternoon", "15:30", "18:30", 45), ("evening", "18:30", "21:00", 60), ("headline", "21:00", "23:00", 90)],
        "second": [("afternoon", "12:00", "17:00", 35), ("evening", "17:00", "22:30", 50)],
        "tent": [("afternoon", "12:00", "17:00", 30), ("evening", "17:00", "22:00", 40)],
        "specialist": [("afternoon", "12:00", "17:00", 30), ("evening", "17:00", "22:00", 40)],
        "discovery": [("daytime", "11:30", "19:00", 25)],
    },
    "club_crawl": {
        "main": [("evening", "18:00", "20:30", 60), ("headline", "20:30", "22:30", 90)],
        "second": [("evening", "18:00", "23:00", 60)],
        "specialist": [("afternoon", "13:00", "18:00", 50), ("evening", "19:00", "23:30", 75)],
        "tent": [("afternoon", "13:00", "18:00", 40), ("evening", "18:00", "23:00", 50)],
        "club": [("day party", "12:00", "18:00", 30), ("showcase", "19:00", "23:00", 40), ("late showcase", "23:00", "02:00", 45)],
        "discovery": [("day party", "12:00", "18:00", 25), ("showcase", "19:00", "01:00", 30)],
    },
    "roots_day": {
        "main": [("late morning", "11:00", "13:30", 45), ("afternoon", "13:30", "16:30", 60), ("closing", "16:30", "19:00", 75)],
        "second": [("late morning", "11:15", "14:00", 45), ("afternoon", "14:00", "18:30", 50)],
        "tent": [("daytime", "11:30", "18:30", 45)],
        "specialist": [("daytime", "11:30", "18:30", 45)],
        "club": [("intimate", "12:00", "18:00", 35)],
        "discovery": [("daytime", "11:00", "18:00", 35)],
    },
    "roots_evening": {
        "main": [("morning", "10:30", "13:00", 60), ("afternoon", "13:00", "17:30", 75), ("evening", "17:30", "20:00", 90), ("headline", "20:00", "22:30", 120)],
        "second": [("daytime", "11:00", "17:00", 60), ("evening", "17:00", "21:00", 75)],
        "tent": [("daytime", "11:00", "18:00", 50)],
        "specialist": [("daytime", "11:00", "18:00", 50)],
        "discovery": [("daytime", "10:30", "17:00", 40)],
        "club": [("late night", "22:30", "01:30", 90)],
    },
    "free_park": {
        "main": [("late morning", "11:00", "13:30", 50), ("afternoon", "13:30", "16:30", 60), ("closing", "16:30", "19:00", 75)],
        "second": [("late morning", "11:00", "13:30", 50), ("afternoon", "13:30", "16:30", 60), ("closing", "16:30", "19:00", 75)],
        "tent": [("daytime", "11:00", "18:45", 55)],
        "discovery": [("daytime", "11:00", "18:30", 45)],
    },
    "jazz_fair": {
        "main": [("late morning", "11:15", "13:00", 60), ("afternoon", "13:00", "16:30", 75), ("closing", "17:00", "19:00", 110)],
        "second": [("late morning", "11:15", "14:00", 60), ("afternoon", "14:00", "17:00", 70), ("closing", "17:15", "19:00", 100)],
        "specialist": [("daytime", "11:15", "19:00", 60)],
        "tent": [("daytime", "11:00", "19:00", 55)],
        "discovery": [("daytime", "11:00", "18:30", 45)],
    },
    "jazz_arena": {
        "main": [("afternoon show", "13:00", "17:00", 60), ("evening show", "19:30", "23:30", 75)],
        "second": [("afternoon", "12:00", "18:00", 60), ("evening", "18:00", "23:00", 75)],
        "specialist": [("afternoon", "12:00", "18:00", 60), ("evening", "18:00", "23:00", 75)],
        "club": [("night", "19:00", "00:00", 60)],
        "discovery": [("daytime", "11:00", "18:00", 45)],
    },
    "touring_day": {
        "main": [("rotating daytime", "11:30", "21:00", 30)],
        "second": [("rotating daytime", "11:30", "20:30", 30)],
        "specialist": [("daytime", "12:00", "19:00", 25)],
        "discovery": [("daytime", "11:00", "19:00", 20)],
        "tent": [("daytime", "12:00", "19:00", 25)],
    },
    "touring_amph": {
        "main": [("support", "16:00", "19:00", 45), ("sub-headline", "19:00", "20:45", 60), ("headline", "21:00", "23:00", 105)],
        "second": [("parking-lot stage", "11:00", "16:00", 25)],
        "discovery": [("side stage", "12:00", "17:00", 20)],
    },
    "stadium_day": {
        "main": [("morning", "10:00", "13:00", 45), ("afternoon", "13:00", "17:00", 60), ("evening", "17:00", "20:00", 75), ("headline", "20:00", "23:00", 120)],
    },
    "marathon": {
        "main": [("afternoon", "13:00", "19:00", 50), ("night", "19:00", "03:00", 60), ("small hours", "03:00", "10:00", 75)],
    },
    "pop_concerts": {
        "main": [("afternoon concert", "13:00", "17:00", 30), ("evening concert", "20:00", "01:00", 40)],
    },
    "theatre_prog": {
        "specialist": [("afternoon", "12:00", "17:30", 75), ("evening", "18:30", "23:30", 120)],
        "club": [("pre-show night", "19:00", "23:30", 90)],
    },
    "field_prog": {
        "specialist": [("daytime", "11:00", "20:00", 75)],
    },
    "farm_small": {
        "main": [("afternoon", "14:00", "18:00", 60), ("evening", "18:00", "22:30", 75)],
        "second": [("afternoon", "13:00", "18:00", 60), ("evening", "18:00", "22:00", 70)],
        "tent": [("daytime", "12:00", "19:00", 50)],
        "club": [("daytime", "12:00", "18:00", 50), ("late night", "22:30", "02:00", 60)],
        "discovery": [("daytime", "11:30", "17:00", 40)],
    },
}

FALLBACK = {"main": ["second", "specialist"], "second": ["main", "tent"], "tent": ["second", "specialist", "main"],
            "specialist": ["tent", "second", "main"], "discovery": ["tent", "specialist", "second", "main"],
            "club": ["discovery", "tent", "specialist", "second", "main"]}


def slots_for(stages, profile):
    prof = P[profile]
    out = []
    for st in stages:
        k = st["kind"]
        bands = prof.get(k)
        if bands is None:
            for alt in FALLBACK[k]:
                if alt in prof:
                    bands = prof[alt]
                    break
        out.append({"stage": st["name"], "bands": [
            {"band": b[0], "from": b[1], "to": b[2], "setMinutes": b[3]} for b in bands]})
    return out
