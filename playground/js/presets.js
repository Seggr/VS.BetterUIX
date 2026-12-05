// Theme presets: complete theme files under themes/ (same schema and byte format as theme.default.json).
// The selected preset is the base the theme editor edits on top of, and what Reset returns to.

import { clone, parseTheme } from './theme.js';

export const PRESETS = [
  { id: 'default', label: 'Default (dark)', file: 'theme.default.json' },
  { id: 'ember-ash', label: 'Ember & Ash', file: 'themes/ember-ash.json' },
  { id: 'rustbound', label: 'Rustbound', file: 'themes/rustbound.json' },
  { id: 'grave-moss', label: 'Grave Moss', file: 'themes/grave-moss.json' },
  { id: 'ash-blood', label: 'Ash & Blood', file: 'themes/ash-blood.json' },
];

export const findPreset = (id) => PRESETS.find((p) => p.id === id) ?? null;

/**
 * Loads a preset. 'default' is the already-loaded theme.default.json; the others are fetched and parsed
 * with UixThemeJson rules (missing keys fall back to the default theme, invalid values throw).
 */
export async function loadPreset(id, defaultTheme) {
  const preset = findPreset(id);
  if (!preset) throw new Error(`Unknown preset '${id}'.`);
  if (preset.id === 'default') return clone(defaultTheme);
  const res = await fetch(preset.file, { cache: 'no-store' });
  if (!res.ok) throw new Error(`${preset.file}: HTTP ${res.status}`);
  return parseTheme(await res.text(), defaultTheme);
}
