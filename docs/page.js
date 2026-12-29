const $ = id => document.getElementById(id);
const GROUPS = { Standard: 'Standard', Deluxe: 'Deluxe', 'Premium Deluxe': 'Premium Deluxe', Aviator: 'Aviator', 'Add-on': 'Add-on' };
const note = a => a.name === 'Flight' ? 'C152, TBM, A350, A380' : a.name === 'Quick start' ? 'Any aircraft' : GROUPS[a.edition];
let craft, page, trail;

function open(a, first = 0) {
  craft = a; trail = [];
  turn(first);
  $('picked').textContent = 'All the pages come with the plugin. You can also get one set by itself.';
  $('get').href = 'profiles/' + a.file;
  $('get').setAttribute('download', '');
  $('get').textContent = 'Download ' + a.name.replace(/ \(.*/, '');
  for (const b of $('list').querySelectorAll('button')) b.setAttribute('aria-current', b.dataset.name === a.name);
}

function turn(n, focus) {
  page = n;
  const [title, keys] = craft.pages[n];
  $('keys').replaceChildren(...keys.map(k => {
    if (k === -1) return document.createElement('span');
    const [i, to, isPhase] = Array.isArray(k) ? k : [k];
    const key = document.createElement(to === undefined ? 'span' : 'button');
    const img = new Image(144, 144);
    img.src = `keys/${i}.webp`;
    if (isPhase) key.dataset.phase = '';
    img.alt = isPhase ? `${LABELS[i]}. Show the next phase` : to === undefined ? LABELS[i] : to < 0 ? `Back to ${LABELS[i]}` : `Open ${LABELS[i]}`;
    key.append(img);
    if (to >= 0) key.onclick = () => { if (!isPhase) trail.push(page); turn(to, isPhase ? 'phase' : 'first'); };
    if (to < 0) key.onclick = () => turn(trail.pop() ?? 0, 'first');
    return key;
  }));
  $('where').textContent = n === 0 || title === craft.name ? craft.name : `${craft.name}: ${title}`;
  if (focus) $('keys').querySelector(focus === 'phase' ? '[data-phase]' : 'button')?.focus({ preventScroll: true });
}

const plain = s => s.normalize('NFD').replace(/[^\p{L}\p{N} ]/gu, '').toLowerCase();
function list() {
  const words = plain($('find').value).split(' ').filter(Boolean);
  const found = AIRCRAFT.filter(a => words.every(w => plain(a.name + ' ' + (a.edition || 'home')).includes(w)));
  $('list').replaceChildren(...found.map(a => {
    const li = document.createElement('li'), b = document.createElement('button'), s = document.createElement('small');
    b.type = 'button'; b.dataset.name = a.name; b.textContent = a.name; s.textContent = note(a);
    b.append(s); b.onclick = () => open(a); b.setAttribute('aria-current', a === craft);
    li.append(b); return li;
  }));
  $('list').hidden = !found.length;
  $('none').hidden = !!found.length;
}

$('find').oninput = list;
$('find').onkeydown = e => { if (e.key === 'Enter') $('list').querySelector('button')?.click(); };
list();
open(AIRCRAFT.find(a => a.name === 'Quick start') ?? AIRCRAFT[0]);
