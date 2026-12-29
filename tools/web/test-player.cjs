// Use a real loopback URL. WebKit can refuse blob: playback with mocked origins.
const fs = require('node:fs');
const path = require('node:path');
const http = require('node:http');

module.exports = async function servePlayer(t) {
  const root = path.resolve(__dirname, '../../docs');
  const types = {'.html':'text/html', '.css':'text/css', '.js':'text/javascript', '.svg':'image/svg+xml', '.woff2':'font/woff2', '.webp':'image/webp'};
  const server = http.createServer((req, res) => {
    const file = path.resolve(root, '.' + new URL(req.url, 'http://localhost').pathname);
    const type = types[path.extname(file)];
    if (!file.startsWith(root + path.sep) || !type || !fs.existsSync(file)) return res.writeHead(404).end();
    res.writeHead(200, {'Content-Type':type});
    fs.createReadStream(file).pipe(res);
  });
  await new Promise(resolve => server.listen(0, '127.0.0.1', resolve));
  t.after(() => server.close());
  return 'http://127.0.0.1:' + server.address().port + '/play.html';
};
