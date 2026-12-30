// Opens links to the old address the way their owners will and looks at what they get at the new one. Both addresses are
// the real ones, but Chrome gets them from here: the old one from web/moved, the new one from a local server.
//
//   node scripts/site-links.mjs http://127.0.0.1:8788/
//
// Run by scripts/site-smoke.mjs, which starts that server and a Chrome.

import { mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';

const [oldHost, newHost] = ['https://i7aket.github.io', 'https://lab.mixsystems.net'];
const served = new URL(process.argv[2]).origin;
const movedPage = readFileSync(join(import.meta.dirname, '..', 'web', 'moved', 'index.html'));

const errors = [];
const wait = ms => new Promise(r => setTimeout(r, ms));
const until = async (what, check) => {
  for (let i = 0; i < 120; i++) {
    const found = await check();
    if (found) return found;
    await wait(500);
  }
  throw new Error([`waited a minute for ${what}`, ...errors].join('\n'));
};
const same = (actual, expected, what) => {
  const [a, b] = [actual, expected].map(value => JSON.stringify(value));
  if (a !== b) throw new Error(`${what}: ${a} instead of ${b}`);
};

// ---------------------------------------------------------------- Chrome

const tabs = await (await until('Chrome', () => fetch('http://127.0.0.1:9222/json').catch(() => null))).json();
const ws = new WebSocket(tabs.find(x => x.type === 'page').webSocketDebuggerUrl);
await new Promise(r => (ws.onopen = r));

let id = 0;
const pending = new Map();
const visited = [];
const send = (method, params = {}) =>
  new Promise(res => { const n = ++id; pending.set(n, res); ws.send(JSON.stringify({ id: n, method, params })); });

async function answer({ requestId, request, resourceType }) {
  const { origin, pathname, search } = new URL(request.url);
  if (resourceType === 'Document') visited.push(request.url + (request.urlFragment ?? ''));
  if (origin === oldHost) {
    const responseHeaders = [{ name: 'Content-Type', value: 'text/html; charset=utf-8' }];
    return send('Fetch.fulfillRequest', { requestId, responseCode: 200, responseHeaders, body: movedPage.toString('base64') });
  }

  if (origin !== newHost) {
    errors.push(`asked for ${request.url}`);
    return send('Fetch.failRequest', { requestId, errorReason: 'BlockedByClient' });
  }

  // Joined as text: to new URL(path, base) a path that starts with two slashes is another host.
  const response = await fetch(served + pathname + search, { redirect: 'manual' });
  const responseHeaders = [...response.headers].map(([name, value]) => ({ name, value }))
    .filter(({ name }) => !['content-encoding', 'content-length', 'transfer-encoding'].includes(name));
  const body = Buffer.from(await response.arrayBuffer()).toString('base64');
  return send('Fetch.fulfillRequest', { requestId, responseCode: response.status, responseHeaders, body });
}

ws.onmessage = e => {
  const { id: n, method, params, result } = JSON.parse(e.data);
  if (pending.has(n)) { pending.get(n)(result); pending.delete(n); }
  if (method === 'Fetch.requestPaused') answer(params).catch(error => errors.push(`${params.request.url}: ${error}`));
  if (method === 'Runtime.exceptionThrown') errors.push(params.exceptionDetails.text);

  // Whatever the policy blocks is told here.
  if (method === 'Log.entryAdded' && params.entry.level === 'error') errors.push(params.entry.text);
};

const ev = async expression =>
  (await send('Runtime.evaluate', { expression, returnByValue: true, awaitPromise: true }))?.result?.value;

// By way of an empty page, or an address that differs in the fragment alone would not be loaded.
const go = async url => {
  await send('Page.navigate', { url: 'about:blank' });
  visited.length = 0;
  await send('Page.navigate', { url });
};

// The calculator starts with a setup of its own, and writes the address anew once it has opened the one in the link.
const recipe = async link => {
  await until('a recipe', () => ev(`!!document.querySelector('.npk fieldset:not([disabled]) .npk-recipe')
    && location.hash.startsWith('#v=3&') && location.hash !== ${JSON.stringify(`#${link}`)}`));
  return ev(`[...document.querySelectorAll('.npk-recipe')[0].querySelectorAll('.npk-weigh tbody tr')]
    .map(row => row.cells[0].firstChild.data.trim() + ' ' + row.cells[1].textContent.trim())`);
};

for (const domain of ['Runtime', 'Log', 'Page', 'DOM']) await send(`${domain}.enable`);
await send('Fetch.enable', { patterns: [{ urlPattern: 'http*' }] });
await send('Browser.setDownloadBehavior', { behavior: 'deny' });

// ---------------------------------------------------------------- links with a recipe in them

const target = 't=N%3D150%20P%3D50%20K%3D210%20Ca%3D160%20Mg%3D50%20';
const own = 'v=3&t=N%3D150%20P%3D50%20K%3D210%20Ca%3D160%20Mg%3D50%20Fe%3D1.4%20Cu%3D0.05%20Mn%3D0.55%20Zn%3D0.33%20B%3D0.33'
  + '%20Mo%3D0.05%20L%3D100&s=boric-acid.copper-sulfate.magnesium-nitrate.magnesium-sulfate.manganese-sulfate'
  + '.monopotassium-phosphate.sodium-molybdate.zinc-sulfate&x=3&c=1&wm=Osmosis&wp=CalciumBicarbonateModerate&we=0'
  + '&wu=MilliSiemensPerCm&ap=5.8&aw=7.6&cs=Shop%20KNO3~KNO3~A~~316&cs=Calcinit~~A~Ca%3A19%3BNh4%3A1.1%3BNo3%3A14.4'
  + '&cs=Iron%20%257E11%25~~B~FeDtpa%3A11&cs=Unused%20KCl~KCl~B~&n=12';

// One link of each version there was, all three from the tests of the library, and the recipe each opened at the old
// address the day before the move.
const links = {
  [`v=1&${target}S%3D65%20L%3D100&n=34&x=0.1.2.3.4.5.7.8.9.10.11.12.13.14.15.17.18.19.20.21.22.25.26.27.28.29.30.31.32.33&c=1`]:
    [
      'Calcium Nitrate, Pure Tetrahydrate (11.9% N, 17% Ca) 90.5 g',
      'Magnesium Sulfate Heptahydrate (MGS) 50.7 g',
      'Potassium Dihydrogen Phosphate (MKP) 22.9 g',
      'Potassium Nitrate 35.1 g',
    ],
  [`v=2&${target}L%3D100&n=34&x=0.1.2.3.4.5.7.8.9.10.11.12.13.14.15.17.18.19.21.22.23.25.26.27.28.29.30.31.32&c=1&wm=Osmosis`
    + '&wp=CalciumBicarbonateModerate&we=0&wu=MilliSiemensPerCm&ap=5.8&aw=7.6']:
    [
      'Calcium Nitrate, Pure Tetrahydrate (11.9% N, 17% Ca) 83.9 g',
      'Magnesium Sulfate Heptahydrate (MGS) 50.7 g',
      'Phosphoric Acid 100% 15.8 g',
      'Potassium Nitrate 48.3 g',
    ],
  [own]:
    [
      'Magnesium Sulfate Heptahydrate (MGS) 50.7 g',
      'Potassium Dihydrogen Phosphate (MKP) 23.9 g',
      'Shop KNO3 31.8 g',
      'Calcinit 76.8 g',
      'Iron ~11% 1.27 g',
      'Trace element stock 100 mL',
    ],
};

for (const [link, expected] of Object.entries(links)) {
  await go(`${oldHost}/NPKTools/#${link}`);
  same(await recipe(link), expected, link.slice(0, 3));
  same(visited, [`${oldHost}/NPKTools/#${link}`, `${newHost}/npk/#${link}`], 'the way there');
  console.log(`ok: ${link.slice(0, 3)}`);
}

// Not only the first page, and not only a fragment.
await go(`${oldHost}/NPKTools/fertilizers?from=chat#top`);
await until('the page of fertilizers', () => ev(`!!document.querySelector('.npk-fertilizer-list li')`));
same(await ev('location.href'), `${newHost}/npk/fertilizers?from=chat#top`, 'the page of fertilizers');
console.log('ok: another page');

await go(`${newHost}/npk/legal`);
await until('the legal page', () => ev(`document.querySelectorAll('main section').length === 4`));
same(await ev(`[...document.querySelectorAll('footer a')].map(a => a.href)`),
  ['https://mixsystems.net/legal', 'https://mixsystems.net/privacy', `${newHost}/npk/legal`], 'the links in the footer');
console.log('ok: the legal page');

// ---------------------------------------------------------------- somebody who has saved something at the old address

const draft = JSON.stringify({
  target: 'N=150 K=210 L=50',
  salts: ['Potassium Nitrate', 'Shop nitrate'],
  customSalts: [{ name: 'Shop nitrate', formula: 'KNO3', tank: 1, percentages: {} }],
});
const list = JSON.stringify({
  schema: 'npktools-fertilizers',
  version: 1,
  items: [{ id: 'my-bag', name: 'My bag', kind: 'solid', label: [{ nutrient: 'N-NO3', as: 'element', percent: 14 }] }],
}, null, 2);

await go(`${newHost}/npk/`);
await recipe();
await ev(`localStorage.clear()`);

// Saving nothing first, or the page would be gone before there is something to find.
await send('Page.navigate', { url: 'about:blank' });
const { identifier } = await send('Page.addScriptToEvaluateOnNewDocument', {
  source: `if (location.origin === '${oldHost}') {
    localStorage.setItem('npktools.state.v1', ${JSON.stringify(draft)});
    localStorage.setItem('npktools.state.v1.fertilizers', ${JSON.stringify(list)});
    localStorage.setItem('npktools.language', 'de');
  }`,
});
await go(`${oldHost}/NPKTools/#${own}`);
await until('the page to offer the files', () => ev(`document.querySelectorAll('section:not([hidden]) a').length === 2`));
await send('Page.removeScriptToEvaluateOnNewDocument', { identifier });
same(await ev('document.documentElement.lang'), 'de', 'the language chosen in the calculator');
same(await ev(`document.getElementById('go').href`), `${newHost}/npk/#${own}`, 'the link onwards');

const files = await ev(`Promise.all([...document.querySelectorAll('section a')].map(a => fetch(a.href).then(r => r.text())))`);
same(files, [draft, list], 'the files');

await ev(`document.querySelectorAll('section a')[0].click()`);
same(await ev(`localStorage.getItem('npktools.moved')`), null, 'done after one file of two');
await ev(`document.querySelectorAll('section a')[1].click()`);
await go(`${oldHost}/NPKTools/`);
await until('the next visit to go straight on', () => ev(`location.origin === '${newHost}'`));
console.log('ok: what was saved');

// The files are only of use if the calculator takes them.
const directory = mkdtempSync(join(tmpdir(), 'npk-links-'));
try {
  const open = async (path, button, file, text) => {
    writeFileSync(join(directory, file), text);
    await go(`${newHost}/npk/${path}`);
    await until(`${button} on ${path || 'the first page'}`, () => ev(`(() => {
      const found = [...document.querySelectorAll('.npk fieldset:not([disabled]) button')].find(b => b.textContent.trim() === '${button}');
      found?.click();
      return !!found;
    })()`));
    await until('the field for a file', () => ev(`!!document.querySelector('input[type=file]')`));
    const { root } = await send('DOM.getDocument');
    const { nodeId } = await send('DOM.querySelector', { nodeId: root.nodeId, selector: 'input[type=file]' });
    await send('DOM.setFileInputFiles', { nodeId, files: [join(directory, file)] });
  };
  const mine = `(JSON.parse(localStorage.getItem('npktools.state.v1.fertilizers'))?.items ?? []).map(item => item.name).sort()`;

  await open('', 'Open', 'npktools-recipe.json', files[0]);
  await until('the recipe from the file', () => ev(`document.querySelector('.npk-recipe h2')?.textContent === 'Recipe for 50 L'`));
  await open('fertilizers', 'Open file', 'npktools-fertilizers.json', files[1]);
  await until('the list to be offered', () => ev(`!!document.querySelector('.npk-import button')`));
  await ev(`document.querySelector('.npk-import button').click()`);
  await until('both fertilizers', async () => (await ev(mine))?.join() === 'My bag,Shop nitrate');
  console.log('ok: the files open at the new address');
} finally {
  rmSync(directory, { recursive: true, force: true });
}

same(errors, [], 'errors');
// Not awaited: Chrome can be gone before it answers, and that ends the script as well.
send('Browser.close');
