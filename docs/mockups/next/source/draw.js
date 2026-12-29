/* node draw.js <png dir>: draws the ideas for the next version. Needs Playwright, and the two B612 fonts in docs/fonts. */
const fs = require('fs'), path = require('path'), { chromium } = require('playwright');
const f = require('./deck.js'), C = f.C, M = f.MODELS;
const T = (t, s, c, x, y, a = 'middle') => `<text x="${x}" y="${y + s * .345}" font-family="B612" font-weight="700" font-size="${s}" fill="${c}" text-anchor="${a}">${t}</text>`;
const R = (x, y, w, h, r, c, more = '') => `<rect x="${x}" y="${y}" width="${w}" height="${h}" rx="${r}" fill="${c}" ${more}/>`;
const plane = (x, y, s, turn = 90) => `<g transform="rotate(${turn} ${x} ${y})">${f.icon('tbm', s, C.white, x, y)}</g>`;
const ROAD = '#46525E';

/* The last five miles, seen from above. The aircraft moves right as it gets closer. */
function approach(x0, x1, y, h, big, rw) {
  const nm = d => x1 - d * (x1 - x0) / 5, half = h * .16;
  let s = `<path d="M ${x1} ${y} L ${x0} ${y - h * .34} L ${x0} ${y + h * .34} Z" fill="${C.green}" opacity=".13"/><path d="M ${x0} ${y} L ${x1} ${y}" stroke="${C.muted}" stroke-width="2" stroke-dasharray="9 8"/>`;
  for (const d of [4, 3, 2, 1]) s += R(nm(d) - 1.5, y - 7, 3, 14, 0, C.muted) + T(d, big, C.muted, nm(d), y + h * .4);
  s += R(x1, y - half, rw, half * 2, 2, ROAD, `stroke="${C.white}" stroke-width="2"`);
  for (let i = 0; i < 4; i++) s += R(x1 + 6, y - half + 4 + i * (half * 2 - 8) / 4, 14, (half * 2 - 8) / 4 - 2, 0, C.white);
  for (let x = x1 + 52 + big; x < x1 + rw - 12; x += 26) s += R(x, y - 1.5, 14, 3, 0, C.white);
  return s + T('21', big * 1.15, C.white, x1 + 26 + big * .8, y);
}
/* The whole runway while you're on it. */
function roll(x0, x1, y, h, big, at) {
  const w = x1 - x0; let s = R(x0, y - h / 2, w, h, 3, ROAD, `stroke="${C.white}" stroke-width="2"`) + R(x0 + w * .8, y - h / 2 + 1, w * .2 - 1, h - 2, 0, C.amber, 'opacity=".28"');
  for (const [x, d] of [[x0 + 6, 1], [x1 - 24, 1]]) for (let i = 0; i < 6; i++) s += R(x, y - h / 2 + 5 + i * (h - 10) / 6, 18, (h - 10) / 6 - 3, 0, C.white);
  for (let x = x0 + 74; x < x1 - 74; x += 34) s += R(x, y - 1.5, 18, 3, 0, C.white);
  s += R(x0 + 2, y - 2, w * at, 4, 0, C.cyan) + T('21', big, C.white, x0 + 48, y - h * .27) + T('03', big, C.white, x1 - 48, y - h * .27);
  for (const [q, l] of [[.42, 'L'], [.68, 'N']]) s += R(x0 + w * q - 9, y + h / 2, 18, 9, 0, ROAD) + T(l, big * .8, C.amber, x0 + w * q + 20, y + h / 2 + 6);
  return s;
}
const PAPI = (x, y, s) => [C.white, C.white, C.red, C.red].map((c, i) => `<circle cx="${x + i * s}" cy="${y}" r="${s * .36}" fill="${c}"/>`).join('');
/* The flight plan as one line. */
function route(x0, x1, y, done, points, big) {
  const w = x1 - x0; let s = R(x0, y - 3, w, 6, 3, C.track) + R(x0, y - 3, w * done, 6, 3, C.green);
  for (const [q, l, c] of points) s += `<path d="M ${x0 + w * q} ${y - 8} l 8 8 l -8 8 l -8 -8 Z" fill="${c || (q < done ? C.green : C.white)}"/>` + T(l, big, c || (q < done ? C.green : C.white), x0 + w * q, y + 24);
  return s;
}

/* A picture spread over the middle row of the 15-key deck. Units match a key: 144 wide, with a 48 gap. */
const spread = draw => s => { const m = M.mk2, k = m.key / 144, y = m.y + m.key + m.gy; let clip = '';
  for (let i = 0; i < 5; i++) clip += `<rect x="${i * 192 + 2}" y="2" width="140" height="140" rx="22"/>`;
  return s + `<clipPath id="row">${clip}</clipPath><g transform="translate(${m.x} ${y}) scale(${k})"><g clip-path="url(#row)">${R(0, 0, 912, 144, 0, 'url(#fd-n)')}${draw}</g></g>`; };
const strip = draw => s => s + `<clipPath id="st">${R(2, 2, 796, 96, 16, '#000')}</clipPath><g transform="translate(${M.plus.strip.x} ${M.plus.strip.y})">${R(0, 0, 800, 100, 0, '#000')}<g clip-path="url(#st)">${R(0, 0, 800, 100, 0, 'url(#fd-n)')}${draw}</g></g>`;
const dialNames = (...a) => a.map(([l, v, on], i) => T(l, 14, on ? C.green : C.muted, 200 * i + 16, 15, 'start') + T(v, 17, C.cyan, 200 * i + 58, 15, 'start')).join('') + [1, 2, 3].map(i => R(200 * i - 1, 4, 2, 20, 0, C.track)).join('');

const K = (label, icon, on, v) => ({ label, icon, on, v }), P = (label, icon, v) => ({ label, icon, v, plain: 1 }), F = (label, icon) => ({ t: 'folder', label, icon }), B = label => ({ t: 'back', label, icon: 'back' }), W = (label, v) => ({ label, v, plain: 1 }), Q = (label, a, b) => ({ t: 'radio', label, a, b });
const X = P('', '');
const boards = {
  Approach15: ['Your 15-key deck: the runway across a whole row', 'The five middle keys make one picture. The aircraft slides towards the runway.', 'mk2',
    [B('TBM 930'), P('RUNWAY', 'landing', '21'), P('DIST', 'nav', '3.4'), P('HEIGHT', 'altitude', '1080'), P('TO GO', 'clock', '2:24'), X, X, X, X, X, K('GEAR', 'gear', 1), P('FLAPS', 'flaps', 'LDG'), K('APR', 'approach', 1), P('XWIND', 'wind', '6 R'), Q('TOWER', '127.400')],
    spread(approach(10, 778, 60, 150, 26, 300) + plane(264, 60, 76) + PAPI(801, 116, 26)), ['Top row says which runway, how far, how high and how long.', 'White and red dots work like the PAPI lights beside a real runway: two of each is on the glidepath.', 'It picks the runway you\'re lined up with. Press RUNWAY to choose another.']],
  ApproachPlus: ['Stream Deck +: the runway on the touch strip', 'The dials keep their autopilot jobs while the strip shows the approach.', 'plus',
    [B('TBM 930'), K('AP', 'ap', 1), K('APR', 'approach', 1), K('GEAR', 'gear', 1), P('RUNWAY', 'landing', '21'), P('DIST', 'nav', '3.4'), P('XWIND', 'wind', '6 R'), Q('TOWER', '127.400')],
    strip(approach(16, 610, 58, 72, 14, 210) + plane(206, 56, 36) + PAPI(700, 36, 15) + dialNames(['HDG', '196°', 0], ['ALT', '2000', 0], ['VS', '−700', 1], ['SPD', '85', 0])), ['Tap the strip to change between the approach and the autopilot numbers.', 'The green wedge is the approach path. Drift off it and you see it straight away.']],
  LandingPlus: ['Stream Deck +: on the runway', 'The strip becomes the runway once the wheels touch.', 'plus',
    [B('TBM 930'), K('LANDING', 'landing', 1), P('FLAPS', 'flapsup'), K('PARK', 'brake'), P('LEFT FT', 'nav', '7200'), P('GS', 'speed', '64'), P('EXIT', 'taxi', 'L'), Q('GROUND', '121.700')],
    strip(roll(14, 786, 56, 58, 17, .36) + plane(14 + 772 * .36, 56, 40) + dialNames(['HDG', '196°', 0], ['ALT', '2000', 0], ['VS', '0', 0], ['SPD', '85', 0])), ['The blue line is the runway you\'ve used. The amber end is the last fifth.', 'LEFT FT counts down the runway ahead. It works for take-off too.', 'Taxiway exits come from the sim, so those are the hardest part and may come later.']],
  Plan15: ['SimBrief: your flight plan', 'Type your SimBrief name once. LOAD fetches the plan you made last.', 'mk2',
    [B('TBM 930'), K('LOAD', 'map', 1), P('FROM', 'home', 'YPPH'), P('TO', 'landing', 'YABA'), P('ETA', 'clock', '09:42Z'), X, X, X, X, X, P('CRUISE', 'altitude', 'FL240'), W('NEXT', 'TOD'), W('NEXT NM', '38'), P('FUEL', 'fuel', '+6'), F('WEATHER', 'wind')],
    spread(route(72, 840, 62, .56, [[0, 'YPPH', C.green], [.25, 'WPT 1'], [.5, 'WPT 2'], [.75, 'TOD', C.cyan], [1, 'YABA']], 25) + plane(72 + 768 * .56, 36, 44)), ['TOD is where to start down. Press CRUISE to set that altitude on the autopilot.', 'FUEL compares what you have now with the plan. Here it\'s 6 gallons better.']],
  Vatsim15: ['VATSIM: who\'s talking near you', 'The controllers online around you, nearest first.', 'mk2',
    [B('TBM 930'), Q('PERTH TWR', '127.400'), Q('PERTH APP', '118.700'), Q('CENTRE', '122.400'), Q('PERTH GND', '121.700'), P('ATIS', 'radio', 'K'), W('QNH', '1013'), W('WIND', '240/12'), W('RUNWAY', '21'), P('NEAR ME', 'c152', '14'), Q('COM1', '127.400', '118.700'), Q('XPDR', '3412'), P('IDENT', 'ident'), P('PLAN', 'map', 'FILED'), P('ONLINE', 'clock', '0:47')],
    s => s, ['Press a controller to put the frequency in COM1 standby.', 'The ATIS key turns amber when the letter changes.', 'Read only. Talking and connecting stay in your VATSIM pilot client.']],
  Charts15: ['Charts on the TBM\'s own screen', 'The keys choose the chart. The chart opens in the cockpit.', 'mk2',
    [B('TBM 930'), K('DEP APT', 'taxi'), K('SID', 'speed'), K('STAR', 'landing'), K('ARR APT', 'taxi'), K('APPROACH', 'approach', 1), P('PAGE', 'back'), P('PAGE', 'map', '1/2'), P('FIT', 'gps'), K('FOLLOW', 'nav', 1), P('ZOOM', 'minus'), P('ZOOM', 'plus'), P('LEFT', 'home', 'MAP'), P('RIGHT', 'home', 'CHART'), K('NIGHT', 'light')],
    s => s, ['Off by default. You\'d add one small folder to your Community folder to turn it on.', 'With Navigraph\'s G3000 plugin you get their charts. Without it, the LIDO or FAA charts that come with the sim.', 'LEFT and RIGHT choose what each half of the screen shows.']],
};
(async () => {
  const out = process.argv[2], b = await chromium.launch(), fonts = path.resolve(__dirname, '../../../fonts');
  const face = (n, w) => `@font-face{font-family:B612;font-weight:${w};src:url(data:font/woff2;base64,${fs.readFileSync(`${fonts}/B612-${n}.woff2`).toString('base64')})}`;
  for (const [name, [title, sub, model, keys, over, notes]] of Object.entries(boards)) {
    const m = M[model], page = { name: title, keys, dials: Array(m.dials || 0).fill({ label: '', v: '' }) };
    let s = f.deck(model, page); s = s.replace(/<\/svg>$/, '') ; s = over(s) + '</svg>';
    const g = await b.newPage({ viewport: { width: 1080, height: 800 }, deviceScaleFactor: 1.5 });
    await g.setContent(`<style>${face('Bold', 700)}${face('Regular', 400)}body{margin:0;background:#C9DCE8;color:#10161D;font:400 20px/1.45 B612}main{padding:44px 60px 48px}h1{font-size:34px;line-height:1.15;margin:0 0 8px}p{margin:0 0 26px;color:#33485A}ul{margin:26px 0 0;padding-left:24px}li{margin:6px 0}</style><main><h1>${title}</h1><p>${sub}</p>${s}<ul>${notes.map(n => `<li>${n}</li>`).join('')}</ul></main>`);
    await g.evaluate(() => document.fonts.ready); await g.screenshot({ path: `${out}/${name}.png`, fullPage: true }); await g.close();
  }
  await b.close();
})();
