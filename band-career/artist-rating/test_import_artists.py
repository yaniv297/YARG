#!/usr/bin/env python3
"""Fake-reply test for import_artists.py. Writes only to a temp folder, never to real_artists.json.

    python3 band-career/artist-rating/test_import_artists.py
"""
import csv
import json
import random
import subprocess
import sys
import tempfile
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
from make_batches import CALIBRATION, DRAFT, IMPORTED, ROLES, header, listed_keys, load_scenes  # noqa: E402

SCENES = load_scenes()
COLS = header(SCENES).split(",")
BRANCHES = {s["id"]: [b["name"] for b in s["branches"]] for s in SCENES}
DRAFT_ROWS = {r["artist_key"]: r for r in csv.DictReader(DRAFT.open(encoding="utf-8"))}


def batch_keys(n):
    return listed_keys((HERE / "batches" / f"batch-{n:02d}.md").read_text())


def two_replies():
    """Every batched artist split into two fake replies, the calibration four in both, whatever the batch layout."""
    keys = list(dict.fromkeys(k for f in sorted((HERE / "batches").glob("batch-*.md")) for k in listed_keys(f.read_text())))
    cal = [k for k in keys if k in CALIBRATION]
    rest = [k for k in keys if k not in CALIBRATION]
    half = len(rest) // 2
    return cal + rest[:half], cal + rest[half:]


def fake_row(key, rnd, bump=0):
    d = DRAFT_ROWS[key]
    own = d["scene"]
    row = {"artist_key": key, "name": d["name"]}
    for s in SCENES:
        row[f"aff_{s['id']}"] = 3 if s["id"] == own else rnd.choice([0, 0, 1])
        row[f"cred_{s['id']}"] = min(3, (2 if s["id"] == own else rnd.choice([0, 1])) + bump)
    row["branches"] = ";".join(BRANCHES[own][:2])
    row["sound_leaning"] = rnd.randint(2, 9)
    row["stature"] = min(5, rnd.randint(1, 5) + bump)
    row["acclaim"] = min(3, rnd.randint(0, 3) + bump)
    row["openness"] = rnd.randint(0, 3)
    row["known_in"] = rnd.choice(["worldwide", "gb;ie", "us", "il"])
    row["cross_scene"] = ";".join(s["id"] for s in SCENES if s["id"] != own and row[f"aff_{s['id']}"])
    row["roles"] = "recommend;headline;cite"  # only written for a legacy-header reply
    # the draft's years where it has them, so a long-gone artist (Gram Parsons) doesn't fail the year check
    row["active_from"] = d["active_from"] or ("1960" if d["active_to"] not in ("", "active") else "1990")
    row["active_to"], row["breaks"] = d["active_to"] or "active", ""
    row["confidence"] = rnd.choice(["high", "medium", "low"])
    row["note"] = "fake, with a comma"
    return row


def write_reply(path, rows, cols=COLS):
    with path.open("w", newline="", encoding="utf-8") as f:
        f.write("```\n")
        w = csv.DictWriter(f, fieldnames=cols, extrasaction="ignore")
        w.writeheader()
        w.writerows(rows)
        f.write("```\n")


def run(tmp, overrides=""):
    out = tmp / "real_artists.json"
    ov = tmp / "overrides.csv"
    ov.write_text("artist_key,field,value\n" + overrides)
    p = subprocess.run([sys.executable, str(HERE / "import_artists.py"), "--replies", str(tmp / "replies"),
                        "--out", str(out), "--overrides", str(ov),
                        "--measured", str(tmp / "no-measured.csv")], capture_output=True, text=True)
    return p.returncode, p.stdout + p.stderr, out


def case(name, mutate, expect, overrides=""):
    with tempfile.TemporaryDirectory() as t:
        tmp = Path(t)
        (tmp / "replies").mkdir()
        rnd = random.Random(1)
        rows = [fake_row(k, rnd) for k in batch_keys(1)]
        cols = list(COLS)
        cols = mutate(rows, cols) or cols
        write_reply(tmp / "replies" / "fake-01.csv", rows, cols)
        code, text, out = run(tmp, overrides)
        assert code != 0, f"{name}: expected a failure\n{text}"
        assert expect in text, f"{name}: expected {expect!r} in\n{text}"
        assert not out.exists(), f"{name}: wrote a file despite errors"
        print(f"ok  rejects {name}")


def good_run():
    with tempfile.TemporaryDirectory() as t:
        tmp = Path(t)
        (tmp / "replies").mkdir()
        rnd = random.Random(1)
        k1, k2 = two_replies()
        b1 = [fake_row(k, rnd) for k in k1]
        b2 = [fake_row(k, rnd, bump=2) for k in k2]  # calibration rows drift here
        write_reply(tmp / "replies" / "fake-01.csv", b1, COLS + ["roles"])  # an old reply with the legacy roles column
        write_reply(tmp / "replies" / "fake-02.csv", b2)
        # a correction pass for some artists: it replaces acclaim and known_in; overrides.csv still wins after it
        fixed = [k for k in k1 if k not in CALIBRATION][:5]
        with (tmp / "replies" / "fix-acclaim.csv").open("w", newline="", encoding="utf-8") as f:
            w = csv.writer(f)
            w.writerow(["artist_key", "name", "acclaim", "known_in"])
            for k in fixed + ["pavement"]:
                w.writerow([k, DRAFT_ROWS[k]["name"], 0, "nz"])
        code, text, out = run(tmp, "pavement,stature,3\npavement,acclaim,2\n")
        assert code == 0, text
        data = json.loads(out.read_text())
        keys = {a["key"] for a in data["artists"]}
        expected = set(k1) | set(k2)
        assert keys == expected, f"{len(keys)} artists, expected {len(expected)}"
        pav = next(a for a in data["artists"] if a["key"] == "pavement")
        assert pav["stature"] == 3 and pav["acclaim"] == 2 and pav["knownIn"] == ["nz"], pav
        assert "events" not in pav, "roles are derived in the game, not imported"
        assert pav["overridden"] == ["acclaim", "stature"], pav
        for a in data["artists"]:
            if a["key"] in fixed:
                assert a["acclaim"] == 0 and a["knownIn"] == ["nz"], a
        assert "not in this fix" in text, "expected the fix's missing-artists warning"
        # the draft's years win over the reply's fake 1990-active
        assert pav["era"]["activeFrom"] == 1989 and pav["era"]["reunions"] == [2010, 2022], pav["era"]
        assert set(data["roles"]) == {r for r, _ in ROLES}
        assert "calibration drift" in text, "expected calibration drift warnings"
        assert not any(a.get("songs") or a.get("albums") for a in data["artists"])
        print(f"ok  imports {len(keys)} fake artists, ignores legacy roles, applies a fix pass and overrides,"
              " keeps draft years, reports drift")
        with_alias = [a for a in data["artists"] if a["aliases"]]
        if with_alias:
            print(f"    e.g. {with_alias[0]['name']}: aliases {with_alias[0]['aliases']}")


def main():
    before = IMPORTED.stat().st_mtime if IMPORTED.exists() else None
    good_run()

    def bad_header(rows, cols):
        return [c for c in cols if c != "stature"]
    case("a bad header", bad_header, "header doesn't match")

    def unknown_name(rows, cols):
        rows[5]["artist_key"] = "not a real band"
    case("an unknown name", unknown_name, "unknown artist_key 'not a real band'")

    def out_of_range(rows, cols):
        rows[6]["aff_rock"] = 4
        rows[7]["stature"] = 0
    case("out-of-range values", out_of_range, "out of range")

    def bad_known_in(rows, cols):
        rows[8]["known_in"] = "Germany"
    case("a bad known_in", bad_known_in, "isn't two-letter country codes")

    def unknown_branch(rows, cols):
        rows[9]["branches"] = "yacht rock"
    case("an unknown branch", unknown_branch, "unknown branch")

    def bad_year(rows, cols):
        rows[10]["active_to"] = "soon"
    case("a bad year", bad_year, "isn't a year")

    case("a bad override", lambda rows, cols: None, "unknown field 'songs'", overrides="pavement,songs,x\n")
    after = IMPORTED.stat().st_mtime if IMPORTED.exists() else None
    assert before == after, "the real real_artists.json was touched"
    print("all passed; real_artists.json untouched")


if __name__ == "__main__":
    main()
