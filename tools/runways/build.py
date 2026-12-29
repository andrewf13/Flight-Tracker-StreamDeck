"""python3 build.py <runways.csv>: packs the world's runways for the plugin.
Get the file from https://davidmegginson.github.io/ourairports-data/runways.csv (OurAirports, public domain).

One record: airport 7 bytes, names of both ends 3 bytes each, then for each end latitude and longitude in ten millionths
of a degree, elevation in feet and displaced threshold in feet, then width in feet. Little endian, gzipped."""
import csv, gzip, math, os, struct, sys

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../FlightStreamDeck.Logics/Assets/runways.bin')
NO_ELEVATION = -32768


def feet(a, b):
    k = math.cos(math.radians((a[0] + b[0]) / 2))
    return math.hypot(a[0] - b[0], ((a[1] - b[1] + 180) % 360 - 180) * k) * 60 * 6076.12


number = lambda t, other: int(float(t)) if t else other
records, odd = [], 0
for r in csv.DictReader(open(sys.argv[1], encoding='utf-8')):
    if r['closed'] == '1' or not all(r[e + k] for e in ('le_', 'he_') for k in ('latitude_deg', 'longitude_deg', 'ident')): continue
    ends = [(float(r[e + 'latitude_deg']), float(r[e + 'longitude_deg'])) for e in ('le_', 'he_')]
    long, listed = feet(*ends), number(r['length_ft'], 0)
    names = [r[e + 'ident'].strip() for e in ('le_', 'he_')]
    # A runway whose two ends don't agree with its listed length has one of them in the wrong place
    if long < 800 or (listed and not .75 < long / listed < 1.33) or any(len(n) > 3 or not n[0].isdigit() for n in names):
        odd += 1
        continue
    record = struct.pack('<7s3s3s', r['airport_ident'].encode()[:7], *[n.encode() for n in names])
    for e, (lat, lon) in zip(('le_', 'he_'), ends):
        shift = number(r[e + 'displaced_threshold_ft'], 0)
        record += struct.pack('<iihH', round(lat * 1e7), round(lon * 1e7), number(r[e + 'elevation_ft'], NO_ELEVATION), shift if 0 <= shift < long / 2 else 0)
    records.append(record + struct.pack('<H', min(number(r['width_ft'], 100) or 100, 999)))
with gzip.GzipFile(OUT, 'wb', 9, mtime=0) as f: f.write(b''.join(records))
print(len(records), 'runways,', odd, 'left out,', os.path.getsize(OUT) // 1024, 'KB')
