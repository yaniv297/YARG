"""Exports the festivals the game can reach (countries given) from the drafts into StreamingAssets/BandCareer/festivals.json.
Artist pools are matched to real_artists.json keys by name or alias; unmatched names are dropped (listed at the end)."""
import json, re, sys, os
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..', '..', '..'))
DRAFTS = os.path.join(ROOT, 'band-career', 'data-drafts', 'festivals')
OUT = os.path.join(ROOT, 'Assets', 'StreamingAssets', 'BandCareer', 'festivals.json')
COUNTRIES = set(sys.argv[1:] or ['GB', 'IE'])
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
            'lat': f['lat'], 'lon': f['lon'], 'months': [MONTHS[m] for m in f['months']], 'days': f['days'],
            'dailyAttendance': f['dailyAttendance'], 'identity': f.get('identity'), 'vibes': f.get('vibes', []),
            'sceneMix': f['sceneMix'], 'stages': stages,
            'headlinerPool': keys(f.get('headlinerPool')), 'fitPool': keys(f.get('fitPool')),
        })

json.dump({'format': 1, 'festivals': result}, open(OUT, 'w', encoding='utf-8', newline='\n'), indent=1, ensure_ascii=False)
print(len(result), 'festivals ->', OUT)
print('pool names with no artist entry:', len(missing))
