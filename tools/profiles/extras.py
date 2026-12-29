"""Pages that every aircraft shares: the walk-around, cameras, and add-ons that run beside the sim.

Names are from Microsoft's documents:
  covers   programming-apis/simvars/aircraft-simvars/aircraft-miscellaneous-variables (COVER ON)
  walking  programming-apis/key-events/miscellaneous-events (Character Actions)
  cameras  programming-apis/simvars/camera-variables (the notes on view types count pilot views 1, 2, 4 and 5)
SayIntentions publishes its own list. GSX's menu variables are the ones other GSX tools use; GSX doesn't document them."""
from keys import *
import pages as p

# Amber while it is still on the aircraft
cover = lambda head, n, icon='cover', **k: T(head, f'A:COVER ON:{n}', f'COVER ON:{n}', icon=icon, **k)
COVERS_OFF = T('ALL OFF', 'TOOLS_QUICK_PREFLIGHT', icon='off')
ALL_LIGHTS = ';'.join(f'{n}_SET' for n in ('BEACON_LIGHTS', 'NAV_LIGHTS', 'STROBES', 'TAXI_LIGHTS', 'LANDING_LIGHTS'))


def preflight(back, i, heli=False): return [
    BACK(back), HOTKEY('IN / OUT', 'door', 67, shift=True), F('WALK', 'walk', i + '_walk'),
    T('LIGHTS', ALL_LIGHTS, 'LIGHT NAV', icon='light', data='1', holdev=ALL_LIGHTS, holddata='0'), T('PIT HEAT', 'PITOT_HEAT_TOGGLE', 'PITOT HEAT'),
    cover('PITOT', 2, on=True), cover('STATIC', 3, on=True), cover('ENGINE', 1), cover('ROTOR', 4) if heli else cover('PROP', 6), cover('WINDSHLD', 7),
    cover('CHOCKS', 0, 'chock', on=True), cover('GEAR PIN', 5), T('OTHER', 'A:COVER GENERIC ON:0', 'COVER GENERIC ON:0', icon='cover'), COVERS_OFF, T('FUEL', disp='FUEL TOTAL QUANTITY', prec=0, icon='fuel', demo='24')]


def walk(back):
    go = lambda head, event, icon: T(head, event, hold=True, icon=icon)
    return [BACK(back), go('LEFT', 'PC_MOVE_LEFT', 'left'), go('FORWARD', 'PC_MOVE_FORWARD', 'trimup'), go('RIGHT', 'PC_MOVE_RIGHT', 'right'), go('LOOK UP', 'PC_FPV_LOOK_UP', 'trimup'),
            T('RUN', 'PC_RUN_SET', data='1', holdev='PC_RUN_SET', holddata='0', icon='walk'), None, go('BACK', 'PC_MOVE_BACKWARD', 'trimdown'), None, go('LOOK DN', 'PC_FPV_LOOK_DOWN', 'trimdown'),
            T('CROUCH', 'PC_CROUCH_TOGGLE', icon='trimdown'), go('LOOK L', 'PC_FPV_LOOK_LEFT', 'left'), None, go('LOOK R', 'PC_FPV_LOOK_RIGHT', 'right'), COVERS_OFF]


VIEW = 'A:CAMERA VIEW TYPE AND INDEX'
def zoom(change): return ';'.join(f'A:{which} CAMERA ZOOM,percent{change}' for which in ('COCKPIT', 'CHASE'))


def camera(back):
    state = lambda head, n, icon='camera', **k: T(head, f'A:CAMERA STATE={n}', f'CAMERA STATE=={n}', icon=icon, **k)
    view = lambda head, state, sub, kind, n, icon='camera': T(head, f'A:CAMERA STATE={state};' + (f'A:CAMERA SUBSTATE={sub};' if sub else '') + f'{VIEW}:0={kind};{VIEW}:1={n}', icon=icon)
    return [BACK(back), state('COCKPIT', 2, 'panel', on=True), state('OUTSIDE', 3, 'plane'), state('FIXED', 4, 'wing'), state('DRONE', 8),
            view('PILOT', 2, '', 1, 2), view('CLOSE', 2, '', 1, 1), view('LANDING', 2, '', 1, 4, 'landing'), view('COPILOT', 2, '', 1, 5), view('PANELS', 2, 5, 2, '0,1,2,3', 'panel'),
            view('ANGLES', 3, 3, 4, '0,1,2,3,4,5,6,7', 'plane'), T('ZOOM', zoom('-5'), hold=True, icon='minus'), T('RESET', 'A:CAMERA REQUEST ACTION=1', holdev=zoom('=50'), icon='home'), T('ZOOM', zoom('+5'), hold=True, icon='plus'),
            T('SMART', 'A:SMART CAMERA ACTIVE', 'SMART CAMERA ACTIVE', icon='camera')]


def gsx(back):
    under_way = lambda head, name, icon: T(head, fb=f'L:FSDT_GSX_{name}_STATE==5', icon=icon)
    return [BACK(back), T('MENU', 'L:FSDT_GSX_MENU_OPEN=1', icon='panel'), under_way('BOARD', 'BOARDING', 'cabin'), under_way('REFUEL', 'REFUELING', 'fuel'), under_way('DEPART', 'DEPARTURE', 'pushback'),
            *[T(str(n), f'L:FSDT_GSX_MENU_CHOICE={n - 1}', icon='none') for n in range(1, 11)]]


def sayintentions(back):
    on = lambda head, name, icon, **k: T(head, 'L:SIAI_' + name, 'L:SIAI_' + name, icon=icon, **k)
    volume = lambda head, name: T(head, f'L:SIAI_VOLUME_{name}=0,25,50,75,100', disp=f'L:SIAI_VOLUME_{name}', prec=0, icon='radio', demo='75')
    return [BACK(back), on('COPILOT', 'COPILOT', 'radio', on=True), on('ATC OFF', 'ATC_MASTER_OFF', 'off'), on('TAXI LN', 'TAXIPATH', 'taxi'), on('FREEZE', 'FREEZE_ALL', 'pause'),
            T('CLR T/O', fb='L:SIAI_CLEARED_FOR_TAKEOFF', icon='flc', on=True), T('CLR LAND', fb='L:SIAI_CLEARED_FOR_LANDING', icon='landing'), T('ON RADIO', fb='L:SIAI_RADIO_PTT', icon='radio'), T('CREW', 'L:SIAI_CREW_ATTEND+1', icon='cabin'), T('MECHANIC', 'L:SIAI_MECH_ATTEND+1', icon='settings'),
            volume('VOL COM1', 'COM1'), volume('VOL COM2', 'COM2'), volume('VOL CREW', 'COCKPIT'), RAD('COM1', '118.700', '126.250'), RAD('XPDR', '1200')]


def replay(back):
    """Pick on top, play in the middle, look from the bottom."""
    k = REPLAY
    return [BACK(back), k('Takeoff', 'TAKEOFF'), k('Landing', 'LANDING'), k('Clips', 'CLIPS'), k('Save', 'SAVE 1 MIN'),
            k('Rewind', 'Back 5 seconds'), k('Play', 'PLAY'), k('Forward', 'Forward 5 seconds'), k('Speed', 'SPEED'), k('Time', 'TIME'),
            k('Director', 'AUTO CAM'), k('Angles', 'ANGLES'), k('Cockpit', 'COCKPIT'), k('Wing', 'WING'), k('Live', 'GO LIVE')]


def extras(back, i, label): return [
    BACK(back), PLANE(label), F('GSX', 'pushback', i + '_gsx'), F('SAY INT', 'radio', i + '_say'), T('TABLET', 'MENU_SR_EFB_TOGGLE', icon='panel'),
    T('TAS', disp='AIRSPEED TRUE', prec=0, icon='speed', demo='131'), T('ZULU', disp='ZULU TIME', prec=1, demo='21:47Z'), p.RATE, p.READ['G'], T('PHOTO', 'CAPTURE_SCREENSHOT', icon='camera'),
    F('REPLAY', 'film', i + '_replay')]


def below(found, i, label, back, name='', heli=False):
    """The pages themselves, to go under a page that has PREFLIGHT, CAMERA and EXTRAS keys on it."""
    name = name + ' ' if name else ''
    found |= {i + '_preflight': (name + 'Preflight', preflight(back, i, heli)), i + '_walk': (name + 'Walk', walk('PREFLIGHT')), i + '_camera': (name + 'Cameras', camera(back)),
              i + '_extras': (name + 'Extras', extras(back, i, label)), i + '_replay': (name + 'Replay', replay('EXTRAS')), i + '_gsx': (name + 'GSX', gsx('EXTRAS')), i + '_say': (name + 'SayIntentions', sayintentions('EXTRAS'))}
    return found


def keys(i): return [F('PREFLIGHT', 'walk', i + '_preflight'), F('CAMERA', 'camera', i + '_camera'), F('EXTRAS', 'settings', i + '_extras')]


def add(found, i, label, heli=False):
    """Opens them from the bottom row of the FLIGHT page."""
    found[i + '_flight'][1][10:13] = keys(i)
    found[i + '_flight'][1][13] = T('PAUSE', 'PAUSE_TOGGLE')
    return below(found, i, label, 'FLIGHT', label, heli)


def quick_start():
    """Works in any aircraft: the sim's own controls, and the key that opens the right pages."""
    i, label = 'any', 'START'
    r = lambda head, var, icon, demo, prec=0, unit='': T(head, disp=var, unit=unit, prec=prec, icon=icon, demo=demo)
    start = lambda n: T(f'START {n}', f'TOGGLE_STARTER{n}', f'GENERAL ENG STARTER:{n}', icon='starter')
    found = {
        i: ('Quick start', [PLANE('C152'), F('AUTOPILOT', 'ap', 'any_ap'), F('LIGHTS', 'light', 'any_lights'), F('RADIOS', 'radio', 'any_radios'), F('ENGINE', 'engine', 'any_engine'),
            *p.FLAPS, p.GEAR, p.PARK, *keys(i)[:2], None, F('FLIGHT', 'speed', 'any_flight'), F('SYSTEMS', 'settings', 'any_systems')]),
        'any_ap': ('Autopilot', p.autopilot(label)), 'any_lights': ('Lights', p.lights(label, 'logo wing')), 'any_radios': ('Radios', p.radios(label)),
        'any_engine': ('Engine', [BACK(label), T('BATT', 'TOGGLE_MASTER_BATTERY', 'ELECTRICAL MASTER BATTERY', on=True), T('AVIONICS', 'TOGGLE_AVIONICS_MASTER', 'AVIONICS MASTER SWITCH', on=True), T('AUTO ON', 'ENGINE_AUTO_START', icon='starter'), T('AUTO OFF', 'ENGINE_AUTO_SHUTDOWN', icon='off'),
            start(1), start(2), r('RPM', 'GENERAL ENG RPM:1', 'engine', '2310'), r('TRQ', 'TURB ENG MAX TORQUE PERCENT:1', 'engine', '82'), r('N1', 'TURB ENG CORRECTED N1:1', 'engine', '86'),
            p.total(56), r('GPH', 'ENG FUEL FLOW GPH:1', 'fuel', '12'), r('EGT', 'ENG EXHAUST GAS TEMPERATURE:1', 'temperature', '640', unit='Celsius'), r('OIL P', 'ENG OIL PRESSURE:1', 'oil', '72'), r('OIL °C', 'ENG OIL TEMPERATURE:1', 'temperature', '84')]),
        'any_systems': ('Systems', [BACK(label), F('GROUND', 'pushback', 'any_ground'), T('WARN', 'MASTER_WARNING_ACKNOWLEDGE', 'MASTER WARNING ACTIVE', icon='warning'), T('CAUTION', 'MASTER_CAUTION_ACKNOWLEDGE', 'MASTER CAUTION ACTIVE', icon='caution'), T('DOOR', 'TOGGLE_AIRCRAFT_EXIT', 'EXIT OPEN:0', icon='door'),
            p.PITOT, T('WINGS', 'TOGGLE_STRUCTURAL_DEICE', 'STRUCTURAL DEICE SWITCH', icon='deice'), T('PROP', 'TOGGLE_PROPELLER_DEICE', 'PROP DEICE SWITCH:1', icon='propeller'), T('CARB', 'ANTI_ICE_TOGGLE_ENG1', 'GENERAL ENG ANTI ICE POSITION:1', icon='carbheat'), p.READ['OAT'],
            *p.TRIM, T('SPOILER', 'SPOILERS_TOGGLE', 'SPOILERS HANDLE POSITION', icon='spoiler'), T('YD', 'YAW_DAMPER_TOGGLE', 'AUTOPILOT YAW DAMPER'), T('GYRO', 'HEADING_GYRO_SET', icon='heading')]),
        'any_ground': ('Ground', p.ground('SYSTEMS')), 'any_flight': ('Flight', p.flight(label, i)), 'any_runway': ('Runway', p.runway('FLIGHT'))}
    # The walk-around and cameras open from the first page here, so FLIGHT has the readings they push out elsewhere
    found['any_flight'][1][10:13] = [T('TAS', disp='AIRSPEED TRUE', prec=0, icon='speed', demo='131'), p.RATE, keys(i)[2]]
    return found


def finish_quick_start(found):
    """After NOW is in, so its keys aren't taken from these pages."""
    below(found, 'any', 'C152', 'START')
    found['any_extras'][1][0] = BACK('FLIGHT')
    return found
