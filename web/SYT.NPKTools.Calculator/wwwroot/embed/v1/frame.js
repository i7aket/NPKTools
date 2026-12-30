// The page inside the frame. It talks to the page around it, and starts .NET when somebody asks for the calculator. The
// messages are in docs/embed.md: other people's pages send and read them, so in v1 they stay as they are.
//
// In the head and not deferred: the theme has to be right before anything is drawn.

(() => {
  'use strict';

  const root = document.documentElement;
  const around = window.parent;

  // Where the page around is from, once it has asked for something. It is told nothing before that.
  let origin;
  let wanted = {};
  let app;

  const tell = message => {
    // A page opened from a disk, and one in a sandbox, has an origin that cannot be written down.
    if (origin) around.postMessage({ v: 1, ...message }, origin === 'null' ? '*' : origin);
  };

  const dress = theme => {
    if (['auto', 'light', 'dark'].includes(theme)) root.style.colorScheme = theme === 'auto' ? '' : theme;
  };
  dress(location.hash.slice(1));

  const measure = () => tell({ type: 'npktools:height', px: Math.ceil(root.getBoundingClientRect().height) });
  new ResizeObserver(measure).observe(root);

  // ---------------------------------------------------------------- what the page around asks for

  const isText = value => value == null || typeof value === 'string';

  // The file, as text or as what JSON.parse makes of it. Checked where all such files are, in FertilizerCatalog.Read.
  const asFile = catalog => (isText(catalog) ? catalog ?? null : JSON.stringify(catalog));

  const pass = () => app?.invokeMethod('Init', wanted.lang ?? null, wanted.target ?? null, wanted.list ?? null);

  addEventListener('message', ({ source, origin: from, data }) => {
    if (around === window || source !== around || data?.type !== 'npktools:init' || data.v !== 1) return;

    const { lang, theme, target, catalog } = data;
    if (![lang, theme, target].every(isText) || !['string', 'object', 'undefined'].includes(typeof catalog)) return;

    origin = from;
    dress(theme);

    // One of the eight, or the language stays what it is.
    const tag = lang?.split('-')[0].toLowerCase();
    const page = [...document.querySelectorAll('link[hreflang]')].find(link => link.hreflang === tag);
    wanted = { lang: page && tag, target, list: asFile(catalog) };

    // The example is a page of its own in every language. The calculator speaks all of them.
    if (page && !app && tag !== root.lang) {
      location.replace(`${page.href}#${root.style.colorScheme || 'auto'}`);
      return;
    }

    if (page) root.lang = tag;
    pass();
    measure();
  });

  // ---------------------------------------------------------------- the calculator

  // Called by EmbedPage.razor.
  globalThis.npktools = {
    connect(component) { app = component; pass(); },

    // What had the focus is gone. Not if the visitor is elsewhere on the page by now.
    shown() { if (document.hasFocus()) document.querySelector('main select')?.focus({ preventScroll: true }); },

    recipe(json) { tell({ type: 'npktools:recipe', recipe: JSON.parse(json) }); },
  };

  document.addEventListener('DOMContentLoaded', () => {
    const start = document.getElementById('start');

    // Blazor shows the same element by itself when a part of it does not arrive, and when it stops working later on.
    const fail = error => {
      console.error('NPKTools:', error);
      document.getElementById('blazor-error-ui').style.display = 'block';
    };
    document.querySelector('#blazor-error-ui .reload').addEventListener('click', () => location.reload());

    start.addEventListener('click', () => {
      start.disabled = true;
      document.getElementById('loading').hidden = false;

      const script = document.createElement('script');
      script.src = root.dataset.runtime;
      script.setAttribute('autostart', 'false');
      script.onload = () => Blazor.start().catch(fail);
      script.onerror = () => fail(`${script.src} did not load`);
      document.body.append(script);
    });
  });
})();
