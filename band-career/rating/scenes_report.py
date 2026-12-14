#!/usr/bin/env python3
"""Writes band-career/reports/scenes-for-review.md from scenes.json + the ratings (mirrors World/Taste.cs).

    python3 band-career/rating/scenes_report.py
"""
import json, math, statistics as st
from pathlib import Path
REPO = Path(__file__).resolve().parents[2]
B = REPO / 'Assets/StreamingAssets/BandCareer'
songs = json.load(open(B / 'song_attributes.json'))['songs']; byk = {s['key']: s for s in songs}
attrs = [a['id'] for a in json.load(open(B / 'attributes.json'))['attributes']]
scenes = json.load(open(B / 'scenes.json'))['scenes']
T = json.load(open(B / 'tuning.json'))['taste']
mu = {a: st.mean(s['values'][a] for s in songs) for a in attrs}
sd = {a: st.pstdev(s['values'][a] for s in songs) or 1 for a in attrs}
Z = {s['key']: [(s['values'][a] - mu[a]) / sd[a] for a in attrs] for s in songs}
def dist(a, b): return math.sqrt(sum((x - y) ** 2 for x, y in zip(a, b)) / len(a))
def smax(v, t): m = max(v); return m + t * math.log(sum(math.exp((x - m) / t) for x in v) / len(v))
def refraw(s, c): return smax([-dist(Z[s['key']], Z[k]) for b in c['branches'] for k in b['songs']], T['tau'])
norm = {c['id']: (st.mean(v), st.pstdev(v)) for c in scenes for v in [[refraw(s, c) for s in songs]]}
def fit(s, c):
    m, d = norm[c['id']]; ref = math.tanh((refraw(s, c) - m) / d / T['refScale'] + c['openness'])
    tot = w = 0
    for a, r in c['traits'].items():
        v = s['values'][a]; out = max(r['min'] - v, v - r['max'], 0)
        tot += r['weight'] * -min(1, out / T['traitFalloff']); w += r['weight']
    return max(-1, min(1, T['wRef'] * ref + T['wTrait'] * (tot / w if w else 0) + T['wGenre'] * c['genres'].get(s['genre'], 0)))
def near(s, c): return max(((b['name'], -dist(Z[s['key']], Z[k])) for b in c['branches'] for k in b['songs']), key=lambda x: x[1])[0]
refs = {k for c in scenes for b in c['branches'] for k in b['songs']}
L = ['# Band Career scenes, for review', '',
     "The game's scene file (Assets/StreamingAssets/BandCareer/scenes.json) in readable form, drafted by Claude. Regenerate with `python3 band-career/rating/scenes_report.py`. Every song here is from the 252 rated songs. A reference song only needs a rating, not a place in the library.", '',
     '**How a scene judges a song (compatibility, not appeal):**',
     '- 65%: how closely it resembles its **nearest** reference song, so one branch is enough.',
     "- 35%: soft objections when it falls outside the scene's comfort ranges. Inside a range never adds anything, and crossover stays possible.",
     '- 15%: a small genre nudge.',
     '- **Openness** makes a scene broader (+) or choosier (−).', '',
     '**Test on unseen songs:** each scene lists its top 8 **non-reference** songs, with the branch each matched.', '']
for c in scenes:
    vals = [fit(s, c) for s in songs]
    L += [f"## {c['name']}  (openness {c['openness']:+}, new-material appetite {c['newMaterialAppetite']}; likes {sum(v > .2 for v in vals)} of {len(songs)} songs)", '', '**Branches and reference songs**', '']
    for b in c['branches']:
        L.append(f"- **{b['name']}**: " + '; '.join(f"{byk[k]['artist']} – {byk[k]['title']}" for k in b['songs']))
    L += ['', '**Comfort ranges** (0–10; outside counts against a song): ' + '; '.join(f"{a} {r['min']}–{r['max']} (weight {r['weight']})" for a, r in c['traits'].items()), '']
    L += ['**Genre nudges**: ' + ', '.join(f"{g} {v:+}" for g, v in sorted(c['genres'].items(), key=lambda x: -x[1])), '']
    r = [s for s in sorted(songs, key=lambda s: -fit(s, c)) if s['key'] not in refs]
    L += ['**Top non-reference songs**: ' + '; '.join(f"{s['artist']} – {s['title']} ({near(s, c)}, {fit(s, c):+.2f})" for s in r[:8]), '']
    L += ['**Least liked**: ' + '; '.join(f"{s['artist']} – {s['title']} ({fit(s, c):+.2f})" for s in r[-4:]), '']
(REPO / 'band-career/reports/scenes-for-review.md').write_text('\n'.join(L) + '\n')
print('wrote reports/scenes-for-review.md')
