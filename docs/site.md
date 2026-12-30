# The site

The calculator is at <https://lab.mixsystems.net/npk/>, a folder of MIX Lab, which is a static site on Cloudflare Pages.
This repository builds the folder and MIX Lab publishes it. The old address, <https://i7aket.github.io/NPKTools/>, sends
people on.

## What is built

```bash
node scripts/build-site.mjs site
```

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

## How it is published

1. CI builds the folder on every push and pull request, serves it with the server of Cloudflare Pages under the rules of
   the lab, checks the headers, uses the calculator on pages of other sites and opens old links, both in Chrome
   (`scripts/site-smoke.mjs`).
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
