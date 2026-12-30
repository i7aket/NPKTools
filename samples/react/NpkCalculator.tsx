'use client';

// The fertilizer calculator of https://lab.mixsystems.net/npk/ as a component, for React 18 or newer. There is no package:
// copy this file. What the calculator takes and tells is described in
// https://github.com/i7aket/NPKTools/blob/main/docs/embed.md

import { useEffect, useRef, useState } from 'react';

const calculator = 'https://lab.mixsystems.net';

const languages = ['en', 'ru', 'uk', 'nl', 'de', 'es', 'pl', 'tr'] as const;
export type Language = (typeof languages)[number];

/** What to weigh, and what the solution then holds. */
export type Recipe = {
  status: 'exact' | 'approximate';
  /** The largest miss, as a share of the target: 0.1 is 10 %. */
  worstDeviation: number;
  liters: number;
  fertilizers: { id: string | null; name: string; grams: number }[];
  /** In ppm. The target is null for an element nobody asked for. */
  elements: { element: string; target: number | null; actual: number }[];
  /** What there is more of than is safe, in ppm. If you show the recipe, show these too. */
  warnings: { element: string; actual: number; limit: number }[];
};

type Props = {
  lang?: Language;
  theme?: 'auto' | 'light' | 'dark';
  /** What to open with, in ppm and litres: "N=150 P=50 K=210 Ca=160 Mg=50 L=20". */
  target?: string;
  /** A file of fertilizers to offer instead of the built-in salts, as text or parsed. */
  catalog?: string | object;
  /** Called after every calculation, with null when there is no recipe. */
  onRecipe?: (recipe: Recipe | null) => void;
};

export function NpkCalculator({ lang = 'en', theme = 'auto', target, catalog, onRecipe }: Props) {
  const frame = useRef<HTMLIFrameElement>(null);
  const [height, setHeight] = useState(600);

  // The types do not keep a router from handing over "de-AT" or "fr", and there is no page for those.
  const tag = languages.find(known => known === String(lang).split('-')[0].toLowerCase()) ?? 'en';

  // The first address stays. With another one the calculator would begin anew, without what the visitor has typed in.
  const [src] = useState(`${calculator}/npk/embed/v1/${encodeURIComponent(tag)}/#${encodeURIComponent(theme)}`);

  useEffect(() => {
    const listen = ({ origin, source, data }: MessageEvent) => {
      // Any page can send this one a message.
      if (origin !== calculator || source !== frame.current?.contentWindow || data?.v !== 1) return;

      if (data.type === 'npktools:recipe') onRecipe?.(data.recipe);
      if (data.type === 'npktools:height' && Number.isFinite(data.px) && data.px > 0) {
        setHeight(Math.min(Math.ceil(data.px), 20000));
      }
    };
    window.addEventListener('message', listen);
    return () => window.removeEventListener('message', listen);
  }, [onRecipe]);

  useEffect(() => {
    const element = frame.current;
    const ask = () => {
      // Until the calculator arrives there is an empty document in the frame, which this page may look into.
      if (!element || element.contentDocument) return;
      element.contentWindow?.postMessage({ type: 'npktools:init', v: 1, lang: tag, theme, target, catalog }, calculator);
    };

    // A frame that came with the page from the server may have loaded before this runs.
    ask();
    element?.addEventListener('load', ask);
    return () => element?.removeEventListener('load', ask);
  }, [tag, theme, target, catalog]);

  return (
    <iframe ref={frame} src={src} title="NPKTools" loading="lazy" style={{ display: 'block', width: '100%', height, border: 0 }} />
  );
}
