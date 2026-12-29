"""Turns a line in aircraft.py into the pages for that aircraft."""
from keys import *

L = lambda header, event, var, on=False, **k: T(header, event, var, on=on, **k)
PITOT = T('PITOT', 'PITOT_HEAT_TOGGLE', 'PITOT HEAT')
PARK = T('PARK', 'PARKING_BRAKES', 'BRAKE PARKING POSITION', on=True)
READ = {
    'IAS': T('IAS', disp='AIRSPEED INDICATED', prec=0, demo='118'), 'ALT': T('ALT', disp='INDICATED ALTITUDE', prec=0, demo='4520'),
    'VS': T('VS', disp='VERTICAL SPEED', prec=0, demo='480'), 'HDG': T('HDG', disp='PLANE HEADING DEGREES MAGNETIC', prec=0, demo='274'),
    'GS': T('GS', disp='GROUND VELOCITY', prec=0, icon='speed', demo='126'), 'OAT': T('OAT', disp='AMBIENT TEMPERATURE', prec=0, icon='temperature', demo='-12'),
    'G': T('G', disp='G FORCE', prec=1, icon='weight', demo='1.0')}


FLAPS_KEY = T('FLAPS', 'FLAPS_INCR', disp='TRAILING EDGE FLAPS LEFT ANGLE', prec=0, icon='flaps', demo='20', holdev='FLAPS_DECR')
LANDING = L('LANDING', 'LANDING_LIGHTS_TOGGLE', 'LIGHT LANDING', True)
GEAR = T('GEAR', 'GEAR_TOGGLE', 'GEAR HANDLE POSITION', on=True)


def runway(back, first=GEAR, flaps=FLAPS_KEY):
    """The runway ahead across the middle row, its numbers above and what you touch on final below."""
    return [BACK(back), *map(RWY, ('Runway', 'Distance', 'Height', 'Time', 'Part1', 'Part2', 'Part3', 'Part4', 'Part5')),
            first, flaps, LANDING, RWY('Wind'), RAD('COM1', '118.700', '126.250')]


# Press for faster, hold for slower
RATE = T('RATE', 'SIM_RATE_INCR', disp='SIMULATION RATE', prec=0, demo='1', holdev='SIM_RATE_DECR')


def flight(back, i=''): return [
    BACK(back), HORIZON, READ['IAS'], READ['ALT'], READ['VS'], READ['HDG'], READ['GS'], WIND, READ['OAT'], F('RUNWAY', 'landing', i + '_runway') if i else READ['G'],
    T('TAS', disp='AIRSPEED TRUE', prec=0, icon='speed', demo='131'), RATE, T('PAUSE', 'PAUSE_TOGGLE'), T('ZULU', disp='ZULU TIME', prec=1, demo='21:47Z'), REPORT]


def radios(back): return [
    BACK(back), RAD('COM1', '118.700', '126.250'), RAD('COM2', '121.500', '119.900'), RAD('NAV1', '113.70', '109.50'), RAD('NAV2', '110.30', '114.70'),
    T('BARO', 'KOHLSMAN_DEC', hold=True, icon='minus'), T('BARO', 'BAROMETRIC', disp='KOHLSMAN SETTING MB', prec=0, demo='1013'), T('BARO', 'KOHLSMAN_INC', hold=True, icon='plus'),
    RAD('XPDR', '1200'), T('IDENT', 'XPNDR_IDENT_ON'),
    DN('VOR1'), T('OBS1', disp='NAV OBS:1', prec=0, icon='nav', demo='057'), UP('VOR1'), RAD('ADF1', '305.0', '400.0'),
    T('GPS NAV', 'TOGGLE_GPS_DRIVES_NAV1', 'GPS DRIVES NAV1', icon='gps', on=True)]


def autopilot(back): return [
    BACK(back), PT('ApMaster', on=True), T('FD', 'TOGGLE_FLIGHT_DIRECTOR', 'AUTOPILOT FLIGHT DIRECTOR ACTIVE', on=True), PT('Nav'), PT('Approach'),
    DN('Heading'), PT('Heading', '275', True), UP('Heading'), PT('FLC', '124'), PT('VerticalSpeed', '700', True),
    DN('Altitude'), PT('Altitude', '6500'), UP('Altitude'), DN('VerticalSpeedAirSpeed'), UP('VerticalSpeedAirSpeed')]


def dial(header, down, up, value, press='', hold='', icon='', demo='', lit=''):
    """Plus, value, minus. Tapping the value presses the knob, holding it pulls."""
    return [T(header, up, hold=True, icon='plus'), T(header, press, lit, value, prec=0, icon=icon, holdev=hold, demo=demo, on=bool(lit)), T(header, down, hold=True, icon='minus')]


def panel(back, ap, modes, *knobs):
    """Laid out like the real panel: one knob to a column."""
    return [key for row in zip([BACK(back), ap, modes], *knobs) for key in row]


AT = T('A/THR', 'AUTO_THROTTLE_ARM', 'AUTOPILOT THROTTLE ARM', icon='speed', on=True)


def boeing_ap(back, modes): return panel(back, PT('ApMaster', on=True), F('MODES', 'settings', modes),
    dial('SPD', 'AP_SPD_VAR_DEC', 'AP_SPD_VAR_INC', 'AUTOPILOT AIRSPEED HOLD VAR', icon='speed', demo='250'),
    [UP('Heading'), PT('Heading', '275', True), DN('Heading')], [UP('Altitude'), PT('Altitude', '35000'), DN('Altitude')],
    dial('VS', 'AP_VS_VAR_DEC', 'AP_VS_VAR_INC', 'AUTOPILOT VERTICAL HOLD VAR', 'AP_PANEL_VS_HOLD', icon='vs', demo='1800', lit='AUTOPILOT VERTICAL HOLD'))


def boeing_modes(back): return [
    BACK(back), AT, T('FD', 'TOGGLE_FLIGHT_DIRECTOR', 'AUTOPILOT FLIGHT DIRECTOR ACTIVE', on=True), T('TO/GA', 'AUTO_THROTTLE_TO_GA', icon='flc'), T('A/T OFF', 'AUTO_THROTTLE_DISCONNECT', icon='off'),
    T('LNAV', 'AP_NAV1_HOLD', 'AUTOPILOT NAV1 LOCK', icon='nav', on=True), T('LOC', 'AP_LOC_HOLD', 'AUTOPILOT APPROACH HOLD', icon='approach'), PT('Approach'), PT('FLC', '250'), T('ALT HOLD', 'AP_ALT_HOLD', 'AUTOPILOT ALTITUDE LOCK', icon='level'),
    T('AP OFF', 'AUTOPILOT_OFF', icon='off')]


# ---- iniBuilds Airbus: every button is a local variable of the aircraft -------------------------------------------------
ini = lambda n: f'L:INI_{n}=1'


def ini_ap(back, modes): return panel(back, T('AP1', ini('AP1_BUTTON'), 'L:INI_ap1_on', icon='ap', on=True), F('MODES', 'settings', modes),
    dial('SPD', ini('AIRSPEED_DIAL_DN_COMMAND'), ini('AIRSPEED_DIAL_UP_COMMAND'), 'L:INI_AIRSPEED_DIAL', ini('FCU_MANAGED_SPEED_BUTTON'), ini('FCU_SELECTED_SPEED_BUTTON'), 'speed', '250'),
    dial('HDG', ini('HEADING_DIAL_DN_COMMAND'), ini('HEADING_DIAL_UP_COMMAND'), 'L:INI_HEADING_DIAL', ini('FCU_MANAGED_HEADING_BUTTON'), ini('FCU_SELECTED_HEADING_BUTTON'), 'heading', '275'),
    dial('ALT', ini('ALTITUDE_DIAL_DN_COMMAND'), ini('ALTITUDE_DIAL_UP_COMMAND'), 'L:INI_ALTITUDE_DIAL', ini('FCU_ALTITUDE_PUSH_COMMAND'), ini('FCU_ALTITUDE_PULL_COMMAND'), 'altitude', '35000'),
    dial('VS', ini('VVI_DIAL_DN_COMMAND'), ini('VVI_DIAL_UP_COMMAND'), 'L:INI_VVI_DIAL', ini('FCU_PUSH_COMMAND'), 'L:AP9_BUTTON=1', 'vs', '1800'))


def ini_modes(back, a350=False): return [
    BACK(back), T('A/THR', 'L:AP8_BUTTON=1', 'L:INI_ATHR_LIGHT', icon='speed', on=True), T('AP2', ini('AP2_BUTTON'), 'L:INI_ap2_on', icon='ap'),
    T('LOC', 'L:AP6_BUTTON=1', 'L:INI_MCU_LOC_LIGHT' if a350 else 'L:INI_LOCALIZER_BUTTON', icon='nav', on=True), T('APPR', 'L:AP7_BUTTON=1', 'L:INI_MCU_LAND_LIGHT' if a350 else 'L:INI_APPROACH_BUTTON', icon='approach'),
    L('FD', *(['L:INI_FD_ON'] * 2 if a350 else ['L:INI_FD1_ON'] * 2), on=True, icon='fd'), L('LS', 'L:INI_LS_CAPTAIN', 'L:INI_LS_CAPTAIN', icon='landing'),
    T('ALT', ini('FCU_LEVEL_OFF_COMMAND'), 'L:INI_LEVEL_OFF_LIGHT', icon='level') if a350 else T('EXPED', 'L:A320_FCU_EXPEDITE_COMMAND=1', 'L:A320_EXPEDITE_LIGHT', icon='flc'),
    T('STEP', ini('FCU_ALTITUDE_MODE_COMMAND'), icon='altitude'), T('HDG TRK', ini('FCU_HDG_VS_COMMAND'), 'L:INI_TRACK_FPA_STATE', icon='heading'),
    T('SPD MACH', ini('SPD_MACH_BUTTON'), 'L:INI_AIRSPEED_IS_MACH', icon='speed'), L('METRIC', 'L:INI_FCU_METRIC_STATE', 'L:INI_FCU_METRIC_STATE', icon='altitude'),
    T('AP OFF', 'L:AUTOPILOT_OFF_REQ=1' if a350 else 'AUTOPILOT_OFF', icon='off')]


def switch(header, names, icon='', cycle='', off='', on=False):
    """A switch that is only a variable. `cycle` lists its positions from off to on."""
    return T(header, f'L:{names}' + (f'={cycle}' if cycle else ''), f'L:{names}!={off}' if off else f'L:{names}', icon=icon, on=on)


def a350(i, back):
    s = switch
    return {
        i: ('A350', [BACK(back), F('AUTOPILOT', 'ap', i + '_ap'), F('LIGHTS', 'light', i + '_lights'), F('RADIOS', 'radio', i + '_radios'), F('ENGINE', 'engine', i + '_engine'),
            *FLAPS, T('GEAR', 'GEAR_TOGGLE', 'GEAR HANDLE POSITION'), PARK,
            N1(1), N1(2), T('SPOILER', 'SPOILERS_ARM_TOGGLE', 'SPOILERS ARMED', icon='spoiler'), T('AUTOBRK', 'L:INI_AUTOBRAKE_ARMED_CMD=1', 'L:INI_AUTOBRAKE_ARMED', icon='brake'), F('SYSTEMS', 'settings', i + '_systems')]),
        i + '_ap': ('A350 Autopilot', ini_ap('A350', i + '_modes')), i + '_modes': ('A350 Modes', ini_modes('AUTOPILOT', True)),
        i + '_radios': ('A350 Radios', radios('A350')),
        i + '_lights': ('A350 Lights', [BACK('A350'), s('BEACON', 'INI_LIGHTS_BEACON', 'beacon', on=True), s('NAV', 'INI_LIGHTS_NAV', 'navlight', '0,1,2', on=True), s('STROBE', 'INI_LIGHTS_STROBE', 'strobe', '2,1,0', '2', on=True), s('LOGO', 'INI_LIGHTS_LOGO', 'logo', '2,1,0', '2'),
            s('NOSE', 'INI_LIGHTS_NOSE', 'taxi', '2,1,0', '2'), s('LANDING', 'INI_LIGHTS_LANDING', 'landing'), s('WING', 'INI_LIGHTS_WING', 'wing'), s('BELTS', 'INI_SEATBELTS_SWITCH', 'seatbelt', '2,1,0', '2', on=True), s('NO MOB', 'INI_SIGNS_NO_MOBILE', 'cabin', '2,1,0', '2')]),
        i + '_engine': ('A350 Engine', [BACK('A350'), s('BATT 1', 'INI_BATTERY_1_SWITCH', 'battery', on=True), s('BATT 2', 'INI_BATTERY_2_SWITCH', 'battery', on=True), s('EMER 1', 'INI_BATTERY_EMER1_SWITCH', 'battery', on=True), s('EMER 2', 'INI_BATTERY_EMER2_SWITCH', 'battery', on=True),
            s('EXT 1', 'INI_GEN_EXT_A_ONLINE', 'alternator'), s('EXT 2', 'INI_GEN_EXT_B_ONLINE', 'alternator'), s('APU', 'INI_APU_MASTER_SWITCH', 'engine', on=True), T('APU ST', ini('APU_START_BUTTON'), 'L:INI_APU_AVAILABLE', icon='starter', on=True), s('APU BLD', 'INI_AIR_BLEED_APU', 'wind', on=True),
            T('MODE', 'L:INI_IGNITION_KNOB=1,2', 'L:INI_IGNITION_KNOB==2', icon='ignition'), s('ENG 1', 'INI_MIXTURE_RATIO1_HANDLE', 'engine', on=True), s('ENG 2', 'INI_MIXTURE_RATIO2_HANDLE', 'engine', on=True), F('GAUGES', 'speed', i + '_gauges'), F('PUMPS', 'fuelpump', i + '_pumps')]),
        i + '_pumps': ('A350 Fuel pumps', [BACK('ENGINE'), s('L MAIN', 'INI_OUTER_TANK_LEFT', 'fuelpump', on=True), s('L STBY', 'INI_INNER_TANK_LEFT', 'fuelpump', on=True), s('CTR L', 'INI_CENTER_TANK_LEFT', 'fuelpump', on=True), None,
            None, s('R MAIN', 'INI_INNER_TANK_RIGHT', 'fuelpump', on=True), s('R STBY', 'INI_OUTER_TANK_RIGHT', 'fuelpump', on=True), s('CTR R', 'INI_CENTER_TANK_RIGHT', 'fuelpump', on=True)]),
        i + '_gauges': ('A350 Gauges', gauges('ENGINE', 'jet', 2)),
        i + '_systems': ('A350 Systems', [BACK('A350'), F('FLIGHT', 'speed', i + '_flight'), F('GROUND', 'pushback', i + '_ground'), T('WARN', ini('MASTER_WARNING_COMMAND'), 'L:INI_MASTER_WARNING_CAPT_TOP', icon='warning'), T('CAUTION', ini('MASTER_CAUTION_COMMAND'), 'L:INI_MASTER_CAUTION_CAPT_TOP', icon='caution'),
            *[s(f'IRS {n}', f'INI_IRS{n}_STATE', 'gps', '0,1', on=True) for n in (1, 2, 3)], T('TO CFG', 'L:PUSH_ECAM_TOCONFIG=1', icon='settings'), s('BRK FAN', 'INI_BRAKE_FAN_ON', 'brake'),
            s('ICE 1', 'INI_ENG_ANTI_ICE1_STATE', 'deice'), s('ICE 2', 'INI_ENG_ANTI_ICE2_STATE', 'deice'), s('WING ICE', 'INI_WING_ANTI_ICE1_STATE', 'deice'), s('PROBE', 'INI_PROBE_WINDOW_HEAT1_STATE', 'pitot'), s('PACK 1+2', 'INI_AIR_PACK1_BUTTON', 'wind', on=True)][:14] + [s('HUD', 'INI_HUD_LEFT_STATE', 'panel')]),
        i + '_flight': ('A350 Flight', flight('SYSTEMS', i)), i + '_runway': ('A350 Runway', runway('FLIGHT')), i + '_ground': ('A350 Ground', ground('SYSTEMS'))}


# ---- FlyByWire A380X ---------------------------------------------------------------------------------------------------
def a380(i, back):
    s = lambda h, n, icon, **k: switch(h, 'A32NX_OVHD_' + n, icon, **k)
    fcu = lambda n: 'A32NX.FCU_' + n
    show = lambda n: f'L:A32NX_FCU_AFS_DISPLAY_{n}_VALUE'
    lit = lambda n: f'L:A32NX_FCU_{n}_LIGHT_ON'
    knob = lambda h, n, v, icon, demo: dial(h, fcu(n + '_DEC'), fcu(n + '_INC'), show(v), fcu(n + '_PUSH'), fcu(n + '_PULL'), icon, demo)
    return {
        i: ('A380', [BACK(back), F('AUTOPILOT', 'ap', i + '_ap'), F('LIGHTS', 'light', i + '_lights'), F('RADIOS', 'radio', i + '_radios'), F('ENGINE', 'engine', i + '_engine'),
            *FLAPS, T('GEAR', 'GEAR_TOGGLE', 'GEAR HANDLE POSITION'), PARK,
            N1(1), N1(4), T('SPOILER', 'SPOILERS_ARM_TOGGLE', 'SPOILERS ARMED', icon='spoiler'), T('AUTOBRK', 'L:A32NX_AUTOBRAKES_SELECTED_MODE=0,1,2,3,4,5', 'L:A32NX_AUTOBRAKES_SELECTED_MODE', 'L:A32NX_AUTOBRAKES_SELECTED_MODE', prec=0, icon='brake', demo='2', on=True), F('SYSTEMS', 'settings', i + '_systems')]),
        i + '_ap': ('A380 Autopilot', panel('A380', T('AP1', fcu('AP_1_PUSH'), lit('AP_1'), icon='ap', on=True), F('MODES', 'settings', i + '_modes'),
            knob('SPD', 'SPD', 'SPD_MACH', 'speed', '250'), knob('HDG', 'HDG', 'HDG_TRK', 'heading', '275'), knob('ALT', 'ALT', 'ALT', 'altitude', '35000'), knob('VS', 'VS', 'VS_FPA', 'vs', '1800'))),
        i + '_modes': ('A380 Modes', [BACK('AUTOPILOT'), T('A/THR', fcu('ATHR_PUSH'), lit('ATHR'), icon='speed', on=True), T('AP2', fcu('AP_2_PUSH'), lit('AP_2'), icon='ap'), T('LOC', fcu('LOC_PUSH'), lit('LOC'), icon='nav', on=True), T('APPR', fcu('APPR_PUSH'), lit('APPR'), icon='approach'),
            T('FD', fcu('FD_PUSH'), icon='fd'), T('LS', fcu('EFIS_L_LS_PUSH'), 'L:A32NX_FCU_EFIS_L_LS_LIGHT_ON', icon='landing'), T('ALT', 'AP_ALT_HOLD', lit('ALT'), icon='level'), T('STEP', fcu('ALT_INCREMENT_TOGGLE'), 'L:A32NX_FCU_ALT_INCREMENT_1000', icon='altitude'), T('HDG TRK', fcu('TRK_FPA_TOGGLE_PUSH'), 'L:A32NX_FCU_AFS_DISPLAY_TRK_FPA_MODE', icon='heading'),
            T('SPD MACH', fcu('SPD_MACH_TOGGLE_PUSH'), 'L:A32NX_FCU_AFS_DISPLAY_MACH_MODE', icon='speed'), T('METRIC', fcu('METRIC_ALT_TOGGLE_PUSH'), icon='altitude'), T('BARO', fcu('EFIS_L_BARO_PUSH'), 'L:A32NX_FCU_EFIS_L_DISPLAY_BARO_IS_STD', holdev=fcu('EFIS_L_BARO_PULL'), icon='baro'), T('AP OFF', fcu('AP_DISCONNECT_PUSH'), icon='off'), T('A/T OFF', fcu('ATHR_DISCONNECT_PUSH'), icon='off')]),
        i + '_radios': ('A380 Radios', radios('A380')),
        i + '_lights': ('A380 Lights', lights('A380', 'logo wing') + [L('BELTS', 'CABIN_SEATBELTS_ALERT_SWITCH_TOGGLE', 'CABIN SEATBELTS ALERT SWITCH', True, icon='seatbelt')]),
        i + '_engine': ('A380 Engine', [BACK('A380'), s('BATT 1', 'ELEC_BAT_1_PB_IS_AUTO', 'battery', on=True), s('BATT 2', 'ELEC_BAT_2_PB_IS_AUTO', 'battery', on=True), s('ESS', 'ELEC_BAT_ESS_PB_IS_AUTO', 'battery', on=True), s('BAT APU', 'ELEC_BAT_APU_PB_IS_AUTO', 'battery', on=True),
            s('EXT 1', 'ELEC_EXT_PWR_1_PB_IS_ON', 'alternator'), s('EXT 2', 'ELEC_EXT_PWR_2_PB_IS_ON', 'alternator'), s('APU', 'APU_MASTER_SW_PB_IS_ON', 'engine', on=True), T('APU ST', 'L:A32NX_OVHD_APU_START_PB_IS_ON=1', 'L:A32NX_OVHD_APU_START_PB_IS_AVAILABLE', icon='starter', on=True), s('APU BLD', 'PNEU_APU_BLEED_PB_IS_ON', 'wind', on=True),
            s('EXT 3', 'ELEC_EXT_PWR_3_PB_IS_ON', 'alternator'), s('EXT 4', 'ELEC_EXT_PWR_4_PB_IS_ON', 'alternator'), T('APU GEN', 'APU_GENERATOR_SWITCH_TOGGLE', data='1', icon='alternator'), F('GAUGES', 'speed', i + '_gauges')]),
        i + '_gauges': ('A380 Gauges', gauges('ENGINE', 'jet', 4)),
        i + '_systems': ('A380 Systems', [BACK('A380'), F('FLIGHT', 'speed', i + '_flight'), F('GROUND', 'pushback', i + '_ground'), F('ECAM', 'panel', i + '_ecam'), T('RTO', 'L:A32NX_OVHD_AUTOBRK_RTO_ARM_IS_PRESSED!', 'L:A32NX_AUTOBRAKES_RTO_ARMED', icon='brake'),
            *[s(f'IRS {n}', f'ADIRS_IR_{n}_MODE_SELECTOR_KNOB', 'gps', cycle='0,1', on=True) for n in (1, 2, 3)], T('WARN', 'L:PUSH_AUTOPILOT_MASTERWAN_L!', 'MASTER WARNING ACTIVE', icon='warning'), T('CAUTION', 'L:PUSH_AUTOPILOT_MASTERCAUT_L!', 'MASTER CAUTION ACTIVE', icon='caution'),
            *[T(f'ICE {n}', f'ANTI_ICE_TOGGLE_ENG{n}', f'ENG ANTI ICE:{n}', icon='deice') for n in (1, 2, 3, 4)], T('WING ICE', 'TOGGLE_STRUCTURAL_DEICE', 'STRUCTURAL DEICE SWITCH', icon='deice')]),
        i + '_ecam': ('A380 ECAM', [BACK('SYSTEMS'), *[T(h, f'L:A32NX_BTN_{n}!', icon=c) for h, n, c in (('TO CFG', 'TOCONFIG', 'settings'), ('C/L', 'CL', 'panel'), ('UP', 'UP', 'trimup'), ('CLR', 'CLR', 'off'),
            ('RCL', 'RCL', 'back'), ('ABN', 'ABNPROC', 'warning'), ('CHECK', 'CHECK_LH', 'level'), ('DOWN', 'DOWN', 'trimdown'), ('MORE', 'MORE', 'plus'))],
            *[T(h, f'L:A32NX_ECAM_SD_CURRENT_PAGE_INDEX=-1,{n}', f'L:A32NX_ECAM_SD_CURRENT_PAGE_INDEX=={n}', icon=c) for h, n, c in (('ENG', 0, 'engine'), ('FUEL', 4, 'fuel'), ('HYD', 5, 'oil'), ('DOOR', 9, 'door'), ('WHEEL', 11, 'gear'))]]),
        i + '_flight': ('A380 Flight', flight('SYSTEMS', i)), i + '_runway': ('A380 Runway', runway('FLIGHT')), i + '_ground': ('A380 Ground', ground('SYSTEMS'))}


# ---- ATR 42 and 72 -----------------------------------------------------------------------------------------------------
def atr_modes(back):
    b = lambda h, n, icon: T(h, f'L:MSATR_FGCP_{n}=1', icon=icon)
    return [BACK(back), L('AP', 'L:MSATR_FGCP_AP', 'AUTOPILOT MASTER', True, icon='ap'), b('YD', 'YD', 'yaw'), b('FD', 'FD1', 'fd'), b('STBY', 'STBY', 'off'),
            b('HDG', 'HDG', 'heading'), b('NAV', 'NAV', 'nav'), b('APP', 'APP', 'approach'), b('BC', 'BC', 'approach'), T('SYNC', 'L:MSATR_SEL_HDG_SYNC=1', icon='heading'),
            b('IAS', 'IAS', 'speed'), b('VS', 'VS', 'vs'), b('ALT', 'ALT', 'altitude'), b('VNAV', 'VNAV', 'vnav'), T('SEL HDG', disp='L:MSATR_SEL_HDG', prec=0, icon='heading', demo='275')]


def atr_systems(back, i): return [
    BACK(back), F('FLIGHT', 'speed', i + '_flight'), F('GROUND', 'pushback', i + '_ground'), T('WARN', 'L:MSATR_FWS_MASTER_WARN=1', icon='warning'), T('CAUTION', 'L:MSATR_FWS_MASTER_CAUT=1', icon='caution'),
    T('BATT', 'L:MSATR_ELEC_BAT_SWITCH=2,1', 'L:MSATR_ELEC_BAT_SWITCH==1', icon='battery', on=True), T('START', 'L:MSATR_ENGS_MODE=0,4', 'L:MSATR_ENGS_MODE', icon='ignition'), T('START 1', 'L:MSATR_ENGS_START1=1', 'L:MSATR_ENGS_START1_ON_LT', icon='starter'), T('START 2', 'L:MSATR_ENGS_START2=1', 'L:MSATR_ENGS_START2_ON_LT', icon='starter'), switch('IDLE GT', 'MSATR_ENG_IDLE_GATE', 'engine'),
    switch('GUSTLK', 'MSATR_ENG_GUSTLOCK', 'wind'), switch('PROP BRK', 'MSATR_ENGS_PROP_BRK', 'propeller'), switch('BELTS', 'MSATR_CABS_SEAT_BELTS', 'seatbelt'), T('PARK', 'L:MSATR_PARK_EMER_BRK=0,2', 'L:MSATR_PARK_EMER_BRK==2', icon='brake', on=True), T('TO CFG', 'L:MSATR_ENG_TO_CONFIG!', icon='settings')]


# ---- everything else, from the flags in aircraft.py ---------------------------------------------------------------------
FLAPS = [T('FLAPS', 'FLAPS_DECR'), T('FLAPS', disp='TRAILING EDGE FLAPS LEFT ANGLE', prec=0, icon='flaps', demo='10'), T('FLAPS', 'FLAPS_INCR')]
TRIM = [T('TRIM', 'ELEV_TRIM_DN', hold=True), T('TRIM', 'ELEV_TRIM_UP', hold=True)]
N1 = lambda n: G(f'N1 {n}', f'TURB ENG CORRECTED N1:{n}', 0, 110, 1, demo=86.4)


def tanks(prec, a, b, hi=''):
    k = FUEL(hi or 'FUEL LEFT CAPACITY', '10:red,15:yellow,75:green', prec, a, b)
    return dict(k, demo_max=max(a, b) * 1.2)


def total(demo): return dict(G('FUEL', 'FUEL TOTAL QUANTITY', 0, 'FUEL TOTAL CAPACITY', demo=demo), demo_max=demo * 1.4)
def rpm(n=1, one=False, demo=2310): return dict(G('RPM' if one else f'RPM {n}', f'GENERAL ENG RPM:{n}', 0, 'MAX RATED ENGINE RPM', demo=demo), demo_max=2700)


def power(kind, n, one):
    if kind == 'jet': return G('N1', 'TURB ENG CORRECTED N1:1', 0, 110, 1, demo=86.4) if one else N1(n)
    if kind == 'turboprop': return G('TRQ' if one else f'TRQ {n}', f'TURB ENG MAX TORQUE PERCENT:{n}', 0, 100, demo=82)
    return rpm(n, one)


def gauges(back, kind, n):
    one = n == 1
    r = lambda head, var, unit='', prec=0, icon='engine', demo='': [T(head if one else f'{head} {e}', disp=f'{var}:{e}', unit=unit, prec=prec, icon=icon, demo=demo) for e in range(1, n + 1)]
    flow, oil = r('GPH', 'ENG FUEL FLOW GPH', icon='fuel', demo='12'), r('OIL P', 'ENG OIL PRESSURE', icon='oil', demo='72') + r('OIL °C', 'ENG OIL TEMPERATURE', icon='temperature', demo='84')
    main = [power(kind, e, one) for e in range(1, n + 1)]
    egt = r('EGT', 'ENG EXHAUST GAS TEMPERATURE', 'Celsius', icon='temperature', demo='640')
    rows = {'jet': [main, r('N2', 'TURB ENG CORRECTED N2', prec=0, demo='91'), egt, flow, oil],
            'turboprop': [main, r('ITT', 'TURB ENG ITT', icon='temperature', demo='712'), r('NG', 'TURB ENG CORRECTED N1', prec=0, demo='97'), r('NP', 'PROP RPM', icon='propeller', demo='1700'), flow, oil],
            'piston': [main, r('MAP', 'RECIP ENG MANIFOLD PRESSURE', 'inHg', 1, demo='23.4'), flow, egt, r('CHT', 'RECIP ENG CYLINDER HEAD TEMPERATURE', 'Celsius', icon='temperature', demo='182'), oil]}[kind]
    keys = [BACK(back)]
    for row in rows:
        if n == 4 and len(keys) % 5 == 0: keys.append(None)  # one column for each engine
        if len(keys) + len(row) <= 15: keys += row
    return keys[:15]


def lights(back, flags):
    f = flags.split()
    return [BACK(back), L('BEACON', 'TOGGLE_BEACON_LIGHTS', 'LIGHT BEACON', True), L('NAV', 'TOGGLE_NAV_LIGHTS', 'LIGHT NAV', True), L('STROBE', 'STROBES_TOGGLE', 'LIGHT STROBE'),
            L('LOGO', 'TOGGLE_LOGO_LIGHTS', 'LIGHT LOGO') if 'logo' in f else L('RECOG', 'TOGGLE_RECOGNITION_LIGHTS', 'LIGHT RECOGNITION', icon='light'),
            L('TAXI', 'TOGGLE_TAXI_LIGHTS', 'LIGHT TAXI', True), L('LANDING', 'LANDING_LIGHTS_TOGGLE', 'LIGHT LANDING'), L('PANEL', 'PANEL_LIGHTS_TOGGLE', 'LIGHT PANEL'), L('CABIN', 'TOGGLE_CABIN_LIGHTS', 'LIGHT CABIN'),
            *([L('WING', 'TOGGLE_WING_LIGHTS', 'LIGHT WING')] if 'wing' in f or 'ice' in f else [])]


def ground(back): return [
    BACK(back), T('DOOR', 'TOGGLE_AIRCRAFT_EXIT', 'EXIT OPEN:0', icon='door'), T('JETWAY', 'TOGGLE_JETWAY', icon='door'), T('PUSH', 'TOGGLE_PUSHBACK', icon='pushback'), T('FUEL', 'REQUEST_FUEL_KEY', icon='fuel'),
    T('STAIRS', 'TOGGLE_RAMPTRUCK', icon='trimup'), T('BAGS', 'REQUEST_LUGGAGE', icon='weight'), T('POWER', 'REQUEST_POWER_SUPPLY', icon='battery'), T('CATER', 'REQUEST_CATERING', icon='cabin')]


def ice(back, kind, n, f):
    keys = [BACK(back), PITOT, T('WSHLD', 'WINDSHIELD_DEICE_TOGGLE', 'WINDSHIELD DEICE SWITCH'), T('WINGS', 'TOGGLE_STRUCTURAL_DEICE', 'STRUCTURAL DEICE SWITCH'), L('WING LT', 'TOGGLE_WING_LIGHTS', 'LIGHT WING')]
    keys += [T('ENG' if n == 1 else f'ENG {e}', f'ANTI_ICE_TOGGLE_ENG{e}', f'GENERAL ENG ANTI ICE POSITION:{e}', icon='deice', on=True) for e in range(1, min(n, 4) + 1)]
    if kind != 'jet': keys.append(T('PROP', 'TOGGLE_PROPELLER_DEICE', 'PROP DEICE SWITCH:1', icon='propeller'))
    return keys + [READ['OAT'], T('ICE %', disp='STRUCTURAL ICE PCT', prec=0, icon='deice', demo='0')]


def engine(back, i, kind, n, f):
    each = lambda head, event, var, icon='', on=False: [T(head if n == 1 else f'{head} {e}', event % e, var % e if var else '', icon=icon, on=on) for e in range(1, n + 1)]
    keys = [BACK(back), T('BATT', 'TOGGLE_MASTER_BATTERY', 'ELECTRICAL MASTER BATTERY', on=True)]
    avionics = T('AVIONICS', 'TOGGLE_AVIONICS_MASTER', 'AVIONICS MASTER SWITCH', on=True)
    page = F('GAUGES', 'speed', i + '_gauges')
    auto = [T('AUTO ON', 'ENGINE_AUTO_START', icon='starter'), T('AUTO OFF', 'ENGINE_AUTO_SHUTDOWN', icon='off')]
    if kind == 'electric':
        return keys + [avionics, T('VOLTS', disp='ELECTRICAL BATTERY VOLTAGE', unit='Volts', prec=0, icon='battery', demo='390'), *auto]
    if n > 4: return keys + [avionics, T('PUMPS', 'FUEL_PUMP', icon='fuelpump'), page, T('START', 'TOGGLE_ALL_STARTERS', icon='starter'), *([T('MAG OFF', 'MAGNETO_OFF', icon='off'), T('MAG ON', 'MAGNETO_BOTH', icon='magneto')] if kind == 'piston' else []), *auto]
    gen = each('ALT' if kind == 'piston' else 'GEN', 'TOGGLE_ALTERNATOR%d', 'GENERAL ENG MASTER ALTERNATOR:%d' if kind == 'piston' else 'GENERAL ENG GENERATOR SWITCH:%d', on=True, icon='alternator')
    start = each('START', 'TOGGLE_STARTER%d', 'GENERAL ENG STARTER:%d', 'starter')
    pump = each('PUMP', 'TOGGLE_ELECT_FUEL_PUMP%d', 'GENERAL ENG FUEL PUMP SWITCH:%d', 'fuelpump')
    rotor = [T('ROTORBRK', 'ROTOR_BRAKE', 'ROTOR BRAKE ACTIVE', icon='brake')] if 'heli' in f and kind != 'piston' else []
    if 'clutch' in f: rotor = [T('CLUTCH', 'ROTOR_CLUTCH_SWITCH_TOGGLE', 'ROTOR CLUTCH SWITCH POS:1', icon='settings'), T('GOV', 'ROTOR_GOV_SWITCH_TOGGLE', 'ROTOR GOV SWITCH POS:1', icon='engine', on=True)]
    levers = [T('MIX', 'MIXTURE_DECR', hold=True, icon='minus'), T('MIX', 'MIXTURE_INCR', hold=True, icon='plus')] if 'mix' in f else []
    if 'cs' in f: levers += [T('PROP', 'PROP_PITCH_DECR', hold=True, icon='minus'), T('PROP', 'PROP_PITCH_INCR', hold=True, icon='plus')]
    if 'cowl' in f: levers += [T('COWL', 'DEC_COWL_FLAPS', hold=True, icon='minus'), T('COWL', 'INC_COWL_FLAPS', hold=True, icon='plus')]
    feather = each('FTHR', 'TOGGLE_FEATHER_SWITCH_%d', 'PROP FEATHER SWITCH:%d', 'propeller') if 'feather' in f else []
    if kind == 'piston' and n == 1 and 'keys' not in f:
        mags = [T('OFF', 'MAGNETO1_OFF', icon='off'), T('RIGHT', 'MAGNETO1_RIGHT', 'RECIP ENG RIGHT MAGNETO:1', on=True), T('LEFT', 'MAGNETO1_LEFT', 'RECIP ENG LEFT MAGNETO:1', on=True), T('BOTH', 'MAGNETO1_BOTH'), T('START', 'MAGNETO1_START', 'GENERAL ENG STARTER:1', icon='starter')]
        order = [keys, gen, [avionics], [page], mags, levers[:4], rotor, pump, levers[4:], auto]
    elif kind == 'piston':
        mags = [] if 'keys' in f else [T('MAG OFF', 'MAGNETO_OFF', icon='off'), T('MAG ON', 'MAGNETO_BOTH', icon='magneto')]
        order = [keys, [avionics, page], start, gen, pump, mags, levers, feather, auto]
    elif kind == 'turboprop':
        order = [keys, [avionics, page], start, gen, pump, [T('IGN', 'TURBINE_IGNITION_SWITCH_TOGGLE', 'TURB ENG IGNITION SWITCH EX1:1', icon='ignition')], rotor, feather, levers, auto]
    else:
        apu = [T('APU', 'APU_STARTER', 'APU PCT RPM', icon='starter'), T('APU OFF', 'APU_OFF_SWITCH', icon='off'), T('APU GEN', 'APU_GENERATOR_SWITCH_TOGGLE', 'APU GENERATOR SWITCH', icon='alternator')] if 'apu' in f else []
        order = [keys, [avionics, page], start, gen, apu, [T('EXT PWR', 'TOGGLE_EXTERNAL_POWER', 'EXTERNAL POWER ON', icon='battery')], pump, [T('BURNER', 'TOGGLE_AFTERBURNER', 'TURB ENG AFTERBURNER:1', icon='engine')] if 'burner' in f else [], auto]
    out = []
    for group in order:
        if len(out) + len(group) <= 15: out += group
    return out


def systems(back, i, kind, n, f):
    has = f.__contains__
    pool = [
        ('ice', F('ICE', 'deice', i + '_ice')), ('ground', F('GROUND', 'pushback', i + '_ground')),
        ('cas', T('WARN', 'MASTER_WARNING_ACKNOWLEDGE', 'MASTER WARNING ACTIVE', icon='warning')), ('cas', T('CAUTION', 'MASTER_CAUTION_ACKNOWLEDGE', 'MASTER CAUTION ACTIVE', icon='caution')),
        ('press', T('CAB ALT', disp='PRESSURIZATION CABIN ALTITUDE', prec=0, icon='altitude', demo='6200')), ('press', T('DIFF', disp='PRESSURIZATION PRESSURE DIFFERENTIAL', unit='psi', prec=1, icon='engine', demo='5.4')),
        ('yd', T('YD', 'YAW_DAMPER_TOGGLE', 'AUTOPILOT YAW DAMPER', on=True)), ('spoilers', T('SPOILER', 'SPOILERS_TOGGLE', 'SPOILERS HANDLE POSITION', icon='spoiler')),
        ('signs', T('BELTS', 'CABIN_SEATBELTS_ALERT_SWITCH_TOGGLE', 'CABIN SEATBELTS ALERT SWITCH', icon='seatbelt', on=True)), ('signs', T('SMOKING', 'CABIN_NO_SMOKING_ALERT_SWITCH_TOGGLE', 'CABIN NO SMOKING ALERT SWITCH', icon='cabin')),
        ('water', T('WATER RD', 'TOGGLE_WATER_RUDDER', 'WATER RUDDER HANDLE POSITION', icon='yaw')), ('tail', T('TAIL LK', 'TOGGLE_TAILWHEEL_LOCK', 'TAILWHEEL LOCK ON', icon='gear')),
        ('hook', T('HOOK', 'TOGGLE_TAIL_HOOK_HANDLE', 'TAILHOOK HANDLE', icon='trimdown')), ('fold', T('FOLD', 'TOGGLE_WING_FOLD', 'FOLDING WING HANDLE POSITION', icon='wing')),
        ('canopy', T('CANOPY', 'TOGGLE_AIRCRAFT_EXIT', 'CANOPY OPEN', icon='door')), ('tow', T('TOW', 'TOW_PLANE_REQUEST', icon='pushback')), ('tow', T('RELEASE', 'TOW_PLANE_RELEASE', icon='off')),
        ('hyd', T('HYD', 'HYDRAULIC_SWITCH_TOGGLE', 'HYDRAULIC SWITCH', icon='oil', on=True)), ('smoke', T('SMOKE', 'SMOKE_TOGGLE', 'SMOKE ENABLE', icon='wind')),
        ('ga', PITOT), ('gyro', T('GYRO', 'HEADING_GYRO_SET', icon='heading')), ('alt', T('ALT STAT', 'TOGGLE_ALTERNATE_STATIC', 'ALTERNATE STATIC SOURCE OPEN', icon='static')),
        ('ga' if 'nobrake' not in f else '-', T('TRIM', disp='ELEVATOR TRIM PCT', prec=0, icon='trim', demo='4')), ('ga', T('DOOR', 'TOGGLE_AIRCRAFT_EXIT', 'EXIT OPEN:0', icon='door')), ('ga' if kind != 'none' else '-', T('REFUEL', 'REQUEST_FUEL_KEY', icon='fuel')),
        ('prime', T('PRIMER', 'TOGGLE_PRIMER', icon='fuelpump')), ('valve', T('FUEL ON', 'TOGGLE_FUEL_VALVE_ALL', 'GENERAL ENG FUEL VALVE:1', icon='fuel', on=True))]
    want = set(f) | (set() if {'airliner', 'heli'} & set(f) else {'ga'})
    if 'glass' not in f and 'ga' in want: want |= {'gyro', 'alt'}
    if 'heli' in f: want |= {'ga'}
    return [BACK(back), F('FLIGHT', 'speed', i + '_flight'), *[k for flag, k in pool if flag in want]][:15]


def aircraft(a, back='', own=False):
    """All pages for one aircraft. `back` is the page above it, or empty when it is the first page of its own profile."""
    i, label, kind, n, f = a['id'], a['label'], a['engine'], a['n'], a['flags'].split()
    if 'a350' in f: return own_top(a350(i, back or label), i, back)
    if 'a380' in f: return own_top(a380(i, back or label), i, back)
    if i in addons.AIRLINERS: return own_top(addons.AIRLINERS[i](i, label, back or label), i, back)
    has, airliner, heli = f.__contains__, 'airliner' in f, 'heli' in f
    pages, name = {}, a['name']
    first = BACK(back) if back else F('FLIGHT', 'speed', i + '_flight')
    ap = F('AUTOPILOT', 'ap', i + '_ap') if has('ap') else HORIZON
    row1 = [first, ap, F('LIGHTS', 'light', i + '_lights'), F('RADIOS', 'radio', i + '_radios'),
            READ['HDG'] if kind == 'none' else F('ENGINE', {'turboprop': 'propeller', 'electric': 'battery'}.get(kind, 'engine'), i + '_engine')]
    row2 = list(FLAPS) if has('flaps') else [READ['IAS'], READ['ALT'], READ['VS']]
    row2.append(T('GEAR', 'GEAR_TOGGLE', 'GEAR HANDLE POSITION', on=True) if has('retract') else T('CARB', 'ANTI_ICE_TOGGLE_ENG1', 'GENERAL ENG ANTI ICE POSITION:1', icon='carbheat') if has('carb')
                else T('TAIL LK', 'TOGGLE_TAILWHEEL_LOCK', 'TAILWHEEL LOCK ON', icon='gear') if has('tail') else READ['GS'])
    row2.append(READ['OAT'] if has('nobrake') else PARK)
    system = F('SYSTEMS', 'settings', i + '_systems')
    if airliner:
        row3 = [power(kind, 1, False), total(a.get('gal', 4200)), T('SPOILER', 'SPOILERS_ARM_TOGGLE', 'SPOILERS ARMED', icon='spoiler'), T('AUTOBRK', 'INCREASE_AUTOBRAKE_CONTROL', 'AUTO BRAKE SWITCH CB', 'AUTO BRAKE SWITCH CB', prec=0, icon='brake', demo='2', holdev='DECREASE_AUTOBRAKE_CONTROL', on=True), system]
    elif heli:
        row3 = [G('ROTOR', 'ROTOR RPM PCT:1', 0, 110, demo=100), rpm(1, True) if kind == 'piston' else power('turboprop', 1, n == 1), total(a.get('gal', 80)), READ['HDG'], system]
    elif kind == 'none' and not has('spoilers'):
        row3 = [READ['G'], WIND, None, None, system]
    elif kind in ('none', 'electric'):
        row3 = [READ['HDG'] if kind != 'none' else T('VARIO', disp='VARIOMETER RATE', unit='Feet per minute', prec=0, icon='vs', demo='320') if has('spoilers') else READ['OAT'], T('SPOILER', 'SPOILERS_TOGGLE', 'SPOILERS HANDLE POSITION', icon='spoiler') if has('spoilers') else READ['G'], *TRIM, system]
    else:
        big = n > 2 or kind == 'jet' or has('total')
        row3 = [power(kind, 1, n == 1), total(a.get('gal', 90)) if big else tanks(0, *a.get('lr', (22, 19))), *TRIM, system]
    pages[i] = (name, row1 + row2 + row3)
    if has('ap'):
        if has('ini'):
            pages[i + '_ap'], pages[i + '_modes'] = (name + ' Autopilot', ini_ap(label, i + '_modes')), (name + ' Modes', ini_modes('AUTOPILOT'))
        elif has('atr'): pages[i + '_ap'] = (name + ' Autopilot', atr_modes(label))
        elif airliner: pages[i + '_ap'], pages[i + '_modes'] = (name + ' Autopilot', boeing_ap(label, i + '_modes')), (name + ' Modes', boeing_modes('AUTOPILOT'))
        else: pages[i + '_ap'] = (name + ' Autopilot', autopilot(label))
    pages[i + '_lights'], pages[i + '_radios'] = (name + ' Lights', lights(label, a['flags'])), (name + ' Radios', radios(label))
    if kind != 'none':
        pages[i + '_engine'] = (name + ' Engine', engine(label, i, kind, n, f))
        if kind != 'electric': pages[i + '_gauges'] = (name + ' Gauges', gauges('ENGINE', kind, n))
    pages[i + '_systems'] = (name + ' Systems', atr_systems(label, i) if has('atr') else systems(label, i, kind, n, f))
    if has('ice'): pages[i + '_ice'] = (name + ' Ice', ice('SYSTEMS', kind, n, f))
    if has('ground') or has('atr'): pages[i + '_ground'] = (name + ' Ground', ground('SYSTEMS'))
    pages[i + '_flight'] = (name + ' Flight', flight(label if not back else 'SYSTEMS', i))
    pages[i + '_runway'] = (name + ' Runway', runway('FLIGHT', row2[3], FLAPS_KEY if has('flaps') else READ['IAS']))
    if not back:
        if has('atr'): pages[i + '_systems'][1][1] = READ['OAT']
        else: pages[i + '_systems'][1].pop(1)
    if i in addons.CHANGES: addons.CHANGES[i](pages, i, label)
    return pages


def own_top(pages, i, back):
    """In a profile of its own, an aircraft's first page has nothing to go back to. FLIGHT takes that key."""
    if not back:
        pages[i][1][0] = F('FLIGHT', 'speed', i + '_flight')
        pages[i + '_systems'][1][1] = READ['OAT']
        pages[i + '_flight'][1][0] = BACK(pages[i][0])
    return pages


import addons  # uses the pages above
