"""The kinds of key a page is made of. `demo` and `on` are only for the preview pictures."""
import uuid
NS = uuid.UUID('6f0b5d1e-6a0d-4d6b-9f55-3c1b7a2d9e10')
P = 'tech.flighttracker.streamdeck.'

def T(header, event='', fb='', disp='', unit='', prec='', icon='', hold=False, demo=None, on=False, data='', holdev='', holddata=''):
    s = dict(Header=header, ToggleValue=event, FeedbackValue=fb, DisplayValue=disp, DisplayValueUnit=unit,
             DisplayValuePrecision=str(prec), Icon=icon, ToggleValueData=data)
    if hold: s.update(HoldValue=event, HoldValueData=data, HoldValueRepeat=True)
    if holdev: s.update(HoldValue=holdev, HoldValueData=holddata, HoldValueSuppressToggle=True)
    return dict(kind='toggle', uuid=P+'generic.toggle', name='Generic Toggle Button', s={k: v for k, v in s.items() if v != ''}, demo=demo, on=on)
def PT(typ, demo=None, on=False): return dict(kind='preset', uuid=P+'preset.toggle', name='Preset Toggle Buttons', s=dict(Type=typ), demo=demo, on=on)
def UP(typ): return dict(kind='adjust', uuid=P+'preset.increase', name='Increase value', s=dict(Type=typ))
def DN(typ): return dict(kind='adjust', uuid=P+'preset.decrease', name='Decrease value', s=dict(Type=typ))
def RAD(typ, a, b=''): return dict(kind='radio', uuid=P+'generic.navcom', name='NAV & COM', s=dict(Type=typ), demo=[a, b])
def G(header, var, lo, hi, prec=0, unit='', demo=0):
    s = dict(Type='Generic', Header=header, DisplayValue=var, MinValue=str(lo), MaxValue=str(hi), ValuePrecision=str(prec))
    if unit: s['ValueUnit'] = unit
    return dict(kind='gauge', uuid=P+'generic.gauge', name='Generic Gauge', s=s, demo=demo)
def FUEL(hi, split, prec, a, b):
    return dict(kind='tanks', uuid=P+'generic.gauge', name='Generic Gauge', demo=[a, b], s=dict(
        Type='Custom', Header='L', HeaderBottom='R', DisplayValue='FUEL LEFT QUANTITY', DisplayValueBottom='FUEL RIGHT QUANTITY',
        MinValue='0', MaxValue=str(hi), DisplayHorizontalValue=True, ChartSplitValue=split, ChartThicknessValue='13',
        ChartChevronSizeValue='3', AbsValText='false', ValuePrecision=str(prec)))
def F(label, icon, page): return dict(kind='folder', label=label, icon=icon, page=page)
def BACK(label): return dict(kind='back', label=label, icon='back')
def RWY(typ): return dict(kind='runway', uuid=P+'runway', name='Runway', s=dict(Type=typ), demo=[3.4, 0, 1140])
PHASE = dict(kind='phase', uuid=P+'phase', name='Phase of flight', s={})
def NOW(by): return dict(kind='now', uuid=P+'now', name='Key for now', by=by, s=dict(Keys={phase: dict(UUID=k['uuid'], Settings=k['s']) for phase, k in by.items()}))
def PLANE(demo): return dict(kind='plane', uuid=P+'plane', name='My plane', s={}, demo=demo)
def HOTKEY(label, icon, code, shift=False, ctrl=False):
    """A keyboard shortcut, sent by the Stream Deck app itself. For the few things the sim gives plugins no way to do."""
    key = lambda **k: dict(dict(KeyCmd=False, KeyCtrl=False, KeyModifiers=0, KeyOption=False, KeyShift=False, NativeCode=146, QTKeyCode=33554431, VKeyCode=-1), **k)
    first = key(KeyShift=shift, KeyCtrl=ctrl, KeyModifiers=shift + 2 * ctrl, NativeCode=code, QTKeyCode=code, VKeyCode=code)
    return dict(kind='hotkey', uuid='com.elgato.streamdeck.system.hotkey', name='Hotkey', label=label, icon=icon, s=dict(Coalesce=True, Hotkeys=[first, key(), key(), key()]))
def REPLAY(typ, head, **s): return dict(kind='replay', uuid=P+'replay', name='Replay', s=dict(Type=typ, **s), head=head)
REPORT = dict(kind='report', uuid=P+'report', name='Report a problem', s={})
HORIZON = dict(kind='horizon', uuid=P+'artificial.horizon', name='Horizon Button', s={}, demo=[-4, 8])
WIND = dict(kind='wind', uuid=P+'wind.direction', name='Wind Button', s={}, demo=[230, 14])
