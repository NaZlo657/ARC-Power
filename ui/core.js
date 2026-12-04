'use strict';
const $ = (s, r = document) => r.querySelector(s);
const send = m => { try { window.chrome.webview.postMessage(m); } catch (e) {} };
window.arcSyncNativeLanguage = () => {
  if (!window.ArcI18n) return;
  const data = ArcI18n.currentData();
  send({cmd: 'setLanguage', code: data.code, translations: data.translations});
};
const esc = s => String(s ?? '').replace(/[&<>"']/g, c => ({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[c]));
const n = (v, d = 0) => v == null ? '—' : Number(v).toFixed(d);

let S = null, T = {}, page = 'home', editId = null, dragging = false, pending = false, hdrCache = '';
let HW = [], hwQ = '', SCAN = null;
const PROBE = {}, DXP = {};
let CAL = {state: 'idle', index: 0, total: 14, pct: 0, label: '', phase: '', live: null, result: null, message: ''};
const TAB = {perf: 'metrics', settings: 'look'};
const COLL = {};
const H = {fps: [], low1: [], gmhz: [], gw: [], gpu: [], cpu: [], mhz: [], cw: []};
let COL = {};

const PAGES = [
  {id:'home',     t:'Главная',            ic:'ri-home-4-line'},
  {id:'profiles', t:'Профили',            ic:'ri-profile-line'},
  {id:'apps',     t:'Игры и программы',   ic:'ri-gamepad-line'},
  {id:'perf',     t:'Производительность', ic:'ri-dashboard-3-line'},
  {id:'calib',    t:'Калибровка',         ic:'ri-focus-3-line'},
  {id:'vulkan',   t:'Vulkan',             ic:'ri-stack-line'},
  {id:'system',   t:'Система',            ic:'ri-cpu-line'},
  {id:'reports',  t:'Отчёты',             ic:'ri-file-chart-line', bottom:true},
  {id:'settings', t:'Настройки',          ic:'ri-settings-3-line', bottom:true}
];
const THEMES = [
  {id:'intel',    n:'Intel Blue', side:'#060D28', bg:'#13214A', card:'#1E2E63', ac:'#00A8FF'},
  {id:'graphite', n:'Графит',     side:'#0E1013', bg:'#1A1D22', card:'#262A31', ac:'#38BDF8'},
  {id:'violet',   n:'Arc Violet', side:'#0C0720', bg:'#1A1038', card:'#2B1B5A', ac:'#A855F7'},
  {id:'ocean',    n:'Океан',      side:'#04141A', bg:'#0A2530', card:'#123646', ac:'#22D3EE'},
  {id:'emerald',  n:'Изумруд',    side:'#04120F', bg:'#0C2420', card:'#15382F', ac:'#10B981'},
  {id:'forest',   n:'Лес',        side:'#08110A', bg:'#142414', card:'#1F361F', ac:'#84CC16'},
  {id:'ember',    n:'Янтарь',     side:'#120805', bg:'#26130D', card:'#3A2016', ac:'#FF7A1A'},
  {id:'crimson',  n:'Рубин',      side:'#130509', bg:'#2A0F16', card:'#40171F', ac:'#F43F5E'},
  {id:'rose',     n:'Роза',       side:'#160812', bg:'#2E1226', card:'#46193A', ac:'#F472B6'},
  {id:'midnight', n:'Полночь',    side:'#000000', bg:'#07080C', card:'#12141B', ac:'#818CF8'},
  {id:'light',    n:'Светлая',    side:'#FFFFFF', bg:'#F1F4FA', card:'#FFFFFF', ac:'#0A84FF'}
];

// ---------- тонкие иконки профилей (нарисованы вручную) ----------
const svg = p => `<svg viewBox="0 0 48 48" fill="none" stroke="currentColor" stroke-width="1.4" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">${p}</svg>`;
const PICON = {
  battery: svg('<rect x="5" y="14" width="33" height="20" rx="3.5"/><path d="M38 21h3.5a1 1 0 0 1 1 1v4a1 1 0 0 1-1 1H38"/><path d="M14 28c0-5.5 4-8.5 12-8.5 0 6.5-3.5 10.5-9.5 10.5-1.6 0-2.5-.6-2.5-2z"/><path d="M15.5 28.5 23 22.5"/>'),
  laptop: svg('<rect x="9" y="9" width="30" height="21" rx="2.5"/><path d="M4.5 36h39"/><path d="M6 36c0 2.2 1.3 3.5 3.5 3.5h29c2.2 0 3.5-1.3 3.5-3.5"/><path d="M25.5 12.5 18.5 20.5H23.5L22 27.5 29.5 18.5H24.5z"/>'),
  gamepad: svg('<path d="M14 14h20c5 0 8 4 9 10l2 10c.5 3-1.5 5-4 5-2 0-3.5-1-5-3l-3-3H15l-3 3c-1.5 2-3 3-5 3-2.5 0-4.5-2-4-5l2-10c1-6 4-10 9-10z"/><path d="M15 21v7M11.5 24.5h7"/><circle cx="32" cy="22.5" r="1.3" fill="currentColor"/><circle cx="36" cy="26.5" r="1.3" fill="currentColor"/>'),
  chip: svg('<rect x="13" y="13" width="22" height="22" rx="3"/><path d="M19 13V7M24 13V7M29 13V7M19 35v6M24 35v6M29 35v6M13 19H7M13 24H7M13 29H7M35 19h6M35 24h6M35 29h6"/><path d="M24 18.5l1.9 4.1 4.1 1.9-4.1 1.9L24 30.5l-1.9-4.1L18 24.5l4.1-1.9z"/>'),
  sliders: svg('<path d="M8 14h32M8 24h32M8 34h32"/><circle cx="17" cy="14" r="3.5" fill="var(--card)"/><circle cx="31" cy="24" r="3.5" fill="var(--card)"/><circle cx="21" cy="34" r="3.5" fill="var(--card)"/>')
};
const ICON_NAMES = ['battery', 'laptop', 'gamepad', 'chip', 'sliders'];
const iconFor = p => PICON[p.icon] ? p.icon : ({'DC-1':'battery','DC-2':'laptop','AC-1':'gamepad','AC-2':'chip'}[p.id] || 'sliders');
const DESC = {
  'DC-1':'Офис и браузер: глубокие режимы сна процессора, частота около базовой. Максимум часов от батареи.',
  'DC-2':'Лёгкие игры без питания: процессор ограничен, чтобы видеокарта не падала до 100 МГц.',
  'AC-1':'Игры от сети: процессор приглушён, максимум токового окна отдаётся видеоядру.',
  'AC-2':'Код, локальные ИИ, рендер: полный процессор и вся пропускная способность памяти.'
};

// ---------- компоненты ----------
const sw = (attr, key, on, dis) => `<span class="ctl"><span class="onoff">${on ? 'Вкл.' : 'Выкл.'}</span><label class="sw"><input type="checkbox" ${attr}="${esc(key)}" ${on ? 'checked' : ''} ${dis ? 'disabled' : ''}><span></span></label></span>`;
const row = (ic, title, desc, ctl, extra) => `<div class="row">${ic ? `<div class="ic"><i class="${ic}"></i></div>` : ''}<div class="tx"><div class="tt">${title}</div>${desc ? `<div class="ds">${desc}</div>` : ''}${extra || ''}</div>${ctl || ''}</div>`;
const sec = (id, title, inner) => `<div class="sh ${COLL[id] ? 'c' : ''}" data-act="sec" data-id="${id}"><i class="ri-arrow-up-s-line"></i>${title}</div><div class="sec ${COLL[id] ? 'c' : ''}">${inner}</div>`;
const chips = (arr, act) => `<div class="chips">${arr.map(x => `<span class="chip">${esc(x)}<button data-act="${act}" data-name="${esc(x)}" title="Убрать"><i class="ri-close-line"></i></button></span>`).join('') || '<span class="muted">пусто</span>'}</div>`;
const adder = (act, ph) => `<div class="add"><input class="inp" type="text" id="in-${act}" placeholder="${ph}" autocomplete="off"><button class="btn" data-act="${act}"><i class="ri-add-line"></i>Добавить</button></div>`;
const kv = (k, v) => `<div class="kv"><span>${k}</span><b>${esc(v)}</b></div>`;
const tabs = (key, list) => `<div class="tabs2">${list.map(([id, t]) => `<button class="${TAB[key] === id ? 'on' : ''}" data-act="tab" data-key="${key}" data-id="${id}">${t}</button>`).join('')}</div>`;

// ---------- диалоги ----------
function dlg(title, body, o = {}) {
  $('#m-box').className = 'dlg' + (o.wide ? ' wide' : '');
  $('#m-t').textContent = title;
  $('#m-b').innerHTML = body;
  const a = $('#m-a');
  a.innerHTML = '';
  if (o.cancel !== false) {
    const c = document.createElement('button');
    c.className = 'btn'; c.textContent = o.cancelText || 'Отмена';
    c.onclick = () => closeDlg();
    a.appendChild(c);
  }
  if (o.ok) {
    const b = document.createElement('button');
    b.className = 'btn pri'; b.textContent = o.ok; b.id = 'm-ok';
    b.onclick = () => { if (o.onOk && o.onOk() === false) return; closeDlg(); };
    a.appendChild(b);
  }
  $('#modal').classList.add('show');
  if (window.ArcI18n) ArcI18n.apply($('#modal'));
}
function closeDlg() { $('#modal').classList.remove('show'); }
const ask = (title, text, ok) => dlg(title, `<p>${text}</p>`, {ok: 'Да', onOk: ok});

// ---------- тема ----------
function lum(hex) {
  const h = hex.replace('#', ''), v = h.length === 3 ? h.split('').map(c => c + c).join('') : h;
  const r = parseInt(v.slice(0, 2), 16), g = parseInt(v.slice(2, 4), 16), b = parseInt(v.slice(4, 6), 16);
  return (0.299 * r + 0.587 * g + 0.114 * b) / 255;
}
function loadCols() {
  const cs = getComputedStyle(document.documentElement);
  ['c1','c2','c3','c4','ac','field'].forEach(k => COL[k] = cs.getPropertyValue('--' + k).trim());
}
function applyTheme(id) {
  const root = document.documentElement;
  root.dataset.theme = id || 'intel';
  if (id === 'custom' && S && S.accent) {
    root.style.setProperty('--ac', S.accent);
    root.style.setProperty('--c1', S.accent);
    root.style.setProperty('--onac', lum(S.accent) > 0.62 ? '#0B0F18' : '#fff');
  } else {
    ['--ac', '--c1', '--onac'].forEach(k => root.style.removeProperty(k));
  }
  loadCols();
}

// ---------- шапка ----------
function header() {
  const arc = T.arcOk != null ? T.arcOk : (S && S.arc && S.arc.ok);
  const o = [];
  o.push(`<span class="st"><i class="dot ${arc ? 'ok' : ''}"></i>Видеокарта: ${arc ? 'датчики подключены' : 'нет данных'}</span>`);
  o.push(`<span class="st"><i class="dot ${T.fps != null ? 'ok' : ''}"></i>FPS: ${T.fps != null ? 'считается' : 'нет игры'}</span>`);
  if (S.rec.on) o.push('<span class="st"><i class="dot warn"></i>Идёт запись</span>');
  if (page === 'profiles' && editId) o.push('<button class="lk" data-act="resetProfile" data-id="' + esc(editId) + '"><i class="ri-restart-line"></i>Сбросить значения</button>');
  if (page === 'perf' && TAB.perf === 'metrics') o.push('<button class="lk" data-act="resetShow"><i class="ri-restart-line"></i>Сбросить показатели</button>');
  return o.join('');
}

function goPage(id) {
  page = id;
  render();
  if (id === 'vulkan') send({cmd: 'vkProbe'});
  if (id === 'perf' && TAB.perf === 'overlay' && T.hwOk && !HW.length) send({cmd: 'hwList'});
}

function render() {
  if (!S) return;
  pending = false;
  if (document.documentElement.dataset.theme !== S.theme || S.theme === 'custom') applyTheme(S.theme);
  document.body.classList.toggle('noanim', !!S.cfg.lite || !!S.game);
  const main = $('#main'), st = main.scrollTop;
  const nav = b => PAGES.filter(p => !!p.bottom === b).map(p => `<button class="nav ${p.id === page ? 'on' : ''}" data-page="${p.id}"><i class="${p.ic}"></i><span>${p.t}</span></button>`).join('');
  $('#nav1').innerHTML = nav(false);
  $('#nav2').innerHTML = nav(true);
  $('#title').textContent = PAGES.find(p => p.id === page).t;
  $('#view').innerHTML = VIEWS[page]();
  hdrCache = header();
  $('#pa').innerHTML = hdrCache;
  main.scrollTop = st;
  if (page === 'calib') calibMount();
  updateTel();
  if (window.ArcI18n) ArcI18n.apply(document.body);
}

// ---------- графики ----------
const hexA = (hex, a) => {
  const h = (hex || '#00a8ff').replace('#', '');
  const v = h.length === 3 ? h.split('').map(c => c + c).join('') : h;
  return `rgba(${parseInt(v.slice(0,2),16)},${parseInt(v.slice(2,4),16)},${parseInt(v.slice(4,6),16)},${a})`;
};

function spark(cv, arr, colorKey) {
  if (!cv || !cv.getContext) return;
  const dpr = window.devicePixelRatio || 1, w = cv.clientWidth, h = cv.clientHeight;
  if (!w || !h) return;
  cv.width = w * dpr; cv.height = h * dpr;
  const g = cv.getContext('2d');
  g.scale(dpr, dpr);
  g.clearRect(0, 0, w, h);
  const v = arr.map(x => x == null ? 0 : x);
  if (v.length < 2 || !arr.some(x => x != null)) return;
  const col = COL[colorKey] || '#00A8FF';
  const mx = Math.max(...v, 1), mn = Math.min(...v, mx);
  const rng = Math.max(mx - mn, mx * 0.15, 1);
  const pts = v.map((y, i) => [i / (v.length - 1) * w, h - 4 - (y - mn) / rng * (h - 10)]);
  const grad = g.createLinearGradient(0, 0, 0, h);
  grad.addColorStop(0, hexA(col, .22)); grad.addColorStop(1, hexA(col, 0));
  g.beginPath(); g.moveTo(pts[0][0], h);
  pts.forEach(p => g.lineTo(p[0], p[1]));
  g.lineTo(w, h); g.closePath(); g.fillStyle = grad; g.fill();
  g.beginPath(); pts.forEach((p, i) => i ? g.lineTo(p[0], p[1]) : g.moveTo(p[0], p[1]));
  g.strokeStyle = col; g.lineWidth = 1.5; g.lineJoin = 'round'; g.stroke();
}

function updateTel() {
  const set = (id, v) => { const e = document.getElementById(id); if (e) e.textContent = v; };
  if (S) { const hd = header(); if (hd !== hdrCache) { hdrCache = hd; $('#pa').innerHTML = hd; } }
  if (page === 'home') {
    set('hc-cpu', T.cpu == null ? '—' : n(T.cpu) + ' %');
    set('hc-mhz', T.mhz == null ? '—' : n(T.mhz) + ' МГц');
    set('hc-cw', T.cw == null ? '—' : n(T.cw, 1) + ' Вт');
    set('hc-gpu', T.gpu == null ? '—' : n(T.gpu) + ' %');
    set('hc-gmhz', T.gmhz == null ? '—' : n(T.gmhz) + ' МГц');
    set('hc-gw', T.gw == null ? '—' : n(T.gw, 1) + ' Вт');
  }
  if (page === 'perf' && TAB.perf === 'metrics') {
    TILES.forEach(t => {
      set('tv-' + t.k, T[t.k] == null ? '—' : n(T[t.k], t.d));
      const el = document.getElementById('tl-' + t.k);
      if (el) el.classList.toggle('na', T[t.k] == null);
      if (!document.hidden) spark(document.getElementById('sp-' + t.k), H[t.k], t.c);
    });
    set('ap', T.fpsProc || '—');
    set('sv-greq', T.greq == null ? '—' : n(T.greq) + ' МГц');
    set('sv-gtemp', T.gtemp == null ? '—' : n(T.gtemp) + ' °C');
    set('sv-ct', T.ct == null ? '—' : n(T.ct) + ' °C');
    set('sv-bat', T.batW == null ? '—' : n(T.batW, 1) + ' Вт' + (T.charging ? ' ↑' : ''));
    const gl = document.getElementById('gl');
    if (gl) {
      const thr = T.gthr;
      gl.textContent = thr == null ? '—' : (thr.length ? thr.join(', ') : 'нет');
      gl.style.color = thr && thr.length ? 'var(--warn)' : '';
    }
  }
  if (page === 'perf' && TAB.perf === 'overlay') { const p = document.getElementById('ovprev'); if (p && S) p.outerHTML = ovPreview(); }
  if (page === 'reports' && S && S.rec.on) set('rec-t', fmtTime(Date.now() - S.rec.started));
  if (window.ArcI18n) { ArcI18n.apply($('#pa')); ArcI18n.apply($('#view')); }
}

function onTel(d) {
  T = d;
  for (const k of Object.keys(H)) { H[k].push(d[k] == null ? null : d[k]); if (H[k].length > 90) H[k].shift(); }
  updateTel();
}

function toast(text, level) {
  const el = document.createElement('div');
  el.className = 't ' + (level || '');
  el.textContent = window.ArcI18n ? ArcI18n.translateText(text) : text;
  $('#toast').appendChild(el);
  setTimeout(() => el.remove(), 3800);
}

function onState(d) {
  S = d;
  if (S.calib) {
    if (S.calib.running) CAL.state = 'running';
    else if (CAL.state !== 'running') { CAL.state = S.calib.state; CAL.result = S.calib.result; CAL.message = S.calib.message; }
  }
  if (page === 'calib' && CAL.state === 'running') return;
  const ae = document.activeElement;
  const typing = ae && ae.tagName === 'INPUT' && (ae.type === 'text' || ae.type === 'number') && ae.value;
  if (dragging || typing) { pending = true; return; }
  render();
}

function onCalib(d) {
  if (d.state === 'running') {
    Object.assign(CAL, d, {state: 'running', again: false});
    if (page === 'calib') { if (!document.getElementById('calRun')) render(); else calibUiUpdate(); }
  } else {
    CAL.state = d.state;
    CAL.message = d.message || '';
    if (d.result) CAL.result = d.result;
    CAL.live = null;
    if (page === 'calib') render();
  }
}

const setFill = (el, lo, hi) => el.style.setProperty('--p', ((el.value - lo) / (hi - lo) * 100) + '%');
function sendVal(k, v) {
  send({cmd: 'setValue', id: editId, key: k, value: v});
  if (S && !S.hw.hybrid && k.endsWith('1')) send({cmd: 'setValue', id: editId, key: k.slice(0, -1) + '0', value: v}); // без гибридных ядер Class 0 повторяет Class 1
}

// ---------- события ----------
document.addEventListener('click', e => {
  const el = e.target.closest('[data-act],[data-page],[data-goto]');
  if (!el) return;
  if (el.dataset.page) { goPage(el.dataset.page); return; }
  if (el.dataset.goto) { goPage(el.dataset.goto); return; }
  const a = el.dataset.act, id = el.dataset.id;
  const val = i => { const x = document.getElementById(i); return x ? x.value.trim() : ''; };
  switch (a) {
    case 'sec': COLL[id] = !COLL[id]; render(); break;
    case 'tab': TAB[el.dataset.key] = id; render(); if (page === 'perf' && id === 'overlay' && T.hwOk && !HW.length) send({cmd: 'hwList'}); break;
    case 'apply': send({cmd: 'apply', id}); break;
    case 'edit': editId = id; render(); break;
    case 'theme': S.theme = id; applyTheme(id); send({cmd: 'setTheme', value: id}); render(); break;
    case 'resetShow': for (const k of Object.keys(H)) H[k].length = 0; updateTel(); break;
    case 'resetProfile': ask('Сбросить значения профиля?', 'Профиль ' + id + ' вернётся к значениям по умолчанию для этого ноутбука.', () => send({cmd: 'resetProfile', id})); break;
    case 'rebuildProfiles': ask('Пересчитать профили?', 'Стандартные профили будут заменены значениями по умолчанию для этого процессора. Ваши собственные профили сохранятся.', () => send({cmd: 'rebuildProfiles'})); break;
    case 'newProfile': openNewProfile(); break;
    case 'delProfile': ask('Удалить профиль?', 'Профиль будет удалён. Игры и программы, привязанные к нему, перейдут на стандартные профили.', () => { send({cmd: 'deleteProfile', id}); editId = null; }); break;
    case 'pickApp': send({cmd: 'pickApp', game: el.dataset.game !== '0'}); break;
    case 'scan': send({cmd: 'scanLibraries'}); break;
    case 'appOpen': openAppDlg(id); break;
    case 'vkAsk': vkInstallAsk(id); break;
    case 'vkRemove': ask('Удалить Vulkan-слой?', 'Файлы DXVK будут удалены из папки игры, оригинальные файлы возвращены.', () => send({cmd: 'dxvkRemove', id})); break;
    case 'calibStart': send({cmd: 'calibStart'}); break;
    case 'calibCancel': send({cmd: 'calibCancel'}); break;
    case 'calibApply': send({cmd: 'calibApply'}); break;
    case 'calibRevert': send({cmd: 'calibRevert'}); break;
    case 'calibAgain': CAL.again = true; render(); break;
    case 'addBg': { const i = document.getElementById('in-addBg'); if (i && i.value.trim()) { send({cmd: 'addBg', name: i.value.trim()}); i.value = ''; } break; }
    case 'removeBg': send({cmd: 'removeBg', name: el.dataset.name}); break;
    case 'killTecno': send({cmd: 'killTecno'}); break;
    case 'arcRetry': send({cmd: 'arcRetry'}); break;
    case 'openBackup': send({cmd: 'openBackup'}); break;
    case 'langImport': { const f = document.getElementById('lang-file'); if (f) f.click(); break; }
    case 'langExport': {
      try {
        ArcI18n.exportTemplate({code: $('#lang-code')?.value.trim(), name: $('#lang-name')?.value.trim(), nativeName: $('#lang-native')?.value.trim()});
        toast('Шаблон языка сохранён');
      } catch (err) { toast(err.message || 'Не удалось экспортировать шаблон', 'bad'); }
      break;
    }
    case 'langExportCurrent': ArcI18n.exportCurrent(); toast('Перевод экспортирован'); break;
    case 'langDelete': ask('Удалить пользовательский язык?', 'Текущий пользовательский перевод будет удалён с этого компьютера.', () => { ArcI18n.removeCurrent(); render(); toast('Пользовательский язык удалён'); }); break;
    case 'langPrompt': {
      const p = ArcI18n.aiPrompt;
      if (navigator.clipboard && navigator.clipboard.writeText) navigator.clipboard.writeText(p).then(() => toast('Инструкция скопирована')).catch(() => toast('Не удалось скопировать инструкцию', 'bad'));
      else { const x = document.createElement('textarea'); x.value = p; document.body.appendChild(x); x.select(); const ok = document.execCommand('copy'); x.remove(); toast(ok ? 'Инструкция скопирована' : 'Не удалось скопировать инструкцию', ok ? '' : 'bad'); }
      break;
    }
    case 'corner': send({cmd: 'setOv', key: 'corner', value: +el.dataset.c}); break;
    case 'ovBg': send({cmd: 'setOv', key: 'bg', value: id}); break;
    case 'ovItem': send({cmd: 'ovItem', key: el.dataset.k, on: !el.classList.contains('on')}); break;
    case 'ovHw': send({cmd: 'ovHw', key: el.dataset.key, on: el.dataset.on === '1'}); break;
    case 'hwList': send({cmd: 'hwList'}); break;
    case 'recStart': send({cmd: 'recStart', label: ''}); break;
    case 'recStop': send({cmd: 'recStop'}); break;
    case 'exportLogs': send({cmd: 'exportLogs'}); break;
    case 'copySummary': send({cmd: 'copySummary'}); break;
    case 'openLogs': send({cmd: 'openLogs'}); break;
    case 'reset': ask('Сбросить к заводским?', 'Будет возвращена исходная схема питания, схемы ARC Power удалены, автопереключение выключено.', () => send({cmd: 'reset', hard: false})); break;
    case 'hardReset': ask('Жёсткий сброс схем?', 'Выполнится powercfg -restoredefaultschemes. Пользовательские схемы Windows будут удалены (копии лежат в папке резервных копий).', () => send({cmd: 'reset', hard: true})); break;
    case 'revertTweaks': ask('Откатить изменения Windows?', 'Исходные значения Game DVR, Игрового режима и службы Intel Energy Server будут возвращены.', () => send({cmd: 'revertTweaks'})); break;
  }
});

document.addEventListener('keydown', e => {
  if (e.key === 'Enter' && e.target.id && e.target.id.startsWith('in-')) {
    const b = document.querySelector('[data-act="' + e.target.id.slice(3) + '"]');
    if (b) b.click();
  }
  if (e.key === 'Escape') closeDlg();
});

let deb = null;
document.addEventListener('change', e => {
  const t = e.target;
  if (t.id === 'lang-select') { ArcI18n.setCurrent(t.value); render(); toast('Язык интерфейса изменён'); return; }
  if (t.id === 'lang-file' && t.files && t.files[0]) {
    const file = t.files[0]; t.value = '';
    ArcI18n.importFile(file).then(info => { render(); toast('Добавлен язык: ' + info.name + ' (' + info.translated + '/' + info.total + ')'); })
      .catch(err => toast(err.message || 'Не удалось импортировать перевод', 'bad'));
    return;
  }
  if (t.closest && t.closest('.sw')) { const o = t.closest('.ctl').querySelector('.onoff'); if (o) o.textContent = ArcI18n.translateText(t.checked ? 'Вкл.' : 'Выкл.'); }
  if (t.dataset.cfg) send({cmd: 'setCfg', key: t.dataset.cfg, value: t.checked});
  else if (t.dataset.cfgi) send({cmd: 'setCfg', key: t.dataset.cfgi, value: !t.checked});
  else if (t.dataset.auto) send({cmd: 'setAutostart', value: t.checked});
  else if (t.dataset.ov) send({cmd: 'setOv', key: t.dataset.ov, value: t.checked});
  else if (t.dataset.tweak) send({cmd: 'setTweak', id: t.dataset.tweak, value: t.checked});
  else if (t.dataset.sel) sendVal(t.dataset.sel, +t.value);
  else if (t.dataset.nm) {
    const s = slDefs().find(x => x.k === t.dataset.nm);
    let v = Math.round(+t.value); if (isNaN(v)) v = 0;
    v = Math.max(0, Math.min(s.max, v));
    t.value = v;
    const r = document.getElementById('r-' + s.k);
    if (r) { r.value = v; setFill(r, 0, s.max); }
    clearTimeout(deb);
    sendVal(s.k, v);
  }
});

document.addEventListener('input', e => {
  const t = e.target;
  if (t.id === 'in-hwq') { hwQ = t.value; const keep = t.selectionStart; render(); const nt = document.getElementById('in-hwq'); if (nt) { nt.focus(); nt.setSelectionRange(keep, keep); } return; }
  if (t.dataset.accent) {
    S.accent = t.value; S.theme = 'custom'; applyTheme('custom');
    clearTimeout(deb); deb = setTimeout(() => send({cmd: 'setAccent', value: t.value}), 250);
    return;
  }
  if (t.dataset.ovs) {
    const k = t.dataset.ovs, v = +t.value, lo = k === 'scale' ? 60 : 30, hi = k === 'scale' ? 200 : 100;
    setFill(t, lo, hi);
    const o = document.getElementById('ov-' + k); if (o) o.textContent = v + ' %';
    clearTimeout(deb); deb = setTimeout(() => send({cmd: 'setOv', key: k, value: v}), 250);
    return;
  }
  if (t.dataset.sl) {
    const s = slDefs().find(x => x.k === t.dataset.sl), v = +t.value;
    setFill(t, 0, s.max);
    const nb = document.getElementById('n-' + s.k); if (nb) nb.value = v;
    clearTimeout(deb);
    deb = setTimeout(() => sendVal(s.k, v), 300);
  }
});

document.addEventListener('pointerdown', e => { if (e.target.type === 'range') dragging = true; });
document.addEventListener('pointerup', () => {
  if (!dragging) return;
  dragging = false;
  setTimeout(() => { if (!dragging && pending) render(); }, 450);
});

try {
  window.chrome.webview.addEventListener('message', e => {
    const d = e.data;
    if (d.type === 'state') onState(d);
    else if (d.type === 'tel') onTel(d);
    else if (d.type === 'toast') toast(d.text, d.level);
    else if (d.type === 'hw') { HW = d.items || []; if (page === 'perf') render(); }
    else if (d.type === 'scan') { SCAN = d.items; openScanDlg(); }
    else if (d.type === 'dxvk') { DXP[d.id] = d; updateDxvk(d.id); if (d.done) toast(d.msg, d.error ? 'bad' : ''); }
    else if (d.type === 'vkProbe') { PROBE[d.id] = d; if (page === 'vulkan' && !dragging) render(); }
    else if (d.type === 'calib') onCalib(d);
    else if (d.type === 'calibGpu') { if (d.cmd === 'start') gpuStart(d.step); else gpuStop(d.step); }
  });
} catch (err) {}

loadCols();
