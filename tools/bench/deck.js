// Plays the Stream Deck app and measures the plugin: node deck.js <Bench.dll> <dotnet> load|feel
const { WebSocketServer } = require('ws'), { spawn } = require('child_process'), fs = require('fs'), path = require('path');
const pages = JSON.parse(fs.readFileSync(path.join(__dirname, 'pages.json'))), port = 28200 + process.pid % 5000, sleep = ms => new Promise(r => setTimeout(r, ms));
const info = { application: { font: 'Arial', language: 'en', platform: 'windows', platformVersion: '10.0', version: '6.9.0.0' }, plugin: { uuid: 'tech.flighttracker.streamdeck', version: '0' }, devicePixelRatio: 1,
  colors: {}, devices: [{ id: 'dev1', name: 'Stream Deck', size: { columns: 5, rows: 3 }, type: 0 }] };
const child = spawn(process.argv[3] || 'dotnet', [process.argv[2], '-port', port, '-pluginUUID', 'bench', '-registerEvent', 'registerPlugin', '-info', JSON.stringify(info)], { stdio: ['ignore', 'pipe', 'inherit'] });
let alloc = 0, requests = 0, ws, images = [];
child.stdout.on('data', d => { for (const m of String(d).matchAll(/@(\d+) (\d+)/g)) [alloc, requests] = [+m[1], +m[2]]; });
child.on('exit', c => { if (c) { console.log('plugin exited', c); process.exit(1); } });
const cpu = () => { const f = fs.readFileSync(`/proc/${child.pid}/stat`, 'utf8').split(') ')[1].split(' '); return (+f[11] + +f[12]) * 10; };
const settings = {}, send = o => ws.send(JSON.stringify({ device: 'dev1', ...o }));
const each = (page, event) => pages[page].forEach((k, i) => k && send({ action: k[0], event, context: page + i, payload: { settings: settings[page + i] || k[1], coordinates: { column: i % 5, row: i / 5 | 0 }, controller: 'Keypad', state: 0, isInMultiAction: false } }));
const press = (page, i, event) => send({ action: pages[page][i][0], event, context: page + i, payload: { settings: settings[page + i], coordinates: { column: i % 5, row: i / 5 | 0 }, state: 0, isInMultiAction: false } });
const report = () => {
  console.log('memory', (+/VmRSS:\s+(\d+)/.exec(fs.readFileSync(`/proc/${child.pid}/status`))[1] / 1024).toFixed(0), 'MB');
  child.kill(); process.exit(0);
};
const mid = a => a.sort((x, y) => x - y)[a.length >> 1];
new WebSocketServer({ port }).on('connection', async socket => {
  ws = socket;
  const start = performance.now();
  ws.on('message', raw => {
    const m = JSON.parse(raw);
    if (m.event === 'setSettings') settings[m.context] = m.payload;
    if (m.event === 'setImage') images.push([performance.now(), m.context, raw.length]);
  });
  await sleep(500);
  if (process.argv[4] !== 'feel') for (const page of ['home', 'tbm_engine', 'tbm_lights', 'tbm_ap']) {
    each(page, 'willAppear'); await sleep(3000);
    const before = [cpu(), alloc, requests, performance.now()]; images = [];
    await sleep(10000);
    const s = (performance.now() - before[3]) / 1000;
    console.log(page.padEnd(11), `cpu ${((cpu() - before[0]) / s / 10).toFixed(1)}% of a core | ${(images.length / s).toFixed(1)} pictures/s | ${(images.reduce((a, b) => a + b[2], 0) / s / 1024).toFixed(0)} KB/s | ${((alloc - before[1]) / s / 1048576).toFixed(1)} MB/s allocated | ${((requests - before[2]) / s).toFixed(0)} requests/s`);
    each(page, 'willDisappear'); await sleep(300);
  }
  if (process.argv[4] === 'load') { report(); }
  const flips = [], presses = [];
  for (let n = 0; n < 9; n++) {
    // RATE shows a reading that never moves, so its last picture is the moment the page is right
    await sleep(300 + n * 13); images = []; const t = performance.now();
    each('home', 'willAppear'); await sleep(1500);
    flips.push(images.filter(i => i[1] === 'home11').at(-1)[0] - t);
    each('home', 'willDisappear');
  }
  each('tbm_lights', 'willAppear');
  for (let n = 0; n < 25; n++) {
    await sleep(700 + n * 17); images = []; const t = performance.now();
    press('tbm_lights', 6, 'keyDown'); setTimeout(() => press('tbm_lights', 6, 'keyUp'), 60); await sleep(500);
    presses.push(images.length ? images[0][0] - t : 999);
  }
  // One key with a variable the sim does not have must not stop the others
  pages.odd = [[pages.home[11][0], { Header: 'ODD', DisplayValue: 'NO SUCH THING' }], pages.home[11]];
  images = []; each('odd', 'willAppear'); await sleep(1000);
  const oddWorks = images.some(i => i[1] === 'odd1');
  // A switch that is only a local variable: press it on, then off
  pages.local = [[pages.home[11][0], { Header: 'BAT 1', ToggleValue: 'L:BAT_1_AUTO', FeedbackValue: 'L:BAT_1_AUTO' }]];
  each('local', 'willAppear'); await sleep(600); const looks = [images.at(-1)?.[2]];
  for (let n = 0; n < 2; n++) { press('local', 0, 'keyDown'); press('local', 0, 'keyUp'); await sleep(400); looks.push(images.filter(i => i[1] === 'local0').at(-1)?.[2]); }
  console.log('a local variable switch', looks[1] !== looks[0] && looks[2] === looks[0] ? 'goes on and off' : 'DOES NOT SWITCH', looks.join(' '));
  console.log('a key with an unknown variable leaves its neighbours', oddWorks ? 'working' : 'STUCK');
  console.log(`page change, until readings show: median ${mid(flips).toFixed(0)} ms, worst ${Math.max(...flips).toFixed(0)} ms`);
  console.log(`key press, until the key lights: median ${mid(presses).toFixed(0)} ms, worst ${Math.max(...presses).toFixed(0)} ms`);
  report();
});
