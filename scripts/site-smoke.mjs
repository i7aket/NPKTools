// Serves a built site as Cloudflare Pages would, with the rules of MIX Lab before its own, and checks its headers and its size,
// what a reload keeps, that axe finds nothing, the calculator on other people's pages, samples/react and samples/html among
// them, and what old links open.
//
//   node scripts/build-site.mjs site && node scripts/site-smoke.mjs site
//
// Needs Chrome. Where it goes by another name: CHROME=/path/to/chrome. To watch it: HEADED=1.

import { execFileSync, spawn } from 'node:child_process';
import { closeSync, cpSync, mkdirSync, mkdtempSync, openSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { basename, join } from 'node:path';

const site = process.argv[2];
if (!site) throw new Error('usage: site-smoke.mjs <directory of build-site.mjs>');

const [server, chrome, react] = ['http://127.0.0.1:8788/', 'http://127.0.0.1:9222/json', 'http://localhost:5204/'];
const wait = ms => new Promise(resolve => setTimeout(resolve, ms));
const answers = url => fetch(url).then(response => response.ok, () => false);
for (const url of [server + 'npk/', chrome, react]) {
  if (await answers(url)) throw new Error(`something else is at ${url}`);
}

const windows = process.platform === 'win32';
const root = mkdtempSync(join(tmpdir(), 'npk-smoke-'));
const log = join(root, 'log.txt');

// Each brings processes of its own, which outlive it unless they are stopped with it.
const started = [];
const start = (command, args, options) => {
  const output = openSync(log, 'a');
  started.push(spawn(command, args, { cwd: root, stdio: ['ignore', output, output], detached: !windows, ...options }));
  closeSync(output);
};
const stop = ({ pid }) => {
  try {
    if (windows) execFileSync('taskkill', ['/pid', pid, '/t', '/f'], { stdio: 'ignore' });
    else process.kill(-pid, 'SIGKILL');
  } catch {
    // It has stopped by itself.
  }
};

const check = (script, ...args) => execFileSync(process.execPath, [join(import.meta.dirname, script), ...args], { stdio: 'inherit' });

try {
  // What the lab does with the two parts. The rules are the ones https://lab.mixsystems.net sent on 30 December 2026.
  const lab = join(root, 'lab');
  mkdirSync(lab);
  cpSync(join(site, 'npk'), join(lab, 'npk'), { recursive: true });
  writeFileSync(join(lab, '404.html'), 'The page of the lab for an unknown address');
  writeFileSync(join(lab, '_headers'), `/*
  Content-Security-Policy: default-src 'none'; script-src 'self'; style-src 'self'; font-src 'self'; img-src 'self'; base-uri 'none'; form-action 'none'; frame-ancestors 'none'
  Strict-Transport-Security: max-age=31536000
  X-Content-Type-Options: nosniff
  X-Frame-Options: DENY
  Referrer-Policy: strict-origin-when-cross-origin
  Permissions-Policy: camera=(), microphone=(), geolocation=(), payment=(), usb=()
  Cross-Origin-Opener-Policy: same-origin${readFileSync(join(site, '_headers'), 'utf8')}`);

  // The server of Pages itself, so that its reading of the rules is the one tested.
  start('npx --yes wrangler@4.177.0 pages dev lab --ip 127.0.0.1 --port 8788', [], { shell: true });
  start(process.env.CHROME ?? 'google-chrome', [
    ...(process.env.HEADED ? [] : ['--headless=new']), '--no-sandbox', '--disable-gpu', '--no-first-run',
    '--remote-debugging-port=9222', `--user-data-dir=${join(root, 'chrome')}`, 'about:blank',
  ]);

  // The sample as somebody who has copied it builds it, from the versions in its lock file. The types are checked as well.
  const sample = { cwd: join(root, 'react'), shell: true, env: { ...process.env, NEXT_TELEMETRY_DISABLED: '1' } };
  cpSync(join(import.meta.dirname, '..', 'samples', 'react'), sample.cwd, {
    recursive: true, filter: file => !['node_modules', '.next'].includes(basename(file)),
  });
  cpSync(join(import.meta.dirname, 'site-react'), join(sample.cwd, 'app', 'two'), { recursive: true });
  execFileSync('npm ci --no-audit --no-fund && npm run build', { ...sample, stdio: 'inherit' });
  start('npm start', [], sample);

  for (let i = 0; !(await answers(server + 'npk/') && await answers(chrome) && await answers(react)); i++) {
    if (i === 120) throw new Error(`no server, no sample or no Chrome after two minutes:\n${readFileSync(log, 'utf8')}`);
    await wait(1000);
  }

  check('site-headers.mjs', server + 'npk/');

  // Two sites in one page are two processes of Chrome, and Playwright sees through both. It and axe are there for this run only.
  execFileSync('npm install --no-save --ignore-scripts --no-audit --no-fund playwright-core@1.66.1 axe-core@4.14.1', { cwd: root, shell: true, stdio: 'ignore' });
  check('site-use.mjs', server, root);
  check('site-embed.mjs', server, root, react);
  check('site-links.mjs', server);
} finally {
  started.forEach(stop);

  // Windows lets go of the files a moment after the processes. What is left after that is in the temporary directory.
  await wait(1000);
  try {
    rmSync(root, { recursive: true, force: true });
  } catch (error) {
    console.warn(`left behind: ${error.message}`);
  }
}
