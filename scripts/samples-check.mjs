// Uses the samples the way a visitor does: types a volume and waits for the recipe for it. That a page has a
// calculator on it proves little, because a prerendered one that never comes to life looks the same.
//
// Run by scripts/package-smoke.sh, which starts the three samples and a Chrome.

const [server, wasm, still] = [5201, 5202, 5203].map(port => `http://127.0.0.1:${port}/`);

const wait = ms => new Promise(r => setTimeout(r, ms));

const until = async (what, check) => {
  for (let i = 0; i < 120; i++) {
    const found = await check();
    if (found) return found;
    await wait(500);
  }
  throw new Error(`waited a minute for ${what}`);
};
const answer = url => until(url, () => fetch(url).then(r => r.ok && r, () => null));
const expect = (truth, what) => { if (!truth) throw new Error(what); };

// ---------------------------------------------------------------- as sent, before any script

const page = await (await answer(still)).text();
expect(page.includes('npk-weigh') && page.includes('<h2>Recipe for 100 L</h2>'), 'static: no recipe');
expect(!page.includes('<script'), 'static: there is a script on it');
const styles = page.match(/href="([^"]*npktools[^"]*\.css)"/)?.[1];
expect((await fetch(new URL(styles, still))).ok, 'static: no stylesheet');
console.log('ok: static');

const prerendered = await (await answer(server)).text();
expect(prerendered.includes('<h2>Recipe for 100 L</h2>'), 'server: no recipe while prerendered');
expect(/<fieldset disabled/.test(prerendered), 'server: the fields take what is typed before anybody listens');
expect(!prerendered.includes('@rendermode'), 'server: takes itself for a static page');
await answer(wasm);

// ---------------------------------------------------------------- in Chrome

const tabs = await (await answer('http://127.0.0.1:9222/json')).json();
const ws = new WebSocket(tabs.find(x => x.type === 'page').webSocketDebuggerUrl);
await new Promise(r => (ws.onopen = r));

let id = 0;
const pending = new Map();
const errors = [];
ws.onmessage = e => {
  const m = JSON.parse(e.data);
  if (pending.has(m.id)) { pending.get(m.id)(m.result); pending.delete(m.id); }
  if (m.method === 'Runtime.exceptionThrown') errors.push(m.params.exceptionDetails.text);
  if (m.method === 'Runtime.consoleAPICalled' && m.params.type === 'error') errors.push(m.params.args.map(a => a.value).join(' '));
};
const send = (method, params = {}) =>
  new Promise(res => { const n = ++id; pending.set(n, res); ws.send(JSON.stringify({ id: n, method, params })); });
const ev = async expression => (await send('Runtime.evaluate', { expression, returnByValue: true }))?.result?.value;

const title = `document.querySelector('.npk fieldset:not([disabled]) .npk-recipe h2')?.textContent`;

await send('Runtime.enable');
for (const [name, url] of [['server', server], ['wasm', wasm]]) {
  await send('Page.navigate', { url });
  await until(`${name} to become interactive`, async () => (await ev(title)) === 'Recipe for 100 L');
  expect(await ev(`getComputedStyle(document.querySelector('.npk-recipe')).borderTopWidth`) === '2px', `${name}: no styles`);

  await ev(`(() => {
    const litres = document.querySelector('[id$="-liters"]');
    litres.value = '37';
    litres.dispatchEvent(new Event('change', { bubbles: true }));
  })()`);
  await until(`${name} to work out another recipe`, async () => (await ev(title)) === 'Recipe for 37 L');
  expect(errors.length === 0, `${name}: ${errors.join('\n')}`);
  console.log(`ok: ${name}`);
}

// That one keeps its setup, which goes through the script of the package and through JSON in a trimmed application.
await send('Page.navigate', { url: 'about:blank' });
await send('Page.navigate', { url: wasm });
await until('wasm to remember the volume', async () => (await ev(title)) === 'Recipe for 37 L');
console.log('ok: wasm remembers');

ws.close();
