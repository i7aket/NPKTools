// Builds the site as it is published: <directory>/npk, to be served at /npk/, and <directory>/_headers for
// Cloudflare Pages. What becomes of the two is in docs/site.md.
//
//   node scripts/build-site.mjs <directory>

import { execFileSync } from 'node:child_process';
import { createHash } from 'node:crypto';
import { cpSync, mkdtempSync, readdirSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';

const out = process.argv[2];
if (!out) throw new Error('usage: build-site.mjs <directory>');

const web = join(import.meta.dirname, '..', 'web');
const app = join(web, 'SYT.NPKTools.Calculator');
const npk = join(out, 'npk');

// Into an empty directory, because dotnet publish leaves in place what an earlier one put there.
const published = mkdtempSync(join(tmpdir(), 'npk-site-'));
try {
  execFileSync('dotnet', ['publish', app, '-c', 'Release', '-o', published], { stdio: 'inherit' });
  rmSync(out, { recursive: true, force: true });

  // Cloudflare compresses by itself and has no use for the compressed copies.
  cpSync(join(published, 'wwwroot'), npk, { recursive: true, filter: file => !/\.(br|gz)$/.test(file) });
} finally {
  rmSync(published, { recursive: true, force: true });
}

const replace = (text, what, by) => {
  if (!text.includes(what)) throw new Error(`there is no ${what} to replace`);
  return text.replaceAll(what, by);
};

// Not committed with /npk/ in it, because `dotnet run` serves from the root. The line ends are what a browser makes of
// them before it takes the hash below.
const page = replace(
  readFileSync(join(npk, 'index.html'), 'utf8').replaceAll('\r\n', '\n'), '<base href="/" />', '<base href="/npk/" />');

// A static host has no routes. Each page of the application is a copy of the first, and so is what an unknown address
// gets, which is where the application says that there is no such page.
const pages = join(app, 'Pages');
const routes = readdirSync(pages).flatMap(file =>
  [...readFileSync(join(pages, file), 'utf8').matchAll(/^@page "\/(\w[\w-]*)"/gm)].map(match => match[1]));
for (const name of ['index', '404', ...routes.filter(route => route !== 'not-found')]) {
  writeFileSync(join(npk, `${name}.html`), page);
}

// The pages for frames on other sites, with a recipe in them that is worked out now.
execFileSync('dotnet', ['run', '-c', 'Release', join(import.meta.dirname, 'embed-pages.cs'), '--', npk], { stdio: 'inherit' });

// The one script that is written in the pages themselves, which the policy lets run only by its hash.
const importMap = page.match(/<script type="importmap">([^<]+)<\/script>/)[1];
const hash = createHash('sha256').update(importMap).digest('base64');
writeFileSync(
  join(out, '_headers'), replace(readFileSync(join(web, 'site', '_headers'), 'utf8'), '{importmap}', `sha256-${hash}`));
