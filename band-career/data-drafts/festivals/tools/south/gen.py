#!/usr/bin/env python3
import json, os, re, sys
here = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, here)
import core
import data_west, data_south, data_east, data_il, data_extra  # noqa: F401
out = sys.argv[1]
with open(out, "w") as fh:
    json.dump(core.ALL, fh, indent=2, ensure_ascii=False)
    fh.write("\n")
text = open(out).read()
bad = [w for w in ["\u2014", "\u2013"] if w in text]
if re.search(r"\b(land|landed|lands)\b", text.replace("Orphaned Land", ""), re.I) or "the room" in text.lower() or bad:
    print("STYLE PROBLEM", bad)
print(len(core.ALL), "festivals written")
