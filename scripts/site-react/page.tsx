'use client';

// Two calculators on one page, for scripts/site-embed.mjs. scripts/site-smoke.mjs builds it into its copy of samples/react,
// as /two.

import { useState } from 'react';
import { NpkCalculator, type Language, type Recipe } from '../../NpkCalculator';
import shop from './shop.json';

export default function Page() {
  const [theme, setTheme] = useState<'dark' | 'light'>('dark');
  const [one, setOne] = useState<Recipe | null>(null);
  const [two, setTwo] = useState<Recipe | null>(null);

  // Languages as a router has them, which the types alone do not keep out.
  return (
    <main>
      <button onClick={() => setTheme('light')}>Light</button>
      <div id="one">
        <NpkCalculator lang={'de-AT' as Language} onRecipe={setOne} />
        <output>{one?.liters}</output>
      </div>
      <div id="two">
        <NpkCalculator lang={'fr' as Language} theme={theme} catalog={shop} target="N=150 P=30 K=120 Ca=160 Mg=30 L=50" onRecipe={setTwo} />
        <output>{two?.liters}</output>
      </div>
    </main>
  );
}
