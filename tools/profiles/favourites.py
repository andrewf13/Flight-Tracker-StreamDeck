"""The two aircraft with pages laid out by hand, and the home page of the Flight profile."""
from keys import *
from pages import *
from now import add

GYRO = T('GYRO', 'HEADING_GYRO_SET', icon='heading')
DOOR = T('DOOR', 'TOGGLE_AIRCRAFT_EXIT', 'EXIT OPEN:0', icon='door')
REFUEL = T('REFUEL', 'REQUEST_FUEL_KEY', icon='fuel')
ALT_STATIC = T('ALT STAT', 'TOGGLE_ALTERNATE_STATIC', 'ALTERNATE STATIC SOURCE OPEN', icon='static')
SYS = lambda i: F('SYSTEMS', 'settings', i + '_systems')


def c152(i='c152', label='C152', back='', ap=True):
    top = BACK(back) if back else F('FLIGHT', 'speed', i + '_flight')
    pages = {
        i: (label, [top, F('AUTOPILOT', 'ap', i + '_ap') if ap else HORIZON, F('LIGHTS', 'light', i + '_lights'), F('RADIOS', 'radio', i + '_radios'), F('ENGINE', 'engine', i + '_engine'),
            *FLAPS, T('CARB', 'ANTI_ICE_TOGGLE_ENG1', 'GENERAL ENG ANTI ICE POSITION:1', icon='carbheat', on=True), PARK,
            None, FUEL(13, '12:red,24:yellow,64:green', 1, 11.2, 9.4), *TRIM, SYS(i)]),
        i + '_lights': (label + ' Lights', [BACK(label), L('BEACON', 'TOGGLE_BEACON_LIGHTS', 'LIGHT BEACON', True), L('NAV', 'TOGGLE_NAV_LIGHTS', 'LIGHT NAV', True), L('STROBE', 'STROBES_TOGGLE', 'LIGHT STROBE'), PITOT,
            L('TAXI', 'TOGGLE_TAXI_LIGHTS', 'LIGHT TAXI', True), L('LANDING', 'LANDING_LIGHTS_TOGGLE', 'LIGHT LANDING'), L('PANEL', 'PANEL_LIGHTS_TOGGLE', 'LIGHT PANEL'), L('CABIN', 'TOGGLE_CABIN_LIGHTS', 'LIGHT CABIN')]),
        i + '_radios': (label + ' Radios', radios(label)),
        i + '_engine': (label + ' Engine', [BACK(label), T('BATT', 'TOGGLE_MASTER_BATTERY', 'ELECTRICAL MASTER BATTERY', on=True), T('ALT', 'TOGGLE_ALTERNATOR1', 'GENERAL ENG MASTER ALTERNATOR:1', on=True),
            L('BEACON', 'TOGGLE_BEACON_LIGHTS', 'LIGHT BEACON', True), G('RPM', 'GENERAL ENG RPM:1', 0, 2550, demo=2310),
            T('OFF', 'MAGNETO1_OFF', icon='off'), T('RIGHT', 'MAGNETO1_RIGHT', 'RECIP ENG RIGHT MAGNETO:1', on=True), T('LEFT', 'MAGNETO1_LEFT', 'RECIP ENG LEFT MAGNETO:1', on=True),
            T('BOTH', 'MAGNETO1_BOTH'), T('START', 'MAGNETO1_START', 'GENERAL ENG STARTER:1', icon='starter'),
            T('MIX', 'MIXTURE_DECR', hold=True, icon='minus'), T('MIX', 'MIXTURE_RICH', disp='GENERAL ENG MIXTURE LEVER POSITION:1', prec=0, demo='100'), T('MIX', 'MIXTURE_INCR', hold=True, icon='plus'),
            G('OIL P', 'ENG OIL PRESSURE:1', 0, 115, demo=72), G('OIL °C', 'ENG OIL TEMPERATURE:1', 0, 118, demo=84)]),
        i + '_systems': (label + ' Systems', [BACK(label), T('FUEL ON', 'TOGGLE_FUEL_VALVE_ENG1', 'GENERAL ENG FUEL VALVE:1', icon='fuel', on=True), T('PRIMER', 'TOGGLE_PRIMER', icon='fuelpump'), GYRO, ALT_STATIC,
            PITOT, T('GPH', disp='ENG FUEL FLOW GPH:1', prec=1, icon='fuel', demo='5.6'), T('DME', disp='NAV DME:1', prec=1, icon='nav', demo='12.4'), T('DENS ALT', disp='DENSITY ALTITUDE', prec=0, icon='altitude', demo='3150'), READ['OAT'],
            T('TRIM', disp='ELEVATOR TRIM PCT', prec=0, icon='trim', demo='4'), READ['G'], T('STALL', fb='STALL WARNING', icon='warning'), DOOR, REFUEL])}
    if ap: pages[i + '_ap'] = (label + ' Autopilot', autopilot(label))
    if not back: pages[i + '_flight'], pages[i + '_runway'] = (label + ' Flight', flight(label, i)), (label + ' Runway', runway('FLIGHT', pages[i][1][8]))
    # Its autopilot is an extra, so the NOW page keeps to what the real one has
    return add(pages, i, label, 10, use_ap=False)


def tbm(back=''):
    top = BACK(back) if back else F('FLIGHT', 'speed', 'tbm_flight')
    itt = G('ITT', 'TURB ENG ITT:1', 0, 840, demo=742)
    trq = G('TRQ', 'TURB ENG MAX TORQUE PERCENT:1', 0, 100, demo=88)
    fuel = FUEL(150, '6:red,10:yellow,84:green', 0, 121, 118)
    tank = lambda h, ev, n, on=False: T(h, ev, f'FUEL TANK SELECTOR:1=={n}', icon='fuel', on=on)
    pages = {
        'tbm': ('TBM 930', [top, F('AUTOPILOT', 'ap', 'tbm_ap'), F('LIGHTS', 'light', 'tbm_lights'), F('RADIOS', 'radio', 'tbm_radios'), F('ENGINE', 'propeller', 'tbm_engine'),
            *FLAPS, T('GEAR', 'GEAR_TOGGLE', 'GEAR HANDLE POSITION'), F('ICE', 'deice', 'tbm_ice'),
            None, fuel, T('YD', 'YAW_DAMPER_TOGGLE', 'AUTOPILOT YAW DAMPER', on=True), PARK, SYS('tbm')]),
        'tbm_ap': ('TBM Autopilot', autopilot('TBM 930')),
        'tbm_lights': ('TBM Lights', [BACK('TBM 930'), L('NAV', 'TOGGLE_NAV_LIGHTS', 'LIGHT NAV', True), L('STROBE', 'STROBES_TOGGLE', 'LIGHT STROBE', True), L('ICE LT', 'TOGGLE_WING_LIGHTS', 'LIGHT WING'), None,
            L('TAXI', 'TOGGLE_TAXI_LIGHTS', 'LIGHT TAXI'), L('LANDING', 'LANDING_LIGHTS_TOGGLE', 'LIGHT LANDING', True), L('PANEL', 'PANEL_LIGHTS_TOGGLE', 'LIGHT PANEL'), L('CABIN', 'TOGGLE_CABIN_LIGHTS', 'LIGHT CABIN')]),
        'tbm_radios': ('TBM Radios', radios('TBM 930')),
        'tbm_engine': ('TBM Engine', [BACK('TBM 930'), T('BATT', 'TOGGLE_MASTER_BATTERY', 'ELECTRICAL MASTER BATTERY', on=True), T('GEN', 'TOGGLE_ALTERNATOR1', 'GENERAL ENG GENERATOR SWITCH:1', on=True),
            T('PUMP', 'TOGGLE_ELECT_FUEL_PUMP1', 'GENERAL ENG FUEL PUMP SWITCH:1'), T('START', 'TOGGLE_STARTER1', 'GENERAL ENG STARTER:1'),
            trq, itt, G('NG', 'TURB ENG CORRECTED N1:1', 0, 104, 1, demo=98.4), G('NP', 'PROP RPM:1', 0, 2000, demo=1998), G('GPH', 'ENG FUEL FLOW GPH:1', 0, 100, demo=57),
            tank('TANK L', 'FUEL_SELECTOR_LEFT', 2, True), fuel, tank('TANK R', 'FUEL_SELECTOR_RIGHT', 3), G('OIL P', 'ENG OIL PRESSURE:1', 0, 135, demo=118), G('OIL °C', 'ENG OIL TEMPERATURE:1', 0, 110, demo=82)]),
        'tbm_ice': ('TBM Ice', [BACK('TBM 930'), T('INERT', 'ANTI_ICE_TOGGLE_ENG1', 'GENERAL ENG ANTI ICE POSITION:1', icon='inertsep', on=True), T('PROP', 'TOGGLE_PROPELLER_DEICE', 'PROP DEICE SWITCH:1', icon='propeller'),
            T('BOOTS', 'TOGGLE_STRUCTURAL_DEICE', 'STRUCTURAL DEICE SWITCH'), T('WSHLD', 'WINDSHIELD_DEICE_TOGGLE', 'WINDSHIELD DEICE SWITCH'),
            PITOT, L('ICE LT', 'TOGGLE_WING_LIGHTS', 'LIGHT WING'), READ['OAT'], T('ICE %', disp='STRUCTURAL ICE PCT', prec=0, icon='deice', demo='0')]),
        'tbm_systems': ('TBM Systems', [BACK('TBM 930'), T('WARN', 'MASTER_WARNING_ACKNOWLEDGE', 'MASTER WARNING ACTIVE', icon='warning'), T('CAUTION', 'MASTER_CAUTION_ACKNOWLEDGE', 'MASTER CAUTION ACTIVE', icon='caution'),
            T('IGN', 'TURBINE_IGNITION_SWITCH_TOGGLE', 'TURB ENG IGNITION SWITCH EX1:1', icon='ignition'), T('BELTS', 'CABIN_SEATBELTS_ALERT_SWITCH_TOGGLE', 'CABIN SEATBELTS ALERT SWITCH', icon='seatbelt', on=True),
            T('CAB ALT', disp='PRESSURIZATION CABIN ALTITUDE', prec=0, icon='altitude', demo='6200'), T('DIFF', disp='PRESSURIZATION PRESSURE DIFFERENTIAL', unit='psi', prec=1, icon='engine', demo='5.4'), T('DUMP', 'PRESSURIZATION_PRESSURE_DUMP_SWITCH', 'PRESSURIZATION DUMP SWITCH', icon='wind'),
            T('LVL', 'AP_WING_LEVELER', 'AUTOPILOT WING LEVELER', icon='level'), T('BANK', 'AP_MAX_BANK_INC', icon='heading'),
            T('TO/GA', 'AUTO_THROTTLE_TO_GA', icon='flc'), T('VNAV', 'L:XMLVAR_VNAVButtonValue', 'L:XMLVAR_VNAVButtonValue', icon='vnav'), T('DME', disp='NAV DME:1', prec=1, icon='nav', demo='42.6'), DOOR, REFUEL])}
    if not back: pages['tbm_flight'], pages['tbm_runway'] = ('TBM Flight', flight('TBM 930', 'tbm')), ('TBM Runway', runway('FLIGHT'))
    return add(pages, 'tbm', 'TBM 930', 10)


def home(folders): return [
    *folders, F('RADIOS', 'radio', 'radios'), *[F(h, c, 'home_' + p) for h, c, p in (('PREFLIGHT', 'walk', 'preflight'), ('CAMERA', 'camera', 'camera'), ('EXTRAS', 'settings', 'extras'))],
    F('RUNWAY', 'landing', 'runway'), T('PAUSE', 'PAUSE_TOGGLE'), HORIZON, WIND, READ['IAS'], READ['ALT'], REPORT]
