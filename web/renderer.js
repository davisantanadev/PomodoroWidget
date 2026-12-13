// =======================================================
//  Pomodoro Widget - logica da interface
// =======================================================

// ---- Elementos ----
const el = {
  phase:      document.getElementById('phaseLabel'),
  time:       document.getElementById('timeDisplay'),
  ring:       document.getElementById('ringFg'),
  cycles:     document.getElementById('cyclesInfo'),
  startBtn:   document.getElementById('startBtn'),
  resetBtn:   document.getElementById('resetBtn'),
  configBtn:  document.getElementById('configBtn'),
  panel:      document.getElementById('configPanel'),
  minBtn:     document.getElementById('minBtn'),
  closeBtn:   document.getElementById('closeBtn'),
  backBtn:    document.getElementById('backBtn'),
  minBtn2:    document.getElementById('minBtn2'),
  closeBtn2:  document.getElementById('closeBtn2'),
  // config inputs
  cfgFocus:   document.getElementById('cfgFocus'),
  cfgShort:   document.getElementById('cfgShort'),
  cfgLong:    document.getElementById('cfgLong'),
  cfgCycles:  document.getElementById('cfgCycles'),
  cfgVolume:  document.getElementById('cfgVolume'),
  cfgTheme:   document.getElementById('cfgTheme'),
  cfgAutostart: document.getElementById('cfgAutostart'),
  saveBtn:    document.getElementById('saveCfgBtn'),
  testSound:  document.getElementById('testSoundBtn'),
  stopSound:  document.getElementById('stopSoundBtn'),
};

const RING_LEN = 2 * Math.PI * 88; // circunferencia do anel

// ---- Configuracao padrao ----
const DEFAULTS = {
  focus: 25,
  short: 5,
  long: 15,
  cyclesUntilLong: 4,
  volume: 0.7,
  theme: 'dark',
  autostart: false,
};

let cfg = loadConfig();

// ---- Estado do timer ----
const PHASE = { FOCUS: 'FOCO', SHORT: 'DESCANSO', LONG: 'DESCANSO LONGO' };
let state = {
  phase: PHASE.FOCUS,
  remaining: cfg.focus * 60, // segundos
  total: cfg.focus * 60,
  running: false,
  alarmPlaying: false,       // se o alarme esta tocando apos o fim do timer
  completedFocus: 0,          // quantos focos ja completados
  intervalId: null,
};

// =======================================================
//  Persistencia
// =======================================================
function loadConfig() {
  try {
    const saved = JSON.parse(localStorage.getItem('pomodoroConfig'));
    return { ...DEFAULTS, ...(saved || {}) };
  } catch {
    return { ...DEFAULTS };
  }
}

function saveConfig() {
  localStorage.setItem('pomodoroConfig', JSON.stringify(cfg));
}

// =======================================================
//  Tema
// =======================================================
function applyTheme(name) {
  document.documentElement.setAttribute('data-theme', name);
}

// =======================================================
//  Alerta sonoro (arquivo MP3 local embutido no app)
//  Toca apenas os primeiros 30 segundos.
// =======================================================
const MAX_PLAY_SECONDS = 30;     // limite de reproducao
let alarmEl = null;              // elemento <audio>
let alarmStopTimer = null;       // timeout que corta em 30s

function getAudioEl() {
  if (!alarmEl) alarmEl = document.getElementById('alarmAudio');
  return alarmEl;
}

// Para o alerta imediatamente (botao "Parar", "Parar teste" ou ao terminar)
function stopAlert() {
  const elAudio = getAudioEl();
  if (alarmStopTimer) { clearTimeout(alarmStopTimer); alarmStopTimer = null; }
  if (elAudio) {
    elAudio.pause();
    elAudio.currentTime = 0;
  }
  if (state.alarmPlaying) {
    state.alarmPlaying = false;
    render();
  }
}

// Toca o MP3 do inicio, com o volume configurado, limitado a 30s
function playAlert() {
  try {
    const elAudio = getAudioEl();
    if (!elAudio) return;
    const vol = Number(cfg.volume);
    if (vol <= 0) return;

    // reinicia do comeco
    if (alarmStopTimer) { clearTimeout(alarmStopTimer); alarmStopTimer = null; }
    elAudio.volume = Math.max(0, Math.min(1, vol));
    elAudio.currentTime = 0;

    const p = elAudio.play();
    if (p && p.catch) p.catch(err => console.error('Falha ao tocar audio:', err));

    // corta em 30 segundos e reseta estado
    alarmStopTimer = setTimeout(() => {
      stopAlert();
    }, MAX_PLAY_SECONDS * 1000);

    // seguranca extra: se o arquivo for mais curto, garante reset ao terminar
    elAudio.onended = () => stopAlert();
  } catch (e) {
    console.error('Erro no audio:', e);
  }
}

// =======================================================
//  Renderizacao
// =======================================================
function format(sec) {
  const m = Math.floor(sec / 60).toString().padStart(2, '0');
  const s = Math.floor(sec % 60).toString().padStart(2, '0');
  return `${m}:${s}`;
}

function render() {
  el.time.textContent = format(state.remaining);

  // anel: offset proporcional ao tempo restante
  const frac = state.total > 0 ? state.remaining / state.total : 0;
  el.ring.style.strokeDasharray = RING_LEN;
  el.ring.style.strokeDashoffset = RING_LEN * (1 - frac);

  const current = (state.completedFocus % cfg.cyclesUntilLong) + 1;
  el.cycles.textContent = `Ciclo ${Math.min(current, cfg.cyclesUntilLong)} de ${cfg.cyclesUntilLong}`;

  // Logica dos botoes e rotulos de fase
  if (state.alarmPlaying) {
    // Alarme tocando: rotulo avisa fim da etapa e botao vira "Parar" destacado
    el.phase.textContent = (state.phase === PHASE.FOCUS) ? 'PAUSA CONCLUÍDA!' : 'FOCO CONCLUÍDO!';
    el.startBtn.textContent = 'Parar';
    el.startBtn.className = 'ctrl primary stop-alarm';
  } else if (state.running) {
    el.phase.textContent = state.phase;
    el.startBtn.textContent = 'Pausar';
    el.startBtn.className = 'ctrl primary';
  } else {
    el.phase.textContent = state.phase;
    el.startBtn.className = 'ctrl primary';
    if (state.phase === PHASE.SHORT || state.phase === PHASE.LONG) {
      el.startBtn.textContent = (state.remaining === state.total) ? 'Iniciar pausa' : 'Continuar';
    } else {
      el.startBtn.textContent = (state.completedFocus === 0 && state.remaining === state.total) ? 'Iniciar' : (state.remaining === state.total ? 'Iniciar foco' : 'Continuar');
    }
  }

  // titulo da aba (util quando minimizado)
  document.title = state.alarmPlaying
    ? `🔔 Alarme - ${state.phase}`
    : `${format(state.remaining)} - ${state.phase}`;
}

// =======================================================
//  Logica de fases
// =======================================================
function durationFor(phase) {
  if (phase === PHASE.FOCUS) return cfg.focus * 60;
  if (phase === PHASE.SHORT) return cfg.short * 60;
  return cfg.long * 60;
}

function setPhase(phase) {
  state.phase = phase;
  state.total = durationFor(phase);
  state.remaining = state.total;
  render();
}

function nextPhase() {
  if (state.phase === PHASE.FOCUS) {
    state.completedFocus++;
    // a cada N focos -> descanso longo
    if (state.completedFocus % cfg.cyclesUntilLong === 0) {
      setPhase(PHASE.LONG);
    } else {
      setPhase(PHASE.SHORT);
    }
  } else {
    // terminou um descanso -> volta ao foco
    setPhase(PHASE.FOCUS);
  }
}

function tick() {
  state.remaining--;
  if (state.remaining <= 0) {
    pause();
    nextPhase();
    state.alarmPlaying = true;
    playAlert();
  }
  render();
}

// =======================================================
//  Controles do timer
// =======================================================
function start() {
  if (state.running) return;
  state.running = true;
  state.intervalId = setInterval(tick, 1000);
  render();
}

function pause() {
  state.running = false;
  if (state.intervalId) clearInterval(state.intervalId);
  state.intervalId = null;
  render();
}

function toggle() {
  if (state.alarmPlaying) {
    stopAlert();
    return;
  }
  state.running ? pause() : start();
}

function reset() {
  stopAlert();
  pause();
  state.completedFocus = 0;
  setPhase(PHASE.FOCUS);
}

// =======================================================
//  Painel de configuracoes
// =======================================================
function openConfig() {
  el.cfgFocus.value = cfg.focus;
  el.cfgShort.value = cfg.short;
  el.cfgLong.value = cfg.long;
  el.cfgCycles.value = cfg.cyclesUntilLong;
  el.cfgVolume.value = cfg.volume;
  el.cfgTheme.value = cfg.theme;
  el.cfgAutostart.checked = cfg.autostart;
  el.panel.classList.add('open');
}

function closeConfig() {
  el.panel.classList.remove('open');
}

function saveFromPanel() {
  cfg.focus  = clamp(+el.cfgFocus.value, 1, 180);
  cfg.short  = clamp(+el.cfgShort.value, 1, 60);
  cfg.long   = clamp(+el.cfgLong.value, 1, 120);
  cfg.cyclesUntilLong = clamp(+el.cfgCycles.value, 1, 12);
  cfg.volume = clamp(+el.cfgVolume.value, 0, 1);
  cfg.theme  = el.cfgTheme.value;
  cfg.autostart = el.cfgAutostart.checked;

  saveConfig();
  applyTheme(cfg.theme);

  // reinicia respeitando novos tempos (so se nao estiver rodando)
  if (!state.running) {
    reset();
  }
  closeConfig();
}

function clamp(v, min, max) {
  if (isNaN(v)) return min;
  return Math.max(min, Math.min(max, v));
}

// Troca o tema em tempo real ao mexer no select
el.cfgTheme.addEventListener('change', () => applyTheme(el.cfgTheme.value));

// =======================================================
//  Eventos
// =======================================================
el.startBtn.addEventListener('click', toggle);
el.resetBtn.addEventListener('click', reset);
el.configBtn.addEventListener('click', () =>
  el.panel.classList.contains('open') ? closeConfig() : openConfig()
);
el.saveBtn.addEventListener('click', saveFromPanel);
el.testSound.addEventListener('click', () => {
  cfg.volume = +el.cfgVolume.value; // usa o volume atual do slider
  playAlert();
});
el.stopSound.addEventListener('click', () => stopAlert());

// Botao "Voltar": fecha o painel de configuracoes
el.backBtn.addEventListener('click', () => closeConfig());

// =======================================================
//  Ponte com o host nativo (WebView2) - substitui o IPC do Electron
// =======================================================
function hostSend(msg) {
  if (window.chrome && window.chrome.webview) {
    window.chrome.webview.postMessage(msg);
  }
}
const widgetAPI = {
  minimize: () => hostSend('minimize'),
  close: () => hostSend('close'),
  toggleAlwaysOnTop: (flag) => hostSend(flag ? 'toggleTop:on' : 'toggleTop:off'),
};

// Botoes de janela (via WebView2 postMessage)
el.minBtn.addEventListener('click', () => widgetAPI.minimize());
el.closeBtn.addEventListener('click', () => widgetAPI.close());
// Mesmos controles dentro do painel de configuracoes
el.minBtn2.addEventListener('click', () => widgetAPI.minimize());
el.closeBtn2.addEventListener('click', () => widgetAPI.close());

// Janela sempre no topo por padrao
widgetAPI.toggleAlwaysOnTop(true);

// Arrastar a janela ao segurar na barra superior (drag zone)
const dragZone = document.getElementById('dragZone');
if (dragZone) {
  dragZone.addEventListener('mousedown', (e) => {
    if (e.button === 0) hostSend('drag');
  });
}

// =======================================================
//  Redimensionamento via bordas e cantos
// =======================================================
document.querySelectorAll('.resize-handle').forEach(handle => {
  handle.addEventListener('mousedown', (e) => {
    if (e.button === 0) {
      e.preventDefault();
      const dir = handle.dataset.dir;
      if (dir) hostSend(`resize:${dir}`);
    }
  });
});

// =======================================================
//  Inicializacao
// =======================================================
applyTheme(cfg.theme);
setPhase(PHASE.FOCUS);
render();
