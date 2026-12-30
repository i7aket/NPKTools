# scripts

`package-smoke.sh` is run by CI: it installs the packed packages into an empty app and solves a recipe, then into
every sample, which `samples-check.mjs` opens in Chrome and uses.

`build-site.mjs` builds the site as it is published, and CI runs it and then `site-smoke.mjs`, which serves the result the way
Cloudflare Pages does. `site-headers.mjs` checks the headers it comes with, there or at the real address,
`site-use.mjs` changes things, reloads and looks whether they are still there, and has axe look at the pages,
`site-embed.mjs` puts the calculator on pages of two other sites, `samples/react` and `samples/html` and uses it there, with
`site-react/` as one more page of `samples/react`, and
`site-links.mjs` opens old links.
The last three need Chrome. `embed-pages.cs` is part of the build: it writes the pages of `embed/v1/`. See
[the site](../docs/site.md).

`site-use.mjs` and `site-embed.mjs` use Playwright. `site-smoke.mjs` installs it and axe in a temporary directory, so the
repository has no `package.json` and nothing to keep up to date but the versions named there.

The rest are `site-start.mjs`, which measures [how long the calculator takes to start](#site-startmjs--how-long-it-takes-to-start), and three small harnesses for checking a change to the browser app. They exist because the two
questions that matter about an interface change — *did the words move?* and *does anything overflow?* —
cannot be answered by reading a diff, and both were answered wrongly at least once by trying.

The harnesses are not part of the build. They and the scripts that use Chrome need Node 24 or newer (for the built-in `WebSocket`) and
Python 3.

## Start a Chrome that will talk to them

```bash
/Applications/Google\ Chrome.app/Contents/MacOS/Google\ Chrome \
  --remote-debugging-port=9222 --user-data-dir=/tmp/chrome-audit \
  --headless=new --no-first-run --disable-gpu about:blank &
```

On Linux, `google-chrome` or `chromium` with the same flags. The `--user-data-dir` matters: without it
Chrome may attach to your everyday profile and refuse the debugging port.

One caution that cost an afternoon: **headless Chrome clamps `--window-size` to about 500 CSS pixels
wide and crops the screenshot silently.** That is why these scripts set the viewport through
`Emulation.setDeviceMetricsOverride` instead, and why a "fix" for a phone-width layout problem should
never be trusted until the measured viewport width is printed.

## `serve.py` — serve a published build like a static host

```bash
python3 scripts/serve.py /tmp/after/wwwroot 8082
```

Threaded, because the WebAssembly runtime pulls dozens of assemblies at once and the stock
single-threaded handler serialises them into a very long wait. Unknown paths fall back to `index.html`,
which is what the Pages `404.html` copy does for deep links. It also sets `application/wasm`, without
which the runtime refuses to start.

## `rendered-text.mjs` — what the page actually shows, as text

```bash
node scripts/rendered-text.mjs http://127.0.0.1:8081/ before.txt
node scripts/rendered-text.mjs http://127.0.0.1:8082/ after.txt      # your branch
diff before.txt after.txt
```

Clears `localStorage` and reloads before capturing, because the app remembers the last setup and the
last language — two builds can only be compared from the same starting state. Takes an optional language
tag as a third argument. Prints a warning if a translation key reached the
screen, which is what happens when a resource file is missing one.

Use it to prove that a refactor changed where words come from and not what they say. Every string that
moved behind a translation key in this repository was checked this way, and the check caught a key
rendering as itself, and Razor swallowing the space between two sentences.

## `layout-audit.mjs` — every label at every width in every language

```bash
node scripts/layout-audit.mjs http://127.0.0.1:8082/
```

Walks eleven widths from 320 to 1440 in all eight languages and reports only failures: text wider than its
own box, and any page that scrolls sideways. Silence is the pass condition.

**Read its silence carefully.** It once reported "no overflow anywhere" while measuring English eight
times, because switching the language did not redraw the page. If you are auditing across languages,
confirm the pages differ in length first — `rendered-text.mjs` per language will tell you in one line
each. A harness that cannot fail is not a harness.

## `site-start.mjs` — how long it takes to start

```bash
node scripts/site-start.mjs https://lab.mixsystems.net/npk/
```

Presses the button in the frame five times, each time with nothing kept, and prints the median from there to the recipe, for two phones
and three networks. The Chrome is the one from above, without `--headless` for a figure to publish, and with nothing else running on the
computer. It is not in CI: a machine shared with others would give another figure every time.

On a real Android phone, with [USB debugging](https://developer.chrome.com/docs/devtools/remote-debugging) on, one tab open in Chrome and
the screen on:

```bash
adb forward tcp:9222 localabstract:chrome_devtools_remote
node scripts/site-start.mjs https://lab.mixsystems.net/npk/ 5 phone
```

It empties the cache of that Chrome. **Nobody has run it on a phone yet.**
