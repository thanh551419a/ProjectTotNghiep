const http = require('http');
const fs = require('fs');
const path = require('path');
const os = require('os');

const root = path.resolve(__dirname, '..', '..');
const port = Number(process.env.PORT) || 8765;
const host = process.env.HOST || '0.0.0.0';
const mime = {
  '.html': 'text/html; charset=utf-8',
  '.css': 'text/css; charset=utf-8',
  '.js': 'text/javascript; charset=utf-8',
  '.json': 'application/json; charset=utf-8',
  '.png': 'image/png',
  '.jpg': 'image/jpeg',
  '.svg': 'image/svg+xml'
};

http.createServer((req, res) => {
  const u = new URL(req.url, `http://127.0.0.1:${port}`);
  if (u.pathname === '/' || u.pathname === '/draft/web' || u.pathname === '/draft/web/') {
    res.writeHead(302, {
      Location: '/draft/web/index.html' + (u.search || ''),
      'Cache-Control': 'no-store'
    });
    return res.end();
  }
  const rel = decodeURIComponent(u.pathname);
  const full = path.resolve(root, '.' + rel);
  if (!full.toLowerCase().startsWith(root.toLowerCase()) || !fs.existsSync(full) || fs.statSync(full).isDirectory()) {
    res.writeHead(404, { 'Content-Type': 'text/plain; charset=utf-8', 'Cache-Control': 'no-store' });
    return res.end('Not found');
  }
  res.writeHead(200, {
    'Content-Type': mime[path.extname(full).toLowerCase()] || 'application/octet-stream',
    'Cache-Control': 'no-store, no-cache, must-revalidate',
    'Pragma': 'no-cache',
    'Expires': '0'
  });
  fs.createReadStream(full).pipe(res);
}).listen(port, host, () => {
  console.log(`Night Ticket preview ready (Local): http://127.0.0.1:${port}/draft/web/index.html`);
  const nets = os.networkInterfaces();
  for (const [name, list] of Object.entries(nets)) {
    for (const net of list) {
      if (net.family === 'IPv4' && !net.internal) {
        console.log(`Night Ticket preview ready (${name} Wi-Fi/LAN): http://${net.address}:${port}`);
      }
    }
  }
});
