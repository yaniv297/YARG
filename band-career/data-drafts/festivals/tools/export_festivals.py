"""Exports the festivals the game can reach (countries given) from the drafts into StreamingAssets/BandCareer/festivals.json.
Artist pools are matched to real_artists.json keys by name or alias; unmatched names are dropped (listed at the end)."""
import json, re, sys, os
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..', '..', '..'))
DRAFTS = os.path.join(ROOT, 'band-career', 'data-drafts', 'festivals')
OUT = os.path.join(ROOT, 'Assets', 'StreamingAssets', 'BandCareer', 'festivals.json')
# Every festival the band can reach: by van in Europe (2026-12-20), by air to Iceland, Israel and America (2026-12-21).
VAN = ['GB', 'IE', 'FR', 'BE', 'NL', 'LU', 'DE', 'DK', 'SE', 'NO', 'FI', 'AT', 'CH', 'ES', 'PT', 'IT', 'CZ', 'PL', 'SK', 'HU', 'SI',
       'HR', 'RS', 'RO', 'BG', 'GR', 'TR', 'EE', 'LV', 'LT']
COUNTRIES = set(sys.argv[1:] or VAN + ['IS', 'IL', 'US'])
MONTHS = {m: i + 1 for i, m in enumerate(['January', 'February', 'March', 'April', 'May', 'June', 'July', 'August', 'September', 'October', 'November', 'December'])}

def slug(s):
    return re.sub(r'[^a-z0-9]+', '-', s.lower()).strip('-')

def norm(s):
    return re.sub(r'\s+', ' ', re.sub(r'[^a-z0-9 ]+', '', s.lower().replace('&', 'and').replace('+', 'and'))).strip()

artists = json.load(open(os.path.join(ROOT, 'Assets', 'StreamingAssets', 'BandCareer', 'real_artists.json'), encoding='utf-8-sig'))
artists = artists['artists'] if isinstance(artists, dict) else artists
names = {}
for a in artists:
    for n in [a['name'], a['key']] + a.get('aliases', []):
        names[norm(n)] = a['key']
        if norm(n).startswith('the '): names[norm(n)[4:]] = a['key']

# The years each festival ran, [from, to] with 0 for still running. Read from the draft's status; written out by hand where
# its note is too loose to read (revivals, cancelled years, a move).
YEARS = {
    'isle-of-wight': [[1968, 1970], [2002, 0]],
    'dynamo-open-air': [[1986, 2005]],
    'doctor-music-festival': [[1996, 1998], [2000, 2000]],
    'metaldays': [[2004, 0]],
    'be-prog-my-friend': [[2014, 2018], [2024, 0]],
}

def years(f):
    if f['id'] in YEARS: return YEARS[f['id']]
    status = f['status']
    if status.startswith('active'): return [[f['founded'], 0]]
    status = status.split(';')[0]  # the years it ran come first; what follows is history (moves, cancelled years)
    out = []
    text = re.sub(r'(\d{4})\s*-\s*(\d{4})', lambda m: out.append([int(m.group(1)), int(m.group(2))]) or ' ', status)
    out += [[int(y), int(y)] for y in re.findall(r'\b(\d{4})\b', text)]
    if not out: raise SystemExit('no years in the status of ' + f['id'] + ': ' + status)
    return sorted(out)

missing = set()
def keys(pool):
    out = []
    for e in pool or []:
        n = norm(e['artist'])
        k = names.get(n) or names.get(n[4:] if n.startswith('the ') else 'the ' + n)
        if k and k not in out: out.append(k)
        elif not k: missing.add(e['artist'])
    return out

result = []
for file in ['festivals-north.draft.json', 'festivals-south.draft.json', 'festivals-us.draft.json']:
    for f in json.load(open(os.path.join(DRAFTS, file), encoding='utf-8-sig')):
        if f.get('country') not in COUNTRIES: continue
        stages, seen = [], set()
        for s in f['stages']:
            sid = slug(s['name'])
            if sid in seen: continue
            seen.add(sid)
            stages.append({'id': sid, 'name': s['name'], 'kind': s['kind'], 'capacity': s['capacity']})
        result.append({
            'id': f['id'], 'name': f['name'], 'country': f['country'], 'region': f.get('region'), 'place': f.get('city'),
            'lat': f['lat'], 'lon': f['lon'], 'months': sorted({MONTHS[m.split(' ')[0]] for m in f['months']}), 'days': f['days'],
            'dailyAttendance': f['dailyAttendance'], 'identity': f.get('identity'), 'vibes': f.get('vibes', []),
            'sceneMix': f['sceneMix'], 'stages': stages,
            'headlinerPool': keys(f.get('headlinerPool')), 'fitPool': keys(f.get('fitPool')), 'years': years(f),
        })

json.dump({'format': 1, 'festivals': result}, open(OUT, 'w', encoding='utf-8', newline='\n'), indent=1, ensure_ascii=False)
print(len(result), 'festivals ->', OUT)
print('pool names with no artist entry:', len(missing))
