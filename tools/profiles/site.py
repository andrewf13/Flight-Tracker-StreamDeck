"""python3 site.py <pages dir> <docs dir>: the keys and page list behind the getting started page.
Most pages share keys, so each different key is saved once."""
import hashlib, json, os, shutil, sys
from PIL import Image
from aircraft import ALL
from build import filename, profiles
from now import drawn

pages_dir, docs = sys.argv[1:]
keys_dir = os.path.join(docs, 'keys')
shutil.rmtree(keys_dir, ignore_errors=True)
os.makedirs(keys_dir)
edition = {a['name']: a['edition'] for a in ALL}
number, labels, out = {}, [], []


def word(k):
    if k is None: return ''
    s = k.get('s', {})
    text = k.get('phase') or k.get('label') or k.get('head') or s.get('Header') or s.get('Type') or k['name']
    return text + {'increase': ' plus', 'decrease': ' minus'}.get(k.get('uuid', '').split('.')[-1], '')


for name, found in profiles():
    found = drawn(found)
    file = filename(name)
    order = list(found)
    pages = []
    for page, (title, keys) in found.items():
        picture = Image.open(os.path.join(pages_dir, f'{file[:-len(".streamDeckProfile")]}__{page}.png')).convert('RGB')
        row = []
        for n in range(15):
            k = keys[n] if n < len(keys) else None
            if k is None:
                row.append(-1)
                continue
            x, y = 32 + n % 5 * 160, 32 + n // 5 * 160
            tile = picture.crop((x, y, x + 144, y + 144))
            digest = hashlib.sha1(tile.tobytes() + word(k).encode()).hexdigest()
            if digest not in number:
                number[digest] = len(labels)
                labels.append(word(k))
                tile.save(os.path.join(keys_dir, f'{number[digest]}.webp'), quality=82, method=6)
            i = number[digest]
            row.append([i, order.index(k['page'])] if k['kind'] == 'folder' else [i, -1] if k['kind'] == 'back' else [i, order.index(k['page']), 1] if k['kind'] == 'phase' else i)
        pages.append([title, row])
    out.append(dict(name=name, edition=edition.get(name, ''), file=file, pages=pages))

with open(os.path.join(docs, 'aircraft.js'), 'w', encoding='utf-8') as f:
    f.write('// Written by tools/profiles/site.py\nconst LABELS=' + json.dumps(labels, ensure_ascii=False, separators=(',', ':')))
    f.write(';\nconst AIRCRAFT=' + json.dumps(out, ensure_ascii=False, separators=(',', ':')) + ';\n')
print(len(labels), 'keys,', len(out), 'profiles')
