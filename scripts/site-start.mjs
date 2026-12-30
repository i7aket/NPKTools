// Measures how long the calculator takes to start: from a press of the button in /npk/embed/v1/ to the recipe on the screen,
// with nothing kept from before. The figures in docs/site.md are from here.
//
//   node scripts/site-start.mjs https://lab.mixsystems.net/npk/ [how many starts, 5 unless given]
//
// It talks to a Chrome at port 9222 (scripts/README.md) and slows it down to the two phones that Chrome's DevTools
// calibrate for. On a phone that is plugged in, with USB debugging on and Chrome open, nothing is slowed down:
//
//   adb forward tcp:9222 localabstract:chrome_devtools_remote
//   node scripts/site-start.mjs https://lab.mixsystems.net/npk/ 5 phone

const [site, starts = '5', phone] = process.argv.slice(2);
if (!site?.endsWith('/npk/')) throw new Error('usage: site-start.mjs <address that ends with /npk/> [starts] [phone]');

// The scores and the networks are the ones of DevTools: CalibrationController.ts and NetworkManager.ts in
// github.com/ChromeDevTools/devtools-frontend. Chrome delays a whole request rather than each packet, which is why its delay is
// a multiple of the round trip it stands for.
const phones = { 'Pixel 5': 1000, 'Moto G Power 2022': 264 };
const bits = 1000 * 1000 / 8 * 0.9;
const networks = {
  'as it is': { latency: 0, downloadThroughput: -1, uploadThroughput: -1 },
  'Fast 4G': { latency: 60 * 2.75, downloadThroughput: 9 * bits, uploadThroughput: 1.5 * bits },
  'Slow 4G': { latency: 150 * 3.75, downloadThroughput: 1.6 * bits, uploadThroughput: 0.75 * bits },
};

// ---------------------------------------------------------------- Chrome

const tabs = await (await fetch('http://127.0.0.1:9222/json')).json();
const ws = new WebSocket(tabs.find(tab => tab.type === 'page').webSocketDebuggerUrl);
await new Promise((resolve, reject) => { ws.onopen = resolve; ws.onerror = () => reject(new Error('no Chrome at port 9222')); });

let id = 0;
let loaded = 0;
const pending = new Map();
ws.onmessage = event => {
  const { id: answered, method, params, result, error } = JSON.parse(event.data);
  if (method === 'Network.loadingFinished') loaded += params.encodedDataLength;
  if (!pending.has(answered)) return;
  const { resolve, reject } = pending.get(answered);
  pending.delete(answered);
  if (error) reject(new Error(error.message));
  else resolve(result);
};
const send = (method, params = {}) => new Promise((resolve, reject) => {
  pending.set(++id, { resolve, reject });
  ws.send(JSON.stringify({ id, method, params }));
});
const run = async (what, ...args) => {
  const { result, exceptionDetails } = await send('Runtime.evaluate', {
    expression: `(${what})(${args.map(arg => JSON.stringify(arg)).join()})`, returnByValue: true, awaitPromise: true,
  });
  if (exceptionDetails) throw new Error(exceptionDetails.exception?.description ?? exceptionDetails.text);
  return result.value;
};
const until = async (what, check) => {
  for (let i = 0; i < 600; i++) {
    if (await check().catch(() => false)) return;
    await new Promise(resolve => setTimeout(resolve, 100));
  }
  throw new Error(`waited a minute for ${what}`);
};
const go = async url => {
  await send('Page.navigate', { url });
  await until(url, () => run(url => location.href === url && document.readyState === 'complete', url));
};

// ---------------------------------------------------------------- how fast this processor is

// BenchmarkIndex of Lighthouse, as DevTools have it: how often a second a long text and a long list can be made.
const benchmark = () => run(() => {
  const often = work => {
    const start = Date.now();
    let times = 0;
    while (times % 10 !== 0 || Date.now() - start < 125) work(times++);
    return times / 10 / ((Date.now() - start) / 1000);
  };
  const lists = [0, 1].map(() => Array.from({ length: 100000 }, (_, i) => i));
  const text = often(() => {
    let made = '';
    for (let i = 0; i < 10000; i++) made += 'a';
    if (made.length === 1) throw new Error('never, but the loop has to be done');
  });
  const list = often(times => {
    const [from, to] = times % 2 === 0 ? lists : [lists[1], lists[0]];
    for (let i = 0; i < from.length; i++) to[i] = from[i];
  });
  return (text + list) / 2;
});
const score = async rate => {
  await send('Emulation.setCPUThrottlingRate', { rate });
  return benchmark();
};

// How many times slower it has to be to score like the phone, by halves.
const slowdown = async target => {
  let [low, high] = [1, await score(1) / target * 1.5];
  if (high < 1.5) throw new Error(`this computer is slower than the phone: ${Math.round(high * target / 1.5)} and ${target}`);
  for (let i = 0; i < 8; i++) {
    const middle = (low + high) / 2;
    if (await score(middle) < target) high = middle;
    else low = middle;
  }
  return Number(((low + high) / 2).toFixed(2));
};

// ---------------------------------------------------------------- a start

// All of it measured in the page, where nothing has to travel first. The recipe counts once it has been drawn.
const press = () => new Promise(done => {
  const ready = '.npk fieldset:not([disabled]) .npk-recipe';
  if (document.querySelector(ready)) throw new Error('it has started already');
  let pressed;
  const watcher = new MutationObserver(() => {
    if (!document.querySelector(ready)) return;
    watcher.disconnect();
    requestAnimationFrame(() => setTimeout(() => {
      const files = performance.getEntriesByType('resource').filter(file => file.name.includes('/_framework/'));
      done({ recipe: performance.now() - pressed, files: Math.max(...files.map(file => file.responseEnd)) - pressed });
    }));
  });
  watcher.observe(document.documentElement, { childList: true, subtree: true, attributes: true });
  pressed = performance.now();
  document.getElementById('start').click();
});

const measure = async (what, rate, network) => {
  const found = [];
  for (let i = 0; i < Number(starts); i++) {
    await send('Emulation.setCPUThrottlingRate', { rate: 1 });
    await send('Network.emulateNetworkConditions', { offline: false, ...networks['as it is'] });
    await go('about:blank');
    await send('Network.clearBrowserCache');
    await go(`${site}embed/v1/en/`);

    await send('Emulation.setCPUThrottlingRate', { rate });
    await send('Network.emulateNetworkConditions', { offline: false, ...network });
    loaded = 0;
    found.push({ ...await run(press), loaded });
  }

  const middle = key => found.map(start => start[key]).sort((a, b) => a - b)[Math.floor(found.length / 2)];
  const seconds = ms => (ms / 1000).toFixed(1);
  console.log(`${what}: ${seconds(middle('recipe'))} s (${found.map(start => seconds(start.recipe)).join(', ')}), `
    + `the last file after ${seconds(middle('files'))} s, ${(middle('loaded') / 1e6).toFixed(2)} MB`);
};

try {
  for (const domain of ['Page', 'Runtime', 'Network']) await send(`${domain}.enable`);
  await go('about:blank');
  await benchmark();
  if (phone) {
    console.log(`BenchmarkIndex ${Math.round(await benchmark())}`);
    await measure('this phone', 1, networks['as it is']);
  } else {
    await send('Emulation.setDeviceMetricsOverride', { width: 390, height: 844, deviceScaleFactor: 3, mobile: true });
    for (const [name, target] of Object.entries(phones)) {
      const rate = await slowdown(target);
      for (const [network, conditions] of Object.entries(networks)) await measure(`${name} (${rate}x slower), ${network}`, rate, conditions);
    }
  }
} finally {
  await send('Emulation.setCPUThrottlingRate', { rate: 1 });
  ws.close();
}
