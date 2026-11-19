// Drives headless Edge through the DevTools Protocol: real login form, panel pages, screenshots.
import { spawn } from 'node:child_process';
import { writeFileSync, mkdtempSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { deflateSync, crc32 } from 'node:zlib';

const OUT = process.argv[2];

/** Small valid PNG (striped page) used as a scanned document. */
function pngFile(path) {
  const w = 300, h = 200;
  const rows = Buffer.concat(Array.from({ length: h }, (_, y) => Buffer.concat([Buffer.from([0]), Buffer.alloc(w * 3, (y >> 4) % 2 ? 230 : 250)])));
  const chunk = (type, data) => {
    const len = Buffer.alloc(4); len.writeUInt32BE(data.length);
    const crc = Buffer.alloc(4); crc.writeUInt32BE(crc32(Buffer.concat([Buffer.from(type), data])) >>> 0);
    return Buffer.concat([len, Buffer.from(type), data, crc]);
  };
  const ihdr = Buffer.alloc(13); ihdr.writeUInt32BE(w, 0); ihdr.writeUInt32BE(h, 4); ihdr.set([8, 2, 0, 0, 0], 8);
  writeFileSync(path, Buffer.concat([Buffer.from([0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a]), chunk('IHDR', ihdr), chunk('IDAT', deflateSync(rows)), chunk('IEND', Buffer.alloc(0))]));
  return path;
}
const EDGE = 'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe';
const WEB = 'http://localhost:4200';
const API = 'http://localhost:5160/api';
const sleep = (ms) => new Promise((r) => setTimeout(r, ms));

const profile = mkdtempSync(join(tmpdir(), 'edge-e2e-'));
const edge = spawn(EDGE, ['--headless=new', '--disable-gpu', '--remote-debugging-port=9333', `--user-data-dir=${profile}`, '--window-size=1280,1000', 'about:blank']);

let ws, id = 0;
const pending = new Map();
const events = [];
function send(method, params = {}) {
  return new Promise((resolve, reject) => {
    const msgId = ++id;
    pending.set(msgId, { resolve, reject });
    ws.send(JSON.stringify({ id: msgId, method, params }));
  });
}
async function evaluate(expr) {
  const r = await send('Runtime.evaluate', { expression: expr, awaitPromise: true, returnByValue: true });
  if (r.exceptionDetails) throw new Error(JSON.stringify(r.exceptionDetails).slice(0, 300));
  return r.result.value;
}
async function go(url, wait = 2500) {
  await send('Page.navigate', { url });
  await sleep(wait);
}
async function shot(name) {
  const r = await send('Page.captureScreenshot', { format: 'png' });
  writeFileSync(join(OUT, name), Buffer.from(r.data, 'base64'));
}
const text = () => evaluate('document.querySelector("main").innerText');
let failures = 0;
function check(name, ok, extra = '') {
  if (!ok) failures++;
  console.log(`${ok ? 'OK   ' : 'FALLA'} ${name}${ok ? '' : '  -> ' + String(extra).slice(0, 200)}`);
}

try {
  let version;
  for (let i = 0; i < 40 && !version; i++) {
    try { version = await (await fetch('http://127.0.0.1:9333/json/list')).json(); } catch { await sleep(250); }
  }
  const page = version.find((t) => t.type === 'page');
  ws = new WebSocket(page.webSocketDebuggerUrl);
  await new Promise((r) => (ws.onopen = r));
  ws.onmessage = (m) => {
    const d = JSON.parse(m.data);
    if (d.id && pending.has(d.id)) { pending.get(d.id).resolve(d.result ?? {}); pending.delete(d.id); }
    else if (d.method === 'Runtime.exceptionThrown' || (d.method === 'Runtime.consoleAPICalled' && d.params.type === 'error')) events.push(JSON.stringify(d.params).slice(0, 300));
  };
  await send('Page.enable');
  await send('Runtime.enable');

  // Unauthenticated access to the panel goes to login
  await go(`${WEB}/panel/propiedades`);
  check('sin sesion -> /ingresar', (await evaluate('location.pathname')) === '/ingresar');

  // Register through the real form
  const s = String(Date.now()).slice(-6);
  await go(`${WEB}/registro`);
  await evaluate(`(() => {
    const set = (n, v) => { const el = document.querySelector('[formcontrolname="' + n + '"]'); el.value = v; el.dispatchEvent(new Event('input', { bubbles: true })); };
    set('nombre', 'Lucía'); set('apellido', 'Demo'); set('ci', '8${s}'); set('telefono', '7${s}2');
    set('email', 'lucia${s}@mail.com'); set('nombreUsuario', 'lucia${s}'); set('contrasena', 'ClaveSegura1');
    const c = document.querySelector('[formcontrolname="aceptaTerminos"]'); c.click();
    document.querySelector('form button[type=submit]').click();
  })()`);
  await sleep(3000);
  check('registro -> /panel', (await evaluate('location.pathname')) === '/panel', await evaluate('location.href'));
  const dash = await text();
  check('resumen muestra cuenta en revision y plan Particular', dash.includes('Cuenta en revisión') && dash.includes('Particular'), dash);
  check('anunciante ve su procedimiento de verificacion', dash.includes('Tu verificación') && dash.includes('Identidad') && dash.includes('Titularidad'), dash);
  await shot('panel-resumen.png');

  // Create a listing through the form
  await go(`${WEB}/panel/propiedades/nueva`);
  await evaluate(`(() => {
    const set = (n, v) => { const el = document.querySelector('[name="' + n + '"]'); el.value = v; el.dispatchEvent(new Event('input', { bubbles: true })); el.dispatchEvent(new Event('change', { bubbles: true })); };
    set('titulo', 'Departamento luminoso en Sirari'); set('precio', '120000'); set('area', '95'); set('hab', '2'); set('ban', '2');
    set('dir', 'Calle Los Pinos 45'); set('zona', 'Sirari'); set('desc', 'Vista al parque, cerca de colegios.');
  })()`);
  await sleep(1500);
  await evaluate(`(() => {
    const m = document.querySelector('app-location-picker .leaflet-container');
    const r = m.getBoundingClientRect();
    const o = { bubbles: true, clientX: r.left + r.width / 2, clientY: r.top + r.height / 2, button: 0 };
    m.dispatchEvent(new MouseEvent('mousedown', o)); m.dispatchEvent(new MouseEvent('mouseup', o)); m.dispatchEvent(new MouseEvent('click', o));
  })()`);
  await sleep(500);
  check('mapa del formulario marca ubicacion', (await text()).includes('Ubicación: -17.'), await text());
  await shot('panel-form.png');
  await evaluate(`document.querySelector('form button[type=submit]').click()`);
  await sleep(2500);
  const list = await text();
  check('anuncio creado aparece en Mis propiedades', list.includes('Departamento luminoso en Sirari'), list);

  // Upload a document of the property and open it in the watermark viewer
  await go(await evaluate(`[...document.querySelectorAll('a')].find((a) => a.textContent.trim() === 'Editar').href`), 3000);
  const { root } = await send('DOM.getDocument', { depth: -1 });
  const { nodeId } = await send('DOM.querySelector', { nodeId: root.nodeId, selector: 'app-listing-documents input[type=file]' });
  check('seccion de documentos en la edicion', !!nodeId);
  await send('DOM.setFileInputFiles', { nodeId, files: [pngFile(join(OUT, 'folio-prueba.png'))] });
  await sleep(2500);
  const docs = await evaluate('document.querySelector("app-listing-documents").innerText');
  check('documento subido queda en revision', docs.includes('folio-prueba.png') && docs.includes('En revisión'), docs);
  await evaluate(`[...document.querySelectorAll('app-listing-documents button')].find((b) => b.textContent.trim() === 'Ver').click()`);
  await sleep(2500);
  check('visor muestra la copia con marca', await evaluate('(() => { const i = document.querySelector("app-document-viewer img"); return !!i && i.naturalWidth > 0; })()'));
  await shot('documento-visor.png');
  await evaluate(`document.querySelector('app-document-viewer button').click()`);
  await shot('panel-propiedades.png');

  // Plan limit message from the API is shown in the form
  await go(`${WEB}/panel/propiedades/nueva`);
  await evaluate(`(() => {
    const set = (n, v) => { const el = document.querySelector('[name="' + n + '"]'); el.value = v; el.dispatchEvent(new Event('input', { bubbles: true })); };
    set('titulo', 'Segunda propiedad'); set('precio', '1000'); set('area', '50'); set('dir', 'X 1'); set('zona', 'Centro');
    document.querySelector('form button[type=submit]').click();
  })()`);
  await sleep(2000);
  check('limite del plan visible', (await text()).includes('permite 1 publicaciones'), await text());

  // Plan page
  await go(`${WEB}/panel/plan`);
  check('pagina de plan con planes pagos', (await text()).includes('Profesional'));
  await shot('panel-plan.png');

  // Advertiser cannot open admin pages (redirected to its home)
  await go(`${WEB}/panel/admin/pagos`);
  check('anunciante en admin -> /panel', (await evaluate('location.pathname')) === '/panel');

  // Public map renders on a property with coordinates
  const withCoords = (await (await fetch(`${API}/Publico/Propiedades?tamanio=48`)).json()).valor.elementos.find((p) => p.latitud);
  await go(`${WEB}/propiedad/${withCoords.id}`, 4000);
  check('mapa publico renderiza', await evaluate('!!document.querySelector("app-property-map .leaflet-tile-loaded, app-property-map .leaflet-container")'));
  await shot('publico-mapa.png');

  // Admin
  await go(`${WEB}/panel`);
  await evaluate(`document.querySelector('.logout').click()`);
  await sleep(1000);
  await go(`${WEB}/ingresar`);
  await evaluate(`(() => {
    const set = (n, v) => { const el = document.querySelector('[formcontrolname="' + n + '"]'); el.value = v; el.dispatchEvent(new Event('input', { bubbles: true })); };
    set('userName', 'admin'); set('password', 'Admin123!');
    document.querySelector('form button[type=submit]').click();
  })()`);
  await sleep(3000);
  check('admin -> resumen', (await evaluate('location.pathname')) === '/panel/admin', await evaluate('location.href'));
  check('resumen admin con metricas', (await text()).includes('Para atender'), await text());
  await shot('admin-resumen.png');
  await go(`${WEB}/panel/admin/documentos`);
  check('cola de documentos muestra el folio', (await text()).includes('Departamento luminoso en Sirari'), await text());
  await shot('admin-documentos.png');
  await go(`${WEB}/panel/admin/anunciantes`);
  check('listado de anunciantes', (await text()).includes('Lucía Demo'), await text());
  await shot('admin-anunciantes.png');
  await evaluate(`[...document.querySelectorAll('a')].find((a) => a.textContent.includes('Lucía Demo')).click()`);
  await sleep(2500);
  check('ficha del anunciante', (await text()).includes('Suspender cuenta'), await text());
  const ficha = await text();
  check('ficha abre en el procedimiento con 4 pasos', ['Identidad', 'Contacto', 'NIT', 'Titularidad', 'Historial'].every((t) => ficha.includes(t)), ficha);
  check('verificar cuenta deshabilitado si faltan pasos', await evaluate(`(() => { const b = [...document.querySelectorAll('button')].find((x) => x.textContent.trim() === 'Verificar cuenta'); return !!b && b.disabled; })()`));
  await shot('admin-ficha.png');
  await go(`${WEB}/panel/admin/verificaciones`);
  check('admin ve a Lucía pendiente', (await text()).includes('Lucía Demo'), await text());
  await shot('admin-verificaciones.png');
  await go(`${WEB}/panel/admin/pagos`);
  await shot('admin-pagos.png');

  // Mobile layout of the panel
  await send('Emulation.setDeviceMetricsOverride', { width: 390, height: 844, deviceScaleFactor: 2, mobile: true });
  await go(`${WEB}/panel/admin/anunciantes`);
  const overflow = await evaluate('[...document.querySelectorAll("body *")].some((e) => e.getBoundingClientRect().right > window.innerWidth + 1 && !e.closest(".table-wrap"))');
  check('sin scroll horizontal en movil', !overflow);
  await shot('admin-anunciantes-movil.png');

  check('sin errores en consola', events.length === 0, events.join(' | '));
} catch (e) {
  failures++;
  console.log('FALLA excepcion', e.message);
} finally {
  console.log(`\n${failures} fallos`);
  ws?.close();
  edge.kill();
  process.exit(0);
}
