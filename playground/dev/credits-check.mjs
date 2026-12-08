// DEV ONLY: drift check for the curated main-menu credits (FEAT-0057, movie credits). No npm dependencies.
//
//   node playground/dev/credits-check.mjs [--data <mainmenu-credits.json>] [--tsv <vanilla-credits.tsv>]
//
// Defaults: BetterUIX/assets/betteruix/config/mainmenu-credits.json against playground/dev/vanilla-credits-1.22.7.tsv (the
// game's credits screen, GuiScreenCredits VTML of VS 1.22.7, one row per name: section, name, role in parentheses).
// Fails (exit 1) unless every vanilla name sits in the data under a section drawn from its vanilla section ("from"), exactly
// once, or is listed in "omitted" with a reason; the data names no one the game does not (none dropped, none invented).
// Translators must also sit under their language's sub-heading. Exact duplicate TSV rows (the game lists one translator twice)
// count once. Also checks the shape the C# loader will rely on. Re-export the TSV when the game's credits change.

import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const here = path.dirname(fileURLToPath(import.meta.url));
const repo = path.resolve(here, '..', '..');
const arg = (name, fallback) => {
  const i = process.argv.indexOf(name);
  return i > 0 && process.argv[i + 1] ? path.resolve(process.argv[i + 1]) : fallback;
};
const dataPath = arg('--data', path.join(repo, 'BetterUIX', 'assets', 'betteruix', 'config', 'mainmenu-credits.json'));
const tsvPath = arg('--tsv', path.join(here, 'vanilla-credits-1.22.7.tsv'));

/** Vanilla sections whose every name carries a role in game (the curated rows must keep one). */
const ROLE_SECTIONS = new Set(['Active Team Members', 'Former Contributors']);
/** The vanilla section whose role is the language: names sit under a sub-heading of that language. */
const LANGUAGE_SECTION = 'Major Translators';

const errors = [];
const fail = (msg) => errors.push(msg);
const key = (from, name, lang) => (lang === undefined ? `${from} | ${name}` : `${from} | ${lang} | ${name}`);

// ---------- vanilla (TSV) ----------
const tsvLines = fs.readFileSync(tsvPath, 'utf8').replace(/^﻿/, '').split(/\r?\n/).filter((l) => l.length > 0);
if (tsvLines[0] !== 'section\tname\trole') fail(`${tsvPath}: header is '${tsvLines[0]}', expected 'section<TAB>name<TAB>role'.`);
const expected = new Map(); // key -> vanilla row
let tsvRows = 0;
const tsvDuplicates = [];
for (const line of tsvLines.slice(1)) {
  const [section, name, role = ''] = line.split('\t');
  tsvRows++;
  const lang = section === LANGUAGE_SECTION ? role.trim().replace(/^\((.*)\)$/, '$1').trim() : undefined;
  const k = key(section, name, lang);
  if (expected.has(k)) tsvDuplicates.push(k); else expected.set(k, { section, name, role });
}

// ---------- curated data ----------
let doc;
try {
  doc = JSON.parse(fs.readFileSync(dataPath, 'utf8').replace(/^﻿/, ''));
} catch (e) {
  console.error(`credits-check: cannot read ${dataPath}: ${e.message}`);
  process.exit(1);
}
const isText = (v) => typeof v === 'string' && v.length > 0 && v === v.trim();
if (doc.version !== 1) fail(`version is ${JSON.stringify(doc.version)}, expected 1.`);
if (!doc.title || !isText(doc.title.title)) fail('title.title must be a non-empty trimmed string.');
if (doc.title && doc.title.subtitle !== undefined && !isText(doc.title.subtitle)) fail('title.subtitle must be a non-empty trimmed string when given.');
if (!Array.isArray(doc.sections) || doc.sections.length === 0) fail('sections must be a non-empty array.');

const actual = new Map(); // key -> where (first occurrence)
let placed = 0;
/**
 * A data name is the vanilla name, or the vanilla name plus the handle the game prints in its role font before the role
 * ("J. W. Bjerk" + role "(eleazzaar) (One Flower, ...)" -> "J. W. Bjerk (eleazzaar)"); both count as that vanilla name.
 */
const vanillaName = (from, name, lang) => {
  if (expected.has(key(from, name, lang))) return name;
  const m = /^(.*) \(([^()]+)\)$/.exec(name);
  if (!m) return name;
  const row = expected.get(key(from, m[1], lang));
  return row && row.role.trim().startsWith(`(${m[2]}) (`) ? m[1] : name;
};
const place = (from, name, lang, where) => {
  placed++;
  const k = key(from, vanillaName(from, name, lang), lang);
  if (actual.has(k)) fail(`${where}: '${name}' is listed twice for ${from}${lang ? ` (${lang})` : ''} (first at ${actual.get(k)}).`);
  else actual.set(k, where);
};
const checkRows = (rows, from, lang, where) => {
  if (!Array.isArray(rows) || rows.length === 0) { fail(`${where}: rows must be a non-empty array.`); return; }
  rows.forEach((row, r) => {
    const at = `${where} row ${r + 1}`;
    if (row.role !== undefined && !isText(row.role)) fail(`${at}: role must be a non-empty trimmed string when given.`);
    if (ROLE_SECTIONS.has(from) && row.role === undefined) fail(`${at}: names from '${from}' keep a role (the game gives every one).`);
    if (lang !== undefined && row.role !== undefined) fail(`${at}: translator rows carry no role (the language is the sub-heading).`);
    if (!Array.isArray(row.names) || row.names.length === 0) { fail(`${at}: names must be a non-empty array.`); return; }
    row.names.forEach((name) => {
      if (!isText(name)) fail(`${at}: name ${JSON.stringify(name)} must be a non-empty trimmed string.`);
      else place(from, name, lang, at);
    });
  });
};
(doc.sections || []).forEach((section, s) => {
  const where = `sections[${s}] '${section.heading}'`;
  if (!isText(section.heading)) fail(`sections[${s}]: heading must be a non-empty trimmed string.`);
  if (!isText(section.from)) { fail(`${where}: from must name the vanilla section.`); return; }
  const hasRows = section.rows !== undefined;
  const hasGroups = section.groups !== undefined;
  if (hasRows === hasGroups) fail(`${where}: give exactly one of rows or groups.`);
  if (section.from === LANGUAGE_SECTION && !hasGroups) fail(`${where}: translators sit in groups (one sub-heading per language).`);
  if (hasRows) checkRows(section.rows, section.from, section.from === LANGUAGE_SECTION ? '' : undefined, where);
  if (hasGroups) {
    if (!Array.isArray(section.groups) || section.groups.length === 0) { fail(`${where}: groups must be a non-empty array.`); return; }
    section.groups.forEach((group, g) => {
      const at = `${where} group ${g + 1} '${group.subheading}'`;
      if (!isText(group.subheading)) fail(`${where} group ${g + 1}: subheading must be a non-empty trimmed string.`);
      checkRows(group.rows, section.from, section.from === LANGUAGE_SECTION ? group.subheading : undefined, at);
    });
  }
});
const omitted = Array.isArray(doc.omitted) ? doc.omitted : [];
if (doc.omitted !== undefined && !Array.isArray(doc.omitted)) fail('omitted must be an array when given.');
omitted.forEach((o, i) => {
  if (!isText(o.name) || !isText(o.from) || !isText(o.reason)) fail(`omitted[${i}]: name, from and reason must be non-empty trimmed strings.`);
  else {
    const matches = [...expected.values()].filter((v) => v.section === o.from && v.name === o.name);
    if (matches.length === 0) fail(`omitted[${i}]: '${o.name}' is not in vanilla '${o.from}'.`);
    matches.forEach((v) => {
      const lang = v.section === LANGUAGE_SECTION ? v.role.trim().replace(/^\((.*)\)$/, '$1').trim() : undefined;
      place(o.from, o.name, lang, `omitted[${i}]`);
    });
  }
});

// ---------- diff ----------
const missing = [...expected.keys()].filter((k) => !actual.has(k));
const invented = [...actual.keys()].filter((k) => !expected.has(k));
missing.forEach((k) => fail(`missing (in the game, not in the data): ${k}`));
invented.forEach((k) => fail(`not in the game's credits (wrong name, section or language): ${k} at ${actual.get(k)}`));

const perSection = {};
for (const v of expected.values()) perSection[v.section] = (perSection[v.section] || 0) + 1;
console.log(`credits-check: ${path.relative(repo, dataPath)} vs ${path.relative(repo, tsvPath)}`);
console.log(`  vanilla rows ${tsvRows}, distinct ${expected.size} (exact duplicates counted once: ${tsvDuplicates.length ? tsvDuplicates.join('; ') : 'none'})`);
console.log(`  per vanilla section: ${Object.entries(perSection).map(([k, n]) => `${k} ${n}`).join(', ')}`);
console.log(`  placed ${placed - omitted.length} in ${(doc.sections || []).length} sections, omitted ${omitted.length} (${omitted.map((o) => `${o.name}: ${o.reason}`).join('; ') || 'none'})`);
if (errors.length) {
  console.error(`credits-check: FAILED, ${errors.length} problem(s):`);
  errors.forEach((e) => console.error(`  - ${e}`));
  process.exit(1);
}
console.log('credits-check: OK (every vanilla name placed or explicitly omitted; none invented)');
