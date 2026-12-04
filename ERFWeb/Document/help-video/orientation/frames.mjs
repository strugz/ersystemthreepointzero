// Screenshots the orientation slides frame by frame at 1920x1080 in a headless Chrome of its own.
// node frames.mjs <page.html> <jobs.json>   jobs: [{ id, beat, p, ending, out }] or [{ t, out }] for the opening
// (make_video.py writes both)
// Needs Node 22+ (built-in WebSocket). CHROME may point to chrome.exe or msedge.exe.
import { spawn } from 'node:child_process';
import { existsSync, mkdtempSync, readFileSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { pathToFileURL } from 'node:url';

const [pagePath, jobsPath] = process.argv.slice(2);
const jobs = JSON.parse(readFileSync(jobsPath, 'utf8'));
const chrome =
  process.env.CHROME ||
  ['C:/Program Files/Google/Chrome/Application/chrome.exe', 'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe'].find(existsSync);
const PORT = 9338;
const proc = spawn(chrome, [
  '--headless=new', `--remote-debugging-port=${PORT}`, '--remote-debugging-address=127.0.0.1',
  `--user-data-dir=${mkdtempSync(join(tmpdir(), 'ers-frames-'))}`, '--hide-scrollbars', '--no-first-run',
  '--force-device-scale-factor=1', '--window-size=1920,1080', 'about:blank',
], { stdio: 'ignore' });

let tabs = [];
for (let i = 0; i < 50 && !tabs.some((t) => t.type === 'page'); i++) {
  await new Promise((r) => setTimeout(r, 200));
  tabs = await fetch(`http://127.0.0.1:${PORT}/json`).then((r) => r.json()).catch(() => []);
}
const ws = new WebSocket(tabs.find((t) => t.type === 'page').webSocketDebuggerUrl);
await new Promise((r) => ws.addEventListener('open', r, { once: true }));
let id = 0;
const pending = new Map();
ws.addEventListener('message', (e) => {
  const m = JSON.parse(e.data);
  if (m.id && pending.has(m.id)) {
    pending.get(m.id)(m);
    pending.delete(m.id);
  }
});
const send = (method, params = {}) =>
  new Promise((resolve, reject) => {
    const n = ++id;
    pending.set(n, (m) => (m.error ? reject(new Error(m.error.message)) : resolve(m.result)));
    ws.send(JSON.stringify({ id: n, method, params }));
  });
const evaluate = async (expression) => {
  const r = await send('Runtime.evaluate', { expression, awaitPromise: true, returnByValue: true });
  if (r.exceptionDetails) throw new Error(r.exceptionDetails.exception?.description ?? 'eval failed');
  return r.result.value;
};

try {
  await send('Page.enable');
  await send('Emulation.setDeviceMetricsOverride', { width: 1920, height: 1080, deviceScaleFactor: 1, mobile: false });
  const loaded = new Promise((r) => ws.addEventListener('message', (e) => JSON.parse(e.data).method === 'Page.loadEventFired' && r()));
  await send('Page.navigate', { url: pathToFileURL(pagePath).href });
  await loaded;
  await evaluate('window.ready');
  let n = 0;
  for (const j of jobs) {
    const h = await evaluate(j.t !== undefined ? `intro(${j.t})` : `show(${JSON.stringify(j.id)}, ${j.beat}, ${j.p}, ${!!j.ending})`);
    if (h > 1080) console.warn(`${j.id}: content is ${h}px tall`);
    const shot = await send('Page.captureScreenshot', { format: 'jpeg', quality: 95, clip: { x: 0, y: 0, width: 1920, height: 1080, scale: 1 } });
    writeFileSync(j.out, Buffer.from(shot.data, 'base64'));
    if (++n % 100 === 0) console.log(`${n}/${jobs.length}`);
  }
} finally {
  ws.close();
  proc.kill();
}
