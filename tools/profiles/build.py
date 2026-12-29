"""Builds the Stream Deck profiles (15 keys).
python3 build.py describe <file.json>        what the preview tool draws, every page of every profile
python3 build.py check [hubhop.json]         names no event or variable the plugin or the community list knows
python3 build.py pack <tiles dir> <out dir>  the .streamDeckProfile files"""
import base64, json, os, re, sys, uuid, zipfile
from keys import NS, F
import favourites, now, pages
from aircraft import ALL

HERE = os.path.dirname(os.path.abspath(__file__))
LOGICS = os.path.join(HERE, '../../FlightStreamDeck.Logics')


def pages_for(a, back=''):
    if a['flags'] == 'c152': return favourites.c152(back=back)
    if a['flags'] == 'tbm': return favourites.tbm(back)
    if a['id'] == 'c152a': return favourites.c152('c152a', a['label'], back, ap=False)
    found = pages.aircraft(a, back)
    # The first page's NOW key takes the place of a reading that another page has as well
    at = 11 if a['flags'] in ('a350', 'a380', 'own') else 4 if a['engine'] == 'none' and 'spoilers' in a['flags'] else 13 if 'heli' in a['flags'].split() or a['engine'] == 'none' else 10
    return now.add(found, a['id'], a['label'], at)


def profiles():
    by = {a['id']: a for a in ALL}
    mine = ['c152', 'tbm', 'a350', 'a380']
    out = {'home': ('Flight', favourites.home([F(by[i]['label'], i if i in ('c152', 'tbm') else 'engine', i) for i in mine])), 'radios': ('Radios', pages.radios('FLIGHT')), 'runway': ('Runway', pages.runway('FLIGHT'))}
    for i in mine: out |= pages_for(by[i], 'FLIGHT')
    yield 'Flight', out
    for a in ALL: yield a['name'], pages_for(a)


def tile(k): return re.sub(r'[^a-z0-9]+', '-', (k['kind'] + '_' + k['label'] + '_' + k['icon']).lower())
def folder(u):  # base32hex with U and V moved up one letter, plus Z (matches the plugin's own Numpad_Plus profile)
    return base64.b32hexencode(uuid.UUID(u).bytes).decode().rstrip('=').translate(str.maketrans('UV', 'VW')) + 'Z'
assert folder('42a0b1f8-92be-431e-8a7c-9945a4e3bc74') == '8AGB3V4INP1HT2JSJ52Q9OTSEGZ'
def filename(name): return re.sub(r'[^A-Za-z0-9.-]+', '-', name.replace('é', 'e')).strip('-') + '.streamDeckProfile'


def verify(name, found):
    seen, todo = set(), [next(iter(found))]
    while todo:
        page = todo.pop()
        if page in seen: continue
        seen.add(page)
        keys = found[page][1]
        assert len(keys) <= 15, f'{name}: {page} has {len(keys)} keys'
        todo += [k['page'] for k in keys if k and k['kind'] == 'folder']
        for k in keys:
            for each in k['by'].values() if k and k['kind'] == 'now' else [k]:
                label = each and (each.get('label') or each['s'].get('Header', ''))
                assert not label or len(label) <= 9, f'{name}: "{label}" is too long'
    assert seen == set(found), f'{name}: nothing opens {set(found) - seen}'


def pack(name, found, tiles, out):
    pid = lambda page: str(uuid.uuid5(NS, f'{name}:{page}'))
    root, first = str(uuid.uuid5(NS, 'profile:' + name)).upper() + '.sdProfile/', next(iter(found))

    def action(k, page, n):
        picture = f'Images/{tile(k)}.png' if 'label' in k else ''
        state = dict(FontFamily='', FontSize=12, FontStyle='', FontUnderline=False, Image=picture, OutlineThickness=2, ShowTitle=False, Title='', TitleAlignment='middle', TitleColor='#ffffff')
        a = dict(ActionID=str(uuid.uuid5(NS, f'{name}:{page}:{n}')), LinkedTitle=False, State=0, States=[state])
        if k['kind'] == 'folder': a.update(Name='Create Folder', UUID='com.elgato.streamdeck.profile.openchild', Settings=dict(ProfileUUID=pid(k['page'])))
        elif k['kind'] == 'back': a.update(Name='Parent Folder', UUID='com.elgato.streamdeck.profile.backtoparent', Settings={})
        else: a.update(Name=k['name'], UUID=k['uuid'], Settings=k['s'])
        return a

    def put(z, path, data): z.writestr(zipfile.ZipInfo(path, (2026, 1, 1, 0, 0, 0)), data, zipfile.ZIP_DEFLATED)  # same input, same file

    with zipfile.ZipFile(os.path.join(out, filename(name)), 'w') as z:
        put(z, root + 'manifest.json', json.dumps(dict(Device=dict(Model='20GBA9901', UUID=''), Name=name, Pages=dict(Current=pid(first), Pages=[pid(first)]), Version='2.0')))
        for page, (_, keys) in found.items():
            at = root + 'Profiles/' + folder(pid(page)) + '/'
            put(z, at + 'manifest.json', json.dumps(dict(Controllers=[dict(Actions={f'{n % 5},{n // 5}': action(k, page, n) for n, k in enumerate(keys) if k}, Type='Keypad')])))
            for t in sorted({tile(k) for k in keys if k and 'label' in k}): put(z, at + f'Images/{t}.png', open(os.path.join(tiles, t + '.png'), 'rb').read())


def check(hubhop):
    """Lists names that neither the plugin's own lists nor the community preset list contain."""
    read = lambda f: open(os.path.join(LOGICS, f), encoding='utf-8-sig').read()
    events, variables = set(re.findall(r'\b[A-Z][A-Z0-9_]{3,}\b', read('KnownEvents.cs'))), set(re.findall(r'\{ "([^"]+)"', read('KnownVariables.cs')))
    codes = ' '.join(p['code'] for p in json.load(open(hubhop))) if hubhop else ''
    events |= set(re.findall(r'>K:(?:\d:)?([A-Z0-9_a-z.]+)', codes)); variables |= {v.strip() for v in re.findall(r'\(A:([^,)]+)', codes)}
    lower = {v.upper() for v in re.findall(r'L:([^,)]+)', codes)}
    odd = {}
    for name, found in profiles():
        for _, keys in found.values():
            for k in filter(None, keys):
                s = k.get('s', {})
                for field in ('ToggleValue', 'HoldValue'):
                    e = s.get(field, '')
                    if e.startswith('L:'):
                        if re.split('[=!]', e)[0][2:].upper() not in lower: odd.setdefault(e, name)
                    elif e and e not in events: odd.setdefault(e, name)
                for field in ('FeedbackValue', 'DisplayValue', 'DisplayValueBottom', 'MaxValue'):
                    v = re.split('[=!]=', s.get(field, ''))[0]
                    if v.startswith('L:'):
                        if v[2:].upper() not in lower: odd.setdefault(v, name)
                    elif v and not re.fullmatch(r'[\d.]+', v) and v not in variables: odd.setdefault(v, name)
    for o, name in sorted(odd.items()): print(f'{o}  ({name})')


if __name__ == '__main__':
    every = list(profiles())
    for name, found in every: verify(name, found)
    if sys.argv[1] == 'check': check(sys.argv[2] if len(sys.argv) > 2 else None)
    elif sys.argv[1] == 'describe':
        json.dump({filename(name)[:-len('.streamDeckProfile')] + '__' + page: dict(name=title, keys=[None if k is None else dict(k, tile=tile(k) if 'label' in k else '') for k in keys])
                   for name, found in every for page, (title, keys) in now.drawn(found).items()}, open(sys.argv[2], 'w'))
        print(len(every), 'profiles,', sum(len(f) for _, f in every), 'pages')
    else:
        os.makedirs(sys.argv[3], exist_ok=True)
        for name, found in every: pack(name, found, sys.argv[2], sys.argv[3])
        print(len(every), 'profiles packed')
