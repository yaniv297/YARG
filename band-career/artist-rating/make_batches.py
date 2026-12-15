#!/usr/bin/env python3
"""Turn artists_draft.csv into self-contained prompts for ChatGPT.

Writes RATING_GUIDE.md (the instructions, for reading) and batches/batch-NN.md
(guide + calibration artists + up to BATCH_SIZE artists, one paste per new chat).

    python3 band-career/artist-rating/make_batches.py
    python3 band-career/artist-rating/make_batches.py --new-only
        batches for artists added since the last round: skips artists already in
        real_artists.json or in any existing batch, keeps every existing file,
        and numbers on from the highest batch-NN.
"""
import argparse
import csv
import json
import random
import re
from pathlib import Path

HERE = Path(__file__).resolve().parent
REPO = HERE.parent.parent
SCENES = REPO / "Assets/StreamingAssets/BandCareer/scenes.json"
DRAFT = HERE / "artists_draft.csv"
IMPORTED = REPO / "Assets/StreamingAssets/BandCareer/real_artists.json"
BATCH_SIZE = 25

# Rated in every batch, so drift between chats shows up on import. Four scenes, four sizes.
CALIBRATION = ["the beatles", "pavement", "television", "opeth"]

ROLES = [
    ("recommend", "praises the band's record in an interview, a post or on the radio"),
    ("headline", "headlines a show or tour the band opens for"),
    ("cite", "names the band as an influence or a favourite"),
    ("curate", "picks the band for a festival, playlist or compilation they put together"),
    ("cover", "plays one of the band's songs live or records it"),
    ("support", "opens a show the band headlines (mostly small acts, or a big one doing a favour)"),
]
# Shared by the full guide and the fix batches (2026-12-16: stricter anchors after the first pass came back generous).
COLUMN_TEXT = {
    "acclaim": (
        "| `acclaim` | **Artistic reputation**: broad standing among critics and other musicians, across all scenes and"
        " apart from sales. A measurement, not a compliment: 0 doesn't mean bad music, only that their reputation"
        " carries no special artistic authority. **0** limited broader critical or artistic recognition (Dirty Honey,"
        " Vaudeville Smash). **1** respected but not especially celebrated artistically (Royal Blood, The Sheepdogs,"
        " Joe Bonamassa). **2** substantial critical recognition or artistic influence (Suede, The National, The"
        " Breeders). **3** exceptional artistic standing or historically significant influence (David Bowie, Bob Dylan,"
        " Television, Kate Bush, Fugazi). Keep 3 genuinely prestigious, even though this list is full of acclaimed"
        " artists. Not scene credibility: a specialist trusted inside one community without broad critical"
        " recognition stays 0 or 1 here. Size doesn't matter either way: Silver Jews can be 3. | 0-3 |"),
    "known_in": (
        "| `known_in` | **Distinctive geographic strength**: where they are *disproportionately* popular compared with"
        " elsewhere, usually their home market or a country that took to them unusually strongly. Not every country"
        " where they tour or have a following. Pulp `gb`, The Tragically Hip `ca`, Rammstein `de`, The Chills `nz`,"
        " Manic Street Preachers `gb`, Aviv Guedj `il`. Lowercase two-letter country codes separated by `;`, usually"
        " one, at most three. `worldwide` only for artists equally huge everywhere (The Beatles), and then alone."
        " | codes |"),
}

STATURE = [
    (1, "cult", "a small, devoted following; mostly known to people who dig deep"),
    (2, "underground", "known across their scene, club and small-festival level"),
    (3, "established", "a steady international following, theatres and big festival stages"),
    (4, "major", "arena level, big hits, known well beyond their scene"),
    (5, "legend", "a household name across generations"),
]
TIER_WORDS = {
    "legendary": "legendary",
    "major_international": "major international",
    "established_alternative": "established alternative",
    "respected_cult": "respected cult",
    "specialist": "specialist",
    "smaller_independent": "smaller independent",
}


def listed_keys(text):
    """artist_keys of the artist lines in a batch file (not the guide's role list)."""
    return re.findall(r"^- `([^`]+)` .*\(draft: ", text, re.M)


def load_scenes():
    return json.loads(SCENES.read_text())["scenes"]


def header(scenes):
    ids = [s["id"] for s in scenes]
    return ",".join(
        ["artist_key", "name"] + [f"aff_{i}" for i in ids] + ["branches", "sound_leaning", "stature", "acclaim"]
        + [f"cred_{i}" for i in ids]
        + ["cross_scene", "openness", "known_in", "active_from", "active_to", "breaks", "confidence", "note"])


def guide(scenes):
    ids = [s["id"] for s in scenes]
    lines = [
        "# Rating real artists for a band-career game",
        "",
        "You are rating real musicians for the career mode of a rhythm game. The player runs a made-up band in a",
        "made-up music world, and real artists can turn up in its story: recommending the band, headlining a show",
        "the band opens, naming the band as an influence, picking it for something they curate, or covering one of",
        "its songs. Your numbers decide which artists fit which of those events and how much their word counts with",
        "each audience. The player never sees the numbers.",
        "",
        "- **Only positive or neutral events.** Nothing here is about anyone's private life.",
        "- **All-time world.** Artists from every era are active at once, so rate each artist at their best-known",
        "  lineup and sound, as if they were working today.",
        "- **Never name songs or albums,** in the note or anywhere else.",
        "",
        "## The seven scenes",
        "",
        "A scene is an audience with its own taste. Each has branches, the musical directions inside it.",
        "",
        "| Scene id | Scene | Branches |",
        "|---|---|---|",
    ]
    for s in scenes:
        lines.append(f"| `{s['id']}` | {s['name']} | {'; '.join(b['name'] for b in s['branches'])} |")
    lines += [
        "",
        "## Columns (in order)",
        "",
        "| Column | What it means | Values |",
        "|---|---|---|",
        "| `artist_key` | Copy it exactly from the list. | text |",
        "| `name` | Copy it from the list. Put it in double quotes if it has a comma. | text |",
        f"| `aff_{ids[0]}` ... `aff_{ids[-1]}` | **Affinity**, one column per scene: how much the artist's music belongs to"
        " that scene. 0 none, 1 an occasional crossover, 2 clearly part of it, 3 the core of it. Most artists have one 3,"
        " a 2 or two, and 0 or 1 elsewhere. | 0-3 |",
        "| `branches` | Up to three branch names from the table above, the ones the artist's music sits closest to,"
        " copied exactly and separated by `;`. | names |",
        "| `sound_leaning` | How experimental or conventional their music is, across the career. 0 very experimental,"
        " 10 very conventional. Captain Beefheart and His Magic Band about 1, Bon Jovi about 9. | 0-10 |",
        "| `stature` | **Reach**: their real commercial size at their peak. See the scale below. | 1-5 |",
        COLUMN_TEXT["acclaim"],
        f"| `cred_{ids[0]}` ... `cred_{ids[-1]}` | **Credibility**, one column per scene: how much that scene's"
        " listeners trust the artist's taste, apart from fame. 0 their word means nothing there, 1 some respect,"
        " 2 well respected, 3 a trusted figure whose nod makes fans go and listen. A small artist can be 3 (Stephen"
        " Malkmus in indie); a huge star can be 1. Credibility can be high where affinity is low (prog fans can"
        " respect a metal guitarist). | 0-3 |",
        "| `cross_scene` | Scene ids outside their own where a link would still be believable, separated by `;`."
        " Surprising but believable matches are welcome (a metal guitarist praising a folk record). Can be empty. | scene ids |",
        "| `openness` | How readily they reach outside their own music: championing, touring with or collaborating with"
        " artists unlike them. A game tendency, so base it on their real record and guess where you have to. 0 stays"
        " in their lane, 1 now and then, 2 often, 3 famously open (David Bowie, Dave Grohl). | 0-3 |",
        COLUMN_TEXT["known_in"],
        "| `active_from` | First year the artist was active. | year |",
        "| `active_to` | Last year active, or `active` if still going. | year or `active` |",
        "| `breaks` | Splits and returns as `split-return` year pairs separated by `;`, e.g. `1996-2014`. Empty if none."
        " | year pairs |",
        "| `confidence` | `high` if you know the artist well, `medium` if somewhat, `low` if you don't really know them."
        " For `low`, rate from what you know of their scene and era, and still fill every number. | high, medium, low |",
        "| `note` | Optional, at most 12 words: what drove an unusual rating, or a correction to the draft. | text |",
        "",
        "If the list gives a scene, tier or years for an artist, that's a draft to help you tell who is meant. Rate what",
        "you know, and say so in the note if the draft looks wrong.",
        "",
        "## Stature scale",
        "",
    ]
    for n, word, what in STATURE:
        lines.append(f"- **{n} {word}**: {what}.")
    lines += [
        "",
        "## The events (for context; not a column)",
        "",
        "The game works out how likely each artist is to do each of these from your other numbers.",
        "",
    ]
    for rid, what in ROLES:
        lines.append(f"- `{rid}`: {what}.")
    lines += [
        "",
        "## Answer format",
        "",
        "Reply with **one CSV code block and nothing else**:",
        "",
        "- the header line exactly as below;",
        "- one row per artist, in the order given, with `artist_key` copied exactly;",
        "- no blank numbers, no extra columns; quote any field that contains a comma.",
        "",
        "```",
        header(scenes),
        "```",
    ]
    return "\n".join(lines)


def artist_line(row, scene_names):
    bits = [f"`{row['artist_key']}`", row["name"]]
    draft = [scene_names.get(row["scene"], row["scene"]), TIER_WORDS.get(row["tier"], row["tier"])]
    start, end = row["active_from"], ("now" if row["active_to"] == "active" else row["active_to"])
    if start and end:
        draft.append(f"active {start}-{end}")
    elif start:
        draft.append(f"active from {start}")
    elif end:
        draft.append("still active" if end == "now" else f"active until {end}")
    if row["hint"]:
        draft.append(row["hint"])
    bits.append(f"(draft: {'; '.join(draft)})")
    return "- " + " ".join(bits)


def fix_batch(columns):
    """One prompt that re-rates only some columns for every kept artist (a correction pass)."""
    unknown = [c for c in columns if c not in COLUMN_TEXT]
    if unknown:
        raise SystemExit(f"no guide text for {unknown}; columns with one: {sorted(COLUMN_TEXT)}")
    scenes = load_scenes()
    scene_names = {s["id"]: s["name"] for s in scenes}
    with DRAFT.open(newline="", encoding="utf-8") as f:
        rows = [r for r in csv.DictReader(f) if r["keep"].strip().lower() in ("yes", "y", "1")]
    head = ",".join(["artist_key", "name"] + columns)
    lines = [
        f"# Correction pass: {', '.join(columns)}",
        "",
        "You are re-rating a few columns for real musicians in the career mode of a rhythm game. Real artists can",
        "turn up in the player's story: recommending the band, inviting it as support, covering one of its songs.",
        "A first pass rated these columns too generously, so the definitions below are stricter. Rate only these",
        "columns, for every artist in the list. The player never sees the numbers.",
        "",
        "| Column | What it means | Values |",
        "|---|---|---|",
        "| `artist_key` | Copy it exactly from the list. | text |",
        "| `name` | Copy it from the list. Put it in double quotes if it has a comma. | text |",
    ] + [COLUMN_TEXT[c] for c in columns] + [
        "",
        "If the list gives a scene, tier or years for an artist, that's a draft to help you tell who is meant.",
        "",
        "## Answer format",
        "",
        "Reply with **one CSV code block and nothing else**: the header line exactly as below, then one row per",
        "artist in the order given, `artist_key` copied exactly. If you have to stop partway, stop at the end of a",
        "row; you'll be asked to continue.",
        "",
        "```",
        head,
        "```",
        "",
        f"## Artists ({len(rows)})",
        "",
    ] + [artist_line(r, scene_names) for r in rows]
    out = HERE / "batches" / f"fix-{'-'.join(c.replace('_', '-') for c in columns)}.md"
    out.write_text("\n".join(lines) + "\n")
    print(f"{len(rows)} artists, columns {columns} -> {out}")


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--new-only", action="store_true",
                    help="only artists not yet rated or batched; keep old files, number from the last batch + 1")
    ap.add_argument("--size", type=int, default=BATCH_SIZE)
    ap.add_argument("--fix", help="comma-separated columns to re-rate for every kept artist, e.g. acclaim,known_in:"
                                  " writes batches/fix-<columns>.md; the reply goes in replies/fix-<anything>.csv")
    args = ap.parse_args()
    if args.fix:
        return fix_batch([c.strip() for c in args.fix.split(",") if c.strip()])
    scenes = load_scenes()
    scene_names = {s["id"]: s["name"] for s in scenes}
    with DRAFT.open(newline="", encoding="utf-8") as f:
        rows = [r for r in csv.DictReader(f) if r["keep"].strip().lower() in ("yes", "y", "1")]
    out = HERE / "batches"
    first = 1
    if args.new_only:
        done = {a["key"] for a in json.loads(IMPORTED.read_text())["artists"]} if IMPORTED.exists() else set()
        for f in out.glob("*.md"):
            done |= set(listed_keys(f.read_text()))
        rows = [r for r in rows if r["artist_key"] not in done or r["artist_key"] in CALIBRATION]
        numbers = [int(m.group(1)) for f in out.glob("batch-*.md") if (m := re.fullmatch(r"batch-(\d+)\.md", f.name))]
        first = max(numbers, default=0) + 1
    by_key = {r["artist_key"]: r for r in rows}
    missing = [k for k in CALIBRATION if k not in by_key]
    if missing:
        raise SystemExit(f"calibration artists missing from the list: {missing}")
    cal = [by_key[k] for k in CALIBRATION]
    rest = [r for r in rows if r["artist_key"] not in CALIBRATION]
    random.Random(2026).shuffle(rest)  # mix scenes and tiers inside every batch

    text = guide(scenes)
    if not args.new_only:
        (HERE / "RATING_GUIDE.md").write_text(text + "\n")
    out.mkdir(exist_ok=True)
    if args.new_only:
        if not rest:
            raise SystemExit("no new artists to batch")
    else:
        for old in out.glob("batch-*.md"):
            old.unlink()
    size = args.size
    chunks = [rest[i:i + size] for i in range(0, len(rest), size)] or [[]]
    last = first + len(chunks) - 1
    for n, chunk in enumerate(chunks, first):
        artists = cal + chunk
        body = [text, "", f"## Artists to rate (batch {n} of {last}, {len(artists)} artists)", ""]
        body += [artist_line(r, scene_names) for r in artists]
        (out / f"batch-{n:02d}.md").write_text("\n".join(body) + "\n")
    print(f"{len(rest) + len(cal)} artists -> {len(chunks)} batches of up to {size}"
          f" (+{len(cal)} calibration each) in {out}"
          + (f": batch-{first:02d} .. batch-{last:02d}" if args.new_only else ""))


if __name__ == "__main__":
    main()
