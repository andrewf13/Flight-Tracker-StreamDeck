/* Draws Flight keys, dial strips, the Neo info bar and whole decks as SVG strings.
   Geometry matches ImageLogic.cs in the plugin (keys are 144 units square). Needs data.js first. */
(function (root) {
const D = root.FD_DATA || require('./data.js'), W = D.w, IC = D.icons, CAP = .69;
const C = { top:'#1E2731', bot:'#10161D', onTop:'#14503A', onBot:'#0A2B20', alTop:'#5A4210', alBot:'#2E2108', track:'#33414F',
  muted:'#9DB0C2', white:'#F2F6FA', green:'#4BE38F', cyan:'#55D6F2', amber:'#FFC24A', red:'#FF5F57', blue:'#5C9EFF' };
const ALERT = ['brake','warning','caution','starter','pause'];
const r = n => Math.round(n * 100) / 100;
const width = (t, s) => [...String(t)].reduce((a, c) => a + (W[c] || .6), 0) * s;
const fit = (t, s, m) => { const w = width(t, s); return w <= m ? s : s * m / w; };
const esc = t => String(t).replace(/&/g, '&amp;').replace(/</g, '&lt;');
function text(t, s, col, x, y, max = 128, anchor = 'middle') {
  if (t == null || t === '') return '';
  s = fit(t, s, max);
  return `<text x="${r(x)}" y="${r(y + s * CAP / 2)}" font-family="B612, Verdana, sans-serif" font-weight="700" font-size="${r(s)}" fill="${col}" text-anchor="${anchor}">${esc(t)}</text>`;
}
const icon = (n, s, col, x, y) => IC[n] ? `<path fill="${col}" transform="translate(${r(x - s / 2)} ${r(y - s / 2)}) scale(${r(s / 24)})" d="${IC[n]}"></path>` : '';
const box = (x, y, w, h, rad, f, more = '') => `<rect x="${r(x)}" y="${r(y)}" width="${r(w)}" height="${r(h)}" rx="${rad}" fill="${f}" ${more}></rect>`;
const defs = `<defs>${[['n', C.top, C.bot], ['g', C.onTop, C.onBot], ['a', C.alTop, C.alBot]].map(([i, a, b]) => `<linearGradient id="fd-${i}" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="${a}"></stop><stop offset="1" stop-color="${b}"></stop></linearGradient>`).join('')}
<linearGradient id="fd-body" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#34373B"></stop><stop offset=".04" stop-color="#232528"></stop><stop offset="1" stop-color="#17181A"></stop></linearGradient>
<linearGradient id="fd-neo" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#FFFFFF"></stop><stop offset="1" stop-color="#DDE3E8"></stop></linearGradient>
<linearGradient id="fd-rim" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#6A7076"></stop><stop offset=".5" stop-color="#33373B"></stop><stop offset="1" stop-color="#141517"></stop></linearGradient>
<linearGradient id="fd-cap" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#3C4146"></stop><stop offset="1" stop-color="#202326"></stop></linearGradient></defs>`;
const tile = s => box(2, 2, 140, 140, 22, `url(#fd-${s})`);
const pt = (a, R, cx = 72, cy = 72) => [cx + R * Math.cos(a * Math.PI / 180), cy + R * Math.sin(a * Math.PI / 180)].map(r).join(' ');
const arc = (col, a, sw, R = 56) => `<path d="M ${pt(a, R)} A ${R} ${R} 0 ${sw > 180 ? 1 : 0} 1 ${pt(a + sw, R)}" fill="none" stroke="${col}" stroke-width="11" stroke-linecap="round"></path>`;

/* One key. k = {t: kind, ...}; see README for each kind. */
function key(k) {
  if (!k) return tile('n').replace(/fill="[^"]+"/, 'fill="#0B0E12"');
  const t = k.t || 'key';
  if (t === 'key' || t === 'folder' || t === 'back') {
    const state = t === 'key' && !k.plain, al = k.on && ALERT.includes(k.icon), ac = al ? C.amber : C.green, col = k.on ? ac : C.muted, hc = k.on ? ac : C.white;
    let s = tile(k.on ? (al ? 'a' : 'g') : 'n');
    if (k.v != null) {
      if (k.icon) { const f = fit(k.label, 26, 94), w = width(k.label, f), l = 72 - (34 + w) / 2; s += icon(k.icon, 28, col, l + 14, 34) + text(k.label, f, hc, l + 34 + w / 2, 34); }
      else s += text(k.label, 28, hc, 72, 34);
      s += text(k.v, 46, state ? C.cyan : C.white, 72, 82);
    } else s += icon(k.icon, 62, col, 72, 47) + text(k.label, 27, hc, 72, 98);
    if (state) s += box(48, 122, 48, 7, 3.5, k.on ? ac : C.track);
    if (t === 'folder') s += box(48, 122, 48, 7, 3.5, C.blue);
    return s;
  }
  if (t === 'adjust') return tile('n') + text(k.label, 27, C.muted, 72, 36) + icon(k.up ? 'plus' : 'minus', 82, C.white, 72, 88);
  if (t === 'radio') return tile('n') + text(k.label, 25, C.white, 72, 28) + (k.b ? text(k.a, 34, C.green, 72, 66) + box(20, 87, 104, 2, 0, C.track) + text(k.b, 30, C.cyan, 72, 110) : text(k.a, 46, C.green, 72, 84));
  if (t === 'gauge') { const q = Math.max(0, Math.min(1, (k.n - (k.min || 0)) / (k.max - (k.min || 0)))), o = k.n > k.max;
    return tile('n') + arc(C.track, 135, 270) + (q > .004 ? arc(o ? C.red : C.cyan, 135, 270 * q) : '') + text(k.v || k.n, 42, o ? C.red : C.white, 72, 70, 88) + text(k.label, 25, C.muted, 72, 122, 76); }
  if (t === 'fuel') { const p = (v, d) => { const x = 16 + v / k.max * 112, y = 72 + d * 4.5; return `<path fill="${C.white}" d="M ${r(x)} ${y} L ${r(x - 10)} ${y + d * 16} L ${r(x + 10)} ${y + d * 16} Z"></path>`; };
    return tile('n') + box(16, 65.5, 13.5, 13, 0, C.red) + box(29.5, 65.5, 26.5, 13, 0, C.amber) + box(56, 65.5, 72, 13, 0, C.green) + p(k.l, -1) + p(k.r, 1) + text('L', 25, C.muted, 32, 24) + text(k.l, 32, C.white, 92, 24, 78) + text('R', 25, C.muted, 32, 120) + text(k.r, 32, C.white, 92, 120, 78); }
  if (t === 'horizon') { const id = 'fd-h' + (++key.n);
    return `<clipPath id="${id}">${box(2, 2, 140, 140, 22, '#000')}</clipPath><g clip-path="url(#${id})">${box(0, 0, 144, 144, 0, '#2F8FD8')}<g transform="rotate(8 72 72)">${box(-80, 88, 320, 320, 0, '#7A4E2B')}${box(-80, 86.5, 320, 3, 0, C.white)}${[48, 68, 108].map((y, i) => box(i === 1 ? 61 : 50, y, i === 1 ? 22 : 44, 2.5, 0, C.white)).join('')}</g><path fill="${C.amber}" d="M 72 20 L 64 7 L 80 7 Z"></path>${box(16, 66.5, 42, 11, 5.5, '#000')}${box(86, 66.5, 42, 11, 5.5, '#000')}${box(18, 68.5, 38, 7, 3.5, C.amber)}${box(88, 68.5, 38, 7, 3.5, C.amber)}<circle cx="72" cy="72" r="7" fill="${C.amber}" stroke="#000" stroke-width="2"></circle></g>`; }
  if (t === 'wind') return tile('n') + text(k.kt, 46, C.white, 38, 40, 54) + text('KT', 22, C.muted, 40, 74) + text(k.deg + '°', 30, C.cyan, 44, 112, 76) + `<circle cx="104" cy="52" r="30" fill="none" stroke="${C.track}" stroke-width="4"></circle><path fill="${C.cyan}" transform="rotate(${k.deg} 104 52)" d="M 104 78 L 88 32 L 104 42 L 120 32 Z"></path>` + text('N', 22, C.muted, 108, 112);
  throw new Error(t);
}
key.n = 0;

/* One 200x100 strip segment above a dial.
   s = {label, icon, v, unit, on, sel, bar:{q,zones?}, tape:{at,step,per,wrap,pad}, sub, sw} */
function strip(s, style = 'readout') {
  const al = s.alert, ac = al ? C.amber : C.green, col = s.on ? ac : C.muted, vc = s.sel === false ? C.white : C.cyan;
  let o = box(2, 2, 196, 96, 16, `url(#fd-${s.on ? (al ? 'a' : 'g') : 'n'})`);
  if (s.standby) { // radio: active on top, standby is what the dial changes
    return o + icon(s.icon, 22, C.muted, 24, 24) + text(s.label, 19, C.white, 38, 24, 56, 'start') + text(s.v, 20, C.green, 186, 24, 84, 'end') + box(14, 43, 172, 2, 0, C.track) + text(s.standby, 38, C.cyan, 186, 71, 130, 'end') + icon('swap', 26, C.muted, 30, 71);
  }
  const tape = style === 'tape' && s.tape;
  o += icon(s.icon, 24, col, 25, 23) + text(s.label, 20, s.on ? ac : C.white, 42, 23, 74, 'start');
  if (s.mode) o += text(s.mode, 16, s.on ? ac : C.muted, 186, 23, 66, 'end');
  if (tape) {
    const id = 'fd-t' + (++key.n), T = s.tape, px = 13; let g = '';
    for (let i = -9; i <= 9; i++) { let n = (Math.round(T.at / T.step) + i) * T.step, x = 100 + (n - T.at) / T.step * px; const big = Math.round(n / T.step) % T.per === 0; if (T.wrap) n = (n + T.wrap) % T.wrap;
      g += box(x - 1, 42, 2, big ? 13 : 8, 0, big ? C.white : C.muted); const lb = T.pad ? String(n).padStart(T.pad, '0') : n, hw = width(lb, 14) / 2, off = Math.abs(x - 100); if (big && off - hw > 38 && off + hw < 95) g += text(lb, 14, C.muted, x, 74, 60); }
    o += `<clipPath id="${id}">${box(6, 38, 188, 56, 10, '#000')}</clipPath><g clip-path="url(#${id})">${g}</g>` + `<path fill="${C.cyan}" d="M 100 53 L 91 40 L 109 40 Z"></path>` + box(64, 57, 72, 34, 9, '#080B0F', `stroke="${C.cyan}" stroke-width="2"`) + text(s.v, 24, C.cyan, 100, 74.5, 62);
    return o;
  }
  const val = s.unit === '°' ? s.v + '°' : s.v, vs = 40; if (s.unit === '°') s = { ...s, unit: '' };
  const uw = s.unit ? width(s.unit, 17) + 6 : 0, f = fit(val, vs, 168 - uw), w = width(val, f);
  o += text(val, f, vc, 16, 58, 999, 'start') + (s.unit ? text(s.unit, 17, C.muted, 16 + w + 6, 58 + (f - 17) * CAP / 2, 60, 'start') : '');
  const b = s.bar || {}, X = 16, B = 168;
  if (b.zones) { let x = X; for (const [q, c] of b.zones) { o += box(x, 83, q * B, 6, 0, C[c]); x += q * B; } } else o += box(X, 83, B, 6, 3, C.track);
  if (b.from != null) { const a = X + Math.min(b.from, b.q) * B, e = X + Math.max(b.from, b.q) * B; o += box(a, 83, Math.max(6, e - a), 6, 3, vc); o += box(X + b.from * B - 1, 80, 2, 12, 0, C.white); }
  else if (b.q != null && !b.zones && !b.pin) o += box(X, 83, Math.max(6, b.q * B), 6, 3, vc);
  if (b.q != null) o += `<circle cx="${r(X + b.q * B)}" cy="86" r="7" fill="${C.white}" stroke="#10161D" stroke-width="2"></circle>`;
  return o;
}

/* Neo info bar, 232x50. items: [{label, v, col?}] up to three */
function infobar(items) {
  const n = items.length, w = 232 / n; let o = box(0, 0, 232, 50, 0, '#0B0E12');
  items.forEach((it, i) => { const x = w * i + w / 2; o += text(it.label, 13, it.on ? C.green : C.muted, x, 14, w - 10) + text(it.v, 23, it.on ? C.green : it.sel ? C.cyan : C.white, x, 34, w - 10); if (i) o += box(w * i - .5, 10, 1, 30, 0, C.track); });
  return o;
}
const at = (x, y, s, c) => `<g transform="translate(${r(x)} ${r(y)}) scale(${r(s)})">${c}</g>`;
function knob(cx, cy, R) {
  let k = ''; for (let a = 0; a < 360; a += 10) k += `<path d="M ${pt(a, R * .99, cx, cy)} L ${pt(a, R * .88, cx, cy)}" stroke="#0B0C0D" stroke-width="2"></path>`;
  return `<ellipse cx="${cx}" cy="${cy + R * .22}" rx="${R * 1.04}" ry="${R}" fill="#060708" opacity=".55"></ellipse><circle cx="${cx}" cy="${cy}" r="${R}" fill="url(#fd-rim)"></circle>${k}<circle cx="${cx}" cy="${cy}" r="${R * .82}" fill="url(#fd-cap)" stroke="#50565B" stroke-width="1.5"></circle>`;
}
/* Whole decks, drawn on their real screen pixels. */
const MODELS = {
  mk2: { cols: 5, rows: 3, key: 120, gx: 40, gy: 36, w: 960, h: 640, x: 100, y: 104 },
  plus: { cols: 4, rows: 2, key: 120, gx: 80, gy: 40, w: 960, h: 768, x: 120, y: 78, strip: { x: 80, y: 402, w: 800 }, dials: 4, dy: 630, dr: 62 },
  plusxl: { cols: 9, rows: 4, key: 112, gx: 30, gy: 30, w: 1440, h: 996, x: 96, y: 66, strip: { x: 120, y: 660, w: 1200 }, dials: 6, dy: 874, dr: 58 },
  neo: { cols: 4, rows: 2, key: 120, gx: 40, gy: 36, w: 800, h: 540, x: 100, y: 82, neo: 1 },
};
function deck(model, page, o = {}) {
  const m = MODELS[model], light = m.neo; let s = defs;
  s += box(14, 30, m.w - 28, m.h - 34, 52, '#22384A', 'opacity=".28"');
  s += box(10, 6, m.w - 20, m.h - 28, 48, light ? 'url(#fd-neo)' : 'url(#fd-body)', light ? 'stroke="#BFC9D1" stroke-width="2"' : 'stroke="#0C0D0E" stroke-width="2"');
  if (page.keys.length > m.cols * m.rows) throw new Error('too many keys: ' + page.name);
  for (let i = 0; i < m.cols * m.rows; i++) {
    const x = m.x + (i % m.cols) * (m.key + m.gx), y = m.y + Math.floor(i / m.cols) * (m.key + m.gy);
    s += box(x - 5, y - 5, m.key + 10, m.key + 10, 24, '#000', light ? 'stroke="#AEB9C2" stroke-width="2"' : 'stroke="#3A3E42" stroke-width="1.5"') + at(x, y, m.key / 144, key(page.keys[i]));
  }
  if (m.strip) { const S = m.strip; s += box(S.x - 10, S.y - 10, S.w + 20, 120, 20, '#000', 'stroke="#3A3E42" stroke-width="1.5"');
    page.dials.forEach((d, i) => { s += at(S.x + i * 200, S.y, 1, strip(d, o.style)) + knob(S.x + i * 200 + 100, m.dy, m.dr); }); }
  if (m.neo) { const y = 418, sc = 1.3; s += box(m.w / 2 - 151 - 6, y - 6, 302 + 12, 65 + 12, 16, '#000') + at(m.w / 2 - 151, y, sc, infobar(page.info));
    for (const [x, d] of [[170, 'M 8 -12 L -6 0 L 8 12'], [m.w - 170, 'M -8 -12 L 6 0 L -8 12']]) s += box(x - 46, y + 12, 92, 40, 20, '#EEF2F5', 'stroke="#AEB9C2" stroke-width="2"') + `<path transform="translate(${x} ${y + 32})" d="${d}" fill="none" stroke="#5B6B79" stroke-width="4" stroke-linecap="round" stroke-linejoin="round"></path>`; }
  return svg(m.w, m.h, s, o.alt || page.name);
}
const svg = (w, h, inner, alt, px) => `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 ${w} ${h}" ${px ? `width="${px}" height="${r(px * h / w)}"` : `style="display: block; width: 100%; height: auto"`} role="img" aria-label="${esc(alt || '').replace(/"/g, '&quot;')}">${inner}</svg>`;
const keySvg = (k, px) => svg(144, 144, defs + key(k), k ? k.label || k.t : 'Empty key', px);
const stripSvg = (s, px, style) => svg(200, 100, defs + strip(s, style), `${s.label} ${s.v}`, px);
const infoSvg = (i, px) => svg(232, 50, infobar(i), 'Info bar', px);
root.FlightDeck = { key, strip, infobar, deck, keySvg, stripSvg, infoSvg, knob, svg, defs, icon, icons: Object.keys(IC), C, MODELS };
if (typeof module !== 'undefined') module.exports = root.FlightDeck;
})(typeof window !== 'undefined' ? window : globalThis);
