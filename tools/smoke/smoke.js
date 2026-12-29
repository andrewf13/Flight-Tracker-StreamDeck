// Pretends to be the Stream Deck app: starts the plugin, shows it one of each key, and expects pictures back.
const { WebSocketServer } = require('ws'), { spawn } = require('child_process'), fs = require('fs'), path = require('path');
const P = 'tech.flighttracker.streamdeck.', exe = path.resolve(process.argv[2]);
const keys = {
  toggle: [P + 'generic.toggle', { Header: 'LANDING', ToggleValue: 'LANDING_LIGHTS_TOGGLE', FeedbackValue: 'LIGHT LANDING' }],
  gauge: [P + 'generic.gauge', { Type: 'Generic', Header: 'RPM', DisplayValue: 'GENERAL ENG RPM:1', MinValue: '0', MaxValue: '2550', ValuePrecision: '0' }],
  tanks: [P + 'generic.gauge', { Type: 'Custom', Header: 'L', HeaderBottom: 'R', DisplayValue: 'FUEL LEFT QUANTITY', DisplayValueBottom: 'FUEL RIGHT QUANTITY', MinValue: '0', MaxValue: '13', DisplayHorizontalValue: true }],
  increase: [P + 'preset.increase', { Type: 'Heading' }],
  decrease: [P + 'preset.decrease', { Type: 'Altitude' }],
  radio: [P + 'generic.navcom', { Type: 'COM1' }],
  horizon: [P + 'artificial.horizon', {}],
  wind: [P + 'wind.direction', {}],
  runway: [P + 'runway', { Type: 'Part3' }],
  distance: [P + 'runway', { Type: 'Distance' }],
  report: [P + 'report', {}],
  phase: [P + 'phase', {}],
  plane: [P + 'plane', {}],
  replay: [P + 'replay', { Type: 'Landing' }],
  now: [P + 'now', { Keys: { Parked: { UUID: P + 'generic.navcom', Settings: { Type: 'XPDR' } } } }],
  seven: [P + 'number.7', {}],
};
const got = {}, device = 'dev1';
const wss = new WebSocketServer({ port: 28196 });
const info = { application: { font: 'Arial', language: 'en', platform: 'windows', platformVersion: '10.0', version: '6.9.0.0' }, plugin: { uuid: 'tech.flighttracker.streamdeck', version: '0.55' }, devicePixelRatio: 1,
  colors: { buttonPressedBackgroundColor: '#303030FF', buttonPressedBorderColor: '#646464FF', buttonPressedTextColor: '#969696FF', disabledColor: '#F7821B59', highlightColor: '#F7821BFF', mouseDownColor: '#CF6304FF' },
  devices: [{ id: device, name: 'Stream Deck', size: { columns: 5, rows: 3 }, type: 0 }] };
let drawn = false, opened;
const started = Date.now();
const child = spawn(exe, ['-port', '28196', '-pluginUUID', 'smoke', '-registerEvent', 'registerPlugin', '-info', JSON.stringify(info)], { cwd: path.dirname(exe), stdio: 'inherit' });
const finish = (code, why) => { console.log(why, got); child.kill(); process.exit(code); };
child.on('exit', c => finish(1, 'plugin exited early with ' + c));
wss.on('connection', ws => ws.on('message', raw => {
  const m = JSON.parse(raw);
  if (m.event === 'registerPlugin') Object.entries(keys).forEach(([context, [action, settings]], i) =>
    ws.send(JSON.stringify({ action, event: 'willAppear', context, device, payload: { settings, coordinates: { column: i % 5, row: i / 5 | 0 }, controller: 'Keypad', state: 0, isInMultiAction: false } })));
  if (m.event === 'setImage' && m.payload.image?.length > 1000) got[m.context] = m.payload.image.length;
  if (m.event === 'switchToProfile') opened = m.payload.profile;
  if (Object.keys(keys).every(k => got[k])) {
    if (!drawn) for (const event of ['keyDown', 'keyUp']) ws.send(JSON.stringify({ action: P + 'plane', event, context: 'plane', device, payload: { settings: {}, coordinates: { column: 0, row: 0 }, state: 0, isInMultiAction: false } }));
    if (!drawn) console.log(`every key drew ${Date.now() - started} ms after the plugin was started`);
    drawn = true;
  }
}));
// The log says whether SimConnect loaded and the tray icon was found
const logs = () => { const dir = path.join(path.dirname(exe), 'logs'); return fs.existsSync(dir) ? fs.readdirSync(dir).map(f => fs.readFileSync(path.join(dir, f), 'utf8')).join('') : ''; };
setInterval(() => {
  if (!drawn || !opened || !logs().includes('Waiting for the sim to start')) return;
  // Without a sim, MY PLANE opens the quick start page. The file has to be in the plugin.
  if (!fs.existsSync(path.join(path.dirname(exe), opened + '.streamDeckProfile'))) finish(1, 'the plugin has no ' + opened);
  const bad = logs().split('\n').filter(l => /\[(WRN|ERR|FTL)\]/.test(l));
  finish(bad.length ? 1 : 0, bad.length ? bad.join('\n') : 'plugin is up and waiting for the sim');
}, 500);
setTimeout(() => finish(1, `timed out\n${logs()}`), 45000);
