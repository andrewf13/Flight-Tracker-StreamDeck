"""The NOW page: one page whose keys change with the phase of flight.
Its keys are taken from the aircraft's other pages, so an Airbus gets its own switches here too."""
from keys import *
import pages as p

PHASES = ('Parked', 'Taxi', 'Takeoff', 'Climb', 'Cruise', 'Descent', 'Final', 'Landed')
PARTS = [RWY(f'Part{n}') for n in range(1, 6)]
XPDR, COM2 = RAD('XPDR', '1200'), RAD('COM2', '121.500', '119.900')
# Fill a place when the aircraft has no such switch, or it is on the page already
SPARE = [T('ZULU', disp='ZULU TIME', prec=1, demo='21:47Z'), COM2, XPDR, p.READ['OAT'], *p.radios('')[6:7], p.READ['HDG'], p.READ['GS'], p.READ['ALT'], RWY('Runway'), RWY('Wind'), p.READ['VS'], T('PAUSE', 'PAUSE_TOGGLE')]


def finder(found):
    def pick(*heads, on=''):
        """The first key with one of these words on it. `on` limits it to a kind of page."""
        for head in heads:
            for page, (_, keys) in found.items():
                if on and not page.endswith(on): continue
                for k in filter(None, keys):
                    s = k.get('s', {})
                    if k['kind'] in ('toggle', 'gauge', 'tanks') and s.get('Header') == head or k['kind'] == 'preset' and s.get('Type') == head: return k
    return pick


def autopilot(keys):
    """Finds the keys on an autopilot page: small aircraft have one layout, airliners have a knob to a column."""
    if not keys: return {}
    if keys[4] and keys[4]['kind'] == 'preset' and keys[4]['s']['Type'] == 'Approach':
        return dict(ap=keys[1], hdg=keys[5:8], vs=keys[9], alt=keys[10:13])
    if keys[10]['kind'] == 'folder':  # a column each for SPD, HDG, ALT and VS, turned up at the top
        return dict(ap=keys[5], hdg=keys[12:1:-5], vs=keys[9], alt=keys[13:2:-5])
    # The ATR has buttons but no knobs
    return dict(ap=keys[1], hdg=[keys[9], keys[5], keys[14]], vs=keys[11], alt=[keys[13], keys[12], keys[10]])


def now(found, i, back, use_ap=True):
    pick = finder(found)
    ap = autopilot(found[i + '_ap'][1]) if use_ap and i + '_ap' in found else {}
    R = p.READ
    main = found[i][1]
    gear = main[8]
    flaps = (pick('FLAPS', on='_runway') or p.FLAPS_KEY) if any(k and k.get('s', {}).get('Header') == 'FLAPS' for page, (_, keys) in found.items() if not page.endswith(('_runway', '_flight')) for k in keys) else pick('NOSE', on='_runway') or R['ALT']
    power = pick('TRQ', 'TRQ 1', 'RPM', 'RPM 1', 'N1 1', 'N1', 'ROTOR', 'VOLTS') or R['GS']
    # A gauge, not the key that asks for the fuel truck
    gauge = lambda head: next((k for _, keys in found.values() for k in keys if k and k['kind'] in ('gauge', 'tanks') and k['s'].get('Header') == head), None)
    fuel = gauge('L') or gauge('FUEL') or (p.total(5200) if power['kind'] == 'gauge' and power['s']['Header'] != 'ROTOR' else R['OAT'])
    down, up = ([k for k in p.TRIM] if pick('TRIM') and pick('TRIM')['s'].get('ToggleValue') else (pick('SPOILER'), pick('AUTOBRK')))
    landing, taxi, strobe = pick('LANDING') or p.LANDING, pick('TAXI', 'NOSE'), pick('STROBE')
    park = pick('PARK') or R['OAT']
    baro = [k for k in p.radios('')[5:8]]
    hdg, alt = ap.get('hdg') or [down, R['HDG'], up], ap.get('alt') or [down, R['ALT'], up]
    nav, approach = pick('Nav', 'LNAV', 'NAV', 'LOC', on='_ap') or pick('LNAV', 'LOC', on='_modes'), pick('Approach', 'APPR', 'APP', on='_ap') or pick('Approach', 'APPR', on='_modes')
    if not ap: nav = approach = None
    engine = lambda *heads: pick(*heads, on='_engine')
    # Two beside COM1, then the middle row, then the bottom row.
    # GEAR, FLAPS and LANDING keep the same place in every phase that has them.
    plan = {
        'Parked': [pick('BATT', 'BATT 1'), pick('BEACON'),
                   engine('FUEL ON', 'PUMP', 'PUMP 1', 'PUMPS', 'APU') or pick('FUEL ON'), engine('MIX', 'APU ST', 'IGN', 'MODE'), engine('START', 'START 1', 'ENG 1', 'START L') or pick('START 1'), engine('BOTH', 'START 2', 'ENG 2', 'MAG ON', 'START R') or pick('START 2'), power,
                   park, engine('AVIONICS', 'EXT PWR', 'EXT 1'), engine('ALT', 'GEN', 'ALT 1', 'GEN 1', 'APU GEN', 'APU BLD'), pick('NAV', on='_lights'), fuel],
        'Taxi': [taxi, park, *baro, R['GS'], R['HDG'], down, flaps, up, strobe, XPDR],
        'Takeoff': [strobe, power, *PARTS, gear, flaps, landing, R['IAS'], R['VS']],
        'Climb': [R['IAS'], R['VS'], *([ap['ap'], hdg[1], *alt] if ap else [R['HDG'], R['ALT'], down, up, R['OAT']]), gear, flaps, landing, power, nav or fuel],
        'Cruise': [R['GS'], fuel, *([ap['ap'], *hdg, nav] if ap else [R['HDG'], R['ALT'], down, up, R['IAS']]), power, pick('ITT', 'GPH', 'GPH 1', 'EGT 1', 'EGT') or R['G'], R['OAT'], p.RATE, RWY('Runway')],
        'Descent': [baro[1], R['VS'], *([approach or ap['ap'], ap.get('vs') or R['HDG'], *alt] if ap else [R['HDG'], R['ALT'], down, up, power]), gear, flaps, landing, RWY('Runway'), RWY('Distance')],
        'Final': [RWY('Distance'), RWY('Height'), *PARTS, gear, flaps, landing, ap.get('ap') or RWY('Wind'), R['IAS']],
        'Landed': [taxi, strobe, pick('SPOILER', 'PITOT') or R['OAT'], R['GS'], RWY('Distance'), XPDR, pick('APU', 'APU ST') or R['HDG'], None if gear and gear['s'].get('Header') == 'GEAR' else gear, flaps, landing, park, REPLAY('Landing', 'Watch the landing', Header='REPLAY')]}
    for phase, keys in plan.items():
        assert len(keys) == 12, (i, phase, len(keys))
        spare = (k for k in SPARE if k not in keys)
        keys[:] = [k if k and k not in keys[:n] else next(spare) for n, k in enumerate(keys)]
    slots = [NOW({phase: plan[phase][n] for phase in PHASES if plan[phase][n]}) for n in range(12)]
    return [BACK(back), PHASE, RAD('COM1', '118.700', '126.250'), *slots]


def add(found, i, back, at, use_ap=True):
    """Puts the page in, and a key for it on the aircraft's first page. What was there is on another page too."""
    found[i + '_now'] = (found[i][0] + ' NOW', now(found, i, back, use_ap))
    found[i][1][at] = F('NOW', 'clock', i + '_now')
    return found


def drawn(found):
    """For pictures: a NOW page becomes eight pages, one for each phase, and its phase key leads to the next."""
    out = {}
    for page, (title, keys) in found.items():
        if PHASE not in keys:
            out[page] = (title, keys)
            continue
        name = lambda n: page + ('' if n % 8 == 0 else '~' + PHASES[n % 8])
        for n, phase in enumerate(PHASES):
            out[name(n)] = (f'{title}, {phase.lower()}', [dict(k, phase=phase, page=name(n + 1)) if k is PHASE else k['by'].get(phase) if k['kind'] == 'now' else k for k in keys])
    return out
