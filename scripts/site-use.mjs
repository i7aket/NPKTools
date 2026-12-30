// Uses the site as somebody does who comes back to it: changes things, reloads the page and expects to find them as they
// were. Then has axe look for what keeps people out, WCAG 2.2 A and AA, in both themes on a phone and a desktop.
//
//   node scripts/site-use.mjs http://127.0.0.1:8788/ <directory where playwright-core and axe-core are installed>
//
// Run by scripts/site-smoke.mjs, which starts that server. Needs Chrome: CHROME=/path/to/chrome. To watch it: HEADED=1. For
// screenshots: SHOTS=<directory>.

import { readFileSync } from 'node:fs';
import { createRequire } from 'node:module';
import { join } from 'node:path';

const [server, modules] = process.argv.slice(2);
const load = createRequire(join(modules, 'here'));
const { chromium } = load('playwright-core');
const axe = readFileSync(load.resolve('axe-core/axe.min.js'), 'utf8');
const npk = new URL('npk/', server).href;
const [meter, acid, add] = ['.npk button:text-is("EC")', 'label:has-text("Neutralise the alkalinity") input', '.npk-fertilizers-head button >> nth=0'];

const expect = (truth, what) => { if (!truth) throw new Error(what); };
const check = async (what, body) => { await body(); console.log(`ok: ${what}`); };

const browser = await chromium.launch({
  ...(process.env.CHROME ? { executablePath: process.env.CHROME } : { channel: 'chrome' }),
  headless: !process.env.HEADED,
  slowMo: process.env.HEADED ? 250 : 0,
  args: ['--no-sandbox'],
});
const errors = [];
const start = async options => {
  const context = await browser.newContext({ locale: 'en-US', ...options });
  context.setDefaultTimeout(60000);
  context.on('console', message => { if (message.type() === 'error') errors.push(`${message.text()} ${message.location().url}`); });
  context.on('weberror', error => errors.push(error.error().message));
  return context;
};
const open = async (context, address) => {
  const tab = await context.newPage();
  await tab.goto(new URL(address, npk).href);
  await tab.waitForSelector('main .npk fieldset:not([disabled]), main .npk-fertilizer-list, main section, #start');
  return tab;
};

// ---------------------------------------------------------------- what a reload keeps

// Everything that can be set, what is weighed for it and the address, a line for each.
const state = tab => tab.evaluate(() => [
  ...[...document.querySelectorAll('select, .npk input:not([type=file])')].map(field =>
    `${field.labels?.[0]?.textContent.trim() || field.ariaLabel}: ${field.type === 'checkbox' ? field.checked : field.value}`),
  ...[...document.querySelectorAll('.npk [aria-pressed=true]')].map(button => `chosen: ${button.textContent.trim()}`),
  ...[...document.querySelectorAll('.npk-recipe h2, .npk-recipe tr, .npk-facts > div')].map(row => row.textContent.trim().replace(/\s+/g, ' ')),
  location.href,
]);
const differ = (a, b) => [...a.filter(line => !b.includes(line)).map(line => `- ${line}`), ...b.filter(line => !a.includes(line)).map(line => `+ ${line}`)];
const keeps = async (tab, expected, what) => {
  let found;
  for (let i = 0; i < 60; i++) {
    found = await state(tab);
    if (found.join('\n') === expected.join('\n')) return;
    await tab.waitForTimeout(250);
  }
  throw new Error(`${what}:\n${differ(expected, found).join('\n')}`);
};

try {
  await check('what somebody has changed is there after a reload, in a new tab, and from the address in another browser', async () => {
    const context = await start();
    const tab = await open(context, '');

    // Each has to show, or the comparison would be of two pages where nothing has happened.
    const change = async (what, act) => {
      const before = (await state(tab)).join('\n');
      await act();
      for (let i = 0; (await state(tab)).join('\n') === before; i++) {
        expect(i < 60, `${what}: nothing has changed`);
        await tab.waitForTimeout(250);
      }
    };
    const type = (id, value) => change(id, async () => {
      await tab.fill(`[id$="-${id}"]`, value);
      await tab.press(`[id$="-${id}"]`, 'Tab');
    });
    const choose = (id, value) => change(id, () => tab.selectOption(`[id$="-${id}"]`, value));

    await tab.waitForSelector('.npk-recipe');
    await type('liters', '37');
    await choose('scales', '1');
    await type('t-K', '190');
    await change('the water', () => tab.click(meter));
    await type('w-ec', '0.4');
    await change('the alkalinity', () => tab.check(acid));
    await choose('acid', 'Nitric60');
    await type('ph-target', '5.9');
    await change('a salt', () => tab.uncheck('.npk-salt-row:has-text("Boric") input'));
    await type('conc', '1.5');
    await change('the language', () => tab.selectOption('select.language', 'de'));
    const changed = await state(tab);
    expect(changed.includes('Rezept für 37 L'), `no recipe to compare:\n${changed.join('\n')}`);

    await tab.reload();
    await tab.waitForSelector('.npk-recipe');
    await keeps(tab, changed, 'after a reload');

    // With nothing in the address, so from what the browser keeps.
    await keeps(await open(context, ''), changed, 'in a new tab');

    // And the other way round. The language is the reader's own and not in the address.
    const other = await start({ locale: 'de-DE' });
    await keeps(await open(other, tab.url()), changed, 'from the address in another browser');
    await context.close();
    await other.close();
  });

  await check('a fertilizer somebody has typed in is there after a reload, and in the calculator', async () => {
    const context = await start();
    const tab = await open(context, 'fertilizers');
    await tab.click(add);
    await tab.fill('[id$="-f-name"]', 'My bag of nitrate');
    await tab.fill('[id$="-f-N-NO3"]', '13.7');
    await tab.fill('[id$="-f-K"]', '46.3');
    await tab.click('.npk-fertilizer-form [type=submit]');
    await tab.waitForSelector('.npk-fertilizer-list li:has-text("My bag of nitrate")');
    const saved = await tab.textContent('.npk-fertilizer-list li:has-text("My bag of nitrate")');

    await tab.reload();
    const bag = await tab.waitForSelector('.npk-fertilizer-list li:has-text("My bag of nitrate")');
    expect(await bag.textContent() === saved, `after a reload: ${await bag.textContent()} instead of ${saved}`);

    const calculator = await open(context, '');
    expect(await calculator.isChecked('.npk-salt-row:has-text("My bag of nitrate") input'), 'not offered in the calculator');
    await context.close();
  });

  // ---------------------------------------------------------------- who is kept out

  const pages = {
    calculator: ['', async tab => {
      await tab.waitForSelector('.npk-recipe');
      await tab.click(meter);
      await tab.check(acid);
      await tab.waitForSelector('[id$="-ph-target"]');
    }],

    // A target that these two salts cannot meet.
    'without a recipe': ['#v=3&t=N%3D150%20L%3D100&s=potassium-chloride&n=1', tab => tab.waitForSelector('[role=alert]')],
    fertilizers: ['fertilizers', async tab => {
      await tab.click(add);
      await tab.click('.npk-fertilizer-form [type=submit]');
      await tab.waitForSelector('.npk-fertilizer-form [aria-invalid=true]');
    }],
    legal: ['legal', () => {}],
    embed: ['embed/v1/en/', () => {}],
    'embed, started': ['embed/v1/en/', async tab => {
      await tab.click('#start');
      await tab.waitForSelector('.npk fieldset:not([disabled]) .npk-recipe');
    }],
  };
  const screens = { phone: { viewport: { width: 390, height: 844 }, isMobile: true, hasTouch: true }, desktop: { viewport: { width: 1440, height: 900 } } };

  await check('axe finds nothing', async () => {
    const problems = [];
    const looked = new Set();
    for (const colorScheme of ['light', 'dark']) {
      for (const [screen, options] of Object.entries(screens)) {
        const context = await start({ colorScheme, ...options });
        for (const [name, [address, prepare]] of Object.entries(pages)) {
          const tab = await open(context, address);
          await prepare(tab);

          // It cannot see into what is folded up.
          await tab.evaluate(() => document.querySelectorAll('details').forEach(details => { details.open = true; }));
          if (process.env.SHOTS) await tab.screenshot({ path: join(process.env.SHOTS, `${name}-${screen}-${colorScheme}.png`), fullPage: true });
          await tab.evaluate(axe);
          const { violations, passes } = await tab.evaluate(() => axe.run({
            runOnly: ['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa', 'wcag22aa'], rules: { 'target-size': { enabled: true } },
          }));
          passes.forEach(rule => looked.add(rule.id));
          for (const { id, nodes } of violations) {
            problems.push(...nodes.map(node => `${name}, ${screen}, ${colorScheme}: ${id}: ${node.target}: ${node.failureSummary}`));
          }
          await tab.close();
        }
        await context.close();
      }
    }

    // Or its silence would mean nothing.
    for (const rule of ['color-contrast', 'label', 'select-name', 'button-name', 'target-size']) expect(looked.has(rule), `axe did not look at ${rule}`);
    expect(problems.length === 0, problems.join('\n'));
  });

  expect(errors.length === 0, `errors:\n${errors.join('\n')}`);
} finally {
  await browser.close();
}
