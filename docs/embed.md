# The calculator on any page

For a blog, a shop or a forum that lets you put HTML on a page. For React there is [a component](your-page.md#react), and for
Blazor [a package](your-page.md#blazor-server).

```html
<div data-npktools></div>
<script src="https://lab.mixsystems.net/npk/embed/v1/embed.js" async></script>
```

What the visitor sees at once is a finished recipe, which is part of the page and about 20 KB with its styles and scripts.
The calculator itself, 2.3 MB, comes when somebody presses the button. On a phone that takes [some seconds](site.md#how-long-it-takes-to-start).

## What you can set

All of it is optional and goes on the `<div>`:

```html
<div data-npktools data-lang="de" data-theme="light" data-target="N=150 P=50 K=210 Ca=160 Mg=50 L=20"
     data-catalog="/my-fertilizers.json"></div>
```

| | Unless set | |
|---|---|---|
| `data-lang` | the `lang` of your page, else English | `en`, `ru`, `uk`, `nl`, `de`, `es`, `pl` or `tr`. `de-AT` is `de`. |
| `data-theme` | `auto` | `light`, `dark`, or what the visitor's system is set to. If your page has only one of the two, say which. |
| `data-target` | the starter target | What the calculator opens with, in ppm, as in its field *As a string*. Name the litres too: without `L=` it is 1 L, and some of the amounts for that are too small to weigh. |
| `data-catalog` | the 39 salts of the library | The address of a [file of fertilizers](fertilizer-format.md), which are offered **instead of** the 39 salts. Make it on [the page for that](https://lab.mixsystems.net/npk/fertilizers). |

`data-target` and `data-catalog` are for the calculator. The recipe that is there before it is always the same example, and says so.

The file of fertilizers is read by your page, so it has to be on the same site, or on one that allows yours to read it (CORS). At most 200 KB
and 200 fertilizers. If it cannot be used, the calculator offers the 39 salts, tells the visitor that they are not the ones
of your site, and gives the reason in the console of the browser. A target that cannot be read is only in the console.

There can be several on one page. One script is enough, and a second one does no harm. A `<div>` that is added after the page has
loaded is not picked up: there, use [the frame itself](#without-embedjs).

## In WordPress

Add a block *Custom HTML* and paste the two lines. WordPress takes the `<script>` out, without a word, when it is saved by a user
who may not write any HTML (`unfiltered_html`), such as an author. Then an administrator has to save it. If the plugin that speeds
up your site joins or delays scripts and the calculator is not there, make an exception for `embed.js`.

## If your site has a Content-Security-Policy

It has to allow `https://lab.mixsystems.net` in `script-src` and in `frame-src`.

## What it does on your page

`embed.js` puts an `<iframe>` in the `<div>` and keeps it as high as what is in it. It adds no styles, reads nothing else on
the page and sends nothing anywhere. In the frame nothing is stored and there are no cookies. The links at the bottom lead to
the site of the calculator, its operator and its privacy policy, and open in a new tab. Please leave them there.

## Messages

The page and the frame talk with `postMessage`. Every message is an object with a `type` and `v: 1`. Ignore the ones you do not know.

From the frame:

| `type` | | When |
|---|---|---|
| `npktools:height` | `px` | Whenever the height changes. `embed.js` sees to it. |
| `npktools:recipe` | `recipe`, or **null when there is none** | After every calculation, from the moment the calculator runs. |

To the frame: `npktools:init` with `lang`, `theme`, `target` and `catalog`, all optional and as above, except that `catalog` is
the file itself, as text or parsed. `embed.js` sends it when the frame has loaded. It can be sent again. Another language or theme keeps
what the visitor has typed in; another target or catalogue begins anew, and so does leaving out one that was there before.

The frame listens to the page around it alone, and tells it nothing until it has had an `npktools:init`.

### The recipe

```js
addEventListener('message', ({ origin, data }) => {
  if (origin !== 'https://lab.mixsystems.net' || data?.type !== 'npktools:recipe' || data.v !== 1) return;
  if (data.recipe) showCart(data.recipe.fertilizers);
  else hideCart();
});
```

Look at `origin` first: any page can send yours a message.

```json
{
  "status": "exact",
  "worstDeviation": 0,
  "liters": 100,
  "fertilizers": [{ "id": "calcium-nitrate-greenhouse", "name": "Calcium Nitrate, Greenhouse Grade (15.5% N, 19% Ca)", "grams": 84.2 }],
  "elements": [{ "element": "N", "target": 150, "actual": 150 }, { "element": "S", "target": null, "actual": 104.4 }],
  "warnings": [{ "element": "B", "actual": 3, "limit": 1 }]
}
```

| | |
|---|---|
| `status` | `exact` or `approximate` |
| `worstDeviation` | The largest miss, as a share of the target: 0.1 is 10 %. |
| `liters` | The volume of the finished solution. |
| `fertilizers` | What to weigh. `id` is the one in the file, or the library's own. One that the visitor has typed in begins with `own-`. `name` is in the language of the calculator. `grams` are not rounded. |
| `elements` | What the solution holds, in ppm. `target` is null for an element nobody asked for. |
| `warnings` | What there is more of than is safe. **If you show the recipe, show these too.** |

The recipe is for the water and the acid that the visitor has entered. They are not in the message, so do not offer it to
others as a recipe for any water.

## Without embed.js

For a page that is not made of HTML. In React, [`NpkCalculator.tsx`](../samples/react/NpkCalculator.tsx) does all of this:

```html
<iframe src="https://lab.mixsystems.net/npk/embed/v1/en/" title="NPKTools" loading="lazy"></iframe>
```

There is one address for each of the eight languages, and `…/embed/v1/` is the English one. When it has loaded, send it
`npktools:init`, at least `{ type: 'npktools:init', v: 1 }`, and set the height that comes back. Check `origin`, and that `source` is
the window of your frame. `embed.js` ignores a height that is not a positive number and stops at 20,000 px, which is a guideline of ours,
about three times the height of everything opened on a phone.

## What stays as it is

Pages with this on them are not touched for years. In `/embed/v1/` the addresses, the attributes, the messages and their fields keep
their names and their meaning. There may be more of them. Anything else will be `/embed/v2/`, and `/embed/v1/` stays.
