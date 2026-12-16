#!/usr/bin/env python3
"""Turn sample_songs.csv into self-contained prompts for ChatGPT.

Writes RATING_GUIDE.md (the instructions, for reading) and batches/batch-NN.md
(guide + calibration songs + up to BATCH_SIZE songs, one paste per new chat).

    python3 band-career/rating/make_batches.py
    python3 band-career/rating/make_batches.py --only lyrical_emphasis,lyrical_depth --size 130
        follow-up batches (batches/fill-NN.md) that rate just those attributes; the
        importer merges them into songs already rated.
    python3 band-career/rating/make_batches.py --songs-from-import
        batches/fill-NN.md for songs song_attributes.json still lacks entirely.
    python3 band-career/rating/make_batches.py --new-only
        batches for songs added to the list since the last round: skips songs already in
        song_attributes.json or in any existing batch/fill file, keeps every existing file,
        and numbers on from the highest batch-NN (batch-08, batch-09, ...).
"""
import argparse
import csv
import json
import random
import re
from pathlib import Path

HERE = Path(__file__).resolve().parent
REPO = HERE.parent.parent
ATTRIBUTES = REPO / "Assets/StreamingAssets/BandCareer/attributes.json"
SONGS = HERE / "sample_songs.csv"
IMPORTED = REPO / "Assets/StreamingAssets/BandCareer/song_attributes.json"
BATCH_SIZE = 40

# Rated in every batch, so drift between chats shows up on import.
CALIBRATION = ["at:the killers|mr brightside", "rb:776798532", "at:ramones|blitzkrieg bop"]


def load_attributes():
    return json.loads(ATTRIBUTES.read_text())["attributes"]


def header(attrs):
    return ",".join(["song_key"] + [a["id"] for a in attrs] + ["recording_demands", "confidence", "note"])


def guide(attrs):
    lines = [
        "# Rating songs for a band-career game",
        "",
        "You are rating songs on musical attributes for a rhythm-game career mode. The numbers are hidden from the player;",
        "the game uses them to decide how different audiences react to a song. Rate what the song *is*, never how good it is.",
        "",
        "## Scale",
        "",
        "- Integers from 0 to 10 for every attribute.",
        "- **5 = typical of popular music as a whole**, not typical of the song's own genre. A gentle metal song can still be heaviness 7;",
        "  a loud folk song can still be heaviness 2.",
        "- Use the whole range. 0–2 and 8–10 should both be common across a varied list.",
        "- Rate the recording as released (the studio version unless the title says live).",
        "- The attributes are independent: energy, heaviness and aggression are three different things, and so are",
        "  catchiness, accessibility and sing-along potential.",
        "",
        "## Attributes (in column order)",
        "",
        "| Column | Attribute | What it means | Low anchor | High anchor |",
        "|---|---|---|---|---|",
    ]
    for a in attrs:
        lines.append(f"| `{a['id']}` | {a['name']} | {a['definition']} | {a['low']} | {a['high']} |")
    lines += [
        "",
        "## Recording demands",
        "",
        "- `recording_demands`: 1-5, what it takes to record the song as released, separate from how hard it is to play:",
        "  1 minimal (\"Pink Moon\", \"Nebraska\"), 2 a standard band (\"Blitzkrieg Bop\"), 3 extra instruments and overdubs,",
        "  4 extensive layering or specialist instruments (\"Paranoid Android\"), 5 large ensembles or orchestration (\"Bohemian Rhapsody\").",
        "  A hard guitar instrumental can be a 2; a simple ballad with strings a 4. Leave it blank if unsure.",
        "",
        "## Confidence and note",
        "",
        "- `confidence`: `high` if you know the song well, `medium` if somewhat, `low` if you don't really know it. For `low`,",
        "  rate from what you know of the artist, album and era, and still fill every number.",
        "- `note`: optional, at most 12 words, e.g. what drove an unusual rating. Never quote lyrics.",
        "",
        "## Answer format",
        "",
        "Reply with **one CSV code block and nothing else**:",
        "",
        "- the header line exactly as below;",
        "- one row per song, in the order given, with `song_key` copied exactly;",
        "- no blank values (except `recording_demands` when unsure), no extra columns; quote the note if it contains a comma.",
        "",
        "```",
        header(attrs),
        "```",
    ]
    return "\n".join(lines)


def song_line(row):
    bits = [f"`{row['song_key']}`", f"{row['artist']} – {row['title']}"]
    extra = ", ".join(x for x in [row.get("album", ""), row.get("year", "")] if x)
    if extra:
        bits.append(f"({extra})")
    return "- " + " ".join(bits)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--only", help="comma-separated attribute ids: write fill batches for just these")
    ap.add_argument("--songs-from-import", action="store_true",
                    help="fill batches for songs missing from song_attributes.json")
    ap.add_argument("--new-only", action="store_true",
                    help="only songs not yet rated or batched; keep old files, number from the last batch + 1")
    ap.add_argument("--size", type=int, default=BATCH_SIZE)
    args = ap.parse_args()
    if args.new_only and (args.only or args.songs_from_import):
        raise SystemExit("--new-only can't be combined with --only or --songs-from-import")
    attrs = load_attributes()
    rows = [r for r in csv.DictReader(SONGS.open()) if r["keep"].strip().lower() in ("yes", "y", "1")]
    fill = bool(args.only or args.songs_from_import)
    if args.only:
        wanted = [x.strip() for x in args.only.split(",")]
        unknown = set(wanted) - {a["id"] for a in attrs}
        if unknown:
            raise SystemExit(f"unknown attributes: {sorted(unknown)}")
        attrs = [a for a in attrs if a["id"] in wanted]
    if args.songs_from_import:
        done = {s["key"] for s in json.loads(IMPORTED.read_text())["songs"]}
        rows = [r for r in rows if r["song_key"] not in done or r["song_key"] in CALIBRATION]
    out = HERE / "batches"
    first = 1
    if args.new_only:
        done = {s["key"] for s in json.loads(IMPORTED.read_text())["songs"]} if IMPORTED.exists() else set()
        for f in out.glob("*.md"):
            done |= set(re.findall(r"^- `([^`]+)`", f.read_text(), re.M))
        rows = [r for r in rows if r["song_key"] not in done or r["song_key"] in CALIBRATION]
        numbers = [int(m.group(1)) for f in out.glob("batch-*.md") if (m := re.fullmatch(r"batch-(\d+)\.md", f.name))]
        first = max(numbers, default=0) + 1
    by_key = {r["song_key"]: r for r in rows}
    missing = [k for k in CALIBRATION if k not in by_key]
    if missing:
        raise SystemExit(f"calibration songs missing from the list: {missing}")
    cal = [by_key[k] for k in CALIBRATION]
    rest = [r for r in rows if r["song_key"] not in CALIBRATION]
    random.Random(2026).shuffle(rest)  # mix scenes inside every batch

    text = guide(attrs)
    prefix = "fill" if fill else "batch"
    if not fill and not args.new_only:
        (HERE / "RATING_GUIDE.md").write_text(text + "\n")
    out.mkdir(exist_ok=True)
    if args.new_only:
        if not rest:
            raise SystemExit("no new songs to batch")
    else:
        for old in out.glob(f"{prefix}-*.md"):
            old.unlink()
    size = args.size
    chunks = [rest[i:i + size] for i in range(0, len(rest), size)] or [[]]
    last = first + len(chunks) - 1
    for n, chunk in enumerate(chunks, first):
        songs = cal + chunk
        body = [text, "", f"## Songs to rate (batch {n} of {last}, {len(songs)} songs)", ""]
        body += [song_line(r) for r in songs]
        (out / f"{prefix}-{n:02d}.md").write_text("\n".join(body) + "\n")
    print(f"{len(rest) + len(cal)} songs, {len(attrs)} attributes -> {len(chunks)} {prefix} batches of up to {size}"
          f" (+{len(cal)} calibration each) in {out}"
          + (f": {prefix}-{first:02d} .. {prefix}-{last:02d}" if args.new_only else ""))


if __name__ == "__main__":
    main()
