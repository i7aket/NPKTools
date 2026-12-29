# Questions the numbers raise

Most of these are not bugs. They are the calculator telling you something about your water, your shelf
or your bag that is easy to mistake for a fault — and each answer says which.

If something here turns out to be a real fault, the fastest bug report is **the link the app puts in the
address bar**: it carries the whole setup, so the problem is reproducible exactly.

## "No recipe for this combination"

Two different failures wear the same words, and the message tells you which one you have.

**"Nothing on the shelf supplies X."** Nothing you ticked contains what is still missing, so there is nothing to
weigh. Tick a source.

**"The selected salts cannot reach this target."** They carry what is missing, but any amount of them would take the
solution further from the target than leaving them out.

Both are rare. A shelf that comes near gives a recipe marked **Approximate** instead.

## What does "Approximate: largest miss 8.8%" mean?

Your salts cannot hit every number at once, so this is the closest they come, and 8.8% is how far the worst element is
from what you asked. The table beside the weights shows all of them. Potassium nitrate, for one, carries nitrogen with its potassium: a target high in potassium and low
in nitrogen needs a potassium source that is not a nitrate.

If one more bag would help, the page names it. It tries the usual salts you have not ticked, one at a time, and says
whether that bag makes the recipe exact or only closer. Urea and potassium chloride are never suggested.

"Exact" means every element within a tenth of a percent.

## What is the difference between an empty field and a zero?

Empty is "auto": nothing is weighed for the sake of that element, and the recipe shows how much of it comes along.
Sulfur is the usual case. Zero keeps out every salt that contains the element, so with a zero for sulfur there is no
magnesium sulfate in the recipe.

## Why does it want me to make a stock bottle?

Because 10 L of solution with 0.05 ppm of copper take 2 mg of copper sulfate, and kitchen scales cannot show that. A portion is
sent to a bottle when it is under ten steps of your scales, where rounding to a step could be more than 5% off. Set the
step of your scales beside the reservoir volume. Ten steps is our guideline, not a published rule.

You make a litre of stock and add 1 mL of it per litre of solution. That is the recipe of Hoagland and Arnon,
[*The Water-Culture Method for Growing Plants without Soil*](https://archive.org/details/watercultureme3450hoag),
1950, page 31: boric acid, manganese chloride, zinc sulfate, copper sulfate and molybdic acid together in a litre,
and "add 1 cc of this solution for each liter of nutrient solution". Iron is a separate solution there, and has its
own bottle here: the [Eurofins manual](https://cdnmedia.eurofins.com/european-west/media/953249/160825_manual_nutrient_solutions_digital_en.pdf)
says an iron chelate stands a narrower range of pH beside unchelated manganese, zinc and copper.

What is ours and has no source: manganese as sulfate instead of chloride and molybdenum as sodium molybdate instead
of the acid in that one bottle, and at most 50 g of a salt in a litre. Nobody here has mixed and stored these bottles,
so the page does not say how long they keep. Do not use one that is cloudy, has sediment or did not dissolve. Any other
salt, borax included, gets a bottle to itself. A bottle fits one target, one water and one set of salts.

From 1000 L of solution there are no bottles: the dose would be the whole litre or more. What your scales cannot show is
then named in a warning, and needs finer scales.

The A/B concentrate holds the whole recipe, the salts of the bottles included. Use the bottles and leave those salts out
of the tanks, or the concentrate alone if you have scales fine enough for them. Both together are a double dose.

## Why are only some salts ticked?

The page opens with greenhouse calcium nitrate, potassium nitrate, MKP, magnesium sulfate, potassium sulfate and
magnesium nitrate, and one source of each micronutrient. The search looks for the lightest mix, so with
everything ticked it reaches for urea, which plants in hydroponics take up unreliably, and it is free to use
potassium chloride, which is nearly half chloride. Both are in the list: tick what you own.

Six salts leave less room than the whole list. If the recipe turns approximate, hard water is the usual reason: switch
acidification on, or tick the salt the page suggests.

A setup you changed and saved before this keeps its ticks. If urea is among them, untick it unless you want it.

## Which calcium nitrate do I have?

If the bag says **15.5% N** (or 15.5-0-0) and **19% Ca** (26% or so CaO), it is *Calcium Nitrate, Greenhouse
Grade*. Nearly every bag sold to growers is. *Calcium Nitrate, Pure Tetrahydrate* is a laboratory salt with
11.9% N and 17% Ca. They are not interchangeable: the bag weighed out by a recipe for the pure salt puts nearly
a third too much of that nitrogen in the tank.

The figures in a salt's name are the ones to compare with your label, for phosphoric acid and the iron chelates
too. When yours differs, add it as your own salt. Fe-DTPA and Fe-EDDHA products may bring some sodium that the
page does not count, because the source for them gives no figure.

## Where do the ready-made targets come from?

In ppm, with the sulfur and the EC the recipe comes to on the salts ticked at the start, in pure water:

| | N | P | K | Ca | Mg | Fe | Mn | Zn | B | Cu | Mo | S, original | S, recipe | EC, mS/cm |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| General purpose | 150 | 50 | 210 | 160 | 50 | 1.4 | 0.55 | 0.33 | 0.33 | 0.05 | 0.05 | – | 104 | 2.0 |
| Hoagland, solution 1 | 210 | 31 | 235 | 200 | 49 | 1.4 | 0.5 | 0.05 | 0.5 | 0.02 | 0.01 | 64 | 92 | 2.3 |
| Steiner, universal | 168 | 31 | 273 | 180 | 48 | 1.4 | 0.55 | 0.33 | 0.33 | 0.05 | 0.05 | 112 | 136 | 2.3 |
| Tomato on rock wool | 227 | 47 | 371 | 216 | 58 | 0.84 | 0.55 | 0.33 | 0.32 | 0.05 | 0.05 | 141 | 147 | 2.8 |

- **Hoagland** is solution 1 in Hoagland and Arnon,
  [*The Water-Culture Method for Growing Plants without Soil*](https://archive.org/details/watercultureme3450hoag),
  1950, page 31. It gives the salts in mmol per litre, converted here, and the micronutrients in ppm. The iron is ours: the
  original adds it about twice a week.
- **Tomato** is the nutrient solution for an inert substrate, such as rock wool, in the
  [Eurofins manual](https://cdnmedia.eurofins.com/european-west/media/953249/160825_manual_nutrient_solutions_digital_en.pdf),
  page 56. The manual puts its EC at 2.6, and our estimate is 8% above that. It also has 35 ppm of chloride, which these
  salts do not bring. It is what growers feed, not what they aim for around the roots.
- **Steiner** is a guideline. These are the figures usually quoted for his universal solution, and we have not read the
  paper. All we could check is that its charges balance, as they must in a real solution.
- **General purpose** is a guideline too: a middle course of our own, not a published formula.
- **Micronutrients.** Where the original has no steady figure, it is the highest of rose, potting plants and tomato in
  table 6 of the same Eurofins manual. Using those with these targets is our choice.

**Sulfur is left open in all of them**, because the other five decide it. Part of the nitrogen in a bag of calcium nitrate
is ammonium, which has the opposite charge to nitrate, and sulfate makes up the difference. Type the original figure and the recipe turns
**Approximate**: it still meets the other five and misses the sulfur by as much as the table shows.

They are starting points, not a promise for your crop. Nobody here has mixed them, measured them or grown anything on
them: make a small batch first and watch the plants.

## "Not in this solution at all: Fe, Mn, Zn, Cu, B, Mo"

The recipe weighs what the target names, and this one names none of them. Plants need these six as well. Choose a
ready-made target, open **Micronutrients** and type what your crop needs, or feed them separately. A setup you saved
before the starting target had micronutrients still has none. Chlorine and
nickel are essential too, in amounts we expect the water and the impurities of the salts to bring. That is a guideline
of ours without a source, and the page does not list them.

## "B: 10 ppm, more than the 1 ppm advised"

The recipe gives what you asked for and says when that can harm plants. The limits, and where each comes from, are in
[the API reference](api-reference.md#safety-limits). Ammonium with urea, and chloride, are held under their limits
by the search itself, unless the water is over them already.

## The tank has more calcium (or nitrogen) than I asked for

Your water already supplied it. **Fertilizer only adds** — there is no salt that removes calcium from
water — so once the water brings 160 ppm of calcium and the target is 140, no recipe can reach the
target and the app says so instead of pretending. Raise the target, dilute the water with rain or
osmosis, or accept it.

The same happens with an acid: nitric acid carries nitrogen, and at a high alkalinity the dose alone can
overshoot a modest nitrogen target. The acid card names an acid that would fit when one does, which is
usually phosphoric or sulfuric depending on which element you have room for.

## The predicted EC does not match my meter

Several honest reasons, in the order they are likely:

- **It is an estimate, give or take about 10%.** That is how far it is from published greenhouse solutions;
  [the README](../README.md#predict-what-the-ec-meter-will-say) has the table and its limits. Do not add salt to
  reach the predicted number.
- **A TDS meter is not an EC meter.** It measures conductivity and multiplies by a factor its
  manufacturer chose — 500 or 700 are the common ones, and Turkish irrigation literature uses 640.
  Two meters can disagree by 40% with both being right. The app shows `TDS ×500` so you know which
  convention it applied.
- **ppm of an element is not the ppm on a TDS meter.** The app's nutrient figures are milligrams of that
  element per litre. A TDS reading is a conductivity proxy for everything dissolved. They are different
  quantities and should not be compared.
- **You acidified without telling the app.** With the acid card on, the recipe's EC counts the acid's own
  nutrient and only the bicarbonate the acid leaves. With it off, it counts all of the water's bicarbonate.
- **The solution is stronger than the model was checked against.** The strongest published solution it was
  compared with is 4 mS/cm; a concentrate at 1:100 is far past that. When you are outside the validated
  range the app says *EC out of range* and the figure should be read as an ordering, not a measurement.
- **Calibration and temperature.** A meter reads what it was last calibrated to believe.

## My bag says 46% K₂O. What do I type?

46. Under **What the bag says** choose what is printed on it — P₂O₅ and K₂O with CaO, or with plain Ca, or the
elements — and copy the figures as they are. The app converts them and shows what they come to.

Labels quote nutrients as **oxides**, and in the EU, Spain, Poland and Turkey that is required by law rather than
being a convention. If you have to do it by hand, for a target or in code:

| On the bag | Divide by | To get |
|---|---|---|
| P₂O₅ | 2.29 | P |
| K₂O | 1.20 | K |
| CaO | 1.40 | Ca |
| MgO | 1.66 | Mg |
| SO₃ | 2.5 | S |

A 46% K₂O potassium nitrate is 38% K. Taking 46 for K overstates potassium by a fifth; on phosphorus the same
mistake is a factor of 2.29. The app warns when a figure is higher than a salt of the element can have, but it cannot
tell for every bag.

For a pure salt without a label, type its formula under **Formula, tank, solubility** and leave the figures empty: the
app works them out.

## Where are my own fertilizers kept?

In this browser only, in a list of their own on the page **My fertilizers**. Clearing the site data deletes them, and
Safari does so by itself after
[seven days of using the browser without a visit to the site](https://webkit.org/blog/10218/full-third-party-cookie-blocking-and-more/).
**Download file** on that page keeps them, and **Open file** brings them back or takes them to another device. The page
reminds you until the list has been downloaded as it is.

What you had typed in before there was such a page is on the list. The setup as it was then is still in the browser's
storage, under `npktools.state.v1.backup`, until you press **Forget**.

## The app says my formula "looks like a chelate"

Because it does, and a formula cannot tell the app what matters. Iron EDTA — `C10H12N2O8FeNa` — parses
fine and yields 7.6% nitrogen, but that nitrogen is holding the iron, not feeding the plant. Entered by formula, the
salt would offer nitrogen it does not have, and the optimizer would count it. So nothing is filled in from such a
formula. Enter the metal from the label and choose the agent beside it.

## "Tank B is at 136% of saturation"

The salts in that tank together need more water than the tank holds. Each one alone might dissolve; they
compete for the same water. Use a larger concentrate volume — a 1:50 concentrate instead of 1:100 — or
move a salt to the other tank if the pairing allows it.

The related warning, **"Tank B needs 20.3 g/L of X, which dissolves to 18 g/L"**, is about one salt
rather than the tank: that salt will probably not dissolve at that strength at 20 °C, whatever else is in
there. "Probably", because a published figure moves with temperature and with the water it is weighed into.
Calcium monobasic phosphate is the usual culprit at 18 g/L, the lowest figure in the table.

## Why does it insist on two tanks?

Calcium and sulfate make gypsum, and calcium and phosphate make a precipitate too. At working strength
they stay in solution; at concentrate strength they do not. So calcium goes in tank A and sulfates and
phosphates in tank B, and the app warns when a tank holds both.

## "Tank B … will probably precipitate" — but the app chose the tanks itself

Usually the cause is monocalcium phosphate. It carries calcium *and* phosphate, so neither tank is right for
it: in B its calcium meets the sulfates and makes gypsum, in A its phosphate meets the calcium nitrate. By
itself it is not flagged. For a concentrate, untick it and take the phosphorus from monopotassium phosphate
instead, or mix that recipe straight into the reservoir, where everything stays dissolved.

The warning goes by strength: it appears once there is more calcium and sulfate (or phosphate) than a
saturated solution of gypsum (or calcium phosphate) holds in pure water. That is a cautious line — the app
does not know the pH of your tank or how the other salts shift it — so read it as "probably", and still look
for cloudiness in a tank that was not flagged.

## Why can a tank be no larger than half the reservoir?

Because both tanks go into it. Two tanks of 60 L do not fit in 100 L of finished solution.

## Which tank do chelates go in?

Tank A by default. [Eurofins' manual](https://cdnmedia.eurofins.com/european-west/media/953249/160825_manual_nutrient_solutions_digital_en.pdf)
allows either tank but fills A with the chelates, because they break down in strong acid and most of the acid
belongs in B. Micronutrients in sulfate form stay in B, away from the calcium.

## Why do I have to choose the acid, and what is the EU limit?

The dose is a volume of one particular bottle. The same volume of a stronger one takes the water far below
the pH you asked for, so the app does not guess: no acid chosen, no dose.

[Regulation (EU) 2019/1148](http://data.europa.eu/eli/reg/2019/1148/oj), Annex I, keeps nitric acid above 3%
and sulfuric acid above 15% by weight from private persons: they may not buy, keep or use it. A member state may
license private persons up to 10% nitric and 40% sulfuric, and not above. Anybody who needs the acid for a trade,
business or profession, farming included, is a professional user and is not covered by the ban. Phosphoric acid
is not in that annex. This is a pointer to the rule, not legal advice.

Whichever acid it is, pour it slowly into the water and never the other way round, with eye protection and
gloves on. The International Chemical Safety Cards for
[nitric](https://chemicalsafety.ilo.org/dyn/icsc/showcard.display?p_card_id=0183&p_version=2&p_lang=en),
[sulfuric](https://chemicalsafety.ilo.org/dyn/icsc/showcard.display?p_card_id=0362&p_version=2&p_lang=en) and
[phosphoric](https://chemicalsafety.ilo.org/dyn/icsc/showcard.display?p_card_id=1008&p_version=2&p_lang=en)
acid all say the same.

## The acid dose is less than my alkalinity. Is that a rounding error?

No, it is the carbonate equilibrium. Neutralising the *whole* alkalinity would take the water to a pH
below where you want it; at pH 5.8 about three quarters of the alkalinity needs neutralising, not all of
it. The common rule of thumb overstates the dose by roughly a quarter.

One caveat the app states rather than hides: it is worked for a **closed** vessel. An open reservoir
loses CO₂ and drifts back up, so the dose you settle on in practice will be nearer the full figure.

## Which pH do I enter?

**Water pH** is the pH of the source water, and it is the one place a pH reading carries real
information: it locates the water on its titration curve, which is what turns an alkalinity into a dose.
It says nothing about composition, which is why the app asks for it nowhere else.

**Target pH** is where you want the reservoir. Between 5.5 and 6.2 for most things in soilless growing.

## I typed 1,5 and it read 1.5. Or: why is everything shown with a dot?

Deliberate, in both directions. A comma is accepted as a decimal point because half of Europe types one.
Display is always a dot, because the app is built without ICU on purpose: a culture-aware parser can
decide a comma means thousands and read **1,5 grams as 15**, which is a tenfold weighing error. One
unambiguous output form is worth more than local familiarity when the number is going to be read aloud,
photographed and pasted across borders.

## There is no acidification card

Your water has no alkalinity to neutralise — which is the case on reverse osmosis, distilled or rain
water, where there is nothing to decide. Switch the water to EC or Analysis mode and describe real water
and the card appears.

(If you are on an older build and the card never appears at all, that was a bug: the panel was not being
redrawn. Fixed.)

## Does any of this leave my browser?

No. There is no server, no account and no telemetry; the whole calculation runs in the page. That is
also why "sync" is a link you copy rather than a service you log into. Opening the page still needs a
connection: the app does not install itself for offline use.

## Why is the link so long?

It carries the whole setup — the target, the water, the acid, the ticked salts, your own fertilizers among them — in the
address itself, so pasting it into another browser reproduces exactly what you were looking at. Nothing
was uploaded anywhere to make that work.

Salts are carried by a permanent id, so an old link opens with the same salts after new ones join the list.
If a link was cut short on the way, the app applies what it can and asks you to check the target, the ticked
salts, your own fertilizers, the water and the acid. Open the whole link instead if you can.

## Does opening somebody's link replace my own setup?

No. Their setup is shown under a notice at the top of the page, and nothing you change there is saved in
this browser until you press **Keep this one**, which replaces yours. Your own fertilizers stay on your
list even then, and theirs come beside them. **Back to mine** returns to your
own. If this browser remembers nothing yet there is nothing to replace, and the link's setup is
remembered straight away.

## The estimated analysis is not an analysis

It says so in the heading. Given a meter reading, the app scales a typical water profile until the
computed conductivity matches your meter — so the proportions between ions come from the profile you
chose, not from your water. If you enter a hardness drop test as well, those measurements are pinned and
only what is left over is scaled. It is a much better starting point than assuming pure water, and it is
not a laboratory result.

If the readings cannot describe the same water — a hardness that already accounts for more conductivity
than the meter read — the app says that too, rather than producing a profile that is arithmetic rather
than water.

## Building and running it

- **.NET 10 SDK.** `global.json` pins `10.0.100` with `rollForward: latestFeature`; a 9.x SDK will not do.
- The solution is **`SYT.NPKTools.slnx`**. Bare `dotnet build` and `dotnet test` find it.
- **A published app served from a plain file server shows nothing.** The WebAssembly runtime needs
  `application/wasm` on the `.wasm` files and a fallback to `index.html` for deep links.
  `scripts/serve.py` does both; `python3 -m http.server` does neither.
- **`dotnet publish -o <dir>` does not clean the directory.** Stale assemblies accumulate and you debug a
  build that is not the one you think. Remove it first.

For the conventions, the test harness and how an interface change is verified, see
[CONTRIBUTING](../CONTRIBUTING.md). For the shape of the code, [architecture](architecture.md).
