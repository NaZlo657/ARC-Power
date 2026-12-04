'use strict';
// ====================================================================== Vulkan (DXVK)
const APIS = {dx9: 'DirectX 9', dx11: 'DirectX 10/11', dx12: 'DirectX 12', unknown: 'DirectX не определён'};

function dxBar(id) {
  const d = DXP[id];
  if (!d) return '';
  return `<div class="ds" style="margin-top:8px;${d.error ? 'color:var(--bad)' : ''}">${esc(ArcI18n.translateText(d.msg))}</div>${d.done ? '' : `<div class="pbar"><i style="width:${d.pct || 0}%"></i></div>`}`;
}
function updateDxvk(id) { const e = document.getElementById('dx-' + id); if (e) e.innerHTML = dxBar(id); }

function vkInstallAsk(id) {
  const a = S.apps.find(x => x.id === id);
  if (!a) return;
  dlg('Установить Vulkan-слой?', `<p>Будет скачан DXVK с GitHub и скопирован в папку игры <b>${esc(a.name)}</b>. Оригинальные файлы сохранятся, удалить слой можно в один клик.</p>
    <p style="margin-top:12px">Слой работает, если:</p>
    <ul class="tips"><li>игра на DirectX 9, 10 или 11 (DirectX 12 не поддерживается);</li><li>драйвер видеокарты поддерживает Vulkan 1.3;</li><li>игра одиночная и без античита (BattlEye, Easy Anti-Cheat и подобные).</li></ul>
    <p style="margin-top:12px">Ускорение не гарантируется: в одних играх растут FPS и плавность, в других результата нет. Проверьте игру, при необходимости удалите слой.</p>`,
    {ok: 'Установить', onOk: () => { DXP[id] = {msg: 'Подготовка…', pct: 1, done: false}; send({cmd: 'dxvkInstall', id}); render(); }});
}

function vVulkan() {
  const vk = S.vk || {}, ok13 = !!vk.ok13;
  const req = (state, title, desc) => `<div class="req"><i class="s ${state === true ? 'ri-checkbox-circle-line ok' : state === false ? 'ri-close-circle-line no' : 'ri-information-line na'}"></i><div class="tx"><div class="tt">${title}</div><div class="ds">${desc}</div></div></div>`;
  const games = S.apps.filter(a => a.isGame);
  const gameRow = a => {
    const p = PROBE[a.id], dx = a.dxvk;
    let tags = '', can = !!a.path && ok13;
    if (p) {
      tags += `<span class="tg">${APIS[p.api] || APIS.unknown}</span><span class="tg">${p.x64 ? '64-бит' : '32-бит'}</span>`;
      if (p.anticheat) { tags += `<span class="tg" style="color:var(--bad)">Античит: ${esc(p.anticheat)}</span>`; can = false; }
      if (p.api === 'dx12' || p.api === 'unknown') can = false;
    } else tags += '<span class="tg">Проверка…</span>';
    if (dx) tags += `<span class="tg ac2">Установлен DXVK ${esc(dx.version)}</span>`;
    const busy = DXP[a.id] && !DXP[a.id].done;
    const btn = dx
      ? `<button class="btn" data-act="vkRemove" data-id="${a.id}" ${busy ? 'disabled' : ''}>Удалить</button>`
      : `<button class="btn pri" data-act="vkAsk" data-id="${a.id}" ${can && p && !busy ? '' : 'disabled'}>Установить</button>`;
    return `<div class="gr"><div class="gi">${cover(a)}</div><div class="gt"><b>${esc(a.name)}</b><div class="tags">${tags}</div><div id="dx-${a.id}">${dxBar(a.id)}</div></div>${btn}</div>`;
  };
  return `
  ${row('ri-stack-line', 'Запуск игр через Vulkan (DXVK)', 'DXVK переводит вызовы DirectX 9, 10 и 11 в Vulkan. Для некоторых игр на видеокартах Intel Arc это даёт больше FPS и ровные кадры, особенно в старых играх. Слой копируется в папку игры, сама Windows не меняется.')}
  ${sec('v-req', 'Когда это работает', `<div>
    ${req(vk.version ? ok13 : false, 'Драйвер видеокарты с Vulkan 1.3', vk.version ? 'Найден Vulkan ' + esc(vk.version) + (ok13 ? '.' : '. Нужна версия 1.3 или новее: обновите драйвер.') : 'Vulkan в системе не найден. Обновите драйвер видеокарты.')}
    ${req(null, 'Игра на DirectX 9, 10 или 11', 'DirectX 12 (например, GTA V Enhanced) не поддерживается: для него нужен другой слой, на встроенной графике он работает нестабильно.')}
    ${req(null, 'Одиночная игра без античита', 'Если в папке игры есть BattlEye, Easy Anti-Cheat и подобные, установка блокируется: замена DLL может привести к блокировке аккаунта.')}
    ${req(null, 'Интернет при первой установке', 'Архив DXVK скачивается с github.com/doitsujin/dxvk (лицензия zlib) и сохраняется на компьютере.')}</div>`)}
  ${sec('v-games', 'Ваши игры', games.length ? games.map(gameRow).join('') : `<div class="empty"><i class="ri-gamepad-line"></i><p>Список игр пуст. Добавьте игры на вкладке «Игры и программы», и здесь появится проверка совместимости.</p><button class="btn pri" data-goto="apps">Перейти к играм</button></div>`)}
  <p class="hint">Если игра стала работать хуже или не запускается, нажмите «Удалить»: файлы игры вернутся в исходное состояние. Проверка файлов игры в Steam или Epic тоже восстанавливает оригиналы.</p>`;
}

// ====================================================================== калибровка
const CPH = [
  ['eff',   'Эффективность процессора', 'Сколько работы на ватт при разных частотах', 0, 5],
  ['game',  'Игровая нагрузка',         'Видеокарта и процессор вместе',               5, 11],
  ['boost', 'Режим Turbo',              'Какой режим даёт больше',                     11, 14]
];

function stagesHtml() {
  const idx = CAL.index || 0;
  return CPH.map(([id, t, d, a, b], i) => {
    const st = idx >= b ? 'done' : (idx >= a ? 'act' : '');
    return `<div class="stg ${st}"><i class="${st === 'done' ? 'ri-check-line' : ''}">${st === 'done' ? '' : i + 1}</i><div><b>${t}</b><small>${d}</small></div></div>`;
  }).join('');
}

function vCalib() {
  if (CAL.state === 'running') return calibRun();
  if (CAL.state === 'done' && CAL.result && !CAL.again) return calibDone();
  return calibIdle();
}

function calibIdle() {
  const ok = S.ac && !S.game;
  const req = (state, t, d) => `<div class="req"><i class="s ${state === true ? 'ri-checkbox-circle-line ok' : state === false ? 'ri-close-circle-line no' : 'ri-information-line na'}"></i><div class="tx"><div class="tt">${t}</div><div class="ds">${d}</div></div></div>`;
  return `
  ${CAL.state === 'error' || CAL.state === 'cancelled' ? `<div class="banner"><i class="ri-information-line"></i>${esc(CAL.message || 'Калибровка остановлена.')}</div>` : ''}
  <div class="cal" style="grid-template-columns:210px minmax(0,1fr)">
    <div class="ring"><svg viewBox="0 0 200 200"><circle class="bg" cx="100" cy="100" r="80"/><circle class="dash spin" cx="100" cy="100" r="92"/></svg><div class="ct"><i class="ri-focus-3-line" style="font-size:56px;color:var(--ac);font-weight:300"></i></div></div>
    <div><div style="font-size:22px;font-weight:300;margin-bottom:6px">Калибровка под ваш ноутбук</div>
      <p>Программа прогонит серию коротких тестов с разными настройками и сама выберет значения профилей: для игр, для работы и для батареи. Ноутбуки отличаются прошивкой и охлаждением, поэтому подбирать лучше по измерениям, а не вслепую.</p>
      <p style="margin-top:8px">Займёт около 3 минут. Вентиляторы будут шуметь, ноутбук нагреется. Не пользуйтесь компьютером во время теста.</p>
      <div class="actions"><button class="btn pri" data-act="calibStart" ${ok ? '' : 'disabled'}><i class="ri-play-circle-line"></i>Начать калибровку</button></div>
      ${ok ? '' : `<p style="margin-top:10px;color:var(--warn)">${S.ac ? 'Закройте игру, чтобы начать.' : 'Подключите ноутбук к питанию: без него калибровка не запускается.'}</p>`}
    </div>
  </div>
  ${sec('c-req', 'Перед началом', `<div>
    ${req(S.ac, 'Ноутбук подключён к питанию', 'Тест нагружает процессор и видеокарту на полную, от батареи он не запускается.')}
    ${req(!S.game, 'Игры закрыты', 'Игры и тяжёлые программы искажают результат.')}
    ${req(S.arc.ok ? true : null, 'Датчики видеокарты', S.arc.ok ? 'Подключены: игровые настройки подбираются по частоте и ограничениям видеокарты.' : 'Не подключены: игровой этап может быть пропущен.')}
    ${req(T.cw != null ? true : null, 'Мощность процессора', T.cw != null ? 'Windows отдаёт мощность: профили для батареи подберутся по эффективности.' : 'Windows не отдаёт мощность на этом ноутбуке: профили для батареи не изменятся.')}</div>`)}
  <p class="hint">Результаты не применяются автоматически: сначала вы увидите, что изменится, и сможете подтвердить или вернуть прежние значения.</p>`;
}

function calibRun() {
  return `
  <div class="cal" id="calRun">
    <div class="stages" id="cStages">${stagesHtml()}</div>
    <div class="ring"><svg viewBox="0 0 200 200"><circle class="bg" cx="100" cy="100" r="80"/><circle class="fg" id="cRing" cx="100" cy="100" r="80"/><circle class="dash spin" cx="100" cy="100" r="92"/></svg>
      <div class="ct"><b id="cPct">0%</b><small id="cLbl">Подготовка</small></div></div>
    <div class="scene" id="gpuHost"><small>Тестовая 3D-сцена</small></div>
  </div>
  <div class="sgrid">
    <div class="sm"><small>ГП · частота</small><b id="cl-gmhz">—</b></div>
    <div class="sm"><small>ГП · мощность</small><b id="cl-gw">—</b></div>
    <div class="sm"><small>ЦП · мощность</small><b id="cl-cw">—</b></div>
    <div class="sm"><small>Ограничение ГП</small><b id="cl-thr">—</b></div>
  </div>
  <div class="actions"><button class="btn bad" data-act="calibCancel"><i class="ri-close-line"></i>Остановить</button></div>
  <p class="hint">Не закрывайте окно и не запускайте другие программы. Если отключить питание, калибровка остановится сама.</p>`;
}

function calibUiUpdate() {
  const set = (id, v) => { const e = document.getElementById(id); if (e) e.textContent = ArcI18n.translateText(String(v)); };
  const ring = document.getElementById('cRing');
  if (ring) ring.style.strokeDashoffset = 502.65 * (1 - Math.max(0, Math.min(100, CAL.pct || 0)) / 100);
  set('cPct', Math.round(CAL.pct || 0) + '%');
  set('cLbl', CAL.label || 'Подготовка');
  const st = document.getElementById('cStages');
  if (st) st.innerHTML = stagesHtml();
  const l = CAL.live || {};
  set('cl-gmhz', l.gmhz == null ? '—' : n(l.gmhz) + ' МГц');
  set('cl-gw', l.gw == null ? '—' : n(l.gw, 1) + ' Вт');
  set('cl-cw', l.cw == null ? '—' : n(l.cw, 1) + ' Вт');
  set('cl-thr', l.gthr == null ? '—' : (l.gthr.length ? l.gthr.join(', ') : 'нет'));
  if (window.ArcI18n) ArcI18n.apply($('#view'));
}

function calibMount() {
  if (CAL.state !== 'running') return;
  const host = document.getElementById('gpuHost');
  if (host && gpuEnsure() && GPU.cv) host.insertBefore(GPU.cv, host.firstChild);
  else if (host) host.innerHTML = '<small style="position:static;background:none">3D-сцена недоступна: игровой этап будет пропущен</small>';
  calibUiUpdate();
}

function calibDone() {
  const r = CAL.result;
  const names = {'AC-1': 'Игры от сети', 'AC-2': 'Работа, ИИ, рендер', 'DC-1': 'Автономность', 'DC-2': 'Мобильные игры'};
  const label = {FMAX1: 'потолок частоты P-ядер', FMAX0: 'потолок слабых ядер', BOOST: 'режим Turbo'};
  const fmtV = (k, v) => k === 'BOOST' ? ({0: 'выключен', 2: 'Aggressive', 3: 'Efficient', 4: 'Efficient Aggressive'}[v] || v) : (v === 0 ? 'без лимита' : v + ' МГц');
  const proposed = r.proposed || {}, previous = r.previous || {};
  const cards = Object.keys(proposed).map(id => {
    const p = S.profiles.find(x => x.id === id);
    const line = Object.keys(proposed[id]).map(k => {
      const was = previous[id] && previous[id][k] != null ? previous[id][k] : 0;
      return `${label[k] || k}: ${r.applied ? '' : esc(fmtV(k, was)) + ' → '}<u>${esc(fmtV(k, proposed[id][k]))}</u>`;
    }).join(' · ');
    return `<div class="rc">${p ? PICON[iconFor(p)] : ''}<div class="tx"><b>${esc(id)} · ${esc(names[id] || (p && p.name) || '')}</b><div class="ch">${line}</div></div></div>`;
  }).join('') || '<p>Для этого ноутбука изменений не потребовалось.</p>';

  const game = (r.steps || []).filter(s => s.phase === 'game' && s.gpuScore > 0);
  const bestCap = proposed['AC-1'] ? proposed['AC-1'].FMAX1 : null;
  let chart = '';
  if (game.length) {
    const mx = Math.max(...game.map(s => s.score || 0), 1);
    chart = sec('c-chart', 'Игровая нагрузка: результат при разных потолках процессора', `<div class="bars">${game.map(s => `<div class="bw ${s.cap === bestCap ? 'best' : ''}"><span>${Math.round(s.score || 0)}</span><div class="bb" style="height:${(s.score || 0) / mx * 100}%"></div><span>${s.cap === 0 ? 'без лимита' : (s.cap / 1000).toFixed(1) + ' ГГц'}</span></div>`).join('')}</div>
      <p style="margin-top:8px">Выше столбик — лучше общий результат видеокарты и процессора вместе. Выбранный потолок подсвечен.</p>`);
    const free = game.find(s => s.cap === 0), best = game.find(s => s.cap === bestCap);
    if (free && best && free !== best) {
      chart += `<div class="sgrid"><div class="sm"><small>Частота ГП без лимита</small><b>${n(free.gpuMhz)} МГц</b></div><div class="sm"><small>Частота ГП с выбранным потолком</small><b>${n(best.gpuMhz)} МГц</b></div>
        <div class="sm"><small>ГП упирался в ток (без лимита)</small><b>${n(free.thrCur)} %</b></div><div class="sm"><small>ГП упирался в ток (с потолком)</small><b>${n(best.thrCur)} %</b></div></div>`;
    }
  }
  const notes = (r.notes || []).map(t => `<div class="note"><i class="ri-information-line"></i><p>${esc(t)}</p></div>`).join('');
  const when = r.date ? new Date(r.date).toLocaleString(ArcI18n.getCurrent() === 'ru' ? 'ru-RU' : ArcI18n.getCurrent()) : '';
  return `
  <div class="okmark" style="margin:18px 0 6px"><div class="ck"><i class="ri-check-line"></i></div><div><b>Калибровка завершена</b><span>${esc(when)}${r.applied ? ' · значения применены' : ' · значения ещё не применены'}</span></div></div>
  ${sec('c-res', 'Рекомендуемые значения', cards)}
  ${chart}${notes}
  <div class="actions">
    ${r.applied
      ? '<button class="btn" data-act="calibRevert"><i class="ri-arrow-go-back-line"></i>Вернуть прежние значения</button>'
      : '<button class="btn pri" data-act="calibApply"><i class="ri-check-line"></i>Применить к профилям</button>'}
    <button class="btn" data-act="calibAgain"><i class="ri-restart-line"></i>Калибровать заново</button>
  </div>`;
}

// ====================================================================== тестовая 3D-сцена (WebGL2)
const FRAG = `#version 300 es
precision highp float;
uniform vec2 uR; uniform float uT; out vec4 o;
void main(){
  vec2 p=(gl_FragCoord.xy*2.-uR)/uR.y;
  vec2 c=vec2(-.78+.08*sin(uT*.4),.15+.06*cos(uT*.3));
  vec2 z=p*1.4; float v=0.;
  for(int i=0;i<160;i++){ z=vec2(z.x*z.x-z.y*z.y,2.*z.x*z.y)+c; float d=dot(z,z); v+=exp(-d*.5); if(d>1e4) break; }
  vec3 col=.5+.5*cos(6.2831*(v*.05+vec3(0.,.33,.67))+uT*.5);
  o=vec4(col*smoothstep(0.,6.,v),1.);
}`;
const VERT = '#version 300 es\nvoid main(){vec2 p=vec2(float((gl_VertexID<<1)&2),float(gl_VertexID&2));gl_Position=vec4(p*2.-1.,0.,1.);}';
const GPU = {cv: null, gl: null, ok: null, N: 2, tuned: false, running: false, step: 0, passes: 0, t0: 0, t1: 0, tuneEnd: 0, px: new Uint8Array(4), uT: null, mc: null};

function gpuEnsure() {
  if (GPU.ok !== null) return GPU.ok;
  try {
    const cv = document.createElement('canvas');
    cv.width = 960; cv.height = 540;
    const gl = cv.getContext('webgl2', {antialias: false, powerPreference: 'high-performance', preserveDrawingBuffer: true});
    if (!gl) throw new Error('webgl2 недоступен');
    const mk = (type, src) => {
      const s = gl.createShader(type);
      gl.shaderSource(s, src); gl.compileShader(s);
      if (!gl.getShaderParameter(s, gl.COMPILE_STATUS)) throw new Error(gl.getShaderInfoLog(s));
      return s;
    };
    const pr = gl.createProgram();
    gl.attachShader(pr, mk(gl.VERTEX_SHADER, VERT));
    gl.attachShader(pr, mk(gl.FRAGMENT_SHADER, FRAG));
    gl.linkProgram(pr);
    if (!gl.getProgramParameter(pr, gl.LINK_STATUS)) throw new Error('не удалось собрать шейдер');
    gl.useProgram(pr);
    gl.uniform2f(gl.getUniformLocation(pr, 'uR'), 960, 540);
    GPU.uT = gl.getUniformLocation(pr, 'uT');
    gl.viewport(0, 0, 960, 540);
    GPU.mc = new MessageChannel();
    GPU.mc.port1.onmessage = gpuLoop;
    GPU.cv = cv; GPU.gl = gl; GPU.ok = true;
  } catch (e) { GPU.ok = false; }
  return GPU.ok;
}

function gpuStart(step) {
  if (!gpuEnsure()) { send({cmd: 'calibGpu', step, score: 0, ms: 0}); return; }
  GPU.step = step; GPU.running = true; GPU.passes = 0;
  GPU.t0 = performance.now(); GPU.t1 = 0;
  GPU.tuneEnd = GPU.tuned ? 0 : GPU.t0 + 1500;
  gpuLoop();
}

function gpuLoop() {
  if (!GPU.running) return;
  const gl = GPU.gl, t = performance.now();
  gl.uniform1f(GPU.uT, (t - GPU.t0) / 1000);
  for (let i = 0; i < GPU.N; i++) gl.drawArrays(gl.TRIANGLES, 0, 3);
  gl.readPixels(0, 0, 1, 1, gl.RGBA, gl.UNSIGNED_BYTE, GPU.px); // синхронизация: ждём, пока видеокарта закончит работу
  const dt = performance.now() - t;
  if (!GPU.tuned) {
    GPU.N = Math.max(1, Math.min(48, Math.round(GPU.N * 14 / Math.max(dt, 1))));  // подбираем нагрузку примерно под 14 мс на итерацию
    if (t > GPU.tuneEnd) GPU.tuned = true;
  } else if (t - GPU.t0 > 1000) {
    if (!GPU.t1) { GPU.t1 = t; GPU.passes = 0; }
    GPU.passes += GPU.N;
  }
  GPU.mc.port2.postMessage(0);
}

function gpuStop(step) {
  if (!GPU.ok) { send({cmd: 'calibGpu', step, score: 0, ms: 0}); return; }
  GPU.running = false;
  const ms = GPU.t1 ? performance.now() - GPU.t1 : 0;
  const score = ms > 500 ? GPU.passes / (ms / 1000) : 0;
  send({cmd: 'calibGpu', step, score, ms});
}
