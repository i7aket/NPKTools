# The fertilizer file

A JSON file with fertilizers of your own: to keep them, to give them to somebody else, or to put them in the calculator on
your page. **Download file** and **Open file** on the page *My fertilizers* write and read it. This is version 1.

```json
{
  "schema": "npktools-fertilizers",
  "version": 1,
  "items": [
    {
      "id": "masterblend-4-18-38",
      "name": "MasterBlend 4-18-38",
      "brand": "MasterBlend",
      "country": "US",
      "kind": "solid",
      "densityKgPerL": null,
      "label": [
        {
          "nutrient": "N-NO3",
          "as": "element",
          "percent": 4
        },
        {
          "nutrient": "P",
          "as": "oxide",
          "percent": 18
        },
        {
          "nutrient": "K",
          "as": "oxide",
          "percent": 38
        },
        {
          "nutrient": "Mg",
          "as": "element",
          "percent": 0.3
        },
        {
          "nutrient": "Fe",
          "as": "element",
          "percent": 0.4,
          "chelate": "DTPA"
        },
        {
          "nutrient": "Mn",
          "as": "element",
          "percent": 0.2,
          "chelate": "EDTA"
        },
        {
          "nutrient": "Zn",
          "as": "element",
          "percent": 0.05,
          "chelate": "EDTA"
        },
        {
          "nutrient": "Cu",
          "as": "element",
          "percent": 0.05,
          "chelate": "EDTA"
        },
        {
          "nutrient": "B",
          "as": "element",
          "percent": 0.2
        },
        {
          "nutrient": "Mo",
          "as": "element",
          "percent": 0.01
        }
      ],
      "formula": null,
      "solubilityGPerL": null,
      "tank": "B",
      "source": "https://customhydronutrients.com/MasterBlend-4-18-38-Tomato-Formula-25-lb_p_23694.html",
      "checkedOn": "2026-12-29"
    }
  ]
}
```

## The fields

Only `id`, `name` and `label` have to be there. Anything else can be left out, and all but `kind` can be `null`. Words such as
`solid`, `A` or `oxide` are taken exactly as they stand here: `SOLID` is an error, and so is `"A, B"`.

| Field | What it is |
|---|---|
| `id` | The permanent name for links and saved recipes: `a`–`z`, `0`–`9` and single hyphens, 80 characters at most. Never change it, and never give it to another composition. |
| `name` | What people see. No two in a file may share one, whatever the case of the letters. |
| `brand`, `country` | Who makes it, and whose label this is, as a two-letter code such as `DE`. The composition of one brand differs between countries. Neither is checked. |
| `kind` | `solid` or `liquid`. Solid unless set. |
| `densityKgPerL` | The density. It is kept for liquids: recipes are in grams, and it takes this to turn them into millilitres. |
| `label` | The figures of the label, see below. |
| `formula` | The chemical formula of a pure salt, such as `Ca(NO3)2*4H2O`. It is compared with the label and never replaces it. |
| `solubilityGPerL` | How many grams dissolve in a litre of water at 20 °C. A concentrate is checked against it. |
| `tank` | `A` or `B`, the tank of a concentrate. Without it the calculator goes by the composition, and says so. |
| `source` | Where the figures are from: a web address, or words such as "the bag". |
| `checkedOn` | The day they were compared with it, as `2026-12-29`. |

### The label

Copy the figures as they are printed. Do not convert anything: that is what `as` is for.

- **`nutrient`** is one of `N-NO3`, `N-NH4`, `N-urea`, `P`, `K`, `Ca`, `Mg`, `S`, `Fe`, `Mn`, `Zn`, `Cu`, `B`, `Mo`, `Si`, `Se`,
  `Cl`, `Na`. Nitrogen goes in by form, because the forms are not equal to a plant. A total on the label is not enough.
- **`as`** is `element` or `oxide`, and has to be there: phosphorus taken for the wrong one is out by a factor of 2.3.
- **`percent`** is by weight, from 0 to 100. The label of a liquid may give percent by volume instead, as grams in 100 ml.
  Divide those by the density in kg/L.
- **`chelate`** is `EDTA`, `DTPA`, `EDDHA` or `HBED`, for `Fe`, `Mn`, `Zn`, `Cu`, `Ca` and `Mg`. Leave it out if the metal is not
  chelated. An agent can have a line of its own, so iron can be there with EDTA and with DTPA.

A label often gives the total of a metal **and** the chelated part of it, "Iron (Fe) 0.4%, chelated by DTPA 0.4%". That is
one line here. If only a part is chelated, take it off the total and write two.

| Nutrient | As an oxide | Times |
|---|---|---|
| `P` | P₂O₅ | 0.436 |
| `K` | K₂O | 0.830 |
| `Ca` | CaO | 0.715 |
| `Mg` | MgO | 0.603 |
| `S` | SO₃ | 0.400 |
| `Na` | Na₂O | 0.742 |
| `Si` | SiO₂ | 0.467 |

The factors are those of [Regulation (EU) 2019/1009](https://www.legislation.gov.uk/eur/2019/1009/annex/III), Annex III, Part I,
point 10, except the one for silicon, which it does not have. The program works them out from the atomic masses to more
digits.

## What is checked

A file with an **error** cannot be used. A **warning** is a figure to look at again.

| Error | |
|---|---|
| `FileUnreadable` | Not JSON, or a field is missing, unknown, there twice or of the wrong type, or `kind`, `tank` or `as` is another word than above. `Value` or the message says where. |
| `FileOfAnotherKind` | It does not say `"schema": "npktools-fertilizers"`. |
| `FileTooNew` | The version is higher than the program knows. |
| `FileTooLarge`, `TooManyItems` | More than 200 KB (204,800 bytes) or 200 fertilizers. |
| `IdInvalid`, `IdRepeated` | See `id` above. |
| `IdOfBuiltIn` | The id belongs to a salt of the built-in catalogue, and the composition is another one. |
| `NameMissing`, `NameRepeated` | See `name` above. |
| `NoNutrients` | Nothing on the label is more than zero. |
| `PercentOutOfRange` | A figure is below 0, above 100 or not a number. |
| `TotalOver100` | The figures come to more than 100%, counted as elements. Oxides may: potassium chloride has 63% K₂O and 47% Cl. |
| `NutrientRepeated` | One nutrient twice, with the same chelating agent or without one. `P` as an element and as an oxide is twice. |
| `NutrientUnknown`, `ChelateUnknown`, `NoOxideForm` | Something other than the values above. |
| `FormulaUnreadable` | The formula cannot be read or is longer than 200 characters. |
| `DensityOutOfRange`, `SolubilityOutOfRange` | Not a number above zero. |
| `ValueUnknown` | Only from code: `Kind`, `Tank` or `As` is a number that its enumeration has no name for. |

| Warning | |
|---|---|
| `SameComposition` | Another fertilizer in the file has the same composition. A recipe takes one of the two. |
| `LooksLikeOxide` | More than 27% P or 53% K as an element: the label probably means P₂O₅ or K₂O. |
| `ChelateInTotal` | A metal has a figure without a chelating agent that is as large as the one with, or larger. It may be the total. |
| `FormulaDisagrees` | The label and the formula are more than 0.5 percentage points apart. A diluted acid is, and rightly. |
| `HasUrea` | Plants in hydroponics take urea up unreliably. |
| `HighChloride` | 3% of chloride or more. |
| `DensityMissing` | A liquid without a density. |
| `SolubilityMissing` | A concentrate with it cannot be checked. |

Where the limits are from:

- 3% of chloride is where the same Annex III, point 9, stops a label from saying "poor in chloride".
- 27% P and 53% K are a guideline: just above the richest dry salts of the built-in catalogue, monoammonium phosphate and
  potassium chloride. Pure phosphoric acid and potassium hydroxide are above them, and the warning is wrong there.
- 0.5 percentage points, 200 KB, 200 fertilizers and 80 characters are guidelines without a source. So is taking two
  compositions for the same when no figure differs by more than 1% of itself.

The checks find slips, not lies. Whether the label is true, and whether the fertilizer suits your crop, nobody has checked.

## In code

```csharp
using SYT.NPKTools.Catalog;

FertilizerFile file = FertilizerCatalog.Read(File.ReadAllText("my-fertilizers.json"));

foreach (FertilizerProblem problem in file.Problems)
{
    Console.WriteLine($"{(problem.IsError ? "error" : "warning")} in item {problem.Item}: {problem.Message}");
}

if (!file.HasErrors)
{
    IReadOnlyList<Fertilizer> shelf = FertilizerCatalog.ToFertilizers(file.Items);   // for RecipeRequest.Fertilizers
    File.WriteAllText("copy.json", FertilizerCatalog.Write(file.Items));
}
```

- `Read` does not throw for anything a file may hold. `Write` and `ToFertilizers` throw an `ArgumentException` for a list with
  an error, so whatever was written can be read.
- Read and written again, a file comes out the same to the last byte, if `Write` made it. One written by hand has the same
  content afterwards, laid out as above.
- `FertilizerCatalog.BuiltIn` is the built-in catalogue in this form, to put on one list with your own.
- The calculator takes such a list as [`Catalog`](architecture.md#fertilizers-of-your-own).

## Later versions

The reader is strict: a field it does not know is an error. If it were skipped, a misspelt `chelate` would turn a chelate
into a plain salt and nobody would hear of it. So a new field means a new version, and every version ever written will be
read.
