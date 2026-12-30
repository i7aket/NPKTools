// Puts the calculator on a page of somebody else's site:
//
//   <div data-npktools data-lang="de" data-theme="auto" data-catalog="/my-fertilizers.json"></div>
//   <script src="https://lab.mixsystems.net/npk/embed/v1/embed.js" async></script>
//
// Such pages stay as they are for years, so in v1 nothing here may stop working. What is promised is in docs/embed.md.

(() => {
  'use strict';

  // Beside this file. A plugin that puts all scripts of a page into one file leaves no trace of where this one was.
  const own = document.currentScript?.src ?? '';
  const base = new URL('.', /^[^?#]*\/embed\/v1\/embed\.js(?:[?#]|$)/.test(own) ? own : 'https://lab.mixsystems.net/npk/embed/v1/');
  const languages = ['en', 'ru', 'uk', 'nl', 'de', 'es', 'pl', 'tr'];

  const show = place => {
    const { lang = document.documentElement.lang, theme = 'auto', target, catalog } = place.dataset;
    const tag = lang.split('-')[0].toLowerCase();
    const frame = document.createElement('iframe');

    // The theme is in the address as well, or a light page would see a dark frame until the message arrives.
    frame.src = new URL(`${languages.includes(tag) ? tag : 'en'}/#${encodeURIComponent(theme)}`, base);
    frame.title = 'NPKTools';
    frame.loading = 'lazy';
    frame.style.cssText = 'display: block; width: 100%; height: 600px; border: 0';

    let list;
    let loaded = false;
    const ask = () => {
      if (loaded) frame.contentWindow?.postMessage({ type: 'npktools:init', v: 1, lang, theme, target, catalog: list }, base.origin);
    };
    frame.addEventListener('load', () => { loaded = true; ask(); });

    // Anybody can send this page a message. Only the frame itself says how high it is.
    addEventListener('message', ({ origin, source, data }) => {
      if (origin !== base.origin || source !== frame.contentWindow) return;
      if (data?.type !== 'npktools:height' || data.v !== 1 || !Number.isFinite(data.px) || data.px <= 0) return;

      // A guideline: several times the height of everything opened on a phone. What is higher scrolls inside.
      frame.style.height = `${Math.min(Math.ceil(data.px), 20000)}px`;
    });

    // Read here and passed on as it is, because the frame is another site and may not read files of this one. A file that
    // cannot be read is passed on as an empty one: the calculator then says that it is not the list of this site.
    if (catalog) {
      fetch(catalog)
        .then(response => { if (!response.ok) throw new Error(`HTTP ${response.status}`); return response.text(); })
        .catch(error => { console.error(`NPKTools: ${catalog}:`, error); return ''; })
        .then(text => { list = text; ask(); });
    }

    place.replaceChildren(frame);
  };

  // The script may be on the page twice, with two calculators, and it may be here before the rest of the page is.
  const look = () => document.querySelectorAll('[data-npktools]').forEach(place => {
    if (!place.querySelector('iframe')) show(place);
  });
  look();
  if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', look);
})();
