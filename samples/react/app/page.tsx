'use client';

// Only because this page does something with the recipe. A page that just shows <NpkCalculator /> needs no 'use client'.

import { useState } from 'react';
import { NpkCalculator, type Language, type Recipe } from '../NpkCalculator';

const languages: Language[] = ['en', 'ru', 'uk', 'nl', 'de', 'es', 'pl', 'tr'];

// Tomato on rock wool, from docs/faq.md, for 50 litres.
const target = 'N=227 P=47 K=371 Ca=216 Mg=58 Fe=0.84 Mn=0.55 Zn=0.33 B=0.32 Cu=0.05 Mo=0.05 L=50';

// Not a fixed number of decimals: a trace of copper would come out as 0.
const show = (amount: number) => amount.toLocaleString('en', { maximumSignificantDigits: 4, useGrouping: false });

export default function Page() {
  const [lang, setLang] = useState<Language>('en');
  const [recipe, setRecipe] = useState<Recipe | null>(null);

  return (
    <main>
      <h1>A feed for tomatoes</h1>
      <p>
        <label>
          Language of the calculator{' '}
          <select value={lang} onChange={event => setLang(event.target.value as Language)}>
            {languages.map(tag => <option key={tag}>{tag}</option>)}
          </select>
        </label>
      </p>

      <NpkCalculator lang={lang} target={target} onRecipe={setRecipe} />

      {recipe && (
        <section>
          <h2>To weigh for {recipe.liters} L</h2>
          <ul>
            {recipe.fertilizers.map(({ name, grams }) => <li key={name}>{name}: {show(grams)} g</li>)}
          </ul>
          {recipe.status === 'approximate' && <p>Up to {show(recipe.worstDeviation * 100)}% off the target.</p>}
          {recipe.warnings.map(({ element, actual, limit }) => (
            <p key={element} role="alert">{element}: {show(actual)} ppm, more than the {show(limit)} ppm advised.</p>
          ))}
        </section>
      )}
    </main>
  );
}
