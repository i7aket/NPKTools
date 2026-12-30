# The site

The calculator is at <https://lab.mixsystems.net/npk/>, a folder of MIX Lab, which is a static site on Cloudflare Pages.
This repository builds the folder and MIX Lab publishes it. The old address, <https://i7aket.github.io/NPKTools/>, sends
people on.

## What is on it

The whole chain on one page: source water in, deducted from the target, the salts you actually own, the recipes they
make, and each recipe's ppm against the target, mM, meq/L, ratios, EC, TDS and A/B concentrate with solubility checked.

One recipe comes first, the lightest of the closest, with "Exact" or the largest miss beside it, and the others wait
behind a button. When the ticked salts cannot meet the target, the page names the one bag that would help most.
Whatever is too little for your scales goes into a stock bottle; [the questions](faq.md#why-does-it-want-me-to-make-a-stock-bottle)
say what may share one and where that comes from.

It opens with six ordinary macronutrient salts, the greenhouse bag of calcium nitrate among them, and one
source of each micronutrient ticked. The rest of the catalogue, urea and potassium chloride included, is there to
tick. The starting target is one of four [ready-made ones](faq.md#where-do-the-ready-made-targets-come-from), next to
Hoagland, Steiner and tomato. All of them come out exactly from those salts in pure water, micronutrients included.

There is no server, no backend and no `HttpClient`: the calculation runs in the browser. To run it from the source:

```bash
dotnet run --project web/SYT.NPKTools.Calculator
```

To start, the calculator loads **6.1 MB of files, 2.3 MB as Cloudflare compresses them**; [how long that takes](#how-long-it-takes-to-start)
depends on the phone more than on the network. Globalization data is left out, because every number is parsed and formatted through the invariant culture on
purpose: the three ICU files were 2.5 MB on disk and 1.1 MB of first load buying nothing. Removing them moved no figure. The
documented tap-water anchor still reads 454 µS/cm, 2.27 meq/L and 139 ppm HCO₃⁻ in the published build.

## How a setup is kept, and how it moves between browsers

Three mechanisms, and they are not alternatives — each answers a question the others cannot:

| | Answers | Reaches another browser | Survives clearing site data |
|---|---|---|---|
| **Automatic** (local storage) | don't lose my work when I close the tab | no | no |
| **The link** | carry this elsewhere, or send it to someone | yes | yes, if you kept the link |
| **The file** | keep several of these, and edit them | yes | yes |

Local storage is written on every edit, so closing the tab costs nothing. It is bound to one browser
profile on one origin — that is how browser storage works, not a shortcoming of the app. The exception
is a setup opened from a link while this browser remembers a different one: that is shown under a notice
and is not saved until you press **Keep this one**, and **Back to mine** returns to your own.

The link carries the whole setup in the fragment, so copying the address *is* the transfer. It names each
ticked salt by its permanent id, `potassium-nitrate`, so it opens with the same salts whatever joins the
catalogue later. How many salts there were comes last, so a link cut short anywhere in a chat window asks you
to check the setup instead of passing off part of it as the whole. Links written before the ids counted
positions in the catalogue of their day; that list is frozen in `LegacyCatalogue.cs`, and they still open.
Your own fertilizers travel in the link when they are ticked, with the figures of their labels. Pasting a link into an already-open tab applies it, which is the way a
shared link actually gets used.

The file is the indented JSON behind **Download file**, with every field spelled out because someone may
open it in a text editor years later. Files with the salts' old names still load. It is the one to use for a
recipe you rely on.
An unreadable file is refused with a message and leaves the setup on screen untouched.

Fertilizers of your own have a page, **My fertilizers**, and a list that "Forget" does not touch. It has a
[file](fertilizer-format.md) of its own too: clearing the site data deletes the list like everything else, so download it.

Nothing leaves the device. There is no account to sync to and no request to make.

## What is built

```bash
dotnet workload install wasm-tools
node scripts/build-site.mjs site
```

It builds without the workload too, but then the runtime is 2.9 MB instead of 2.3, and the check below refuses it.

| | |
|---|---|
| `site/npk/` | the application, for the address `/npk/` and no other: its `<base href>` says so |
| `site/_headers` | what Cloudflare Pages has to send with it |

There is a copy of `index.html` for every page, so that `/npk/fertilizers` opens by itself, and one as `404.html`. A page
added to `web/SYT.NPKTools.Calculator/Pages` gets one too. The `.br` and `.gz` files of `dotnet publish` are left out,
because Cloudflare compresses by itself.

`site/npk/embed/v1/` is [the calculator for other people's pages](embed.md): a page for each language, 14 KB at most, with a recipe
in it that `scripts/embed-pages.cs` works out from the same model the calculator uses, and nothing that loads .NET until
somebody asks for it. Those pages are made by the build, so `dotnet run` does not have them.

The headers, from `web/site/_headers`:

- everything in `_framework/` has a fingerprint in its name and is kept for a year; everything else is asked for again;
- the policy lets the page run its own scripts, WebAssembly and the one import map written in it, by its hash, and get
  nothing from anywhere else;
- only the lab itself may show the page in a frame, except for `embed/`, which any site may. It says so by leaving
  `frame-ancestors` out: `*` would not allow a page opened from a disk.

## Who runs it, and what it keeps

The operator is BezKordoniv OÜ. Its [legal notice](https://mixsystems.net/legal) and
[privacy policy](https://mixsystems.net/privacy) are pages of MIX Systems, and the footer of every page links to them. They
are not copied here, so an address or a phone number changes in one place. `/npk/legal` has the rest, in the eight languages:
what the browser keeps, the disclaimer and the line on trademarks. None of it has been checked by a lawyer.

`/npk/legal` says what is stored, and that nothing typed in is sent anywhere and there are no cookies and no analytics. A
change to any of that changes the page too.

Whatever else shows the calculator to people needs the same three links, and the pages of `embed/` have them. In a frame they
open in a new tab (`target="_blank"`), because the headers let nobody but the lab show those pages in a frame.

The footer is for the site alone. `SYT.NPKTools.Blazor` on somebody else's page has none: that page has an operator of its own.

## How long it takes to start

From a press of *Calculate your own* in the frame to the recipe on the screen, with nothing kept from an earlier visit. The median of five
starts from <https://lab.mixsystems.net/npk/> on 30 December 2026, in Chrome 159:

| | Network as it is | Fast 4G | Slow 4G |
|---|---|---|---|
| Like a Pixel 5 | 4.9 s | **5.6 s** | 17.9 s |
| Like a Moto G Power 2022 | 15.3 s | **17.2 s** | 29.3 s |

**No phone was measured.** This is a desktop computer, slowed down until it scores what Chrome's own DevTools
[take these phones to score](https://github.com/ChromeDevTools/devtools-frontend/blob/main/front_end/panels/mobile_throttling/CalibrationController.ts):
1000 and 264. The two networks are [presets of DevTools](https://github.com/ChromeDevTools/devtools-frontend/blob/main/front_end/core/sdk/NetworkManager.ts)
as well, 9 and 1.6 Mbit/s. The score is of JavaScript and not of WebAssembly, and only the main thread is slowed down, so a real phone,
which also has slower memory and gets warm, may well take longer.

Loading the files is the smaller part unless the network is slow. Without a limit on it, and with one more measurement that marks the steps:

| | Pixel 5 | Moto G Power 2022 |
|---|---|---|
| .NET is loaded and running | 2.0 to 3.7 s | 6.9 to 7.6 s |
| the first recipe is worked out | 1.4 to 1.8 s | 6.1 to 7.4 s |
| it is drawn | 0.5 to 0.7 s | 2.3 to 2.9 s |
| every change after that | 0.8 to 1.4 s | 2.9 to 4.6 s |

We had set ourselves 5 seconds, a guideline of ours. This is more, so **a calculation in TypeScript is the first project after 1.0**, with a
file of examples that both it and the library have to agree on.

To measure again, `node scripts/site-start.mjs https://lab.mixsystems.net/npk/`; `scripts/README.md` says how, on a real phone too.

## How it is published

1. CI builds the folder on every push and pull request, serves it with the server of Cloudflare Pages under the rules of
   the lab and checks it (`scripts/site-smoke.mjs`), all but the first in Chrome:
   - the headers, and that the runtime is at most 2.55 MB compressed, a guideline of ours a tenth above what it was;
   - that a reload, a new tab and the address in another browser bring back what somebody has changed, and a reload the
     fertilizers they have typed in;
   - with axe, WCAG 2.2 A and AA: the calculator, the fertilizers, the legal page and the frame, in both themes, at the width of a phone and of a
     desktop;
   - the calculator on pages of other sites and in [two of the samples](../samples/README.md);
   - old links.
2. On `main`, `.github/workflows/pages.yml` puts what CI has checked in the release
   [`site`](https://github.com/i7aket/NPKTools/releases/tag/site) as `npktools-site.tar.gz`. Its notes name the commit.
3. MIX Lab takes that file when it deploys, before its call of `wrangler`:

   ```bash
   mkdir npk-site
   curl -fsSL https://github.com/i7aket/NPKTools/releases/download/site/npktools-site.tar.gz | tar -xz -C npk-site
   cat npk-site/_headers >> _headers
   mv npk-site/npk npk
   rm -r npk-site
   ```

   Not straight into its own folder: the `_headers` in the file would replace the one of the lab. Added to the end, its
   rules win under `/npk/` and nowhere else.
4. The same workflow then asks <https://lab.mixsystems.net/npk/> for the calculator and its headers, and only if all is
   well puts `web/moved/index.html` at the old address. Until the lab has the folder this job fails, on purpose, and the
   old address keeps the calculator it has. Run the job again afterwards.

To check the real site at any time:

```bash
node scripts/site-headers.mjs https://lab.mixsystems.net/npk/
```

## A pull request

It gets a preview at `https://npktools-pr-<number>.mix-lab.pages.dev/npk/`, linked from the pull request as a deployment.
For that the repository needs the variable `CLOUDFLARE_ACCOUNT_ID` and the secret `CLOUDFLARE_API_TOKEN`, a token that may
edit Cloudflare Pages. Without them, and for a fork, there is no preview, and the folder is the artifact `site` of the CI
run. Such a token is for all of the account's Pages projects, so it can also deploy the lab itself.

## The old address

A link with a recipe goes on to the same path, query and fragment. What somebody saved in the browser cannot: local storage
belongs to an address. So who has something saved gets a page, in the language they had chosen, with their recipe and their
fertilizers to download and where to open the files. Once everything on it has been downloaded, the next visit goes
straight on. Nothing is deleted there.
