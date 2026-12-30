// Puts the calculator on pages of other sites, the way docs/embed.md says, and uses it there. The calculator, the site around
// it and a third one that has no business there are three origins.
//
//   node scripts/site-embed.mjs http://127.0.0.1:8788/ <directory where playwright-core is installed> http://localhost:5204/
//
// Run by scripts/site-smoke.mjs, which starts that server and, at the last address, samples/react. Needs Chrome: CHROME=/path/to/chrome. To watch it: HEADED=1. For
// screenshots: SHOTS=<directory>.

import { readFileSync } from 'node:fs';
import { createServer } from 'node:http';
import { createRequire } from 'node:module';
import { join } from 'node:path';
import { pathToFileURL } from 'node:url';

const [server, modules, react] = process.argv.slice(2);
const { chromium } = createRequire(join(modules, 'here'))('playwright-core');

const calculator = new URL(server).origin;
const [blog, stranger] = ['http://localhost:8789', 'http://127.0.0.1:8790'];
const v1 = `${calculator}/npk/embed/v1/`;
const real = 'https://lab.mixsystems.net/npk/embed/v1/';

const expect = (truth, what) => { if (!truth) throw new Error(what); };
const same = (actual, expected, what) => {
  const [a, b] = [actual, expected].map(value => JSON.stringify(value));
  if (a !== b) throw new Error(`${what}: ${a} instead of ${b}`);
};
const until = async (what, check) => {
  for (let i = 0; i < 240; i++) {
    const found = await check();
    if (found) return found;
    await new Promise(resolve => setTimeout(resolve, 250));
  }
  throw new Error(`waited a minute for ${what}`);
};

// ---------------------------------------------------------------- the other sites

const shop = JSON.parse(readFileSync(join(import.meta.dirname, 'site-react', 'shop.json'), 'utf8'));

// Remembers what it is told and by whom, as the page of docs/embed.md does.
const page = (body, lang = 'en') => `<!DOCTYPE html>
<html lang="${lang}"><meta charset="utf-8"><meta name="viewport" content="width=device-width"><link rel="icon" href="data:,"><title>A blog</title>
<style>body { max-width: 760px; margin: 0 auto; padding: 12px; font: 18px/1.6 Georgia, serif } button, table { border: 5px dotted red }</style>
<script>const told = []; addEventListener('message', ({ origin, data }) => told.push({ origin, ...data }));</script>
<h1>What the basil gets in winter</h1>${body}<p>The rest of the page.</p></html>`;
const script = `<script src="${v1}embed.js" async></script>`;

const pages = {
  // Two calculators and the script twice, which is what two blocks of a content management system make.
  '/two': page(`<div id="one" data-npktools data-theme="dark"></div>${script}
    <div id="two" data-npktools data-lang="tr" data-target="N=150 P=30 K=120 Ca=160 Mg=30 L=50" data-catalog="/shop.json"></div>${script}`, 'de-AT'),
  '/shop.json': JSON.stringify(shop),
  '/bad.json': JSON.stringify({ ...shop, items: [{ id: 'bad', name: 'Bad', kind: 'solid', label: [{ nutrient: 'Ca', as: 'element', percent: 190 }] }] }),
  '/bad': page(`<div data-npktools data-catalog="/bad.json" data-target="nonsense"></div>${script}`),
  '/missing': page(`<div data-npktools data-catalog="/no-such-file.json"></div>${script}`),
  '/unknown': page(`<div data-npktools data-lang="fr" data-theme="pink"></div>${script}`),

  // Without embed.js, as the component for React does it.
  '/frame': page(`<iframe id="frame" src="${v1}" style="width: 100%; height: 600px"></iframe>`),

  // The scripts of a page put into one file, as some plugins do, and into a module.
  '/packed.js': readFileSync(join(import.meta.dirname, '..', 'web/SYT.NPKTools.Calculator/wwwroot/embed/v1/embed.js'), 'utf8'),
  '/packed': page('<div data-npktools></div><script src="/packed.js"></script>'),
  '/module': page('<div data-npktools></div><script type="module" src="/packed.js"></script>'),
  '/strange': '<!DOCTYPE html><title>A stranger</title>',
};

const serve = address => {
  const { hostname, port } = new URL(address);
  const kinds = { json: 'application/json', js: 'text/javascript' };
  return new Promise(resolve => {
    const site = createServer(({ url }, response) => {
      const found = pages[url.split('?')[0]];
      response.writeHead(found ? 200 : 404, { 'Content-Type': `${kinds[url.split('.')[1]] ?? 'text/html'}; charset=utf-8` });
      response.end(found);
    }).listen(Number(port), hostname, () => resolve(site));
  });
};

// ---------------------------------------------------------------- in Chrome

const sites = [await serve(blog), await serve(stranger)];
const browser = await chromium.launch({
  ...(process.env.CHROME ? { executablePath: process.env.CHROME } : { channel: 'chrome' }),
  headless: !process.env.HEADED,
  slowMo: process.env.HEADED ? 250 : 0,
  args: ['--no-sandbox'],
});

// Every page starts in a browser of its own, with nothing kept from the one before.
const open = async (path, { asked = [], prepare, waitUntil, ...options } = {}) => {
  const context = await browser.newContext({ viewport: { width: 1000, height: 900 }, ...options });
  await prepare?.(context);
  const tab = await context.newPage();
  const errors = [];
  tab.on('request', request => asked.push(request.url()));
  // To send a message to a frame that has something else in it is only a warning.
  tab.on('console', message => { if (message.type() === 'error' || message.text().includes('postMessage')) errors.push(`${message.text()} ${message.location().url}`); });
  tab.on('pageerror', error => errors.push(error.message));
  await tab.goto(new URL(path, blog).href, { waitUntil });
  return { context, tab, errors, asked };
};
// The samples have the real address in them. What is there comes from the server here.
const home = context => context.route(`${new URL(real).origin}/**`, async route => {
  const { pathname, search } = new URL(route.request().url());
  await route.fulfill({ response: await route.fetch({ url: calculator + pathname + search }) });
});
const inside = async (tab, selector = 'iframe') => {
  const frame = await until(`the frame of ${selector}`, async () => {
    const found = await (await tab.$(selector))?.contentFrame();
    return [v1, real].some(address => found?.url().startsWith(address)) && found;
  });
  await frame.waitForLoadState();
  return frame;
};
const shot = async (tab, name) => {
  if (!process.env.SHOTS) return;

  // As high as the page: Chrome draws no more of a frame from another site than the window shows.
  const { width, height } = tab.viewportSize();
  await tab.setViewportSize({ width, height: await tab.evaluate(() => document.documentElement.scrollHeight) });
  await tab.waitForTimeout(300);
  await tab.screenshot({ path: join(process.env.SHOTS, `${name}.png`) });
  await tab.setViewportSize({ width, height });
};
// Everything there is to weigh, what it gives, the bottles and the EC. The concentrate is in the calculator alone.
const rows = frame => frame.$$eval('.npk-weigh tbody tr, .npk-result tbody tr, .npk-stock tbody tr, .npk-facts > div',
  found => found.map(row => [...row.children].map(cell => cell.textContent.trim().replace(/\s+/g, ' ')).join(' | ')));
const live = frame => frame.waitForSelector('.npk fieldset:not([disabled]) .npk-recipe', { timeout: 60000 });
const title = frame => frame.$eval('.npk-recipe h2', heading => heading.textContent);
const offered = frame => frame.$$eval('.npk-salt-row > span:not(.npk-formula)', found => found.map(row => row.textContent));
const fits = (tab, selector = 'iframe') => until(`${selector} to be as high as what is in it`, async () => {
  const [box, content] = [await (await tab.$(selector)).boundingBox(), await inside(tab, selector)];
  return box.height === await content.evaluate(() => Math.ceil(document.documentElement.getBoundingClientRect().height));
});
const recipes = tab => tab.evaluate(() => told.filter(message => message.type === 'npktools:recipe'));

const check = async (what, body) => { await body(); console.log(`ok: ${what}`); };

try {
  await check('two calculators on a page, each with its own language, theme, target and fertilizers', async () => {
    // Slowly enough to see it load.
    const { context, tab, errors, asked } = await open('/two', {
      prepare: context => context.route('**/*.wasm', async route => {
        await new Promise(resolve => setTimeout(resolve, 200));
        await route.continue();
      }),
    });
    const one = await inside(tab, '#one iframe');
    same(await tab.$$eval('iframe', found => found.length), 2, 'frames');

    // Before anybody asks for the calculator.
    same(await one.evaluate(() => [document.documentElement.lang, getComputedStyle(document.body).backgroundColor]),
      ['de', 'rgb(14, 16, 23)'], 'the language of the page and the theme it asked for');
    const example = await rows(one);
    expect(example.length > 20, 'no recipe in the page');
    await fits(tab, '#one iframe');
    await shot(tab, 'example');
    expect(!asked.some(url => url.includes('_framework')), `loads .NET before anybody wants it: ${asked}`);

    await one.click('#start');
    expect(await one.isDisabled('#start') && await one.isVisible('#loading'), 'does not say that it is loading');
    await until('the bar to move', () => one.evaluate(() => {
      const [bar, whole] = ['::after', '::before'].map(part => parseFloat(getComputedStyle(document.getElementById('loading'), part).width));
      return bar > 0 && bar < whole;
    }));
    await shot(tab, 'loading');
    await live(one);

    same(await rows(one), example, 'the recipe in the page and the one of the calculator');
    same(await one.evaluate(() => document.activeElement.tagName), 'SELECT', 'what has the focus');
    await fits(tab, '#one iframe');
    await shot(tab, 'calculator');

    await one.fill('[id$="-liters"]', '37');
    await one.press('[id$="-liters"]', 'Tab');
    await until('another recipe', async () => await title(one) === 'Rezept für 37 L');
    const [first, last] = [(await recipes(tab))[0], (await recipes(tab)).at(-1)];
    same([first.origin, first.v, first.recipe.status, first.recipe.liters, last.recipe.liters],
      [calculator, 1, 'exact', 100, 37], 'the recipes the page is told');
    const nitrate = first.recipe.fertilizers.find(bag => bag.id === 'calcium-nitrate-greenhouse');
    expect(example.some(row => row.startsWith(nitrate.name) && row.includes(`${nitrate.grams.toFixed(1)} g`)),
      `another recipe than on the screen: ${JSON.stringify(nitrate)}`);
    same(first.recipe.elements.find(element => element.element === 'S').target, null, 'a target nobody set');

    const two = await inside(tab, '#two iframe');
    await two.click('#start');
    await live(two);
    same([await title(two), (await offered(two)).sort()], ['50 L için reçete', shop.items.map(item => item.name).sort()], 'the other one');
    same(await title(one), 'Rezept für 37 L', 'the first one, after the second');
    await fits(tab, '#two iframe');
    await shot(tab, 'two');

    // The page around has said nothing about storage to its visitors.
    same(await one.evaluate(() => [localStorage.length, document.cookie]), [0, ''], 'kept in the browser');
    same(errors, [], 'errors');
    await context.close();
  });

  await check('messages that are not from the frame, or make no sense, change nothing on the page', async () => {
    const { context, tab, errors } = await open('/two');
    const one = await inside(tab, '#one iframe');
    await fits(tab, '#one iframe');
    await fits(tab, '#two iframe');
    const heights = () => tab.$$eval('iframe[title=NPKTools]', found => found.map(frame => frame.style.height));
    const before = await heights();

    // Well-formed, but from the page itself and from a stranger in another frame.
    await tab.evaluate(async stranger => {
      const frame = document.createElement('iframe');
      frame.src = `${stranger}/strange`;
      await new Promise(resolve => { frame.onload = resolve; document.body.append(frame); });
      postMessage({ type: 'npktools:height', v: 1, px: 11 }, '*');
    }, stranger);
    const other = tab.frames().find(frame => frame.url().startsWith(stranger));
    await other.evaluate(() => parent.postMessage({ type: 'npktools:height', v: 1, px: 12 }, '*'));

    // From the right origin, but not from one of the two frames.
    await other.goto(`${v1}en/`);
    await other.evaluate(() => parent.postMessage({ type: 'npktools:height', v: 1, px: 13 }, '*'));

    // From the frame, and broken.
    await one.evaluate(() => {
      for (const message of [null, 'npktools:height', 7, [], {}, { type: 'npktools:height', px: 14 }, { type: 'npktools:height', v: 2, px: 14 },
        ...['14', null, undefined, NaN, Infinity, -14, 0, {}, [14]].map(px => ({ type: 'npktools:height', v: 1, px }))]) {
        parent.postMessage(message, '*');
      }
    });
    await until('all of them to arrive', () => tab.evaluate(() => told.length >= 16));
    await tab.waitForTimeout(500);
    same(await heights(), before, 'heights');

    // Without a limit a mistake of ours would make the page of somebody else endless.
    await one.evaluate(() => parent.postMessage({ type: 'npktools:height', v: 1, px: 1e9 }, '*'));
    await until('the limit', async () => (await heights())[0] === '20000px');
    same((await heights())[1], before[1], 'the height of the other frame');
    same(errors, [], 'errors');

    // From the frame, which is no longer ours.
    await tab.$eval('#one iframe', (frame, address) => { frame.src = address; }, `${stranger}/strange?gone`);
    const gone = await until('the frame to be elsewhere', () => tab.frames().find(frame => frame.url().endsWith('?gone')));
    await gone.waitForLoadState();
    await gone.evaluate(() => parent.postMessage({ type: 'npktools:height', v: 1, px: 15 }, '*'));
    await until('that one to arrive', () => tab.evaluate(() => told.some(message => message.px === 15)));
    same((await heights())[0], '20000px', 'after a message from another site in the same frame');
    await context.close();
  });

  await check('a frame without embed.js, and whom it listens to', async () => {
    const { context, tab, errors } = await open('/frame');
    const frame = await inside(tab);
    const state = () => frame.evaluate(() => [document.documentElement.lang, document.documentElement.style.colorScheme]);
    const say = messages => tab.evaluate(
      ([messages, origin]) => messages.forEach(message => frame.contentWindow.postMessage(message, origin)), [messages, calculator]);

    // A stranger beside it, who asks for the same as the page may.
    await tab.evaluate(async stranger => {
      const other = document.createElement('iframe');
      other.src = `${stranger}/strange`;
      await new Promise(resolve => { other.onload = resolve; document.body.append(other); });
    }, stranger);
    await tab.frames().find(other => other.url().startsWith(stranger)).evaluate(() =>
      parent.frames[0].postMessage({ type: 'npktools:init', v: 1, lang: 'ru', theme: 'dark' }, '*'));
    await say([null, 'npktools:init', {}, { type: 'npktools:init', lang: 'ru' }, { type: 'npktools:init', v: 2, lang: 'ru' },
      { type: 'npktools:init', v: 1, lang: { toString: 'ru' }, theme: 'dark' }, { type: 'npktools:init', v: 1, theme: 7, lang: 'ru' },
      { type: 'npktools:init', v: 1, catalog: 7, lang: 'ru' }, { type: 'npktools:init', v: 1, target: [], theme: 'dark' }]);
    await tab.waitForTimeout(500);
    same([await state(), await tab.evaluate(() => told.length)], [['en', ''], 0], 'after what nobody should listen to');

    await say([{ type: 'npktools:init', v: 1, lang: 'ru-RU', theme: 'dark' }]);
    await until('the page in Russian', async () => (await frame.evaluate(() => document.documentElement.lang).catch(() => '')) === 'ru');
    same(await state(), ['ru', 'dark'], 'on the way to the other language');
    await frame.click('#start');
    await live(frame);

    // Once it runs, another language is no reason to begin again, and the same question twice is none either.
    await frame.fill('[id$="-liters"]', '20');
    await frame.press('[id$="-liters"]', 'Tab');
    await until('another volume', async () => await title(frame) === 'Рецепт на 20 L');
    await say([1, 2].map(() => ({ type: 'npktools:init', v: 1, lang: 'es', theme: 'light', catalog: undefined })));
    await until('the calculator in Spanish', async () => await title(frame) === 'Receta para 20 L');
    same(await state(), ['es', 'light'], 'after the change');

    // As an object, which is what a page that imports the file has.
    await say([{ type: 'npktools:init', v: 1, lang: 'es', catalog: shop, target: 'N=150 P=30 K=120 Ca=160 Mg=30 L=10' }]);
    await until('the fertilizers of the shop', async () => (await offered(frame)).length === 3 && await title(frame) === 'Receta para 10 L');
    same(errors, [], 'errors');
    await context.close();
  });

  await check('a frame at the address without a language, which stays there', async () => {
    const init = { type: 'npktools:init', v: 1 };
    for (const asks of [[], [init], [{ ...init, lang: 'en' }], [{ ...init, lang: 'fr' }]]) {
      const { context, tab, errors } = await open('/frame');
      const frame = await inside(tab);
      await tab.evaluate(([asks, origin]) => asks.forEach(ask => frame.contentWindow.postMessage(ask, origin)), [asks, calculator]);
      if (asks.length) await until('an answer', () => tab.evaluate(() => told.length > 0));
      await frame.click('#start');
      await live(frame);
      same([frame.url(), await title(frame)], [v1, 'Recipe for 100 L'], `after ${JSON.stringify(asks)}`);
      same(errors, [], 'errors');
      await context.close();
    }
  });

  await check('a list or a target that cannot be used', async () => {
    for (const [path, reason] of [['/bad', 'number 1'], ['/missing', 'HTTP 404']]) {
      const { context, tab, errors } = await open(path);
      const frame = await inside(tab);
      await frame.click('#start');
      await live(frame);
      await until('the visitor to hear of it', () => frame.isVisible('text=This site has a list of fertilizers of its own'));
      same([(await offered(frame)).length, await title(frame)], [39, 'Recipe for 100 L'], 'what there is instead');
      expect(errors.some(error => error.includes('NPKTools') && error.includes(reason)), `the owner is not told why: ${errors}`);
      expect(path !== '/bad' || errors.some(error => error.includes('NPKTools: target')), `nor about the target: ${errors}`);
      await context.close();
    }
  });

  await check('a language it does not have, and a script that is not where it was', async () => {
    const { context, tab } = await open('/unknown');
    same(await (await inside(tab)).evaluate(() => [document.documentElement.lang, document.documentElement.style.colorScheme]), ['en', ''], 'instead');
    await context.close();

    for (const path of ['/packed', '/module']) {
      const other = await open(path, { prepare: context => context.route(`${real}**`, route => route.fulfill({ body: 'there' })) });
      await until(path, () => other.tab.$eval('iframe', (frame, real) => frame.src === `${real}en/#auto`, real));
      await other.context.close();
    }
  });

  await check('samples/html, opened from the disk', async () => {
    const { context, tab, errors } = await open(pathToFileURL(join(import.meta.dirname, '..', 'samples', 'html', 'index.html')).href, { prepare: home });
    const frame = await inside(tab);
    await fits(tab);
    await frame.click('#start');
    await live(frame);
    same(await title(frame), 'Recipe for 20 L', 'the target of the page');
    await fits(tab);
    await shot(tab, 'html');
    same(errors, [], 'errors');
    await context.close();
  });

  await check('samples/react: a component that is rendered on the server', async () => {
    const sent = await (await fetch(react)).text();
    expect(sent.includes(`<iframe src="${real}en/#auto"`), 'no frame in the page as sent');

    // The frame and the scripts of the page load side by side, and either can be first.
    const load = async held => {
      let release;
      const wait = new Promise(resolve => { release = resolve; });
      const page = await open(react, {
        prepare: async context => {
          await home(context);
          await context.route(held, async route => { await wait; await route.fallback(); });
          await context.addInitScript(() => {
            if (parent !== window) return;
            window.told = [];
            addEventListener('message', ({ data }) => window.told.push(data));
          });
        },
        waitUntil: 'commit',
      });
      return { ...page, release };
    };

    const slow = await load(`${real}en/`);
    await until('React', () => slow.tab.evaluate(() => Object.keys(document.querySelector('iframe') ?? {}).some(key => key.startsWith('__react'))));
    await slow.tab.waitForTimeout(500);
    slow.release();
    await inside(slow.tab);
    await fits(slow.tab);
    same(slow.errors, [], 'errors when the frame is last');
    await slow.context.close();

    const { context, tab, errors, asked, release } = await load('**/_next/static/**/*.js*');
    const frame = await inside(tab);
    same(await tab.evaluate(() => told.length), 0, 'what the page hears before it has asked');
    release();
    await fits(tab);
    expect(!asked.some(url => url.includes('_framework')), 'loads .NET before anybody wants it');

    // The target of the page, and the recipe back to it.
    await frame.click('#start');
    await live(frame);
    const list = () => tab.$$eval('main section > *', found => found.map(part => part.innerText.trim()));
    const weighed = async () => {
      const { liters, fertilizers } = (await recipes(tab)).at(-1).recipe;
      return [`To weigh for ${liters} L`, fertilizers.map(({ name, grams }) => `${name}: ${Number(grams.toPrecision(4))} g`).join('\n')];
    };
    same(await title(frame), 'Recipe for 50 L', 'the target of the page');
    await until('the recipe on the page', async () => (await list()).length > 0);
    same(await list(), await weighed(), 'the recipe on the page');
    expect((await list())[1].split('\n').length > 8, `too short a recipe: ${await list()}`);
    await fits(tab);
    await shot(tab, 'react');

    // Another language, and the visitor has lost nothing.
    await frame.fill('[id$="-liters"]', '37');
    await frame.press('[id$="-liters"]', 'Tab');
    await until('another recipe', async () => (await list())[0] === 'To weigh for 37 L');
    await tab.selectOption('select', 'de');
    await until('the calculator in German', async () => await title(frame).catch(() => '') === 'Rezept für 37 L');
    await fits(tab);

    // A recipe that is no longer one does not stay on the page.
    await frame.fill('[id$="-liters"]', '0');
    await frame.press('[id$="-liters"]', 'Tab');
    await until('the recipe to go from the page', async () => (await list()).length === 0);
    same((await recipes(tab)).at(-1).recipe, null, 'what the page is told');
    await fits(tab);

    // Nobody but the frame is listened to, and not even the frame when it makes no sense.
    await tab.evaluate(() => {
      window.heights = [];
      const frame = document.querySelector('iframe');
      new MutationObserver(() => window.heights.push(frame.style.height)).observe(frame, { attributes: true });
    });
    const recipe = { status: 'exact', worstDeviation: 0, liters: 7, fertilizers: [], elements: [], warnings: [] };
    await tab.evaluate(recipe => [{ type: 'npktools:height', px: 11 }, { type: 'npktools:recipe', recipe }]
      .forEach(message => postMessage({ v: 1, ...message }, '*')), recipe);
    await frame.evaluate(async recipe => {
      for (const message of [null, 'npktools:height', { type: 'npktools:height', px: 12 }, { type: 'npktools:recipe', v: 2, recipe },
        ...['13', null, undefined, NaN, Infinity, -13, 0].map(px => ({ type: 'npktools:height', v: 1, px }))]) {
        parent.postMessage(message, '*');

        // One at a time, or React draws only what the last of them comes to.
        await new Promise(resolve => setTimeout(resolve, 50));
      }
    }, recipe);
    await tab.waitForTimeout(500);
    same([await tab.evaluate(() => window.heights), await list()], [[], []], 'after messages to ignore');
    await frame.evaluate(() => parent.postMessage({ type: 'npktools:height', v: 1, px: 1e9 }, '*'));
    await until('the limit', () => tab.evaluate(() => window.heights.includes('20000px')));
    same(errors, [], 'errors');
    await context.close();
  });

  await check('two components on a page, each with its own language, theme, fertilizers and recipe', async () => {
    const address = new URL('two', react).href;
    const sent = await (await fetch(address)).text();
    same([...sent.matchAll(/<iframe src="([^"]*)"/g)].map(([, src]) => src), [`${real}de/#auto`, `${real}en/#dark`], 'the frames in the page as sent');

    const { context, tab, errors } = await open(address, { prepare: home });
    const [one, two] = [await inside(tab, '#one iframe'), await inside(tab, '#two iframe')];
    for (const frame of [one, two]) {
      await frame.click('#start');
      await live(frame);
    }
    same([await title(one), await title(two)], ['Rezept für 100 L', 'Recipe for 50 L'], 'the languages and the targets');
    same([(await offered(one)).length, (await offered(two)).sort()], [39, shop.items.map(item => item.name).sort()], 'the fertilizers');

    const background = frame => frame.evaluate(() => getComputedStyle(document.body).backgroundColor);
    same([await background(one), await background(two)], ['rgb(255, 255, 255)', 'rgb(14, 16, 23)'], 'the themes');

    // Not with the mouse: the page scrolls up for that, and Chrome gives the click to the frame that was there a moment before.
    await tab.$eval('button', button => button.click());
    await until('the light theme', async () => await background(two) === 'rgb(255, 255, 255)');

    // What one of them says is not taken for the other.
    const told = () => tab.$$eval('output', found => found.map(output => output.textContent));
    await until('both recipes', async () => (await told()).every(Boolean));
    same(await told(), ['100', '50'], 'the recipes on the page');
    await one.fill('[id$="-liters"]', '37');
    await one.press('[id$="-liters"]', 'Tab');
    await until('another recipe', async () => (await told()).includes('37'));
    same(await told(), ['37', '50'], 'the recipes after one of them has changed');
    await fits(tab, '#one iframe');
    await fits(tab, '#two iframe');
    await shot(tab, 'react-two');
    same(errors, [], 'errors');
    await context.close();
  });

  await check('.NET that does not arrive', async () => {
    for (const file of ['**/blazor.webassembly.*.js', '**/dotnet.native.*.wasm']) {
      const { context, tab } = await open('/two');
      await context.route(file, route => route.abort());
      const frame = await inside(tab, '#one iframe');
      await frame.click('#start');
      await frame.waitForSelector('#blazor-error-ui .reload', { state: 'visible', timeout: 60000 });
      expect((await rows(frame)).length > 20 && !await frame.isVisible('#loading'), `${file}: what is left`);
      await fits(tab, '#one iframe');
      await shot(tab, 'failed');

      await context.unroute(file);
      await frame.click('#blazor-error-ui .reload');
      await until('the example', () => frame.isEnabled('#start', { timeout: 1000 }).catch(() => false));
      await frame.click('#start');
      await live(frame);
      await fits(tab, '#one iframe');
      await context.close();
    }
  });
} finally {
  await browser.close();
  sites.forEach(site => site.close());
}
