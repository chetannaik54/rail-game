// Renders exported geometry with a port of the Unity shader (RailSurface / RailLighting / RailSky).
// Usage: node preview.mjs dataDir shots.json   (needs playwright and three; for development only)
import http from 'http'; import fs from 'fs'; import path from 'path'; import { createRequire } from 'module';
const require = createRequire(process.cwd() + '/');
const { chromium } = require('playwright');
const [dir, shotsFile] = process.argv.slice(2);
const three = path.dirname(require.resolve('three'));
const root = path.dirname(new URL(import.meta.url).pathname);
const server = http.createServer((q, r) => {
  const u = decodeURIComponent(q.url.split('?')[0]);
  const f = u === '/' ? path.join(root, 'preview.html') : u.startsWith('/three/') ? path.join(three, u.slice(7)) : u.startsWith('/Shaders/') ? path.join(root, '../../Assets/RailGame/Resources', u) : path.join(dir, u);
  if (!fs.existsSync(f)) { r.writeHead(404); return r.end(); }
  r.writeHead(200, { 'content-type': f.endsWith('.html') ? 'text/html' : f.endsWith('js') ? 'text/javascript' : 'application/octet-stream' });
  fs.createReadStream(f).pipe(r);
}).listen(0);
await new Promise(r => server.once('listening', r));
const b = await chromium.launch({ executablePath: process.env.CHROME || undefined, args: ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'] });
const p = await b.newPage({ viewport: { width: 1280, height: 720 } });
p.on('console', m => console.log('page:', m.text())); p.on('pageerror', e => console.log('ERR', e.message));
await p.goto(`http://127.0.0.1:${server.address().port}/`);
await p.waitForFunction('window.ready');
for (const s of JSON.parse(fs.readFileSync(shotsFile, 'utf8'))) {
  const url = await p.evaluate(s => window.shot(s), s);
  fs.writeFileSync(s.out, Buffer.from(url.split(',')[1], 'base64'));
  console.log(s.out);
}
await b.close(); server.close();
