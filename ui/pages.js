'use strict';
const clean = s => (s || '').replace(/\((R|TM)\)/g, '').replace(/\s+/g, ' ').trim();
function fmtTime(ms) { const s = Math.max(0, Math.floor(ms / 1000)); return String(Math.floor(s / 60)).padStart(2, '0') + ':' + String(s % 60).padStart(2, '0'); }

// ---------- описание настроек профиля ----------
function slDefs() {
  const hy = S.hw.hybrid, mx = S.hw.sliderMax, l = [];
  if (hy) l.push({k:'EPP0', t:'EPP · слабые ядра (E/LP-E)', h:'0 — быстрее, 100 — экономнее', max:100, step:1, u:'%'});
  l.push({k:'EPP1', t: hy ? 'EPP · P-ядра' : 'EPP', h:'Energy Performance Preference: 0 — быстрее, 100 — экономнее', max:100, step:1, u:'%'});
  if (hy) l.push({k:'FMAX0', t:'Потолок частоты · слабые ядра', h:'0 — без лимита', max:Math.round(mx * 0.7 / 100) * 100, step:100, u:'МГц'});
  l.push({k:'FMAX1', t: hy ? 'Потолок частоты · P-ядра' : 'Потолок частоты', h:'0 — без лимита. Чем ниже потолок, тем больше тока остаётся видеокарте. Шаг 200 МГц, смотрите на FPS', max:mx, step:100, u:'МГц'});
  if (hy) l.push({k:'CORES0', t:'Мин. активных слабых ядер', h:'Парковка ядер: 0 — можно паркать все', max:100, step:5, u:'%'});
  return l;
}
function selDefs() {
  const l = [{k:'BOOST', t:'Turbo Boost', o:[[0,'Выключен'],[2,'Aggressive'],[3,'Efficient Enabled'],[4,'Efficient Aggressive']]}];
  if (S.hw.intelGpu) l.push({k:'IGFX', t:'Intel Graphics Power Plan', o:[[0,'Max Battery Life'],[1,'Balanced'],[2,'Maximum Performance']]});
  l.push({k:'ASPM', t:'PCIe ASPM', o:[[0,'Выключено'],[1,'Умеренно'],[2,'Максимальная экономия']]});
  return l;
}
const TILES = [
  {k:'fps',  t:'FPS',               u:'',    d:0, c:'c1'},
  {k:'low1', t:'FPS · 1% low',      u:'',    d:0, c:'c1'},
  {k:'gpu',  t:'Использование ГП',  u:'%',   d:0, c:'c4'},
  {k:'gmhz', t:'Частота ГП',        u:'МГц', d:0, c:'c2'},
  {k:'gw',   t:'Мощность ГП',       u:'Вт',  d:1, c:'c2'},
  {k:'cpu',  t:'Использование ЦП',  u:'%',   d:0, c:'c3'},
  {k:'mhz',  t:'Частота ЦП',        u:'МГц', d:0, c:'c3'},
  {k:'cw',   t:'Мощность ЦП',       u:'Вт',  d:1, c:'c3'}
];
const OVI = [
  ['fps','FPS',t=>n(t.fps)], ['low1','1% low',t=>n(t.low1)], ['frame','Время кадра',t=>t.frameMs==null?'—':n(t.frameMs,1)+' мс'],
  ['cpu','ЦП загрузка',t=>t.cpu==null?'—':n(t.cpu)+' %'], ['mhz','ЦП частота',t=>t.mhz==null?'—':n(t.mhz)+' МГц'],
  ['ct','ЦП темп.',t=>t.ct==null?'—':n(t.ct)+' °C'], ['cw','ЦП мощность',t=>t.cw==null?'—':n(t.cw,1)+' Вт'],
  ['gpu','ГП загрузка',t=>t.gpu==null?'—':n(t.gpu)+' %'], ['gmhz','ГП частота',t=>t.gmhz==null?'—':n(t.gmhz)+' МГц'],
  ['gw','ГП мощность',t=>t.gw==null?'—':n(t.gw,1)+' Вт'], ['glim','ГП лимит',t=>t.gthr==null?'—':(t.gthr.length?t.gthr.join(', '):'нет')],
  ['bat','Батарея',t=>t.batW==null?'—':n(t.batW,1)+' Вт'], ['prof','Профиль',()=>S.current||'—']
];

// ---------- главная ----------
function chipSvg(kind) {
  const cpu = kind === 'cpu', id = cpu ? 'c' : 'g';
  const [d1, d2, d3] = cpu ? ['#0a3d8f', '#2aa8ff', '#9be0ff'] : ['#4a1a9a', '#b13cf2', '#ff7fdc'];
  const label = cpu
    ? '<text x="120" y="76" text-anchor="middle" font-size="19" font-weight="700" fill="#fff" letter-spacing="3">CORE</text><text x="120" y="94" text-anchor="middle" font-size="9" fill="rgba(255,255,255,.85)" letter-spacing="4">ULTRA</text>'
    : '<text x="120" y="76" text-anchor="middle" font-size="22" font-weight="700" fill="#fff" letter-spacing="3">ARC</text><text x="120" y="94" text-anchor="middle" font-size="8" fill="rgba(255,255,255,.85)" letter-spacing="3.5">GRAPHICS</text>';
  let caps = '';
  for (let i = 0; i < 7; i++) caps += `<rect x="46" y="${34 + i * 13}" width="7" height="3.6" rx=".8" fill="#8a8f9c" opacity=".7"/>`;
  return `<svg viewBox="0 0 240 170" aria-hidden="true"><defs>
    <linearGradient id="pk${id}" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="#2b3140"/><stop offset="1" stop-color="#0d1019"/></linearGradient>
    <linearGradient id="dg${id}" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="${d1}"/><stop offset=".55" stop-color="${d2}"/><stop offset="1" stop-color="${d3}"/></linearGradient>
    <pattern id="gp${id}" width="7" height="7" patternUnits="userSpaceOnUse"><path d="M7 0H0V7" fill="none" stroke="rgba(255,255,255,.14)" stroke-width=".5"/></pattern>
    <clipPath id="cp${id}"><rect x="70" y="42" width="100" height="66" rx="4"/></clipPath></defs>
    <rect x="38" y="12" width="164" height="140" rx="9" fill="url(#pk${id})" stroke="rgba(255,255,255,.16)"/>
    <circle cx="47" cy="21" r="2" fill="#c9a227"/><circle cx="193" cy="21" r="2" fill="#c9a227"/><circle cx="47" cy="143" r="2" fill="#c9a227"/><circle cx="193" cy="143" r="2" fill="#c9a227"/>
    ${caps}<rect x="110" y="138" width="7" height="4" rx=".8" fill="#8a8f9c" opacity=".7"/><rect x="122" y="138" width="7" height="4" rx=".8" fill="#8a8f9c" opacity=".7"/>
    <rect x="66" y="38" width="108" height="74" rx="6" fill="#06080f" opacity=".55"/>
    <rect x="70" y="42" width="100" height="66" rx="4" fill="url(#dg${id})"/><rect x="70" y="42" width="100" height="66" rx="4" fill="url(#gp${id})"/>
    <g clip-path="url(#cp${id})"><g><rect x="-30" y="30" width="30" height="100" fill="rgba(255,255,255,.22)" transform="skewX(-22)"/><animateTransform attributeName="transform" type="translate" values="-40 0;260 0" dur="5s" repeatCount="indefinite"/></g></g>
    ${label}
    <circle cx="190" cy="30" r="2.2" fill="${d3}"><animate attributeName="opacity" values="1;.2;1" dur="1.8s" repeatCount="indefinite"/></circle></svg>`;
}

function vHome() {
  const cur = S.profiles.find(p => p.id === S.current);
  const hw = S.hw;
  return `
  <section class="hero">
    <div><small>Управление питанием и производительностью</small><div class="wm"><b>ARC</b><span>Power</span></div></div>
    <div class="okmark"><div class="ck"><i class="ri-check-line"></i></div><div><b>${cur ? 'Профиль ' + esc(cur.id) + ' активен' : 'Профиль не применён'}</b><span>${cur ? esc(cur.name) + ' · ' : ''}${S.ac ? 'питание от сети' : 'работа от батареи'}</span></div></div>
  </section>
  <div class="hwrow">
    <section class="hwc cpu"><div class="art"><span class="tag">Процессор</span>${chipSvg('cpu')}</div>
      <div class="info"><div class="nm">${esc(clean(hw.cpu) || 'Процессор')}</div><div class="sb">${esc(hw.layout)} · база ${(hw.baseMhz / 1000).toFixed(2)} ГГц</div>
      <div class="live"><div><small>Загрузка</small><b id="hc-cpu">—</b></div><div><small>Частота</small><b id="hc-mhz">—</b></div><div><small>Мощность</small><b id="hc-cw">—</b></div></div></div></section>
    <section class="hwc gpu"><div class="art"><span class="tag">Видеокарта</span>${chipSvg('gpu')}</div>
      <div class="info"><div class="nm">${esc(clean(hw.gpu) || 'Видеокарта')}</div><div class="sb">драйвер ${esc(hw.gpuDriver || '—')} · ${hw.ramGb} ГБ общей памяти</div>
      <div class="live"><div><small>Загрузка</small><b id="hc-gpu">—</b></div><div><small>Частота</small><b id="hc-gmhz">—</b></div><div><small>Мощность</small><b id="hc-gw">—</b></div></div></div></section>
  </div>
  ${sec('home-auto', 'Автоматизация',
    row('ri-magic-line', 'Автопереключение профилей', 'От сети включается «Работа / ИИ», от батареи «Автономность».', sw('data-cfg', 'auto', S.cfg.auto)) +
    row('ri-gamepad-line', 'Профили для игр и программ', 'При запуске игры или программы из вашего списка включается привязанный к ней профиль.', sw('data-cfg', 'gameDetect', S.cfg.gameDetect)) +
    (hw.hasBattery ? row('ri-computer-line', '60 Гц на батарее', 'Экран ' + esc(S.display) + '. Максимальная частота возвращается при подключении питания.', sw('data-cfg', 'hz60', S.cfg.hz60)) : ''))}`;
}

// ---------- профили ----------
function vProfiles() {
  if (!editId || !S.profiles.some(p => p.id === editId)) editId = S.current || S.profiles[0].id;
  const p = S.profiles.find(x => x.id === editId);
  const active = S.current === p.id;
  const grid = S.profiles.map(x => `<div class="pt ${x.id === editId ? 'sel' : ''}" data-act="edit" data-id="${esc(x.id)}">
      ${x.id === S.current ? '<div class="on"><i></i>Активен</div>' : ''}
      ${PICON[iconFor(x)]}<b>${esc(x.id)}</b><div class="pn">${esc(x.name)}</div><div class="pd">${DESC[x.id] || 'Свой профиль: включается вручную или при запуске привязанной программы.'}</div></div>`).join('')
    + '<div class="pt add" data-act="newProfile"><i class="ri-add-line"></i><div>Создать профиль</div></div>';
  const sl = slDefs().map(s => {
    const v = Math.min(p.v[s.k] ?? 0, s.max);
    return `<div class="row"><div class="tx"><div class="tt">${s.t}</div><div class="ds">${s.h}</div></div>
      <div class="trk"><input type="range" id="r-${s.k}" min="0" max="${s.max}" step="${s.step}" value="${v}" data-sl="${s.k}" style="--p:${v / s.max * 100}%"><div class="lb"><span>0</span><span>${s.max}</span></div></div>
      <div class="numbox"><input class="num" type="number" id="n-${s.k}" data-nm="${s.k}" min="0" max="${s.max}" step="1" value="${v}"><span class="unit">${s.u}</span></div></div>`;
  }).join('');
  const sel = selDefs().map(s => {
    const v = p.v[s.k];
    return `<div class="row"><div class="tx"><div class="tt">${s.t}</div></div><select data-sel="${s.k}">${s.o.map(o => `<option value="${o[0]}" ${o[0] === v ? 'selected' : ''}>${o[1]}</option>`).join('')}</select></div>`;
  }).join('');
  const bound = S.apps.filter(a => a.profileAc === p.id || a.profileDc === p.id);
  return `
  <div class="pgrid">${grid}</div>
  ${active ? '' : '<div class="banner"><i class="ri-information-line"></i>Профиль сейчас не активен: изменения сохраняются и применятся после включения.</div>'}
  <div class="actions"><button class="btn pri" data-act="apply" data-id="${esc(p.id)}"><i class="ri-check-line"></i>${active ? 'Применить заново' : 'Включить профиль'}</button>
    ${p.custom ? `<button class="btn bad" data-act="delProfile" data-id="${esc(p.id)}"><i class="ri-delete-bin-line"></i>Удалить профиль</button>` : ''}</div>
  ${p.custom ? `<div class="note"><i class="ri-information-line"></i><p>Свой профиль включается вручную: кнопкой выше или из меню в трее. Чтобы он включался сам, привяжите его к игре или программе на вкладке «Игры и программы». ${bound.length ? 'Сейчас привязан к: ' + bound.map(a => esc(a.name)).join(', ') + '.' : 'Пока ни к чему не привязан.'}</p></div>` : (bound.length ? `<p class="hint">Привязан к: ${bound.map(a => esc(a.name)).join(', ')}.</p>` : '')}
  ${sec('prof-par', 'Параметры профиля ' + esc(p.id) + ' · применяются на лету', sl + sel)}
  <p class="hint">Подбор для игры: включите профиль AC-1, запустите игру с оверлеем и опускайте потолок частоты шагами по 200 МГц. Следите за FPS и за строкой «ГП лимит»: пока там «ток», снижение потолка процессора помогает. Лучшая точка там, где FPS перестаёт расти. Это же автоматически делает вкладка «Калибровка».</p>`;
}

function openNewProfile() {
  let icon = 'sliders';
  const body = `<div class="fld">Название</div><input class="inp" id="np-name" placeholder="Например: Рендер в Blender" maxlength="40" autocomplete="off">
    <div class="fld">Взять за основу</div><select id="np-base">${S.profiles.map(p => `<option value="${esc(p.id)}" ${p.id === editId ? 'selected' : ''}>${esc(p.id)} · ${esc(p.name)}</option>`).join('')}</select>
    <div class="fld">Значок</div><div class="icopick">${ICON_NAMES.map(k => `<button data-ico="${k}" class="${k === icon ? 'on' : ''}">${PICON[k]}</button>`).join('')}</div>
    <p style="margin-top:14px">Свой профиль включается вручную: кнопкой «Включить профиль» или из меню в трее. Чтобы он включался сам, привяжите его к игре или программе на вкладке «Игры и программы».</p>`;
  dlg('Новый профиль', body, {ok: 'Создать', onOk: () => { send({cmd: 'createProfile', name: $('#np-name').value, base: $('#np-base').value, icon}); }});
  document.querySelectorAll('.icopick button').forEach(b => b.onclick = () => {
    icon = b.dataset.ico;
    document.querySelectorAll('.icopick button').forEach(x => x.classList.toggle('on', x === b));
  });
}

// ---------- игры и программы ----------
const SRC = {steam: 'Steam', epic: 'Epic Games', rockstar: 'Rockstar', manual: ''};
const placeholder = a => `<div class="ph">${a.icon ? `<img src="${a.icon}" alt="">` : `<b>${esc(((a.name || '?')[0] || '?').toUpperCase())}</b>`}</div>`;
function cover(a) {
  if (a.steamId) return `<img src="https://cdn.cloudflare.steamstatic.com/steam/apps/${a.steamId}/library_600x900.jpg" data-sid="${a.steamId}" onerror="coverFail(this)" loading="lazy" alt="">`;
  return placeholder(a);
}
function coverFail(img) {
  const st = +(img.dataset.st || 0) + 1;
  img.dataset.st = st;
  if (st === 1) { img.src = 'https://cdn.cloudflare.steamstatic.com/steam/apps/' + img.dataset.sid + '/header.jpg'; return; }
  const a = (S && S.apps.find(x => String(x.steamId) === img.dataset.sid)) || {name: '?'};
  const d = document.createElement('div');
  d.innerHTML = placeholder(a);
  img.replaceWith(d.firstChild);
}
const appCard = a => `<div class="ac" data-act="appOpen" data-id="${a.id}"><div class="cv">${cover(a)}${a.running ? '<div class="run"><i class="dot ok"></i>Запущено</div>' : ''}</div>
  <div class="cn">${esc(a.name)}</div><div class="cb"><span class="tg">${esc(a.profileAc)} · ${esc(a.profileDc)}</span>${a.dxvk ? '<span class="tg ac2">Vulkan</span>' : ''}${a.isGame ? '' : '<span class="tg">программа</span>'}</div></div>`;

function vApps() {
  if (COLL['a-bg'] === undefined) COLL['a-bg'] = true;
  const tools = `<div class="actions" style="margin-top:16px">
      <button class="btn pri" data-act="pickApp" data-game="1"><i class="ri-add-line"></i>Добавить игру</button>
      <button class="btn" data-act="pickApp" data-game="0"><i class="ri-add-line"></i>Добавить программу</button>
      <button class="btn" data-act="scan"><i class="ri-search-line"></i>Найти установленные игры</button></div>`;
  const body = S.apps.length
    ? `<div class="agrid">${S.apps.map(appCard).join('')}</div>`
    : `<div class="empty"><i class="ri-gamepad-line"></i><p>Здесь появятся ваши игры и программы. Для каждой можно выбрать свой профиль питания: он включится сам при запуске.</p><button class="btn pri" data-act="scan"><i class="ri-search-line"></i>Найти установленные игры</button></div>`;
  return `${tools}${body}
  ${sec('a-opt', 'Во время игры',
    row('ri-rocket-2-line', 'Приоритет игре', 'Windows отдаёт игре больше процессорного времени и не переводит её в режим энергосбережения.', sw('data-cfg', 'boostGame', S.cfg.boostGame)) +
    row('ri-leaf-line', 'Приглушать фоновые программы', 'Браузеры, лаунчеры и подобные программы переводятся в экономный режим Windows. Освобождается ток, тепло и память для видеокарты. После игры всё возвращается.', sw('data-cfg', 'boostBg', S.cfg.boostBg)))}
  ${sec('a-bg', 'Список приглушаемых программ', (S.throttled.length ? `<p style="margin-bottom:8px">Сейчас приглушены: ${S.throttled.map(esc).join(', ')}.</p>` : '') + chips(S.background, 'removeBg') + adder('addBg', 'например chrome') + '<p class="hint">Discord и музыкальные плееры по умолчанию не в списке: экономный режим может добавлять задержку голосу и звуку.</p>')}`;
}

function openAppDlg(id) {
  const a = S.apps.find(x => x.id === id);
  if (!a) return;
  const opts = sel => S.profiles.map(p => `<option value="${esc(p.id)}" ${p.id === sel ? 'selected' : ''}>${esc(p.id)} · ${esc(p.name)}</option>`).join('');
  const body = `<div class="gr" style="box-shadow:none;padding:0;background:none"><div class="gi">${cover(a)}</div><div class="gt"><b>${esc(a.name)}</b><div class="muted" style="font-size:12px;word-break:break-all">${esc(a.path || a.exe + '.exe')}</div>${SRC[a.source] ? `<div class="tags"><span class="tg">${SRC[a.source]}</span></div>` : ''}</div></div>
    <div class="fld">Профиль при работе от сети</div><select id="ap-ac">${opts(a.profileAc)}</select>
    <div class="fld">Профиль при работе от батареи</div><select id="ap-dc">${opts(a.profileDc)}</select>
    <div class="row" style="margin:14px 0 0;background:var(--field);box-shadow:none"><div class="tx"><div class="tt">Это игра</div><div class="ds">Игре даётся приоритет, фон приглушается, работает оверлей. Для обычной программы включается только профиль.</div></div>${sw('data-appgame', a.id, a.isGame)}</div>`;
  dlg(a.name, body, {ok: 'Готово', cancel: false});
  const del = document.createElement('button');
  del.className = 'btn bad'; del.textContent = ArcI18n.translateText('Убрать из списка');
  del.onclick = () => { closeDlg(); send({cmd: 'removeApp', id}); };
  $('#m-a').prepend(del);
  $('#ap-ac').onchange = e => send({cmd: 'setApp', id, key: 'profileAc', value: e.target.value});
  $('#ap-dc').onchange = e => send({cmd: 'setApp', id, key: 'profileDc', value: e.target.value});
  const g = $('#m-b').querySelector('[data-appgame]');
  if (g) g.onchange = e => send({cmd: 'setApp', id, key: 'isGame', value: e.target.checked});
}

function openScanDlg() {
  const items = SCAN || [];
  if (!items.length) { dlg('Игры не найдены', '<p>В Steam, Epic Games и Rockstar не найдено новых установленных игр. Добавьте игру вручную кнопкой «Добавить игру».</p>', {cancelText: 'Закрыть'}); return; }
  const list = items.map(i => `<label><input type="checkbox" data-scan="${i.key}" checked><span>${esc(i.name)}</span><small>${SRC[i.source] || ''}</small></label>`).join('');
  dlg('Найдено игр: ' + items.length, `<p>Отметьте игры, для которых нужно включать игровой профиль при запуске.</p><div class="scanlist">${list}</div>`, {
    ok: 'Добавить выбранные', wide: true,
    onOk: () => {
      const keys = [...document.querySelectorAll('[data-scan]')].filter(c => c.checked).map(c => +c.dataset.scan);
      if (keys.length) send({cmd: 'addApps', keys});
    }
  });
}

// ---------- производительность ----------
function ovPreview() {
  const o = S.ov, items = o.items;
  let rows = '';
  for (const [k, l, f] of OVI) {
    if (['fps', 'low1'].includes(k) || !items.includes(k)) continue;
    const v = f(T);
    if (v === '—' && k !== 'prof') continue;
    rows += `<div class="pr"><span>${l}</span><b style="font-weight:400">${esc(v)}</b></div>`;
  }
  for (const key of o.hw) {
    const r = HW.find(x => x.key === key);
    if (r) rows += `<div class="pr"><span>${esc(r.label.slice(0, 22))}</span><b style="font-weight:400">${esc(String(+(+r.value).toFixed(2)))} ${esc(r.unit)}</b></div>`;
  }
  const hero = items.includes('fps')
    ? `<div class="pf"><b>${n(T.fps)}</b><span class="muted">FPS</span><span class="muted" style="margin-left:auto">${items.includes('low1') && T.low1 ? '1% ' + n(T.low1) : ''}</span></div>` : '';
  return `<div class="prev ${o.bg === 'gray' ? 'gray' : ''}" id="ovprev"><div class="pt2"><b>ARC Power</b><span class="muted">${esc(S.current || '—')}</span></div>${hero}${rows}</div>`;
}

const mTile = t => `<div class="mt ${T[t.k] == null ? 'na' : ''}" id="tl-${t.k}"><div class="mh"><div><b>${t.t}</b><small>Сейчас</small></div><div class="mv"><b id="tv-${t.k}">—</b><i>${t.u}</i></div></div><div class="chart"><canvas id="sp-${t.k}"></canvas></div></div>`;

function vPerf() {
  const t = tabs('perf', [['metrics', 'Показатели'], ['overlay', 'Оверлей']]);
  if (TAB.perf === 'overlay') return t + vOverlay();
  return t + `
  <div class="tool"><span>Активный процесс: <b id="ap">${esc(T.fpsProc || '—')}</b></span><span>Ограничение ГП: <b id="gl">—</b></span></div>
  <div class="mgrid">${TILES.map(mTile).join('')}</div>
  <div class="sgrid">
    <div class="sm"><small>ГП · запрошенная частота</small><b id="sv-greq">—</b></div>
    <div class="sm"><small>ГП · температура</small><b id="sv-gtemp">—</b></div>
    <div class="sm"><small>ЦП · температура (ACPI)</small><b id="sv-ct">—</b></div>
    <div class="sm"><small>Батарея</small><b id="sv-bat">—</b></div>
  </div>
  <p class="hint">Показатели обновляются раз в секунду, пока открыто это окно. «Ограничение ГП» показывает, почему видеокарта не работает на запрошенной частоте: упирается в ток, мощность или температуру.</p>`;
}

function vOverlay() {
  const o = S.ov;
  const corner = [0, 1, 2, 3].map(c => `<div class="pos pos${c} ${o.corner === c ? 'on' : ''}" data-act="corner" data-c="${c}"></div>`).join('');
  const items = OVI.map(([k, l]) => `<span class="chip sel ${o.items.includes(k) ? 'on' : ''}" data-act="ovItem" data-k="${k}">${l}</span>`).join('');
  const showHw = T.hwOk || HW.length;
  const q = hwQ.toLowerCase();
  const list = HW.filter(x => !q || (x.group + ' ' + x.label).toLowerCase().includes(q)).slice(0, 120);
  const hwRows = list.map(x => `<div class="hr"><div class="l"><b style="font-weight:400">${esc(x.label)}</b> <small>${esc(x.group)}</small></div><span>${esc(String(+(+x.value).toFixed(2)))} ${esc(x.unit)}</span><button class="btn sm" data-act="ovHw" data-key="${esc(x.key)}" data-on="${o.hw.includes(x.key) ? 0 : 1}"><i class="${o.hw.includes(x.key) ? 'ri-subtract-line' : 'ri-add-line'}"></i></button></div>`).join('');
  return `
  <div style="margin-top:14px">
  ${row('ri-picture-in-picture-2-line', 'Показывать оверлей', 'Горячая клавиша Ctrl + Shift + O. Окно полупрозрачное, пропускает клики и не отбирает фокус у игры.', sw('data-ov', 'enabled', o.enabled))}
  ${row('ri-gamepad-line', 'Только во время игры', 'Появляется при запуске игры из вашего списка и скрывается после неё.', sw('data-ov', 'onlyGame', o.onlyGame))}
  </div>
  ${sec('ov-look', 'Внешний вид', `<div class="ovwrap">
    <div class="screen" title="Выберите угол">${corner}</div>
    <div>
      <div class="orow"><b style="font-weight:400">Размер</b><input type="range" min="60" max="200" step="10" value="${o.scale}" data-ovs="scale" style="--p:${(o.scale - 60) / 140 * 100}%"><output id="ov-scale">${o.scale} %</output></div>
      <div class="orow"><b style="font-weight:400">Прозрачность</b><input type="range" min="30" max="100" step="5" value="${o.opacity}" data-ovs="opacity" style="--p:${(o.opacity - 30) / 70 * 100}%"><output id="ov-opacity">${o.opacity} %</output></div>
      <div class="orow"><b style="font-weight:400">Подложка</b><div class="chips" style="margin:0"><span class="chip sel ${o.bg !== 'gray' ? 'on' : ''}" data-act="ovBg" data-id="black">Чёрная</span><span class="chip sel ${o.bg === 'gray' ? 'on' : ''}" data-act="ovBg" data-id="gray">Серая</span></div><span></span></div>
      <p style="margin:10px 0">Превью (данные живые):</p>${ovPreview()}
    </div></div>`)}
  ${sec('ov-items', 'Что показывать', `<div class="chips">${items}</div><p>FPS считается по кадрам игры (DirectX 9–12). Частота, мощность, температура и ограничения видеокарты читаются напрямую из драйвера Intel.</p>`)}
  ${showHw ? sec('ov-hw', 'Дополнительные датчики (если запущен HWiNFO)', `
    <div class="add" style="margin-bottom:12px"><button class="btn" data-act="hwList"><i class="ri-refresh-line"></i>${HW.length ? 'Обновить список' : 'Загрузить датчики'}</button><input class="inp" type="text" id="in-hwq" placeholder="поиск: Power, Limit…" value="${esc(hwQ)}" autocomplete="off"></div>
    ${o.hw.length ? `<div class="chips">${o.hw.map(k => `<span class="chip">${esc(k.split('|')[1] || k)}<button data-act="ovHw" data-key="${esc(k)}" data-on="0"><i class="ri-close-line"></i></button></span>`).join('')}</div>` : ''}
    ${HW.length ? `<div class="hwlist">${hwRows}</div>` : ''}`) : ''}
  <div class="note"><i class="ri-information-line"></i><p>Оверлей виден поверх игр в оконном и безрамочном режимах. В «настоящем» полноэкранном режиме он может не отображаться: выберите в игре «Окно без рамки». Игра не изменяется, поэтому античит не затрагивается.</p></div>`;
}

// ---------- система ----------
function vSystem() {
  const hw = S.hw;
  const info = [
    ['Процессор', clean(hw.cpu)], ['Ядра и потоки', hw.layout], ['Базовая частота', (hw.baseMhz / 1000).toFixed(2) + ' ГГц'],
    ['Оперативная память', hw.ramGb + ' ГБ'], ['Видеокарта', clean(hw.gpu) || '—'], ['Драйвер видеокарты', hw.gpuDriver || '—'],
    ['Батарея', hw.hasBattery ? 'есть' : 'нет (настольный режим)'], ['Экран', S.display]
  ].map(([k, v]) => kv(k, v)).join('');
  const tw = S.tweaks.map(t => row('ri-tools-line', esc(t.title), esc(t.desc), sw('data-tweak', t.id, t.on, !t.available),
    (t.note ? `<div class="nt">${esc(t.note)}</div>` : '') + (t.available ? '' : '<div class="nt">Не найдено на этом компьютере</div>'))).join('');
  const dg = S.diag.map(d => `<div class="drow"><span class="dot ${d.level}"></span><div><b style="font-weight:400">${esc(d.label)}</b><span class="muted"> — ${esc(d.value)}</span>${d.hint ? `<p>${esc(d.hint)}</p>` : ''}</div>${d.action ? `<button class="btn sm" data-act="${d.action}">Закрыть</button>` : ''}</div>`).join('');
  return `
  ${sec('s-info', 'Информация о системе', `<div>${info}</div>`)}
  ${sec('s-gpu', 'Датчики видеокарты',
    row('ri-pulse-line', 'Читать данные видеокарты напрямую', 'Частота, мощность, температура и причина ограничения берутся из драйвера Intel (Level Zero и IGCL). Сейчас: ' + (S.arc.ok ? 'работает (' + esc(S.arc.backend) + ')' : 'нет данных') + '.', sw('data-cfg', 'arcNative', S.cfg.arcNative)) +
    row('ri-restart-line', 'Перезапустить опрос видеокарты', 'Нужно, если опрос отключился после сбоя или вы обновили драйвер.', '<button class="btn" data-act="arcRetry">Перезапустить</button>'))}
  ${sec('s-tw', 'Настройки Windows для игр (можно откатить)', tw)}
  ${sec('s-dg', 'Диагностика', `<div>${dg}</div>`)}
  ${sec('s-ai', 'Локальные нейросети на этом ноутбуке', `<div class="row"><ul class="tips">
    <li>Скорость генерации упирается в пропускную способность памяти. Берите квантизацию Q4 и модели 3–8B.</li>
    <li>Используйте GPU/NPU-бэкенд: llama.cpp с Vulkan или SYCL, OpenVINO, IPEX-LLM. Чисто процессорный режим заметно медленнее.</li>
    <li>На время генерации держите профиль AC-2 и питание от сети.</li></ul></div>`)}`;
}

// ---------- отчёты ----------
function vReports() {
  const r = S.rec;
  const cards = (S.recCards || []).map(c => `<div class="sm"><small>${esc(c.title)}</small><b>${esc(c.value)}${c.unit ? ' <span class="muted" style="font-size:13px">' + esc(c.unit) + '</span>' : ''}</b></div>`).join('');
  const sess = S.sessions.map(x => `<div class="drow"><i class="ri-file-text-line muted"></i><div>${esc(x.name.replace('session-', 'Запись ').replace('.csv', ''))} <span class="muted">${x.kb} КБ</span></div></div>`).join('') || '<p>Записей пока нет.</p>';
  return `
  ${sec('r-rec', 'Запись игровой сессии',
    `<div class="row"><div class="ic"><i class="ri-record-circle-line"></i></div><div class="tx"><div class="tt">${r.on ? 'Идёт запись' : 'Записать производительность'}</div><div class="ds">Пока запись идёт, программа раз в секунду сохраняет FPS, частоты, мощность и ограничения видеокарты. Нажмите «Остановить», когда закончите играть, и увидите итог.</div></div>
    ${r.on ? `<div class="rec"><span class="rdot"></span><b id="rec-t" style="font-weight:300;font-size:20px">${fmtTime(Date.now() - r.started)}</b><button class="btn bad" data-act="recStop"><i class="ri-stop-circle-line"></i>Остановить</button></div>` : '<button class="btn pri" data-act="recStart"><i class="ri-record-circle-line"></i>Начать запись</button>'}</div>
    ${cards ? `<div class="sgrid" style="margin-top:8px">${cards}</div><div class="actions"><button class="btn" data-act="copySummary"><i class="ri-file-copy-line"></i>Скопировать результаты</button></div>` : ''}`)}
  ${sec('r-sup', 'Отчёт для поддержки',
    row('ri-archive-line', 'Создать отчёт о ноутбуке', 'ZIP-файл с данными о системе, версии драйвера, настройках профилей и последними записями. Его можно приложить к сообщению об ошибке на GitHub. Личные данные в отчёт не попадают.', '<button class="btn pri" data-act="exportLogs"><i class="ri-archive-line"></i>Создать отчёт</button>') +
    row('ri-folder-open-line', 'Папка с данными программы', 'Здесь лежат журналы, записи и резервные копии.', '<button class="btn" data-act="openLogs">Открыть папку</button>'))}
  ${sec('r-his', 'История записей', `<div>${sess}</div>`)}
  ${S.fpsErr ? `<div class="note"><i class="ri-error-warning-line"></i><p>Подсчёт FPS не запустился: ${esc(S.fpsErr)}</p></div>` : ''}`;
}

// ---------- настройки ----------
function vSettings() {
  const t = tabs('settings', [['look', 'Внешний вид'], ['language', 'Язык'], ['start', 'Запуск'], ['backup', 'Резервные копии'], ['about', 'О программе']]);
  if (TAB.settings === 'look') {
    const g = THEMES.map(h => `<div class="th ${S.theme === h.id ? 'sel' : ''}" data-act="theme" data-id="${h.id}">
      <div class="pv" style="background:${h.bg}"><i style="background:${h.side}"></i><div><u style="background:${h.card};width:80%"></u><u style="background:${h.ac};width:46%"></u><u style="background:${h.card};width:64%"></u></div></div><div>${h.n}</div></div>`).join('');
    const custom = `<div class="th ${S.theme === 'custom' ? 'sel' : ''}" data-act="theme" data-id="custom">
      <div class="pv" style="background:#1A1D22"><i style="background:#0E1013"></i><div><u style="background:#262A31;width:80%"></u><u style="background:${esc(S.accent || '#00A8FF')};width:46%"></u><u style="background:#262A31;width:64%"></u></div></div><div>Свой цвет</div>
      <input type="color" data-accent="1" value="${esc(S.accent || '#00A8FF')}"></div>`;
    return t + `<p style="margin-top:14px">Цветовая схема применяется сразу. Цвета заголовка окна, меню в трее и оверлея тоже меняются.</p><div class="thgrid">${g}${custom}</div>
    <div style="margin-top:18px">${row('ri-sparkling-line', 'Анимации', 'Плавные эффекты на главной странице и в калибровке. Во время игры отключаются сами.', sw('data-cfgi', 'lite', !S.cfg.lite))}</div>`;
  }
  if (TAB.settings === 'language') {
    const current = ArcI18n.getCurrent();
    const languages = ArcI18n.languageList();
    const options = languages.map(x => `<option value="${esc(x.code)}" ${x.code === current ? 'selected' : ''}>${esc(x.nativeName)}${x.builtIn ? '' : ' · Пользовательский'}</option>`).join('');
    const custom = languages.filter(x => !x.builtIn);
    const hasCurrentCustom = ArcI18n.isCustom();
    return t + `<div style="margin-top:14px">
      <div class="row"><div class="tx"><div class="tt">Язык интерфейса</div><div class="ds">Выберите язык, на котором будут отображаться страницы, настройки и сообщения.</div></div><select id="lang-select">${options}</select></div>
      <div class="row"><div class="tx"><div class="tt">Пользовательские языки</div><div class="ds">Можно импортировать собственный перевод в формате JSON.</div></div><span class="muted">${custom.length}</span></div>
      <div class="row" style="align-items:flex-end;flex-wrap:wrap"><div class="tx"><div class="tt">Целевой язык</div><div class="ds">Укажите язык, на который ИИ должен перевести интерфейс.</div></div>
        <div style="display:grid;grid-template-columns:90px minmax(120px,1fr) minmax(120px,1fr);gap:8px;flex:1;min-width:350px">
          <label><div class="fld">Код языка</div><input class="inp" id="lang-code" placeholder="de" maxlength="16" autocomplete="off"></label>
          <label><div class="fld">Название на английском</div><input class="inp" id="lang-name" placeholder="German" maxlength="60" autocomplete="off"></label>
          <label><div class="fld">Название на своём языке</div><input class="inp" id="lang-native" placeholder="Deutsch" maxlength="60" autocomplete="off"></label>
        </div></div>
      <div class="actions">
        <button class="btn pri" data-act="langImport"><i class="ri-upload-2-line"></i>Добавить перевод из файла</button>
        <button class="btn" data-act="langExport"><i class="ri-file-download-line"></i>Экспортировать шаблон для ИИ</button>
      </div>
      <input id="lang-file" type="file" accept=".json,application/json" style="display:none">
      <p class="hint">Сначала укажите код и названия целевого языка, затем экспортируйте JSON. Отправьте файл и скопированную инструкцию в ИИ, получите готовый JSON и импортируйте его сюда.</p>
      <p class="hint">Переводы хранятся только на этом компьютере. Приложение не отправляет ваши настройки или системные данные в ИИ.</p>
      ${hasCurrentCustom ? `<div class="actions"><button class="btn" data-act="langExportCurrent"><i class="ri-download-line"></i>Экспортировать текущий перевод</button><button class="btn bad" data-act="langDelete"><i class="ri-delete-bin-line"></i>Удалить пользовательский язык</button></div>` : (custom.length ? `<p class="muted">Установлено пользовательских языков: ${custom.length}. Выберите такой язык, чтобы экспортировать или удалить его.</p>` : '<p class="muted">Нет пользовательских языков.</p>')}
      <div class="note"><i class="ri-information-line"></i><p>Примеры: de — German / Deutsch, fr — French / Français, es — Spanish / Español, pl — Polish / Polski. Все ключи и структура JSON должны остаться без изменений.</p></div>
      <div class="actions"><button class="btn" data-act="langPrompt"><i class="ri-file-copy-line"></i>Скопировать инструкцию для ИИ</button></div>
    </div>`;
  }
  if (TAB.settings === 'start') {
    return t + `<div style="margin-top:14px">${row('ri-rocket-line', 'Запускать вместе с Windows', 'ARC Power стартует свёрнутым в трей при входе в систему, без окна подтверждения и в том числе при работе от батареи. Профили включаются сразу.', sw('data-auto', 'auto', S.autostart))}</div>
    <p class="hint">Программа работает с правами администратора: они нужны, чтобы менять схемы питания. Для автозапуска создаётся задание в планировщике Windows, его можно отключить здесь же.</p>`;
  }
  if (TAB.settings === 'backup') {
    return t + `<div style="margin-top:14px">
    ${row('ri-folder-open-line', 'Резервные копии схем питания', 'Исходные схемы Windows сохранены при первом запуске в .pow-файлы.', '<button class="btn" data-act="openBackup">Открыть папку</button>')}
    ${row('ri-magic-line', 'Пересчитать профили под этот ноутбук', 'Значения частот берутся от базовой частоты вашего процессора. Стандартные профили будут заменены, свои сохранятся.', '<button class="btn" data-act="rebuildProfiles">Пересчитать</button>')}
    ${row('ri-restart-line', 'Сбросить к заводским', 'Вернёт исходную схему питания, удалит схемы ARC Power и выключит автопереключение.', '<button class="btn" data-act="reset">Сбросить</button>')}
    ${row('ri-history-line', 'Откатить изменения Windows', 'Вернёт исходные значения Game DVR, Игрового режима и службы Intel Energy Server.', '<button class="btn" data-act="revertTweaks">Откатить</button>')}
    ${row('ri-delete-bin-line', 'Жёсткий сброс', 'powercfg -restoredefaultschemes: удалит и пользовательские схемы Windows (копии лежат в папке резервных копий).', '<button class="btn bad" data-act="hardReset">Жёсткий сброс</button>')}</div>`;
  }
  return t + `<div style="margin-top:14px">${kv('Программа', 'ARC Power')}${kv('Версия', '1.0 (бета)')}${kv('Автор', 'NaZlo')}${kv('Лицензия', 'Открытый исходный код. Репозиторий будет опубликован на GitHub')}${kv('Горячая клавиша оверлея', 'Ctrl + Shift + O')}${kv('Данные и журналы', 'C:\\ProgramData\\ArcPower')}${kv('Источники данных', 'Level Zero / Intel IGCL, счётчики Windows, события DirectX')}</div>
  <div class="note"><i class="ri-information-line"></i><p>ARC Power — неофициальное приложение с открытым исходным кодом. Оно не связано с корпорацией Intel и не одобрено ею. Intel, Intel Arc и Intel Core — товарные знаки Intel Corporation. Программа не изменяет драйверы и не вмешивается в работу служб Intel DTT/IPF. Оверлей не внедряется в игры, все изменения обратимы.</p></div>`;
}

const VIEWS = {home: vHome, profiles: vProfiles, apps: vApps, perf: vPerf, calib: vCalib, vulkan: vVulkan, system: vSystem, reports: vReports, settings: vSettings};
