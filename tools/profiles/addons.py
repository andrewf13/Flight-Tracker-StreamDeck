"""Pages for add-on aircraft that have switches of their own. Each function returns the pages of one aircraft.
Where the names come from: FlyByWire's documentation, the makers' manuals for the F-35 and Concorde, and the switch lists
that owners of the Fenix, PMDG, Headwind and SC Designs aircraft publish on hubhop.mobiflight.com."""
from keys import *
from pages import AT, GEAR, FLAPS, FLAPS_KEY, LANDING, N1, PARK, READ, dial, flight, gauges, ground, lights, panel, radios, runway, switch as s

NOSE_KEY = T('NOSE', 'FLAPS_INCR', disp='FLAPS HANDLE INDEX', prec=0, icon='trimdown', demo='2', holdev='FLAPS_DECR')
SPOILER = T('SPOILER', 'SPOILERS_ARM_TOGGLE', 'SPOILERS ARMED', icon='spoiler')
BELTS = T('BELTS', 'CABIN_SEATBELTS_ALERT_SWITCH_TOGGLE', 'CABIN SEATBELTS ALERT SWITCH', icon='seatbelt', on=True)


def airliner(i, name, back, *, ap, modes, lights, engine, systems, last, engines=2, flaps=FLAPS, flaps_key=FLAPS_KEY, park=PARK, **more):
    """The pages every airliner has. `last` is the middle of the first page's bottom row; `more` is any other page."""
    page = lambda title, keys: (f'{name} {title}', keys)
    return {
        i: (name, [BACK(back), F('AUTOPILOT', 'ap', i + '_ap'), F('LIGHTS', 'light', i + '_lights'), F('RADIOS', 'radio', i + '_radios'), F('ENGINE', 'engine', i + '_engine'),
            *flaps, GEAR, park, N1(1), N1(engines), *last, F('SYSTEMS', 'settings', i + '_systems')]),
        i + '_ap': page('Autopilot', panel(name, *ap)), i + '_modes': page('Modes', [BACK('AUTOPILOT'), *modes]),
        i + '_lights': page('Lights', [BACK(name), *lights]), i + '_radios': page('Radios', radios(name)),
        i + '_engine': page('Engine', [BACK(name), *engine]), i + '_gauges': page('Gauges', gauges('ENGINE', 'jet', engines)),
        i + '_systems': page('Systems', [BACK(name), F('FLIGHT', 'speed', i + '_flight'), F('GROUND', 'pushback', i + '_ground'), *systems]),
        i + '_flight': page('Flight', flight('SYSTEMS', i)), i + '_runway': page('Runway', runway('FLIGHT', GEAR, flaps_key)), i + '_ground': page('Ground', ground('SYSTEMS')),
        **{f'{i}_{k}': page(title, [BACK(up), *keys]) for k, (title, up, keys) in more.items()}}


# ---- FlyByWire A32NX, and the Headwind A330-900neo that is built from it ------------------------------------------------
def a32nx(i, name, back):
    o = lambda h, n, icon, **k: s(h, 'A32NX_OVHD_' + n, icon, **k)
    fcu, lit = lambda n: 'A32NX.FCU_' + n, lambda n: f'L:A32NX_FCU_{n}_LIGHT_ON'
    knob = lambda h, n, v, icon, demo: dial(h, fcu(n + '_DEC'), fcu(n + '_INC'), f'L:A32NX_FCU_AFS_DISPLAY_{v}_VALUE', fcu(n + '_PUSH'), fcu(n + '_PULL'), icon, demo)
    brake = lambda h, n, level: T(h, 'A32NX.AUTOBRAKE_BUTTON_' + n, f'L:A32NX_AUTOBRAKES_ARMED_MODE=={level}', icon='brake', on=n == 'MED')
    show = lambda h, n, icon: T(h, f'L:A32NX_ECAM_SD_CURRENT_PAGE_INDEX=-1,{n}', f'L:A32NX_ECAM_SD_CURRENT_PAGE_INDEX=={n}', icon=icon)
    push = lambda h, n, icon: T(h, f'L:A32NX_BTN_{n}!', icon=icon)
    return airliner(i, name, back,
        ap=[T('AP1', fcu('AP_1_PUSH'), lit('AP_1'), icon='ap', on=True), F('MODES', 'settings', i + '_modes'),
            knob('SPD', 'SPD', 'SPD_MACH', 'speed', '250'), knob('HDG', 'HDG', 'HDG_TRK', 'heading', '275'), knob('ALT', 'ALT', 'ALT', 'altitude', '35000'), knob('VS', 'VS', 'VS_FPA', 'vs', '1800')],
        modes=[T('A/THR', fcu('ATHR_PUSH'), lit('ATHR'), icon='speed', on=True), T('AP2', fcu('AP_2_PUSH'), lit('AP_2'), icon='ap'), T('LOC', fcu('LOC_PUSH'), lit('LOC'), icon='nav', on=True), T('APPR', fcu('APPR_PUSH'), lit('APPR'), icon='approach'),
            T('FD', fcu('EFIS_L_FD_PUSH'), 'L:A32NX_FCU_EFIS_L_FD_LIGHT_ON', icon='fd', on=True), T('LS', fcu('EFIS_L_LS_PUSH'), 'L:A32NX_FCU_EFIS_L_LS_LIGHT_ON', icon='landing'), T('EXPED', fcu('EXPED_PUSH'), lit('EXPED'), icon='flc'),
            T('STEP', fcu('ALT_INCREMENT_TOGGLE'), 'L:A32NX_FCU_ALT_INCREMENT_1000', icon='altitude'), T('HDG TRK', fcu('TRK_FPA_TOGGLE_PUSH'), 'L:A32NX_FCU_AFS_DISPLAY_TRK_FPA_MODE', icon='heading'),
            T('SPD MACH', fcu('SPD_MACH_TOGGLE_PUSH'), 'L:A32NX_FCU_AFS_DISPLAY_MACH_MODE', icon='speed'), T('METRIC', fcu('METRIC_ALT_TOGGLE_PUSH'), icon='altitude'),
            T('BARO', fcu('EFIS_L_BARO_PUSH'), disp='L:A32NX_FCU_EFIS_L_DISPLAY_BARO_VALUE', prec=0, holdev=fcu('EFIS_L_BARO_PULL'), icon='baro', demo='1013'), T('AP OFF', fcu('AP_DISCONNECT_PUSH'), icon='off'), T('A/T OFF', fcu('ATHR_DISCONNECT_PUSH'), icon='off')],
        lights=lights('', 'logo wing')[1:] + [BELTS],
        engine=[o('BATT 1', 'ELEC_BAT_1_PB_IS_AUTO', 'battery', on=True), o('BATT 2', 'ELEC_BAT_2_PB_IS_AUTO', 'battery', on=True), o('EXT PWR', 'ELEC_EXT_PWR_PB_IS_ON', 'alternator'), o('APU', 'APU_MASTER_SW_PB_IS_ON', 'engine', on=True),
            T('APU ST', 'L:A32NX_OVHD_APU_START_PB_IS_ON=1', 'L:A32NX_OVHD_APU_START_PB_IS_AVAILABLE', icon='starter', on=True), o('APU BLD', 'PNEU_APU_BLEED_PB_IS_ON', 'wind', on=True), F('GAUGES', 'speed', i + '_gauges'), F('ECAM', 'panel', i + '_ecam')],
        last=[SPOILER, brake('AUTOBRK', 'MED', 2)],
        systems=[T('WARN', 'L:A32NX_MASTER_WARNING=0', 'L:A32NX_MASTER_WARNING', icon='warning'), T('CAUTION', 'L:PUSH_AUTOPILOT_MASTERCAUT_L!', 'L:A32NX_MASTER_CAUTION', icon='caution'),
            *[o(f'IRS {n}', f'ADIRS_IR_{n}_MODE_SELECTOR_KNOB', 'gps', cycle='0,1', on=True) for n in (1, 2, 3)], brake('BRK LO', 'LO', 1), brake('BRK MAX', 'MAX', 3),
            T('ICE 1', 'ANTI_ICE_TOGGLE_ENG1', 'ENG ANTI ICE:1', icon='deice'), T('ICE 2', 'ANTI_ICE_TOGGLE_ENG2', 'ENG ANTI ICE:2', icon='deice'), T('WING ICE', 'TOGGLE_STRUCTURAL_DEICE', 'STRUCTURAL DEICE SWITCH', icon='deice'), s('PROBE', 'A32NX_MAN_PITOT_HEAT', 'pitot'),
            s('BRK FAN', 'A32NX_BRAKE_FAN_BTN_PRESSED', 'brake')],
        ecam=('ECAM', 'ENGINE', [push('TO CFG', 'TOCONFIG', 'settings'), push('CLR', 'CLR', 'off'), push('RCL', 'RCL', 'back'), show('ENG', 0, 'engine'), show('BLEED', 1, 'wind'), show('PRESS', 2, 'altitude'), show('ELEC', 3, 'battery'),
            show('HYD', 4, 'oil'), show('FUEL', 5, 'fuel'), show('APU', 6, 'starter'), show('DOOR', 8, 'door'), show('WHEEL', 9, 'gear'), show('F/CTL', 10, 'flaps'), show('STATUS', 11, 'panel')]))


# ---- Fenix A319, A320 and A321 -----------------------------------------------------------------------------------------
def fenix(i, name, back):
    fcu = lambda h, n, icon, lamp='', on=False: T(h, f'L:S_FCU_{n}++', f'L:I_FCU_{lamp or n}', icon=icon, on=on)  # these buttons count every press and release
    knob = lambda h, n, pull, icon, demo: dial(h, f'L:E_FCU_{n}-1', f'L:E_FCU_{n}+1', f'L:N_FCU_{n}', f'L:S_FCU_{pull}-1', f'L:S_FCU_{pull}+1', icon, demo)
    o = lambda h, n, icon, **k: s(h, 'S_OH_' + n, icon, **k)
    brake = lambda h, n, **k: T(h, f'L:S_MIP_AUTOBRAKE_{n}!', f'L:I_MIP_AUTOBRAKE_{n}_L', icon='brake', **k)
    pump = lambda h, n: o(h, 'FUEL_' + n, 'fuelpump', on=True)
    lever = [T('FLAPS', 'L:S_FC_FLAPS-1', icon='flapsup'), T('FLAPS', disp='L:S_FC_FLAPS', prec=0, icon='flaps', demo='1'), T('FLAPS', 'L:S_FC_FLAPS+1', icon='flapsdown')]
    return airliner(i, name, back, flaps=lever, park=s('PARK', 'S_MIP_PARKING_BRAKE', 'brake', on=True),
        flaps_key=T('FLAPS', 'L:S_FC_FLAPS+1', disp='L:S_FC_FLAPS', prec=0, icon='flaps', demo='3', holdev='L:S_FC_FLAPS-1'),
        ap=[fcu('AP1', 'AP1', 'ap', on=True), F('MODES', 'settings', i + '_modes'), knob('SPD', 'SPEED', 'SPEED', 'speed', '250'), knob('HDG', 'HEADING', 'HEADING', 'heading', '275'),
            knob('ALT', 'ALTITUDE', 'ALTITUDE', 'altitude', '35000'), knob('VS', 'VS', 'VERTICAL_SPEED', 'vs', '1800')],
        modes=[fcu('A/THR', 'ATHR', 'speed', on=True), fcu('AP2', 'AP2', 'ap'), fcu('LOC', 'LOC', 'nav', on=True), fcu('APPR', 'APPR', 'approach'),
            T('FD', 'L:S_FCU_EFIS1_FD!', 'L:I_FCU_EFIS1_FD', icon='fd', on=True), T('LS', 'L:S_FCU_EFIS1_LS!', 'L:I_FCU_EFIS1_LS', icon='landing'), fcu('EXPED', 'EXPED', 'flc'), s('STEP', 'S_FCU_ALTITUDE_SCALE', 'altitude'),
            fcu('HDG TRK', 'HDGVS_TRKFPA', 'heading', 'TRACK_FPA_MODE'), fcu('SPD MACH', 'SPD_MACH', 'speed', 'MACH_MODE'), T('METRIC', 'L:S_FCU_METRIC_ALT++', icon='altitude')],
        lights=[o('BEACON', 'EXT_LT_BEACON', 'beacon', on=True), o('NAV', 'EXT_LT_NAV_LOGO', 'navlight', cycle='0,1,2', on=True), o('STROBE', 'EXT_LT_STROBE', 'strobe', cycle='0,1,2'), o('WING', 'EXT_LT_WING', 'wing'),
            o('NOSE', 'EXT_LT_NOSE', 'taxi', cycle='0,1,2', on=True), T('LANDING', 'L:S_OH_EXT_LT_LANDING_BOTH=0,2', 'L:S_OH_EXT_LT_LANDING_BOTH==2', icon='landing'), o('TURNOFF', 'EXT_LT_RWY_TURNOFF', 'taxi'), o('DOME', 'INT_LT_DOME', 'cabin', cycle='0,1,2'), o('SMOKING', 'SIGNS_NO_SMOKING', 'cabin')],
        engine=[o('BATT 1', 'ELEC_BAT1', 'battery', on=True), o('BATT 2', 'ELEC_BAT2', 'battery', on=True), T('EXT PWR', 'L:S_OH_ELEC_EXT_PWR+1', 'L:I_OH_ELEC_EXT_PWR_L', icon='alternator'), F('PUMPS', 'fuelpump', i + '_pumps'),
            T('APU', 'L:S_OH_ELEC_APU_MASTER+1', 'L:I_OH_ELEC_APU_MASTER_L', icon='engine', on=True), T('APU ST', 'L:S_OH_ELEC_APU_START++', 'L:I_OH_ELEC_APU_START_L', icon='starter', on=True), o('APU BLD', 'PNEUMATIC_APU_BLEED', 'wind', on=True),
            T('MODE', 'L:S_ENG_MODE=1,2', 'L:S_ENG_MODE==2', icon='ignition'), s('ENG 1', 'S_ENG_MASTER_1', 'engine', on=True), s('ENG 2', 'S_ENG_MASTER_2', 'engine', on=True), o('PACK 1', 'PNEUMATIC_PACK_1', 'wind', on=True), o('PACK 2', 'PNEUMATIC_PACK_2', 'wind', on=True), F('GAUGES', 'speed', i + '_gauges')],
        last=[brake('BRK MAX', 'MAX'), brake('AUTOBRK', 'MED', on=True)],
        systems=[T('WARN', 'L:S_MIP_MASTER_WARNING_CAPT!', 'L:I_MIP_MASTER_WARNING_CAPT', icon='warning'), T('CAUTION', 'L:S_MIP_MASTER_CAUTION_CAPT!', 'L:I_MIP_MASTER_CAUTION_CAPT', icon='caution'),
            *[o(f'IRS {n}', f'NAV_IR{n}_MODE', 'gps', cycle='0,1', on=True) for n in (1, 2, 3)], brake('BRK LO', 'LO'), s('BRK FAN', 'S_MIP_BRAKE_FAN', 'brake'),
            o('ICE 1', 'PNEUMATIC_ENG1_ANTI_ICE', 'deice'), o('ICE 2', 'PNEUMATIC_ENG2_ANTI_ICE', 'deice'), o('WING ICE', 'PNEUMATIC_WING_ANTI_ICE', 'deice'), o('PROBE', 'PROBE_HEAT', 'pitot'), T('CLR', 'L:S_ECAM_CLR_LEFT!', 'L:I_ECAM_CLR_LEFT', icon='off')],
        pumps=('Fuel pumps', 'ENGINE', [pump('L 1', 'LEFT_1'), pump('L 2', 'LEFT_2'), pump('R 1', 'RIGHT_1'), pump('R 2', 'RIGHT_2'), None, pump('CTR 1', 'CENTER_1'), pump('CTR 2', 'CENTER_2'), o('XFEED', 'FUEL_XFEED', 'fuel')]))


# ---- PMDG: one event for every switch, and a number that says which switch and which mouse button ----------------------------
def click(header, number, lit='', icon='', on=False, hold='', **k): return T(header, 'ROTOR_BRAKE', lit, icon=icon, data=str(number), on=on, holdev='ROTOR_BRAKE' if hold else '', holddata=str(hold), **k)


def wheel(header, less, more, value, icon, demo, push='', lit=''):
    turn = lambda number, icon: T(header, 'ROTOR_BRAKE', hold=True, icon=icon, data=str(number))
    middle = click(header, push, lit, icon, bool(lit), disp=value, prec=0, demo=demo) if push else T(header, disp=value, prec=0, icon=icon, demo=demo)
    return [turn(more, 'plus'), middle, turn(less, 'minus')]


def pmdg737(i, name, back):
    at = lambda n: f'L:switch_{n}_73X'
    k = lambda h, n, icon, **o: click(h, n * 100 + 1, at(f'{n:02}'), icon, **o)
    mcp = lambda h, n, lamp, icon, **o: click(h, n, 'L:ngx_MCP_' + lamp, icon, **o)
    return airliner(i, name, back,
        ap=[mcp('CMD A', 40201, 'CMDA', 'ap', on=True), F('MODES', 'settings', i + '_modes'), wheel('SPD', 38408, 38407, 'L:ngx_SPDwindow', 'speed', '250', 38201, 'L:ngx_MCP_Speed'), wheel('HDG', 39008, 39007, 'L:ngx_HDGwindow', 'heading', '275', 39201, 'L:ngx_MCP_HdgSel'),
            wheel('ALT', 40008, 40007, 'L:ngx_ALTwindow', 'altitude', '35000', 88501), wheel('VS', 40107, 40108, 'L:ngx_VSwindow', 'vs', '1800', 39501, at(3951))],
        modes=[mcp('A/T ARM', 38001, 'ATArm', 'speed', on=True), mcp('CMD B', 40301, 'CMDB', 'ap'), mcp('LNAV', 39701, 'LNav', 'nav', on=True), mcp('VNAV', 38601, 'VNav', 'vnav', on=True), mcp('LVL CHG', 39101, 'LvlChg', 'flc'), mcp('LOC', 39601, 'VORLock', 'nav'), mcp('APP', 39301, 'App', 'approach'),
            mcp('ALT HOLD', 39401, 'AltHold', 'level'), mcp('N1', 38101, 'N1', 'engine'), mcp('FD', 37801, 'FDLeft', 'fd', on=True), click('TO/GA', 68401, icon='flc'), click('C/O', 38301, icon='speed'), click('SPD INTV', 38701, icon='speed'), click('AP OFF', 100401, icon='off')],
        lights=[k('BEACON', 124, 'beacon', on=True), click('NAV', 12301, at(123) + '!=50', 'navlight', on=True, hold=12302), click('STROBE', 12302, at(123) + '==0', 'strobe', hold=12301), k('LOGO', 122, 'logo'), click('LANDING', 11001, at(111) + '==100', 'landing', hold=11002),
            k('FIXED L', 113, 'landing', on=True), k('FIXED R', 114, 'landing', on=True), k('TAXI', 117, 'taxi', on=True), k('TURN L', 115, 'taxi'), k('TURN R', 116, 'taxi'), k('WING', 125, 'wing'), k('WHEEL', 126, 'gear'), k('SMOKING', 103, 'cabin')],
        engine=[k('BATT', 1, 'battery', on=True), click('APU', 11802, at(118), 'starter', on=True, hold=11801), k('APU BLD', 211, 'wind', on=True), F('GAUGES', 'speed', i + '_gauges'),
            click('START 1', 11908, at(119) + '==0', 'starter', hold=11907), click('START 2', 12108, at(121) + '==0', 'starter', hold=12107), click('ENG 1', 68801, at(688) + '==0', 'engine', on=True), click('ENG 2', 68901, at(689) + '==0', 'engine', on=True), k('BLEED 1', 210, 'wind', on=True),
            click('GEN 1', 2702, icon='alternator', hold=2701), click('GEN 2', 3002, icon='alternator', hold=3001), click('APU G 1', 2802, icon='alternator', hold=2801), click('APU G 2', 2902, icon='alternator', hold=2901), k('BLEED 2', 212, 'wind', on=True)],
        last=[SPOILER, click('AUTOBRK', 46007, at(460) + '!=10', 'brake', on=True, hold=46008)],
        systems=[F('ICE', 'deice', i + '_ice'), click('CAUTION', 34801, at(3481), 'caution'), k('HYD E1', 165, 'oil', on=True), k('HYD E2', 166, 'oil', on=True), k('HYD EL1', 168, 'oil', on=True), k('HYD EL2', 167, 'oil', on=True), k('BUS', 18, 'alternator', on=True),
            click('HORN', 71301, icon='gear'), k('HUD', 979, 'panel')],
        ice=('Ice', 'SYSTEMS', [k('ENG 1', 157, 'deice', on=True), k('ENG 2', 158, 'deice', on=True), k('WING', 156, 'deice'), READ['OAT'], k('PROBE A', 140, 'pitot', on=True), k('PROBE B', 141, 'pitot', on=True), *[k(f'WINDOW {n}', sw, 'deice', on=True) for n, sw in enumerate((135, 136, 138, 139), 1)]]))


def pmdg777(i, name, back):
    at = lambda n: f'L:switch_{n}_a'
    k = lambda h, n, icon, lamp=None, **o: click(h, n * 100 + 1, at(lamp or f'{n:02}'), icon, **o)
    ice = lambda h, n: click(h, n * 100 + 7, at(n) + '==100', 'deice', hold=n * 100 + 8)
    return airliner(i, name, back, park=click('PARK', 51501, at(515), 'brake', on=True),
        ap=[k('AP', 203, 'ap', 2031, on=True), F('MODES', 'settings', i + '_modes'), wheel('SPD', 21008, 21007, 'L:ngx_SPDwindow', 'speed', '250', 210001), wheel('HDG', 218008, 218007, 'L:ngx_HDGwindow', 'heading', '275', 21801),
            wheel('ALT', 225008, 225007, 'L:ngx_ALTwindow', 'altitude', '35000', 225101), wheel('VS', 22207, 22208, 'L:ngx_VSwindow', 'vs', '1800', 22301, at(2231))],
        modes=[k('A/T ARM', 204, 'speed', on=True), k('A/T ARM R', 205, 'speed', on=True), k('LNAV', 211, 'nav', 2111, on=True), k('VNAV', 212, 'vnav', 2121, on=True), k('FLCH', 213, 'flc', 2131), k('LOC', 227, 'nav', 2271), k('APP', 228, 'approach', 2281),
            k('ALT HOLD', 226, 'level', 2261), k('HDG HOLD', 219, 'heading', 2191), k('FD', 202, 'fd', on=True), k('A/T', 207, 'speed', 2071), click('CLB CON', 20601, icon='flc'), click('IAS MACH', 20801, icon='speed'), click('AP OFF', 21401, icon='off')],
        lights=[k('BEACON', 114, 'beacon', on=True), k('NAV', 115, 'navlight', on=True), k('STROBE', 122, 'strobe'), k('LOGO', 116, 'logo'), click('LANDING', 234101, at(22), 'landing'), k('LDG NOSE', 23, 'landing'), k('TAXI', 121, 'taxi', on=True), k('TURN L', 119, 'taxi'), k('TURN R', 120, 'taxi'), k('WING', 117, 'wing')],
        engine=[k('BATT', 1, 'battery', on=True), click('APU', 307, at('03'), 'starter', on=True, hold=308), k('APU GEN', 2, 'alternator', on=True), F('GAUGES', 'speed', i + '_gauges'), k('AUTOST', 96, 'settings', on=True), k('START L', 94, 'starter'), k('START R', 95, 'starter'),
            click('ENG L', 52001, icon='engine'), click('ENG R', 52101, icon='engine'), k('GEN L', 9, 'alternator', on=True), k('BUS L', 5, 'alternator', on=True), k('APU BLD', 131, 'wind', on=True), k('ADIRU', 59, 'gps', on=True), F('PUMPS', 'fuelpump', i + '_pumps')],
        last=[SPOILER, click('AUTOBRK', 29207, at(292) + '!=10', 'brake', on=True, hold=29208)],
        systems=[T('WARN', fb=at(1772), icon='warning'), T('CAUTION', fb=at(1771), icon='caution'), ice('ICE L', 112), ice('ICE R', 113), ice('WING ICE', 111), k('HYD C1', 40, 'oil', on=True), *[k(f'WINDOW {n}', 44 + n, 'deice', on=True) for n in (1, 2, 3, 4)]],
        pumps=('Fuel pumps', 'ENGINE', [*[k(h, n, 'fuelpump', on=True) for h, n in (('L FWD', 103), ('L AFT', 104), ('R FWD', 105), ('R AFT', 106))], None, k('CTR L', 109, 'fuelpump', on=True), k('CTR R', 110, 'fuelpump', on=True)]))


# ---- DC Designs Concorde: the flap lever moves the nose and visor -----------------------------------------------------------
def concorde(i, name, back):
    knob = lambda h, n, by, icon, demo, *press: dial(h, f'L:{n}_AP_VALUE-{by}', f'L:{n}_AP_VALUE+{by}', f'L:{n}_AP_VALUE', *press, icon=icon, demo=demo)
    hold = lambda h, event, var, icon, **k: T(h, event, 'AUTOPILOT ' + var, icon=icon, **k)
    each = lambda h, event, var, icon, on=False: [T(f'{h} {n}', event % n, var % n, icon=icon, on=on) for n in (1, 2, 3, 4)]
    return airliner(i, name, back, engines=4, flaps=[T('NOSE', 'FLAPS_DECR', icon='trimup'), T('NOSE', disp='FLAPS HANDLE INDEX', prec=0, icon='flaps', demo='2'), T('NOSE', 'FLAPS_INCR', icon='trimdown')], flaps_key=NOSE_KEY,
        ap=[T('AP', 'AP_MASTER', 'AUTOPILOT MASTER', icon='ap', on=True), F('MODES', 'settings', i + '_modes'), knob('IAS', 'IAS', 1, 'speed', '400'), knob('HDG', 'HDG', 1, 'heading', '275', 'AP_HDG_HOLD'), knob('ALT', 'ALT', 100, 'altitude', '55000', 'AP_ALT_HOLD'),
            dial('VS', 'AP_VS_VAR_DEC', 'AP_VS_VAR_INC', 'AUTOPILOT VERTICAL HOLD VAR', 'AP_VS_HOLD', icon='vs', demo='1800', lit='AUTOPILOT VERTICAL HOLD')],
        modes=[hold('A/THR 1', 'AUTO_THROTTLE_ARM', 'THROTTLE ARM:1', 'speed', data='1', on=True), hold('A/THR 2', 'AUTO_THROTTLE_ARM', 'THROTTLE ARM:2', 'speed', data='2'), hold('INS', 'AP_NAV1_HOLD', 'NAV1 LOCK', 'nav', on=True), hold('VOR LOC', 'AP_LOC_HOLD', 'APPROACH HOLD', 'nav'),
            hold('GLIDE', 'AP_APR_HOLD', 'GLIDESLOPE HOLD', 'approach'), hold('HDG HOLD', 'AP_HDG_HOLD', 'HEADING LOCK', 'heading'), hold('ALT HOLD', 'AP_ALT_HOLD', 'ALTITUDE LOCK', 'level'), hold('TURB', 'AP_WING_LEVELER', 'WING LEVELER', 'yaw'), T('MACH', disp='AIRSPEED MACH', prec=2, icon='speed', demo='2.02'),
            hold('FD', 'TOGGLE_FLIGHT_DIRECTOR', 'FLIGHT DIRECTOR ACTIVE:1', 'fd', data='1', on=True), T('GO ARND', 'AUTO_THROTTLE_TO_GA', icon='flc'), hold('BACK CRS', 'AP_BC_HOLD', 'BACKCOURSE HOLD', 'approach'), T('INS RAD', 'L:GPS_DRIVES_NAV', 'GPS DRIVES NAV1', icon='gps', on=True), T('AP OFF', 'AUTOPILOT_OFF', icon='off')],
        lights=lights('', 'logo wing')[1:],
        engine=[T('BATT', 'TOGGLE_MASTER_BATTERY', 'ELECTRICAL MASTER BATTERY', icon='battery', on=True), T('EXT PWR', 'TOGGLE_EXTERNAL_POWER', 'EXTERNAL POWER ON', icon='alternator'), F('GAUGES', 'speed', i + '_gauges'), T('AUTO ON', 'ENGINE_AUTO_START', icon='starter'),
            None, *each('START', 'TOGGLE_STARTER%d', 'GENERAL ENG STARTER:%d', 'starter'), T('AUTO OFF', 'ENGINE_AUTO_SHUTDOWN', icon='off'), *each('GEN', 'TOGGLE_ALTERNATOR%d', 'GENERAL ENG GENERATOR SWITCH:%d', 'alternator', True)],
        last=[T('MACH', disp='AIRSPEED MACH', prec=2, icon='speed', demo='2.02'), T('OUTSIDE', disp='TOTAL AIR TEMPERATURE', prec=0, icon='temperature', demo='127')],
        systems=[T('WARN', 'MASTER_WARNING_ACKNOWLEDGE', 'MASTER WARNING ACTIVE', icon='warning'), T('CAUTION', 'MASTER_CAUTION_ACKNOWLEDGE', 'MASTER CAUTION ACTIVE', icon='caution'), T('CAB ALT', disp='PRESSURIZATION CABIN ALTITUDE', prec=0, icon='altitude', demo='5900'),
            T('CG %', disp='CG PERCENT', prec=1, icon='weight', demo='53.5'), T('PITOT', 'PITOT_HEAT_TOGGLE', 'PITOT HEAT'), T('ANTISKID', 'ANTISKID_BRAKES_TOGGLE', 'ANTISKID BRAKES ACTIVE', icon='brake', on=True), BELTS])


# ---- Fighters: the usual pages, with their own switches in place of the ones that are not there ---------------------------
def f35(pages, i, label):
    name = pages[i][0]
    screen = lambda n, h, page, icon: T(f'{n} {h}', f'L:MFD{n}_Screen={page}', f'L:MFD{n}_Screen=={page}', icon=icon)
    views = (('EFIS', 6, 'fd'), ('MAP', 18, 'nav'), ('TFLIR', 17, 'panel'), ('FUEL', 11, 'fuel'), ('ENG', 7, 'engine'))
    pages[i + '_systems'] = (name + ' Systems', [*pages[i + '_systems'][1][:2], F('SCREENS', 'panel', i + '_screens'), s('CANOPY', 'CanopyCommand', 'door'), s('HOOK', 'lever_tailhook', 'trimdown'),
        s('REFUEL', 'switch_IFR_door', 'fuel'), s('BAY DOORS', 'switch_weapon_doors', 'door'), s('LAUNCH', 'switch_launch_bar_position', 'pushback'), T('FOLD', 'TOGGLE_WING_FOLD', 'FOLDING WING HANDLE POSITION', icon='wing'), s('MASTER', 'MasterArmSwitch', 'warning'),
        s('SEAT PIN', 'SafetyPin1', 'settings', on=True), s('SEAT ARM', 'EjectionSeatArmPilot', 'caution'), T('NAV SRC', 'L:NAVMode=1,2,3', 'L:NAVMode', 'L:NAVMode', prec=0, icon='nav', demo='1', on=True), T('CAB PRES', 'L:IPPCabinPressureSelector=1,2', 'L:IPPCabinPressureSelector==1', icon='altitude', on=True), READ['G']])
    pages[i + '_screens'] = (name + ' Screens', [BACK('SYSTEMS'), T('1 MENU', 'L:MFD1_Screen=0', icon='panel'), T('2 MENU', 'L:MFD2_Screen=0', icon='panel'), T('3 MENU', 'L:MFD3_Screen=0', icon='panel'), T('4 MENU', 'L:MFD4_Screen=0', icon='panel'),
        *[screen(2, *v) for v in views], *[screen(3, *v) for v in views]])
    engine = pages[i + '_engine'][1]
    engine[2:2] = [s('IPP', 'IPPMasterSwitch', 'starter', on=True), s('ICC 1', 'ICC1Switch', 'alternator', on=True), s('ICC 2', 'ICC2Switch', 'alternator', on=True)]
    del engine[15:]


def f16(pages, i, label):
    name = pages[i][0]
    pages[i + '_systems'] = (name + ' Systems', [*pages[i + '_systems'][1][:2], s('CANOPY', 'Canopy Lever', 'door'), s('HOOK', 'Tailhook', 'trimdown'), s('REFUEL', 'Refuel_Switch', 'fuel'),
        T('AP PITCH', 'L:PITCH_ALT_HOLD=1,0,2', 'L:PITCH_ALT_HOLD!=1', icon='level', on=True), T('AP ROLL', 'L:MODE_HEADING=0,1', 'L:MODE_HEADING==0', icon='heading', on=True), s('ALT FLAP', 'ALT_FLAPS', 'flaps'), s('LE FLAPS', 'LE_FLAPS', 'flaps', on=True), T('RADAR ALT', 'L:ALT_RADAR=2,0', 'L:ALT_RADAR==0', icon='altitude'),
        s('FORM LT', 'Formation Lights', 'light'), T('ANTISKID', 'ANTISKID_BRAKES_TOGGLE', 'ANTISKID BRAKES ACTIVE', icon='brake', on=True), T('SPEEDBRK', 'SPOILERS_TOGGLE', 'SPOILERS HANDLE POSITION', icon='spoiler'), READ['G'], T('MACH', disp='AIRSPEED MACH', prec=2, icon='speed', demo='0.92')])


AIRLINERS = dict(a32nx=a32nx, a339=a32nx, fenix=fenix, pmdg737=pmdg737, pmdg777=pmdg777, concorde=concorde)
CHANGES = dict(f35=f35, f16=f16)
