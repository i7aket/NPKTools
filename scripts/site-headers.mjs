// Asks a served site for its files and checks the headers they come with: what a browser may keep, what the page may do
// and that the runtime is compressed. And that there is not too much of it. The site can be a local one or the real one:
//
//   node scripts/site-headers.mjs https://lab.mixsystems.net/npk/

import { createHash } from 'node:crypto';
import { brotliCompressSync, constants } from 'node:zlib';

const site = process.argv[2];
if (!site?.endsWith('/npk/')) throw new Error('usage: site-headers.mjs <address that ends with /npk/>');

const problems = [];
const expect = (truth, what) => { if (!truth) problems.push(what); };

const get = async path => {
  const response = await fetch(new URL(path, site), { headers: { 'Accept-Encoding': 'br' }, redirect: 'manual' });
  const bytes = Buffer.from(await response.arrayBuffer());
  return { status: response.status, bytes, body: bytes.toString(), header: name => response.headers.get(name) ?? '' };
};

// ---------------------------------------------------------------- the pages

const first = await get('');
expect(first.status === 200, `the page: ${first.status}`);
expect(first.body.includes('<base href="/npk/" />'), 'the page: another base href');
expect(first.header('cache-control') === 'no-cache', `the page: Cache-Control: ${first.header('cache-control')}`);

const importMap = first.body.match(/<script type="importmap">([^<]+)<\/script>/)?.[1] ?? '';
const hash = createHash('sha256').update(importMap).digest('base64');
const policy = first.header('content-security-policy');
for (const part of [`'wasm-unsafe-eval'`, `'sha256-${hash}'`, `connect-src 'self'`, `frame-ancestors 'self'`]) {
  expect(policy.includes(part), `the page: no ${part} in its policy: ${policy}`);
}

// A comma is where the policy of the lab was joined to this one. Then both hold, and nothing runs.
expect(!policy.includes(','), 'the page: more than one policy');
expect(first.header('x-frame-options') === '', 'the page: X-Frame-Options forbids what the policy allows');

for (const page of ['fertilizers', 'legal']) {
  const other = await get(page);
  expect(other.status === 200 && other.body === first.body, `${page}: ${other.status}, or not the application`);
}

// The pages for frames on other sites. They come before anything else of the calculator, on a phone too, so they are small.
const languages = [...(await get('embed/v1/')).body.matchAll(/hreflang="(\w+)" href="embed/g)].map(match => match[1]);
expect(languages.length === 8, `embed: languages: ${languages}`);
for (const path of ['', ...languages.map(language => `${language}/`)].map(page => `embed/v1/${page}`)) {
  const { status, body, header } = await get(path);
  const [size, itsPolicy] = [Buffer.byteLength(body), header('content-security-policy')];
  expect(status === 200 && body.includes('npk-weigh'), `${path}: ${status}, or no recipe`);
  expect(size <= 30 * 1024, `${path}: ${size} bytes`);
  expect(!/(?:src|href)="[^"]*_framework/.test(body), `${path}: loads the runtime by itself`);
  expect(itsPolicy.includes(`'sha256-${hash}'`) && itsPolicy.includes(`connect-src 'self'`) && !itsPolicy.includes(','), `${path}: policy: ${itsPolicy}`);
  expect(!itsPolicy.includes('frame-ancestors') && header('x-frame-options') === '', `${path}: not for a frame on another site`);
  expect(header('cache-control') === 'no-cache', `${path}: Cache-Control: ${header('cache-control')}`);
}

const unknown = await get('no-such-page');
expect(unknown.status === 404 && unknown.body === first.body, `an unknown page: ${unknown.status}, or not the application`);

// ---------------------------------------------------------------- its files

// The start of the runtime is named in the page, and everything else in the start of the runtime.
const start = first.body.match(/_framework\/dotnet\.\w+\.js/)?.[0];
const runtime = new Set(first.body.match(/_framework\/[\w.]+\.js/g)?.filter(file => /\.[a-z0-9]{10}\.js$/.test(file)));
for (const file of (start ? (await get(start)).body : '').match(/[\w.]+\.[a-z0-9]{10}\.(?:wasm|js)/g) ?? []) {
  runtime.add(`_framework/${file}`);
}

expect([...runtime].filter(file => file.endsWith('.wasm')).length > 20, 'the runtime: its files are not where they were');

let size = 0;
for (const file of runtime) {
  const { status, bytes, header } = await get(file);
  size += brotliCompressSync(bytes, { params: { [constants.BROTLI_PARAM_QUALITY]: 4 } }).length;
  expect(status === 200, `${file}: ${status}`);
  expect(header('cache-control') === 'public, max-age=31536000, immutable', `${file}: Cache-Control: ${header('cache-control')}`);
  expect(header('content-encoding') === 'br', `${file}: Content-Encoding: ${header('content-encoding')}`);
  expect(!file.endsWith('.wasm') || header('content-type') === 'application/wasm', `${file}: ${header('content-type')}`);
}

// What everybody waits for, on a phone too. Compressed here, because Cloudflare does it better than its local server: this comes
// to what Cloudflare sends. The limit is a guideline of ours, a tenth above what there was when it was set.
expect(size <= 2.55e6, `the runtime: ${size} bytes to load. Was it built with the workload wasm-tools?`);

// These keep their names when they change.
for (const file of ['embed/v1/embed.js', 'embed/v1/frame.js', 'app.css', '_content/SYT.NPKTools.Blazor/npktools.css', '_content/SYT.NPKTools.Blazor/storage.js']) {
  const { status, header } = await get(file);
  expect(status === 200 && header('cache-control') === 'no-cache', `${file}: ${status}, Cache-Control: ${header('cache-control')}`);
}

// Kept for a year, a file that was missing for a minute would be missing for a year.
const missing = await get('_framework/missing.0123456789.wasm');
expect(missing.status === 404 && !missing.header('cache-control').includes('immutable'), 'a missing file: kept as if it were there');

if (problems.length > 0) {
  console.error(problems.join('\n'));
  process.exit(1);
}

console.log(`ok: ${site}, ${runtime.size} files of the runtime, ${(size / 1e6).toFixed(2)} MB`);
