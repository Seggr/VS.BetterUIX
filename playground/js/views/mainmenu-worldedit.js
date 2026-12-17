// Main menu, Worlds window sub-screens (decision 12, "same shell for Modify World / New World"): SHOWCASE for the user's
// review, no C# yet. Vanilla GuiScreenSingleplayerModify, GuiScreenWorldCustomize and GuiScreenSingleplayerNewWorld redrawn
// INSIDE the Worlds window (views/mainmenu-worlds.js): same window rect, title bar "Worlds" + close (= home), the 34 px tab
// strip slot becomes a header row (back button = Escape, screen title, context), the same footer (utilities left, secondary +
// primary right, utilities collapse to icons), the Worlds modal pattern (scrim + dialog) for confirmations, and the in-game
// settings window's form language for the rows (label + short description left, control in a right column, page list with
// search on the left). Every vanilla function is kept (inventory in worldedit-mock.md in the session notes); BetterMods'
// playstyle additions (custom presets on Create New World, Save / Delete playstyle, the customize dropdown names) included.
// Geometry, style alphas and the vanilla rules: js/mainmenu-worldedit-consts.js. Everything only reports what the game would do.
//
// Used by views/interfaces.js: worldEditSection(theme) (one section) and wireWorldEdit(root, report) (in mount).

import { btn, esc, icon, number, search, section, select, slider } from './_html.js';
import { initWidgets } from '../widgets/index.js';
import * as I from '../interfaces.js';
import * as W from '../mainmenu-worlds-consts.js';
import * as E from '../mainmenu-worldedit-consts.js';
import { BUTTON_METRICS, NAVIGATION_METRICS, navListPreferredWidth, rowGrow } from '../controls-consts.js';
import { themeToCssVars } from '../theme.js';
import { relayoutWhenFontsReady } from '../font-load.js';

// Own stylesheet (kept out of the shared controls.css / index.html while in showcase phase).
const CSS_HREF = new URL('../../css/mainmenu-worldedit.css', import.meta.url).href;
if (typeof document !== 'undefined' && !document.querySelector('link[data-we-css]')) {
  const link = document.createElement('link');
  link.rel = 'stylesheet';
  link.href = CSS_HREF;
  link.dataset.weCss = '';
  document.head.appendChild(link);
}

// ---------- vanilla data (VSSurvivalMod / VSCreativeMod world config + en.json, 1.22.7) ----------

const PLAYER = 'Tobias';
const NOW = new Date('2026-12-05T18:00:00');

/** Customize pages: page 0 holds vanilla's top fields (playstyle, world height, seed), then the world config categories. */
const PAGES = [
  ['world', 'Playstyle and world', 'sliders'],
  ['spawnndeath', 'Player spawn and death', 'heart'],
  ['survivalchallenges', 'Survival challenges', 'shield'],
  ['temporalstability', 'Temporal stability', 'clock'],
  ['worldgen', 'World generation', 'map'],
  ['multiplayer', 'Multiplayer', 'user'],
];
const PAGE_NAME = Object.fromEntries(PAGES.map(([k, n]) => [k, n]));

const dd = (cat, code, def, values, names, label, desc, onlyDuringWorldCreate = false) => ({ cat, code, type: 'dropdown', default: def, values, names, label, desc, onlyDuringWorldCreate });
const bo = (cat, code, def, label, desc) => ({ cat, code, type: 'bool', default: def, values: ['true', 'false'], label, desc });
const pct = (vals) => vals.map((v) => `${Math.round(Number(v) * 100)}%`);
const SPEED7 = ['2', '1.5', '1.25', '1', '0.75', '0.5', '0.25'];
const SPEED7N = ['Very fast (200%)', 'Fast (150%)', 'Slightly faster (125%)', 'Normal (100%)', 'Slightly slower (75%)', 'Slower (50%)', 'Much slower (25%)'];
const SIZES_V = ['8192000', '4096000', '2048000', '1024000', '600000', '512000', '384000', '256000', '102400', '51200', '25600', '10240', '5120', '1024', '512', '384', '256', '128', '64', '32'];
const SIZES_N = ['8 mil blocks', '4 mil blocks', '2 mil blocks', '1 mil blocks', '600k blocks', '512k blocks', '384k blocks', '256k blocks', '102k blocks', '51k blocks', '25k blocks', '10k blocks', '5120 blocks', '1024 blocks', '512 blocks', '384 blocks', '256 blocks', '128 blocks', '64 blocks', '32 blocks'];
const RARITY = ['Very common', 'Common', 'Uncommon', 'Rare', 'Very Rare', 'Extremly rare', 'Never'];
const REALISTIC_ONLY = ' Only applies if Climate Distribution is set to Realistic.';

/** Every world config attribute shown on vanilla's customize screen, in vanilla order (file order grouped by category). */
const ATTRS = [
  dd('spawnndeath', 'gameMode', 'survival', ['survival', 'creative'], ['Survival', 'Creative'], 'Game mode', 'Creative mode: infinite blocks, infinite health, can fly and use the world edit tools. Survival mode: limited blocks, limited health, cannot fly.'),
  dd('spawnndeath', 'playerlives', '-1', ['1', '2', '3', '4', '5', '10', '20', '-1'], ['1', '2', '3', '4', '5', '10', '20', 'Infinite'], 'Player lives', 'The number of times the player can die in this world before permanent death. Infinite is normal, 1 is hardcore mode.'),
  dd('spawnndeath', 'startingClimate', 'temperate', ['hot', 'warm', 'temperate', 'cool', 'icy'], ['Hot (28-32°C)', 'Warm (19-23 °C)', 'Temperate (6-14 °C)', 'Cool (-5 to 1 °C)', 'Icy (-15 to -10°C)'], 'Starting climate', `The approximate general climate conditions (based on latitude) which the player will start out in.${REALISTIC_ONLY}`, true),
  dd('spawnndeath', 'spawnRadius', '50', ['10000', '5000', '2500', '1000', '500', '250', '100', '50', '25', '0'], ['10000 blocks', '5000 blocks', '2500 blocks', '1000 blocks', '500 blocks', '250 blocks', '100 blocks', '50 blocks', '25 blocks', '0 blocks'], 'Random respawn radius', 'When a new player joins or dies without setting a new spawn point, this is the radius around the map center inside which the player randomly spawns.'),
  dd('spawnndeath', 'graceTimer', '0', ['10', '5', '4', '3', '2', '1', '0'], ['10 days before monsters appear', '5 days before monsters appear', '4 days before monsters appear', '3 days before monsters appear', '2 days before monsters appear', '1 day before monsters appear', 'No timer. Monsters spawn right away.'], 'Grace timer', 'How many days before mobs begin to spawn.', true),
  dd('spawnndeath', 'deathPunishment', 'drop', ['drop', 'keep'], ['Drop inventory contents', 'Keep inventory contents'], 'Death punishment', 'Whether or not to keep your inventory when you die (default: lose inventory).'),
  dd('spawnndeath', 'droppedItemsTimer', '600', ['300', '600', '1200', '1800', '3600'], ['5 minutes', '10 minutes', '20 minutes', '30 minutes', '1 hour'], 'Timer for items dropped on death', 'If you drop your inventory contents when you die, how long (in real world time) the dropped items will remain before being automatically de-spawned.'),
  dd('survivalchallenges', 'seasons', 'enabled', ['enabled', 'spring', 'summer', 'fall', 'winter'], ['Enabled', 'Off, always spring', 'Off, always summer', 'Off, always fall', 'Off, always winter'], 'Seasons', 'Seasonal temperature changes and snow accumulation.'),
  dd('survivalchallenges', 'daysPerMonth', '9', ['30', '20', '12', '9', '6', '3'], ['30 days (24 real life hours)', '20 days (16 real life hours)', '12 days (9.6 real life hours)', '9 days (7.2 real life hours)', '6 days (4.8 real life hours)', '3 days (2.4 real life hours)'], 'Days per month', 'Amount of days each in-game month should have. This determines the length of a year and the length of seasons. One year is always 12 months.'),
  dd('survivalchallenges', 'harshWinters', 'true', ['true', 'false'], ['Enabled', 'Disabled'], 'True winters', 'When enabled, cold temperatures will damage crops, reduce animal spawn during winter and reduce meat harvested from animals.'),
  dd('survivalchallenges', 'blockGravity', 'sandgravel', ['sandgravel', 'sandgravelsoil'], ['Sand and gravel', 'Sand, gravel and soil with sideways instability'], 'Block gravity', 'Which blocks should fall down if they are not supported by a block below.'),
  dd('survivalchallenges', 'caveIns', 'off', ['off', 'on'], ['Disabled', 'Enabled'], 'Cave-ins', 'Causes unstable rock to collapse when mined.'),
  bo('survivalchallenges', 'allowFallingBlocks', 'true', 'Allow falling blocks', 'Allows unstable blocks to fall.'),
  bo('survivalchallenges', 'allowFireSpread', 'true', 'Allow fire spread', 'Allows fire to spread to other flammable blocks.'),
  bo('survivalchallenges', 'lightningFires', 'false', 'Fire from lightning', 'Whether a lightning strike should ignite a fire without protection from lightning rods.'),
  bo('survivalchallenges', 'allowUndergroundFarming', 'false', 'Allow underground farming', 'On: crops can be grown below sea level with artificial light. Off: each meter below sea level incurs a 1 light level penalty.'),
  bo('survivalchallenges', 'noLiquidSourceTransport', 'false', 'Prevent liquid source transport by buckets', 'On: buckets cannot be used to create new water source blocks.'),
  dd('survivalchallenges', 'playerHealthPoints', '15', ['5', '10', '15', '20', '25', '30', '35'], ['5 hp', '10 hp', '15 hp', '20 hp', '25 hp', '30 hp', '35 hp'], 'Player health points', 'How many base health points the player starts out with, excluding the extra health points gained from the nutrition system.'),
  dd('survivalchallenges', 'playerHealthRegenSpeed', '1', SPEED7, SPEED7N, 'Health regeneration rate', 'The rate at which the player regenerates health (default: Normal).'),
  dd('survivalchallenges', 'playerHungerSpeed', '1', SPEED7, SPEED7N, 'Hunger rate', 'The rate at which the player gets hungry (default: Normal).'),
  dd('survivalchallenges', 'lungCapacity', '40000', ['10000', '20000', '30000', '40000', '60000', '120000', '3600000'], ['10 seconds', '20 seconds', '30 seconds', '40 seconds', '60 seconds', '2 minutes', '60 minutes'], 'Lung capacity', 'How long you can breathe underwater.'),
  dd('survivalchallenges', 'bodyTemperatureResistance', '0', ['-40', '-30', '-25', '-20', '-15', '-10', '-5', '0', '5', '10', '15', '20'], ['-40', '-30', '-25', '-20', '-15', '-10', '-5', '0', '5', '10', '15', '20'], 'Body temperature hardiness', 'The outside temperature the player can withstand without clothing, when dry and standing still.'),
  dd('survivalchallenges', 'playerMoveSpeed', '1.5', ['2', '1.75', '1.5', '1.25', '1', '0.75'], ['Fast', 'Slightly faster', 'Normal', 'Slightly slower', 'Slower', 'Much slower'], 'Walk speed', 'The speed at which the player normally moves around (default: Normal). Character class and armor also affect it.'),
  dd('survivalchallenges', 'creatureHostility', 'aggressive', ['aggressive', 'passive', 'off'], ['Aggressive', 'Passive', 'Never hostile'], 'Creature hostility', 'Aggressive: wolves, drifters and locusts attack on sight. Passive: creatures only attack when provoked. Never hostile: creatures never fight back.'),
  dd('survivalchallenges', 'creatureStrength', '1', ['4', '2', '1.5', '1', '0.5', '0.25'], ['Deadly (400%)', 'Very Strong (200%)', 'Strong (150%)', 'Normal (100%)', 'Weak (50%)', 'Very weak (25%)'], 'Creature strength', 'How much damage a creature should inflict, e.g. at 200% creatures do twice the usual damage (default: 100%).'),
  dd('survivalchallenges', 'creatureSwimSpeed', '2', ['0.5', '0.75', '1', '1.25', '1.5', '1.75', '2', '3'], pct(['0.5', '0.75', '1', '1.25', '1.5', '1.75', '2', '3']), 'Creature swim speed', 'Affects overall swim speed of all creatures.'),
  dd('survivalchallenges', 'foodSpoilSpeed', '1', ['4', '3', '2', '1.5', '1.25', '1', '0.75', '0.5', '0.25'], pct(['4', '3', '2', '1.5', '1.25', '1', '0.75', '0.5', '0.25']), 'Food spoilage rate', 'How fast food should spoil (default: 100%).'),
  dd('survivalchallenges', 'saplingGrowthRate', '1', ['16', '8', '4', '2', '1.5', '1', '0.75', '0.5', '0.25'], ['Extremely slow (16x)', 'Much slower (8x)', 'Slower (4x)', 'Somewhat slower (2x)', 'Slightly slower (1.5x)', 'Normal (1x)', 'Slightly faster (0.75x)', 'Faster (0.5x)', 'Much faster (0.25x)'], 'Tree sapling growth time', 'Affects how much time is needed before a sapling grows into a full tree.'),
  dd('survivalchallenges', 'toolDurability', '1', ['4', '3', '2', '1.5', '1.25', '1', '0.75', '0.5'], pct(['4', '3', '2', '1.5', '1.25', '1', '0.75', '0.5']), 'Tool durability', 'How long tools should last until they break (default: 100%).'),
  dd('survivalchallenges', 'toolMiningSpeed', '1', ['3', '2', '1.5', '1.25', '1', '0.75', '0.5', '0.25'], pct(['3', '2', '1.5', '1.25', '1', '0.75', '0.5', '0.25']), 'Tool mining speed', 'How fast tools should break blocks (default: 100%).'),
  dd('survivalchallenges', 'propickNodeSearchRadius', '0', ['0', '2', '4', '6', '8'], ['Disabled', '2 blocks', '4 blocks', '6 blocks', '8 blocks'], 'Prospecting Pick node search radius', 'When the Node Search mode is enabled, a detected node guarantees the ore is within the specified range.'),
  dd('survivalchallenges', 'microblockChiseling', 'stonewood', ['off', 'stonewood', 'all'], ['Off', 'Stone and Wood', 'Most cubic blocks'], 'Microblock chiseling', 'If enabled, the chisel can be used to carve and change the shape of blocks.'),
  bo('survivalchallenges', 'allowCoordinateHud', 'true', 'Coordinate overlay', 'Whether to allow the use of the coordinate overlay (toggled via Ctrl+V by default).'),
  bo('survivalchallenges', 'allowMap', 'true', 'World map', 'Whether to allow the use of the world map.'),
  bo('survivalchallenges', 'colorAccurateWorldmap', 'false', 'Color-accurate World map', 'If activated, the world map is rendered with the authentic block colors, otherwise it looks like a medieval world map.'),
  bo('survivalchallenges', 'loreContent', 'true', 'Lore content', 'Whether to generate lore related content or anything related to previous human history.'),
  dd('survivalchallenges', 'clutterObtainable', 'ifrepaired', ['ifrepaired', 'yes', 'no'], ['Only if first repaired using glue', 'Yes, simply by breaking them', 'No, they always shatter'], 'Clutter obtainable', 'Can the player obtain clutter blocks from ruins by breaking them?'),
  bo('temporalstability', 'temporalStability', 'true', 'Temporal stability', 'Enables or disables the temporal stability game mechanic.'),
  dd('temporalstability', 'temporalStorms', 'sometimes', ['off', 'veryrare', 'rare', 'sometimes', 'often', 'veryoften'], ['Off', 'Every 30-40 days, increase strength/frequency by 2.5% each time, capped at +25%', 'Approx. every 20-30 days, increase strength/frequency by 5% each time, capped at +50%', 'Approx. every 10-20 days, increase strength/frequency by +10% each time, capped at 100%', 'Approx. every 5-10 days, increase strength/frequency by 15% each time, capped at +150%', 'Approx. every 3-6 days, increase strength/frequency by 20% each time, capped at +200%'], 'Temporal storms', 'How often temporal storms should occur.'),
  dd('temporalstability', 'tempstormDurationMul', '1', SPEED7, ['Much longer (200%)', 'Longer (150%)', 'Slightly longer (125%)', 'Normal (100%)', 'Slightly shorter (75%)', 'Shorter (50%)', 'Much Shorter (25%)'], 'Temporal storm length', 'How long a temporal storm should last.'),
  dd('temporalstability', 'temporalRifts', 'visible', ['off', 'invisible', 'visible'], ['Off', 'Invisible', 'Visible'], 'Temporal Rifts', 'Temporal rifts cause Drifters to appear on the world surface. Invisible rifts spawn drifters but cannot be seen or heard.'),
  dd('temporalstability', 'temporalGearRespawnUses', '1', ['-1', '20', '10', '5', '4', '3', '2', '1'], ['Infinite', '20 times', '10 times', '5 times', '4 times', '3 times', '2 times', 'One time'], 'Temporal gear respawn uses', 'How often a spawn point set with the temporal gear can be used for respawning.'),
  dd('temporalstability', 'temporalStormSleeping', '1', ['0', '1'], ['Disallowed', 'Allowed'], 'Sleeping during temporal storms', 'Are players allowed to sleep during temporal storms, and so miss all the fun?'),
  dd('worldgen', 'worldClimate', 'realistic', ['realistic', 'patchy'], ['Realistic', 'Patchy'], 'Climate distribution', 'Realistic: cold towards north, hot towards south (recommended). Patchy: random patches of hot and cold.', true),
  dd('worldgen', 'landcover', '0.975', ['0', '0.1', '0.2', '0.3', '0.4', '0.5', '0.6', '0.7', '0.8', '0.9', '0.95', '0.975', '1'], ['~0%', '10%', '20%', '30%', '40%', '50%', '60%', '70%', '80%', '90%', '95%', '97.5%', '100%'], 'Landcover', 'How much percent of the world should be land. The rest is ocean.', true),
  dd('worldgen', 'oceanscale', '5', ['0.1', '0.25', '0.5', '0.75', '1', '1.25', '1.5', '1.75', '2', '3', '4', '5'], pct(['0.1', '0.25', '0.5', '0.75', '1', '1.25', '1.5', '1.75', '2', '3', '4', '5']), 'Landcover scale', 'Determines how much ocean will be between pieces of land.', true),
  dd('worldgen', 'upheavelCommonness', '0.3', ['0', '0.1', '0.2', '0.3', '0.4', '0.5', '0.6', '0.7', '0.8', '0.9', '1'], pct(['0', '0.1', '0.2', '0.3', '0.4', '0.5', '0.6', '0.7', '0.8', '0.9', '1']), 'Upheaval rate', 'How common geologic upheaval should be. Produces large scale hilly terrain.', true),
  dd('worldgen', 'geologicActivity', '0.05', ['0', '0.05', '0.1', '0.2', '0.4'], ['None', 'Rare', 'Uncommon', 'Common', 'Very Common'], 'Geologic Activity', 'High geologic activity means hot springs and lava closer to the surface.', true),
  dd('worldgen', 'landformScale', '1.0', ['0.2', '0.4', '0.6', '0.8', '1.0', '1.2', '1.4', '1.6', '1.8', '2', '3'], pct(['0.2', '0.4', '0.6', '0.8', '1.0', '1.2', '1.4', '1.6', '1.8', '2', '3']), 'Landform scale', 'An increased landform scale means the same landform occupies a larger area: wider mountains, lakes and flat lands.', true),
  dd('worldgen', 'worldWidth', '1024000', SIZES_V, SIZES_N, 'World width', 'How wide the world map should be (X axis, West-East).', true),
  dd('worldgen', 'worldLength', '1024000', SIZES_V, SIZES_N, 'World length', 'How long the world map should be (Z axis, North-South).', true),
  dd('worldgen', 'worldEdge', 'traversable', ['blocked', 'traversable'], ['Blocked', 'Traversable (Can fall down)'], 'World edge', 'What should happen when a player or a creature walks over the edge of the world.'),
  dd('worldgen', 'polarEquatorDistance', '50000', ['800000', '400000', '200000', '100000', '50000', '25000', '15000', '10000', '5000'], ['800k blocks', '400k blocks', '200k blocks', '100k blocks', '50k blocks', '25k blocks', '15k blocks', '10k blocks', '5000 blocks'], 'Polar-Equator distance', `How far (in blocks) a player must walk to reach the equator starting from polar regions.${REALISTIC_ONLY}`, true),
  dd('worldgen', 'storyStructuresDistScaling', '1', ['0.15', '0.25', '0.5', '0.75', '1', '1.5', '2', '3'], pct(['0.15', '0.25', '0.5', '0.75', '1', '1.5', '2', '3']), 'Story structures distance scaling', 'If lore content is enabled, how far you have to travel to reach the story locations.', true),
  dd('worldgen', 'globalTemperature', '1', ['4', '2', '1.5', '1', '0.75', '0.5', '0.25'], ['Scorching hot', 'Very hot', 'Hot', 'Normal', 'Cold', 'Very Cold', 'Snowball earth'], 'Global temperature', 'Changes the world wide temperature. Low or high temperatures might be difficult or impossible to survive.', true),
  dd('worldgen', 'globalPrecipitation', '1', ['4', '2', '1.5', '1', '0.5', '0.25', '0.1'], ['Super humid', 'Very humid', 'Humid', 'Normal', 'Semi-Arid', 'Arid', 'Hyperarid'], 'Global precipitation', 'Changes the world wide precipitation levels. Extreme aridity or humidity might be difficult or impossible to survive.', true),
  dd('worldgen', 'globalForestation', '0', ['1', '0.9', '0.75', '0.5', '0.25', '0', '-0.25', '-0.5', '-0.75', '-0.9', '-1'], ['Forest World (+100%)', 'Extremely forested (+90%)', 'Very highly forested (+75%)', 'Highly forested (+50%)', 'Somewhat more forest (+25%)', 'Normal', 'Somewhat less forest (-25%)', 'Significantly less forested (-50%)', 'Much less forested (-75%)', 'Near Tree-less (-90%)', 'Tree-less World (-100%)'], 'Forestation & shrubs', 'Changes the amount of forests and shrubs to be generated.', true),
  dd('worldgen', 'globalDepositSpawnRate', '1', ['3', '2', '1.8', '1.6', '1.4', '1.2', '1', '0.8', '0.6', '0.4', '0.2'], pct(['3', '2', '1.8', '1.6', '1.4', '1.2', '1', '0.8', '0.6', '0.4', '0.2']), 'Global deposit spawn rate', 'Affects the spawn rate of all ores. Does not affect areas devoid of certain minerals.'),
  dd('worldgen', 'surfaceCopperDeposits', '0.12', ['1', '0.5', '0.2', '0.12', '0.05', '0.015', '0'], RARITY, 'Surface copper deposit frequency', 'How often surface copper deposits should spawn.'),
  dd('worldgen', 'surfaceTinDeposits', '0.007', ['0.5', '0.25', '0.12', '0.03', '0.014', '0.007', '0'], RARITY, 'Surface tin deposit frequency', 'How often surface tin deposits should spawn.'),
  dd('worldgen', 'snowAccum', 'true', ['true', 'false'], ['Enabled', 'Disabled'], 'Snow and ice', 'When enabled, snow accumulates in cold snowy weather and water freezes; both melt at warm temperatures.'),
  bo('multiplayer', 'allowLandClaiming', 'true', 'Land claiming', 'Whether to allow the land claiming system, which lets players deny other players access to areas of the world.'),
  bo('multiplayer', 'classExclusiveRecipes', 'true', 'Class exclusive recipes', 'If enabled, some crafting recipes become exclusive to certain character classes (recommended).'),
  bo('multiplayer', 'auctionHouse', 'true', 'Auction house', 'Whether to allow the use of the server wide auction house at traders.'),
  // A non-core mod's attributes (stand-ins): vanilla draws the label in the warning colour and adds "This attribute was added by
  // {mod}." to the hover text. They show every control type vanilla supports besides dropdown / switch.
  { cat: 'spawnndeath', code: 'respawnDelay', type: 'intinput', default: '5', min: 0, max: 60, label: 'Respawn delay (seconds)', desc: 'Seconds before the respawn button becomes active.', mod: 'Sample Wildlife' },
  { cat: 'survivalchallenges', code: 'wolfPackSize', type: 'intrange', default: '3', min: 1, max: 8, step: 1, alarm: 6, label: 'Wolf pack size', desc: 'Largest number of wolves spawning together. Above 6 packs get dangerous.', mod: 'Sample Wildlife' },
  { cat: 'survivalchallenges', code: 'huntingTrophies', type: 'bool', default: 'true', values: ['true', 'false'], label: 'Hunting trophies', desc: 'Large animals can drop a mountable trophy.', mod: 'Sample Wildlife', onlyDuringWorldCreate: true },
];
const ATTR = Object.fromEntries(ATTRS.map((a) => [a.code, a]));

/** Vanilla playstyles (listOrder order) + BetterMods' custom presets (appended after vanilla's sort; stand-ins). */
const PLAYSTYLES = [
  { code: 'surviveandbuild', title: 'Standard', icon: 'pickaxe', desc: 'The default survival experience of Vintage Story. Balanced exploration, building and survival.',
    config: { worldClimate: 'realistic', gameMode: 'survival', temporalStability: 'true', temporalStorms: 'sometimes', graceTimer: '0', microblockChiseling: 'stonewood', polarEquatorDistance: '100000', lungCapacity: '40000', harshWinters: 'true', daysPerMonth: '9', saplingGrowthRate: '1', propickNodeSearchRadius: '6', allowUndergroundFarming: 'false', allowFallingBlocks: 'true', allowFireSpread: 'true', temporalGearRespawnUses: '20', temporalStormSleeping: '0', clutterObtainable: 'ifrepaired' } },
  { code: 'exploration', title: 'Exploration', icon: 'compass', desc: 'For players that do not enjoy combat or a significant focus on survival. Greater focus on exploration and building, less focus on survival.',
    config: { worldClimate: 'realistic', gameMode: 'survival', microblockChiseling: 'all', deathPunishment: 'keep', graceTimer: '5', creatureHostility: 'passive', playerHealthPoints: '20', playerHungerSpeed: '0.5', playerHealthRegenSpeed: '1', foodSpoilSpeed: '0.5', lungCapacity: '120000', toolDurability: '2', saplingGrowthRate: '0.5', playerMoveSpeed: '1.25', temporalStability: 'false', temporalStorms: 'off', surfaceCopperDeposits: '0.2', surfaceTinDeposits: '0.03', globalDepositSpawnRate: '1.6', propickNodeSearchRadius: '8', polarEquatorDistance: '50000', harshWinters: 'false', allowUndergroundFarming: 'true', allowFallingBlocks: 'true', allowFireSpread: 'true', temporalGearRespawnUses: '-1', temporalStormSleeping: '1', classExclusiveRecipes: 'false', clutterObtainable: 'yes' } },
  { code: 'wildernesssurvival', title: 'Wilderness Survival', icon: 'sword', desc: 'For players that enjoy challenging combat and survival mechanics. Greater focus on survival, less on exploration and building. Respawn randomly within 5000 blocks upon death.',
    config: { worldClimate: 'realistic', gameMode: 'survival', microblockChiseling: 'off', deathPunishment: 'drop', bodyTemperatureResistance: '10', blockGravity: 'sandgravelsoil', caveIns: 'on', allowFallingBlocks: 'true', allowFireSpread: 'true', creatureHostility: 'aggressive', playerHealthPoints: '10', creatureStrength: '1.5', playerHungerSpeed: '1.25', playerHealthRegenSpeed: '1', lungCapacity: '20000', foodSpoilSpeed: '1.25', graceTimer: '0', allowCoordinateHud: 'false', allowMap: 'false', allowLandClaiming: 'false', surfaceCopperDeposits: '0.05', surfaceTinDeposits: '0', saplingGrowthRate: '2', temporalStability: 'true', temporalStorms: 'often', polarEquatorDistance: '100000', harshWinters: 'true', daysPerMonth: '9', spawnRadius: '5000', allowUndergroundFarming: 'false', noLiquidSourceTransport: 'true', temporalGearRespawnUses: '3', temporalStormSleeping: '0', clutterObtainable: 'ifrepaired', lightningFires: 'true' } },
  { code: 'homosapiens', title: 'Homo sapiens', icon: 'leaf', desc: 'Removes all lore content and evidence of current or past civilizations. You are the first and only human on the planet. Stronger focus on realistic survival.',
    config: { worldClimate: 'realistic', gameMode: 'survival', deathPunishment: 'drop', bodyTemperatureResistance: '5', blockGravity: 'sandgravelsoil', allowFallingBlocks: 'true', allowFireSpread: 'true', creatureHostility: 'aggressive', playerHealthPoints: '10', creatureStrength: '1.5', playerHungerSpeed: '1', playerHealthRegenSpeed: '1', lungCapacity: '30000', foodSpoilSpeed: '1.25', graceTimer: '0', allowCoordinateHud: 'false', allowMap: 'false', allowLandClaiming: 'false', surfaceCopperDeposits: '0.05', surfaceTinDeposits: '0', saplingGrowthRate: '2', temporalStorms: 'off', polarEquatorDistance: '200000', harshWinters: 'true', daysPerMonth: '9', allowUndergroundFarming: 'false', noLiquidSourceTransport: 'true', spawnRadius: '5000', temporalGearRespawnUses: '0', temporalStormSleeping: '0', temporalRifts: 'off', temporalStability: 'false', loreContent: 'false', clutterObtainable: 'no' } },
  { code: 'creativebuilding', title: 'Creative Building', icon: 'hammer', desc: 'Flat and empty terrain with unlimited blocks, the ability to fly and world editing tools.',
    config: { worldClimate: 'superflat', gameMode: 'creative', hoursPerDay: '2400', cloudypos: '0.5', temporalStability: 'false', temporalStorms: 'off', snowAccum: 'false', colorAccurateWorldmap: 'true', temporalRifts: 'off', loreContent: 'false' } },
  // BetterMods (CustomPlaystyles): title = the preset's name, RightTopText = Custom / By <author> / From a mod / Unavailable,
  // DetailText = description + "Based on <base>, world height <h>.".
  { code: 'bettermods:cozy-homestead', title: 'Cozy Homestead', icon: 'home', tag: 'Custom', custom: true, height: 320, base: 'Standard',
    desc: 'Mild winters and slow food spoilage, for building.', config: { worldClimate: 'realistic', gameMode: 'survival', harshWinters: 'false', foodSpoilSpeed: '0.5', temporalStorms: 'rare', daysPerMonth: '12' } },
  { code: 'bettermods:hardcore-nights', title: 'Hardcore Nights', icon: 'moon', tag: 'By Ramona', readOnly: true, height: 256, base: 'Wilderness Survival',
    desc: 'One life, aggressive creatures and long temporal storms.', config: { worldClimate: 'realistic', gameMode: 'survival', playerlives: '1', creatureHostility: 'aggressive', creatureStrength: '2', temporalStorms: 'veryoften', tempstormDurationMul: '1.5' } },
  { code: 'bettermods:tropical-isles', title: 'Tropical Isles', icon: 'sun', tag: 'Unavailable', unusable: true, base: 'Standard',
    desc: 'Needs the mod "Tropical Islands", which is not enabled.', config: {} },
];
const PS = Object.fromEntries(PLAYSTYLES.map((p) => [p.code, p]));
const psDetail = (p) => (p.unusable ? p.desc : p.base ? `${p.desc} Based on ${p.base}, world height ${p.height}.` : p.desc);

const WORLD = {
  name: 'Rivermouth', file: 'Rivermouth.vcdbs', seed: '1734563912', seconds: 148320, createdWith: '1.21.6', createdBy: PLAYER,
  playstyle: 'surviveandbuild', height: 256, size: '1024000 x 256 x 1024000',
  custom: { temporalStorms: 'rare', daysPerMonth: '12', foodSpoilSpeed: '0.75' },
};
const CORRUPT = { name: '', file: 'island-backup.vcdbs', corrupt: true };

/** Vanilla lang (English). */
const T = {
  window: 'Worlds',
  modify: 'Modify World',
  customize: 'Customize Playstyle',
  newWorld: 'Create New World',
  disabledNote: 'Some settings are disabled, as they cannot be changed in existing worlds.',
  corrupt: (f) => `Corrupt Savegame '${f}'`,
  deleteWorld: (f) => `Really delete world '${f}'?`,
  backupAsk: 'Create back up now?',
  backupDone: 'Ok, backup created',
  repairAsk: 'Running in repair mode disables entity spawning and puts you in spectator mode, this might help fix crashes related to entity loading. It will also regenerate any corrupted chunks. Once loaded, let the chunks load in the area where it crashes then exit a minute later. Ready to continue?',
  copySeed: 'Copies the seed to your clipboard',
  copyPlaystyle: 'Copies the playstyle and full world configuration to your clipboard',
  pastePlaystyle: 'Pastes the playstyle and full world configuration from your clipboard (Ctrl+V)',
  heightWarn: {
    'creative-large': (h) => `The recommended world height for creative building is 128-1024 blocks, you've selected ${h}. This will slow down certain parts of the game. Continue?`,
    'survival-large': (h) => `The recommended world height for survival is 256 blocks, you've selected ${h}. This will slow down certain parts of the game. Also World generation is not well adapted to large heights yet. Continue?`,
    'survival-small': (h) => `The recommended world height for survival is 256 blocks, you've selected ${h}. You might not get the full survival experience at that height. Continue?`,
  },
};

// ---------- small builders ----------

const px = (r) => I.at(r);
const rect = (x, y, w, h) => ({ x, y, w, h });

/** Glyphs the shared icon set lacks (24 px stroke style of js/icons.js). */
const GLYPHS = {
  dice: '<rect x="4" y="4" width="16" height="16" rx="3"/><path d="M8.5 8.5h.01M15.5 8.5h.01M12 12h.01M8.5 15.5h.01M15.5 15.5h.01" stroke-width="2.6"/>',
  paste: '<rect x="6" y="4.5" width="12" height="16" rx="2"/><path d="M9.5 4.5V3.5h5v1M9 10h6M9 13.5h6M9 17h3.5"/>',
  wrench: '<path d="M14.5 6.5a4 4 0 0 1 5 5l-2.2-.6-1.7 1.7.6 2.2a4 4 0 0 1-5-5L4.5 16.5a1.8 1.8 0 0 0 2.5 2.5l6.7-6.7"/>',
  lock: '<rect x="5" y="10.5" width="14" height="9.5" rx="2"/><path d="M8 10.5V8a4 4 0 0 1 8 0v2.5"/>',
  archive: '<rect x="3.5" y="4.5" width="17" height="4.5" rx="1"/><path d="M5 9v9.5a1.5 1.5 0 0 0 1.5 1.5h11a1.5 1.5 0 0 0 1.5-1.5V9M10 13h4"/>',
  sprout: '<path d="M12 20v-8M12 12c0-3.5-2.5-6-6.5-6 0 3.8 2.6 6 6.5 6zM12 14c0-3.2 2.3-5.5 6.5-5.5 0 3.5-2.4 5.5-6.5 5.5z"/>',
  play: '<path d="M8 5.5v13l10.5-6.5z" fill="currentColor"/>',
  globe: '<circle cx="12" cy="12" r="8.5"/><path d="M3.5 12h17M12 3.5c2.6 2.4 3.8 5.3 3.8 8.5s-1.2 6.1-3.8 8.5c-2.6-2.4-3.8-5.3-3.8-8.5S9.4 5.9 12 3.5z"/>',
};
const glyph = (name, size = 16) => `<svg class="uix-icon" width="${size}" height="${size}" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">${GLYPHS[name]}</svg>`;
const ico = (name, size = 16) => (GLYPHS[name] ? glyph(name, size) : icon(name, { size }));
/** A button with any icon (shared set or local glyph); label '' = icon button (label in the tooltip). */
const ibtn = (label, iconName, { variant = 'primary', size = 'md', disabled = false, cls = '', attrs = '', tip = '' } = {}) => {
  const local = iconName && GLYPHS[iconName];
  const html = btn(label, { variant, size, disabled, cls, attrs: `data-uix-style="button.${variant}"${tip ? ` data-tooltip="${esc(tip)}"` : ''}${!label && tip ? ` aria-label="${esc(tip)}"` : ''} ${attrs}`, iconName: local ? undefined : iconName || undefined });
  if (!local) return html;
  return label ? html.replace('<span>', `${glyph(iconName)}<span>`) : html.replace(/(<button[^>]*class="[^"]*)("[^>]*>)/, '$1 uix-btn--icon$2').replace('></button>', `>${glyph(iconName)}</button>`);
};
const badge = (variant, text, title = '', iconName = '') => `<span class="uix-badge uix-badge--${variant}" data-uix-style="badge.${variant}"${title ? ` title="${esc(title)}"` : ''}>${iconName ? ico(iconName, W.WORLDS_BADGE.glyphSize) : ''}${esc(text)}</span>`;

// ---------- measuring (as the C# views: labels at the drawn font, the theme's weights included) ----------

/** The theme of the last render (the Interfaces view re-renders this section on a theme change). */
let lastTheme = null;
const measureCtx = typeof document !== 'undefined' ? document.createElement('canvas').getContext('2d') : null;

/** Width (unscaled px) of text at the theme's font role ('body' / 'button') and size; 0 before the first render or without a canvas. */
function textWidth(text, role, size) {
  if (!measureCtx || !lastTheme || !text) return 0;
  const v = themeToCssVars(lastTheme);
  measureCtx.font = `${v[`--uix-weight-${role}`]} ${size}px ${v[`--uix-font-${role}`]}`;
  return measureCtx.measureText(text).width;
}

/**
 * UixButton.MeasureWidth (Md): label at the button role + icon and its gap (space-2) + the padding on both sides, rounded up. What the
 * C# WorldEdit*View classes grow their design widths to (UixRowFit.Grow). 0 = not measured (no theme yet): the design widths stay.
 */
function buttonWidth(label, hasIcon) {
  if (!lastTheme || !label) return 0;
  const base = lastTheme.spacing.base;
  const iconPart = hasIcon ? 16 + 2 * base : 0; // Md icon 16 (UixIconScale.Snap(fs * iconFontRatio))
  return Math.ceil(textWidth(label, 'button', lastTheme.typography.sizes.base) + iconPart + 2 * BUTTON_METRICS.mdPaddingStep * base);
}

function styleVars() {
  const S = E.WORLDEDIT_STYLE;
  const WS = W.WORLDS_STYLE;
  const p = (a) => `${Math.round(a * 100)}%`;
  return `--we-row-hover:${p(S.rowHoverAlpha)};--we-disabled:${S.disabledTextAlpha};--we-facts-fill:${p(S.factsFillAlpha)};--we-facts-border:${p(S.factsBorderAlpha)};`
    + `--we-card-fill:${p(S.cardFillAlpha)};--we-card-hover:${p(S.cardHoverAlpha)};--we-card-sel-fill:${p(S.cardSelectedFillAlpha)};`
    + `--we-card-sel-border:${p(S.cardSelectedBorderAlpha)};--we-card-off:${S.cardDisabledAlpha};`
    + `--we-icon-fill:${p(WS.iconFillAlpha)};--we-icon-mix:${p(WS.iconPrimaryMix)};--we-tip-fill:${p(WS.tooltipFillAlpha)};--we-dim:${WS.dimTextAlpha};`
    + `--we-scrim:${p(WS.scrimAlpha)};--we-tip-w:${W.WORLDS_TOOLTIP.width}px;`
    // C# WorldsBadge (UixWorldsBadgeLayout) and the shared hover text padding (UixWorldsTooltipLayout), PG-01 / PG-02.
    + `--we-badge-h:${W.WORLDS_BADGE.height}px;--we-badge-pad:${W.WORLDS_BADGE.paddingX}px;--we-badge-glyph-gap:${W.WORLDS_BADGE.glyphGap}px;`
    + `--we-tip-pad-x:${W.WORLDS_TOOLTIP.paddingX}px;--we-tip-pad-y:${W.WORLDS_TOOLTIP.paddingY}px`;
}

// ---------- state ----------

/** Live state per window instance (the flow demo + the fixed galleries). */
const instances = new Map();
const sizes = new Map();

function newWorldState(over = {}) {
  return { name: "Tobias' Kingdom Valley", nameCustom: false, seed: '', playstyle: 'surviveandbuild', height: E.WORLD_HEIGHT.defaultHeight, custom: {}, pinTip: null, ...over };
}

function instance(id, init = {}) {
  if (!instances.has(id)) {
    const world = init.world ?? WORLD;
    const st = {
      id, screen: init.screen ?? 'modify', modal: init.modal ?? null,
      world: { ...world, custom: { ...(world.custom ?? {}) } },
      modify: { name: world.name, file: world.file, status: null, dirty: false, ...(init.modify ?? {}) },
      nw: newWorldState(init.nw),
      cz: null,
      /** Customize as a modal dialog over the frozen parent window (C# key CustomizePlaystyleAsDialog, default on). */
      czDialog: init.czDialog ?? true,
      /** Galleries: initial scroll of the content ('end' = bottom), applied once after the first render. */
      scroll: init.scroll ?? null,
    };
    if (init.cz) st.cz = customizeState(init.cz.from, init.cz.from === 'newworld' ? st.nw : st.world, init.cz);
    instances.set(id, st);
  }
  return instances.get(id);
}

/** Opens Customize on a copy (vanilla: wcu.Clone()); from = 'modify' (existing world) | 'newworld'. */
function customizeState(from, src, over = {}) {
  const isNew = from === 'newworld';
  const cz = {
    from, isNew, page: 0, query: '',
    playstyle: src.playstyle, height: src.height, seed: isNew ? src.seed : String(src.seed ?? ''), custom: { ...(src.custom ?? {}) },
    ...over,
  };
  cz.initial = czSnapshot(cz);
  return cz;
}

/** The edited values of Customize (C#: WorldEditCustomizeView.Snapshot): changed = unsaved changes (decision 6). */
const czSnapshot = (cz) => JSON.stringify([cz.playstyle, cz.height, cz.seed, Object.keys(cz.custom).sort().map((k) => [k, cz.custom[k]])]);
const czDirty = (cz) => !!cz && czSnapshot(cz) !== cz.initial;

const playstyleOf = (code) => PS[code] ?? PLAYSTYLES[0];
const valueOf = (a, cz) => E.configValue(a, playstyleOf(cz.playstyle).config, cz.custom);

// ---------- shared pieces: title bar, header row, footer, modal ----------

function titleBarHtml(w) {
  const close = I.closeIconRect(w);
  const D = I.DIALOG_SHELL;
  return `<div class="uix-iface-titlebar" style="width:${w}px;height:${D.titleBarHeight}px">`
    + `<span class="uix-iface-titlebar__title" style="left:${I.TITLE_BAR.titlePaddingLeft}px;height:${D.titleBarHeight - 1}px;line-height:${D.titleBarHeight - 1}px">${T.window}</span>`
    + `<button type="button" class="uix-iface-titlebar__close" data-uix-style="button.close" style="${px(I.closeButtonRect(close))}" aria-label="Close (back to the home screen)" title="Close: back to the home screen (Escape goes back one level)" data-we-act="close">${icon('x', { size: 14 })}</button></div>`;
}

/** Header row in the tab-strip slot: back (= Escape, one level up), the screen title, the context (world / playstyle). */
function headerHtml(shell, backLabel, title, context, close = null) {
  const local = (r) => ({ x: r.x - shell.header.x, y: r.y - shell.header.y, w: r.w, h: r.h });
  // Dialog (Customize as a modal): no back button; a ghost X at the right end goes back one level like Escape / Cancel.
  const lead = close
    ? `<div class="uix-we-slot uix-we-dialog__close" style="${px(local(close))}">${ibtn('', 'x', { variant: 'ghost', size: 'sm', attrs: 'data-we-act="back"', tip: `Back to ${backLabel} (Escape)` })}</div>`
    : `<div class="uix-we-slot" style="${px(local(shell.back))}">${ibtn(backLabel, 'chevron-left', { variant: 'ghost', attrs: 'data-we-act="back"', tip: `Back to ${backLabel} (Escape)` })}</div>`;
  return `<div class="uix-we-header" data-uix-style="worldedit.header" style="${px(shell.header)}">`
    + lead
    + `<b class="uix-we-header__title" style="${px(local(shell.title))}">${esc(title)}</b>`
    + `<span class="uix-we-header__context" style="${px(local(shell.context))}">${context}</span></div>`;
}

/**
 * Footer: [width, label, icon, act, tip, variant, disabled] utilities left (collapse to icons), [width, html, label, icon] right. As C#
 * WorldEditView.AddFooter: every design width is a minimum grown to its label measured at the drawn font (rowGrow); the right group is
 * squeezed only when the row cannot hold it even with the utilities collapsed (worldsFooterLayout with the measured widths).
 */
function footerHtml(footer, left, right) {
  const leftWidths = left.map(([width, label, iconName]) => rowGrow(width, buttonWidth(label, !!iconName)));
  const rightRequired = right.map(([, , label, iconName]) => buttonWidth(label, !!iconName));
  const g = E.worldEditFooterLayout(footer, leftWidths, rowGrow(right.map((b) => b[0]), rightRequired), rightRequired);
  const lh = left.map(([, label, iconName, act, tip, variant = 'outline', disabled = false], i) => {
    const iconOnly = g.compact;
    return `<div class="uix-we-slot" style="${px(g.left[i])}">${ibtn(iconOnly ? '' : label, iconName, { variant, disabled, tip: iconOnly ? (tip ? `${label}: ${tip}` : label) : tip, attrs: `data-we-act="${act}"` })}</div>`;
  }).join('');
  return lh + right.map(([, html], i) => `<div class="uix-we-slot" style="${px(g.right[i])}">${html}</div>`).join('');
}

const M = W.WORLDS_MODAL;
const spacer = '<span class="uix-we-modal__spacer"></span>';

function modalShell(title, width, body, buttons, iconHtml = '') {
  return `<div class="uix-we-modal" role="dialog" aria-modal="true" aria-label="${esc(title)}" data-uix-style="card.raised" style="width:${width}px;padding:${M.padding}px;gap:${M.rowGap}px">`
    + `<b class="uix-we-modal__title">${iconHtml}${esc(title)}</b>${body}<div class="uix-we-modal__buttons">${buttons}</div></div>`;
}

function modalHtml(st) {
  const m = st.modal;
  if (!m) return '';
  const cancel = (label = 'Cancel') => ibtn(label, '', { variant: 'outline', attrs: 'data-we-act="modal-cancel"' });
  if (m.kind === 'discard') {
    // Decision 6: leaving Modify World / Customize with edits (back, Escape, X) asks first.
    return modalShell('Discard changes?', M.confirmWidth, '<p class="uix-we-modal__text">You have unsaved changes. Leave without saving them?</p>',
      ibtn('Keep editing', '', { variant: 'outline', attrs: 'data-we-act="modal-cancel"' }) + spacer + ibtn('Discard', '', { variant: 'danger', attrs: 'data-we-act="discard-confirm"' }),
      icon('alert-triangle', { size: 18 }));
  }
  if (m.kind === 'delete') {
    return modalShell('Delete world', M.confirmWidth, `<p class="uix-we-modal__text">${esc(T.deleteWorld(st.world.file))}</p><p class="uix-we-modal__note">The file is moved to the recycle bin (vanilla).</p>`,
      cancel() + spacer + ibtn('Delete', 'trash', { variant: 'danger', attrs: 'data-we-act="delete-confirm"' }), icon('trash', { size: 18 }));
  }
  if (m.kind === 'backup') {
    return modalShell('Create a backup', M.confirmWidth, `<p class="uix-we-modal__text">${esc(T.backupAsk)}</p><p class="uix-we-modal__note">Saved as <code>${esc(E.backupFileName(st.world.file, NOW))}</code> in the BackupSaves folder.</p>`,
      cancel() + spacer + ibtn('Create backup', '', { attrs: 'data-we-act="backup-confirm"' }), icon('download', { size: 18 }));
  }
  if (m.kind === 'repair') {
    return modalShell('Run in repair mode', M.formWidth, `<p class="uix-we-modal__text">${esc(T.repairAsk)}</p>`,
      cancel() + spacer + ibtn('Start in repair mode', '', { attrs: 'data-we-act="repair-confirm"' }), icon('settings', { size: 18 }));
  }
  if (m.kind === 'height') {
    return modalShell('World height', M.formWidth, `<p class="uix-we-modal__text">${esc(T.heightWarn[m.warning](st.nw.height))}</p>`,
      cancel() + spacer + ibtn('Create World', '', { attrs: 'data-we-act="create-confirm"' }), icon('alert-triangle', { size: 18 }));
  }
  if (m.kind === 'save-playstyle') {
    const cur = playstyleOf(st.nw.playstyle);
    const row = (label, control) => `<div class="uix-we-modal__row" style="grid-template-columns:${M.labelWidth - 40}px 1fr;min-height:${M.fieldHeight}px"><label>${label}</label>${control}</div>`;
    // In game this is BetterMods' own prompt screen (it replaces the window and returns to Create New World); stand-in here.
    return modalShell('Save playstyle', M.formWidth,
      `<p class="uix-we-modal__note">BetterMods' prompt (its own screen in game). Saves the selected playstyle's settings, including anything changed under Customize, and the world height. The seed and world name are not saved.</p>`
      + row('Name', `<input class="uix-input" data-uix-style="input" aria-label="Name" value="${esc(cur.custom ? cur.title : '')}" placeholder="Enter a name.">`)
      + row('Description', `<input class="uix-input" data-uix-style="input" aria-label="Description (optional)" placeholder="(optional)" value="${esc(cur.custom ? cur.desc : '')}">`),
      cancel() + spacer + ibtn('Save', '', { attrs: 'data-we-act="save-playstyle-confirm"' }), icon('bookmark', { size: 18 }));
  }
  if (m.kind === 'delete-playstyle') {
    return modalShell('Delete playstyle', M.confirmWidth, `<p class="uix-we-modal__text">Delete the playstyle '${esc(playstyleOf(st.nw.playstyle).title)}'? Worlds created with it keep their settings.</p>`,
      cancel() + spacer + ibtn('Delete', 'trash', { variant: 'danger', attrs: 'data-we-act="delete-playstyle-confirm"' }), icon('trash', { size: 18 }));
  }
  return '';
}

// ---------- form pieces (settings window language) ----------

const L = E.WORLDEDIT_LAYOUT;
const sectionHead = (title, extra = '') => `<div class="uix-we-section" data-uix-style="worldedit.section" style="height:${L.sectionHeaderHeight}px"><span>${esc(title)}</span>${extra}</div>`;

/** Label | field row (Modify / New World), the Worlds modal's form row. */
function formRow(label, control, hint = '', hintTone = '') {
  return `<div class="uix-we-form" style="grid-template-columns:${L.formLabelWidth}px minmax(0, ${L.fieldMaxWidth}px)">`
    + `<label class="uix-we-form__label">${esc(label)}</label><div class="uix-we-form__control" style="min-height:${L.fieldHeight}px">${control}</div>`
    + (hint ? `<span></span><p class="uix-we-form__hint${hintTone ? ` is-${hintTone}` : ''}">${hint}</p>` : '') + '</div>';
}

/** Settings row: label + short description left (full help on hover), control right in the control column. */
function settingRow(o, controlWidth) {
  const cls = `uix-we-row${o.disabled ? ' is-disabled' : ''}${o.mod ? ' is-mod' : ''}`;
  const style = o.disabled ? 'worldedit.row.disabled' : o.mod ? 'worldedit.row.mod' : 'worldedit.row';
  const tip = [o.tip ?? o.desc, o.disabled ? 'Can only be set when creating a world.' : '', o.mod ? `This attribute was added by ${o.mod}.` : ''].filter(Boolean).join(' ');
  return `<div class="${cls}" data-uix-style="${style}"${o.code ? ` data-we-code="${o.code}"` : ''} style="grid-template-columns:minmax(0, 1fr) ${controlWidth}px;column-gap:${L.labelGap}px;padding:${L.rowPaddingY}px 6px">`
    + `<div class="uix-we-row__text"${tip ? ` data-tooltip="${esc(tip)}"` : ''}><span class="uix-we-row__label">${o.disabled ? glyph('lock', 12) : ''}<span>${esc(o.label)}</span>${o.mod ? badge('outline', o.mod, `Added by ${o.mod}`) : ''}</span>`
    + (o.desc ? `<span class="uix-we-row__desc">${esc(o.desc)}</span>` : '') + '</div>'
    + `<div class="uix-we-row__control">${o.control}</div></div>`;
}

let outputs = 0;

/** A slider control with the value label right of it and the alarm zone (settings window slider). */
function sliderControl(label, { min, max, step, value, format, alarm, disabled, code }) {
  const id = `uix-we-out-${++outputs}`;
  const zone = alarm != null && alarm < max ? `<span class="uix-we-slider__alarm" style="--we-alarm-from:${(alarm - min) / (max - min)}"></span>` : '';
  return `<div class="uix-we-slider${disabled ? ' is-disabled' : ''}" data-uix-style="slider"${code ? ` data-we-slider="${code}"` : ''}>${zone}${slider({ label, min, max, step, value, format, disabled, output: id })}<output id="${id}" class="uix-we-slider__value"></output></div>`;
}

/** The control of one world config attribute (vanilla type -> BetterUIX control). */
function configControl(a, value, disabled) {
  if (a.type === 'bool') {
    return `<input type="checkbox" role="switch" class="uix-switch" data-uix-style="switch${value === 'true' ? '.checked' : ''}" aria-label="${esc(a.label)}"${value === 'true' ? ' checked' : ''}${disabled ? ' disabled' : ''} data-we-config="${a.code}">`;
  }
  if (a.type === 'intrange') {
    return sliderControl(a.label, { min: a.min, max: a.max, step: a.step ?? 1, value: Number(value), format: '{v}', alarm: a.alarm, disabled, code: a.code });
  }
  if (a.type === 'intinput') {
    return `<div class="uix-we-number" data-we-number="${a.code}" data-uix-style="input">${number({ label: a.label, value: Number(value), min: a.min, max: a.max, disabled })}</div>`;
  }
  // dropdown: an unknown stored value is appended as its own option (vanilla)
  const values = [...a.values];
  const names = [...a.names];
  if (!values.includes(value)) { values.push(value); names.push(value); }
  const options = values.map((v, i) => ({ value: v, label: esc(names[i]) }));
  return `<div class="uix-we-select" data-uix-style="dropdown" data-we-select="${a.code}">${select({ label: a.label, options, value, disabled })}</div>`;
}

// ---------- screens ----------

function modifyScreen(st, shell) {
  const w = st.world;
  const ps = playstyleOf(w.playstyle);
  const B = E.WORLDEDIT_BUTTONS;
  if (w.corrupt) {
    const content = `<div class="uix-we-content" style="${px(shell.content)}"><div class="uix-we-empty" data-uix-style="worlds.empty">`
      + `<span class="uix-we-empty__icon" style="width:${W.WORLDS_LIST.emptyIconSize}px;height:${W.WORLDS_LIST.emptyIconSize}px">${icon('alert-triangle', { size: 22 })}</span>`
      + `<b>${esc(T.corrupt(w.file))}</b><p>The save could not be read, so it cannot be renamed or customized. Delete it, or try Repair from the Worlds list.</p></div></div>`;
    return headerHtml(shell, 'Worlds', T.modify, `<span class="uix-we-ellipsis">${esc(w.file)}</span>`)
      + content
      + footerHtml(shell.footer, [[B.deleteWidth, 'Delete', 'trash', 'delete', 'Moves the save to the recycle bin', 'danger']], []);
  }
  const fileIssue = E.fileNameProblem(st.modify.file);
  const fileHint = fileIssue === 'extension' ? 'Without .vcdbs the world no longer shows in the Worlds list.'
    : fileIssue === 'invalid' ? 'A file name cannot contain \\ / : * ? " &lt; &gt; |' : fileIssue === 'empty' ? 'Enter a file name.'
      : 'Renames the save file when you save.';
  const copy = (act, tip) => ibtn('', 'copy', { variant: 'ghost', size: 'sm', cls: 'uix-we-copy', tip, attrs: `data-we-act="${act}"` });
  const cols = E.factsColumns(shell.content.w - L.scrollGutter);
  const fact = (label, value, extra = '') => `<div class="uix-we-fact" style="min-height:${L.factsRowHeight}px"><dt>${esc(label)}</dt><dd><span class="uix-we-ellipsis">${value}</span>${extra}</dd></div>`;
  const facts = `<dl class="uix-we-facts" data-uix-style="worldedit.facts" style="grid-template-columns:repeat(${cols}, minmax(0, 1fr));padding:${L.factsPadding / 2}px ${L.factsPadding}px">`
    + fact('Seed', `<span class="uix-we-mono">${esc(w.seed)}</span>`, copy('copy-seed', T.copySeed))
    + fact('Playstyle', `${ico(ps.icon, 14)} ${esc(ps.title)}${Object.keys(w.custom).length ? ` ${badge('secondary', 'customized', 'Some settings differ from the playstyle')}` : ''}`, copy('copy-playstyle', T.copyPlaystyle))
    + fact('Total time played', esc(W.prettyTime(w.seconds)))
    + fact('World size', `<span class="uix-we-mono">${esc(w.size)}</span>`)
    + fact('Created with', `Version ${esc(w.createdWith)}`)
    + fact('Created by', esc(w.createdBy))
    + '</dl>';
  const cw = E.customizeControlWidth(shell.content.w - L.scrollGutter);
  // C# WorldEditModifyView: the row action design width is a minimum, the column grows to the widest button label at the drawn font
  // (UixRowFit.Grow) + rowActionColumnExtra, still capped by the control width.
  const actionButtons = [['Create a backup', 'download'], ['New world...', 'plus'], ['Repair...', 'settings']];
  const widestAction = Math.max(...actionButtons.map(([label, iconName]) => buttonWidth(label, !!iconName)));
  const actionW = Math.min(cw, rowGrow(E.WORLDEDIT_BUTTONS.rowActionWidth, widestAction) + L.rowActionColumnExtra);
  const action = (label, desc, act, btnLabel, iconName, variant = 'outline') => settingRow({ label, desc, control: ibtn(btnLabel, iconName, { variant, attrs: `data-we-act="${act}"` }) }, actionW);
  const status = st.modify.status
    ? `<div class="uix-alert uix-we-status" data-tone="success" role="status" data-uix-style="alert.success">${icon('check-circle')}<p class="uix-alert__title">${esc(T.backupDone)}</p><p class="uix-alert__body">${esc(st.modify.status)}</p></div>`
    : '';
  const body = status
    + sectionHead('World')
    + formRow('World name', `<input class="uix-input" data-uix-style="input" aria-label="World name" value="${esc(st.modify.name)}" data-we-field="world-name">`)
    + formRow('Filename on disk', `<input class="uix-input" data-uix-style="input${fileIssue ? '.invalid' : ''}"${fileIssue ? ' aria-invalid="true"' : ''} aria-label="Filename on disk" value="${esc(st.modify.file)}" data-we-field="file-name">`, fileHint, fileIssue ? 'warn' : '')
    + sectionHead('Details') + facts
    + sectionHead('Maintenance')
    // Icons from the shared set (the C# UixIcon set has no archive / sprout / wrench).
    + action('Create a backup', 'Copies the save file to the BackupSaves folder.', 'backup', 'Create a backup', 'download')
    + action('New world with this seed', 'Opens Create New World with this seed and playstyle.', 'new-with-seed', 'New world...', 'plus')
    + action('Run in repair mode', 'For worlds that crash while loading: no entity spawning, spectator mode, corrupted chunks regenerated.', 'repair', 'Repair...', 'settings');
  const context = (st.modify.dirty ? badge('warning', 'Unsaved changes', 'Save writes them to the file; Back discards them (vanilla)') : '') + `<span class="uix-we-ellipsis">${esc(w.file)}</span>`;
  return headerHtml(shell, 'Worlds', T.modify, context)
    + `<div class="uix-we-content uix-we-scroll" data-we-scroll style="${px(shell.content)}">${body}</div>`
    + footerHtml(shell.footer,
      [[B.deleteWidth, 'Delete', 'trash', 'delete', 'Moves the save to the recycle bin (asks first)', 'danger']],
      [[B.customizeWidth, ibtn('Customize', 'sliders', { variant: 'secondary', attrs: 'data-we-act="customize"' }), 'Customize', 'sliders'],
        [B.saveWidth, ibtn('Save', 'check', { attrs: 'data-we-act="save"' }), 'Save', 'check']]);
}

function customizeScreen(st, shell, close = null) {
  const cz = st.cz;
  const searching = cz.query.trim().length > 0;
  const matches = E.filterConfigRows(ATTRS, cz.query);
  const count = (key) => (key === 'world' ? 3 : (searching ? matches : ATTRS).filter((a) => a.cat === key).length);
  // C#: UixTabs.PreferredVerticalWidth (icon + label + right-aligned badge slot + rail) -> UixCustomizeDialogLayout.NavWidth.
  const g = E.customizeLayout(shell.content, { note: !cz.isNew, navWidth: navListWidth(PAGES.map(([key, name]) => [name, key === 'world' ? (searching ? null : 3) : count(key)])) });
  const pageRows = (key) => (key === 'world' ? [] : ATTRS.filter((a) => a.cat === key));
  const B = E.WORLDEDIT_BUTTONS;
  const worldRows = () => {
    const ps = playstyleOf(cz.playstyle);
    const range = E.worldHeightRange(cz.playstyle);
    const off = !cz.isNew;
    const options = PLAYSTYLES.filter((p) => !p.unusable).map((p) => ({ value: p.code, label: esc(p.title) }));
    return settingRow({ label: 'Playstyle', desc: 'Picking another playstyle resets the other pages to its values.', disabled: off, control: `<div class="uix-we-select" data-uix-style="dropdown" data-we-playstyle>${select({ label: 'Playstyle', options, value: ps.code, disabled: off })}</div>` }, g.controlWidth)
      + settingRow({ label: 'World Height', desc: `Blocks from bedrock to sky. Above ${range.alarm} chunk loading gets slow.`, disabled: off, tip: `Slow chunk loading above ${range.alarm} blocks.`, control: sliderControl('World Height', { min: range.min, max: range.max, step: range.step, value: Math.min(range.max, Math.max(range.min, cz.height)), format: '{v} blocks', alarm: range.alarm, disabled: off, code: '__height' }) }, g.controlWidth)
      + settingRow({ label: 'World Seed (optional)', desc: 'Leave empty for a random seed.', disabled: off, control: `<input class="uix-input" data-uix-style="input" aria-label="World Seed (optional)" placeholder="Random" value="${esc(cz.seed)}"${off ? ' disabled' : ''} data-we-field="cz-seed">` }, g.controlWidth);
  };
  const rowsOf = (list) => list.map((a) => settingRow({ code: a.code, label: a.label, desc: a.desc, mod: a.mod, disabled: !E.configRowEnabled(a, cz.isNew), control: configControl(a, valueOf(a, cz), !E.configRowEnabled(a, cz.isNew)) }, g.controlWidth)).join('');
  let rows;
  if (searching) {
    const groups = PAGES.slice(1).map(([key, name]) => [name, matches.filter((a) => a.cat === key)]).filter(([, list]) => list.length);
    rows = groups.length
      ? groups.map(([name, list], i) => `<div style="margin-top:${i ? L.sectionGap : 0}px">${sectionHead(name)}</div>${rowsOf(list)}`).join('')
      : `<div class="uix-we-empty" data-uix-style="worlds.empty"><b>No setting matches "${esc(cz.query)}"</b>${ibtn('Clear search', 'x', { variant: 'ghost', attrs: 'data-we-act="clear-search"' })}</div>`;
  } else {
    const key = PAGES[cz.page][0];
    rows = key === 'world' ? worldRows() : rowsOf(pageRows(key));
  }
  const locked = (key) => (cz.isNew ? 0 : key === 'world' ? 3 : ATTRS.filter((a) => a.cat === key && !E.configRowEnabled(a, false)).length);
  const nav = `<div class="uix-tabs uix-tabs--vertical uix-we-nav${g.nav.w < 170 ? ' is-narrow' : ''}" data-uix-style="nav" style="${px(g.nav)}"><div class="uix-tabs__list" role="tablist" aria-label="Pages">`
    + PAGES.map(([key, name, ic], i) => {
      const n = count(key);
      const lk = locked(key);
      const sel = !searching && i === cz.page;
      // The search covers the world config rows; page 1 (playstyle, height, seed) is always one click away.
      const dim = searching && (key === 'world' || n === 0);
      return `<button type="button" class="uix-tab uix-tab--vertical${dim ? ' is-empty' : ''}" role="tab" aria-selected="${sel}" data-we-page="${i}"${lk ? ` title="${lk} of ${count(key)} locked in an existing world"` : ''}>${ico(ic, 15)}<span class="uix-we-nav__name" title="${esc(name)}">${esc(name)}</span><span class="uix-tab__count">${searching && key === 'world' ? '' : n}</span></button>`;
    }).join('') + '</div></div>';
  const note = cz.isNew ? '' : `<div class="uix-alert uix-we-note" role="status" data-uix-style="alert.info" style="${px(g.note)}">${icon('info')}<p class="uix-alert__title">${esc(T.disabledNote)}</p></div>`;
  const ps = playstyleOf(cz.playstyle);
  const unsaved = czDirty(cz) ? badge('warning', 'Unsaved changes', 'Apply keeps them; Cancel / Escape asks first') : '';
  const context = unsaved + (cz.isNew ? `<span class="uix-we-ellipsis">New world · ${esc(ps.title)}</span>` : `${glyph('lock', 12)}<span class="uix-we-ellipsis">${esc(st.modify.name)} · existing world</span>`);
  return headerHtml(shell, backLabelOf(st), T.customize, context, close)
    + `<div class="uix-we-search" style="${px(g.search)}" data-uix-style="input">${search({ label: 'Search settings', placeholder: 'Search settings...', value: esc(cz.query) })}</div>`
    + nav + note
    + `<div class="uix-we-content uix-we-scroll uix-we-rows" data-we-scroll role="tabpanel" style="${px(g.rows)}">${rows}</div>`
    + footerHtml(shell.footer,
      [[B.copySettingsWidth, 'Copy settings', 'copy', 'copy-settings', 'Copies the playstyle and full world configuration to your clipboard (new here; vanilla has it on Modify World)'],
        [B.pasteSettingsWidth, 'Paste settings', 'file', 'paste-settings', T.pastePlaystyle]],
      [[B.cancelWidth, ibtn('Cancel', '', { variant: 'outline', attrs: 'data-we-act="back"', tip: 'Discards the changes (Escape)' }), 'Cancel', ''],
        [B.applyWidth, ibtn('Apply', 'check', { attrs: 'data-we-act="apply"' }), 'Apply', 'check']]);
}

function newWorldScreen(st, shell) {
  const nw = st.nw;
  const B = E.WORLDEDIT_BUTTONS;
  const sel = playstyleOf(nw.playstyle);
  const listW = shell.content.w - L.scrollGutter;
  const grid = E.playstyleGridLayout(PLAYSTYLES.length, listW);
  const customized = Object.keys(nw.custom).length > 0 || nw.height !== (sel.height ?? E.WORLD_HEIGHT.defaultHeight);
  const cards = PLAYSTYLES.map((p, i) => {
    const r = grid.cards[i];
    const on = p.code === nw.playstyle;
    const style = p.unusable ? 'worldedit.playstyle.disabled' : on ? 'worldedit.playstyle.selected' : 'worldedit.playstyle';
    const tag = p.tag ? badge(p.unusable ? 'warning' : p.custom ? 'secondary' : 'outline', p.tag) : '';
    const extra = on && customized ? badge('secondary', 'Customized', 'Changed under Customize') : '';
    return `<button type="button" class="uix-we-card${on ? ' is-selected' : ''}${p.unusable ? ' is-disabled' : ''}" role="radio" aria-checked="${on}"${p.unusable ? ' aria-disabled="true"' : ''} data-uix-style="${style}" data-we-ps="${esc(p.code)}" style="${px(r)};padding:${L.cardPadding}px">`
      + `<span class="uix-we-card__icon" data-uix-style="worlds.row.icon" style="width:${L.cardIconSize}px;height:${L.cardIconSize}px">${ico(p.icon, 18)}</span>`
      + `<span class="uix-we-card__text"><span class="uix-we-card__title"><b>${esc(p.title)}</b>${extra}${tag}</span><span class="uix-we-card__desc">${esc(psDetail(p))}</span></span></button>`;
  }).join('');
  const deletable = !!sel.custom;
  const name = `<span class="uix-we-inline"><input class="uix-input" data-uix-style="input" aria-label="World Name" value="${esc(nw.name)}" data-we-field="nw-name">`
    + ibtn('', 'refresh', { variant: 'outline', cls: 'uix-we-square', tip: 'Random name', attrs: `data-we-act="dice" style="width:${L.iconButtonSize}px;height:${L.iconButtonSize}px"` }) + '</span>';
  const seed = `<input class="uix-input" data-uix-style="input" aria-label="World Seed (optional)" placeholder="Leave empty for a random seed" value="${esc(nw.seed)}" data-we-field="nw-seed">`;
  // As built: the two form rows and vanilla's "Select A Playstyle" label row stay put, only the playstyle well scrolls. BetterMods
  // puts its Save / Delete playstyle buttons on the right end of that label row (decision 8: where BetterMods puts them; in game
  // they are BetterMods' own small vanilla buttons and open BetterMods' prompt screens).
  const c = shell.content;
  const rowH = L.fieldHeight + 2 * L.formRowPaddingY;
  const labelY = c.y + 2 * rowH;
  const well = rect(c.x, labelY + L.playstyleLabelHeight + L.playstyleLabelGap, c.w, Math.max(40, c.y + c.h - labelY - L.playstyleLabelHeight - L.playstyleLabelGap));
  const bm = `<span class="uix-we-bm" title="BetterMods (added by its own patch)">`
    + `<button type="button" class="uix-we-bm__btn" data-we-act="save-playstyle" title="BetterMods: saves the selection, its customizations and the world height as a playstyle">Save playstyle</button>`
    + `<button type="button" class="uix-we-bm__btn" data-we-act="delete-playstyle"${deletable ? '' : ' disabled'} title="BetterMods: only your own saved playstyles">Delete playstyle</button></span>`;
  const labelRow = `<div class="uix-we-section uix-we-labelrow" data-uix-style="worldedit.section" style="${px(rect(c.x, labelY, c.w, L.playstyleLabelHeight))};padding:0 0 0 ${L.formPaddingX}px">`
    + `<span>Select A Playstyle<span class="uix-we-section__aside">${esc(sel.title)} · world height ${nw.height}</span></span>${bm}</div>`;
  const form = `<div class="uix-we-content" style="${px(rect(c.x, c.y, c.w, 2 * rowH))}">`
    + formRow('World Name', name) + formRow('World Seed (optional)', seed) + '</div>';
  return headerHtml(shell, 'Worlds', T.newWorld, `<span class="uix-we-ellipsis">${esc(E.worldSaveFileName(nw.name))}</span>`)
    + form + labelRow
    + `<div class="uix-we-content uix-we-scroll" data-we-scroll style="${px(well)}"><div class="uix-we-cards" role="radiogroup" aria-label="Playstyle" style="height:${grid.height}px">${cards}</div></div>`
    + footerHtml(shell.footer, [],
      [[B.customizeWidth, ibtn('Customize', 'sliders', { variant: 'secondary', attrs: 'data-we-act="customize"' }), 'Customize', 'sliders'],
        [B.createWidth, ibtn('Create World', 'check', { attrs: 'data-we-act="create"' }), 'Create World', 'check']]);
}

/** Flow demo only: the Worlds window's list stands in as a stub (the real one is the section above). */
function worldsStub(st, shell) {
  return `<div class="uix-we-header" style="${px(shell.header)}"><b class="uix-we-header__title" style="left:0;top:0;width:${shell.header.w}px;height:${shell.header.h}px">Singleplayer</b></div>`
    + `<div class="uix-we-content" style="${px(shell.content)}"><div class="uix-we-empty" data-uix-style="worlds.empty">`
    + `<span class="uix-we-empty__icon" style="width:${W.WORLDS_LIST.emptyIconSize}px;height:${W.WORLDS_LIST.emptyIconSize}px">${glyph('globe', 22)}</span>`
    + '<b>Worlds list</b><p>Stand-in for the Worlds window above. Its pen opens Modify World, Create New World opens the new-world screen.</p>'
    + `<span class="uix-we-empty__actions">${ibtn('Edit Rivermouth', 'edit', { variant: 'outline', attrs: 'data-we-act="open-modify"' })}${ibtn('Edit a corrupt save', 'alert-triangle', { variant: 'outline', attrs: 'data-we-act="open-corrupt"' })}${ibtn(T.newWorld, 'plus', { attrs: 'data-we-act="open-newworld"' })}</span></div></div>`;
}

/**
 * Unscaled width the Customize page list needs (C# UixTabs.PreferredVerticalWidth: icon + label + the right-aligned count badge slot +
 * rail), the labels at the tab label font (Base, button weight) and the counts (Xs, body weight) measured at the theme's fonts.
 * pages = [label, count | null]. 0 before the first render (no theme): the layout then keeps its window-ratio width.
 */
function navListWidth(pages) {
  if (!lastTheme) return 0;
  const sizes = lastTheme.typography.sizes;
  const N = NAVIGATION_METRICS;
  const badges = pages.filter(([, n]) => n != null).map(([, n]) => Math.max(N.countMinWidth, textWidth(String(n), 'body', sizes.xs) + 2 * N.countPaddingX));
  return navListPreferredWidth(pages.map(([label]) => textWidth(label, 'button', sizes.base)), lastTheme.spacing.base,
    { badgeSlot: badges.length ? Math.max(...badges) : 0 });
}

/**
 * Customize as a modal dialog (C# WorldEditView.PresentAsDialog, key CustomizePlaystyleAsDialog): the parent screen (New World /
 * Modify World) frozen underneath (no input), a worlds.scrim over the whole window, the card (card.raised) sized by
 * customizeDialogLayout with Customize's header (title + context, X = back), page list, rows and footer inside it.
 */
function customizeDialogHtml(st, w, h, shell) {
  const d = E.customizeDialogLayout(w, h);
  const parent = st.cz.from === 'newworld' ? newWorldScreen(st, shell) : modifyScreen(st, shell);
  // Frozen: no handlers, no scroll restore, no tooltips (the game renders the parent's composer without input).
  const frozen = parent.replace(/ data-we-(scroll|act|field|ps|page|playstyle)(="[^"]*")?/g, '');
  return `<div class="uix-we-frozen" inert aria-hidden="true">${frozen}</div>`
    + `<div class="uix-we-dialog" role="dialog" aria-modal="true" aria-label="${esc(T.customize)}">`
    + `<div class="uix-we-dialog__scrim" data-uix-style="worlds.scrim" style="left:0;top:0;width:${w}px;height:${h}px"></div>`
    + `<div class="uix-we-dialog__card" data-uix-style="card.raised" style="${px(d.card)}"></div>`
    + customizeScreen(st, d.shell, d.close) + '</div>';
}

/** The header's back label of the screen shown (C# BackLabel()): one level up. */
const backLabelOf = (st) => (st.screen === 'customize' ? (st.cz?.from === 'modify' ? 'Modify World' : 'New World') : 'Worlds');

/** The whole window (GUI units). */
function windowHtml(st, w, h) {
  const dialog = st.screen === 'customize' && st.czDialog;
  // C# WorldEditView.Compose: the back button's design width grows to its label (with the chevron) at the drawn font. Customize as a
  // dialog has no back button; the frozen parent screen underneath keeps its own ("Worlds").
  const shell = E.worldEditShellLayout(w, h, buttonWidth(dialog ? 'Worlds' : backLabelOf(st), true));
  const D = I.DIALOG_SHELL;
  const screen = dialog ? customizeDialogHtml(st, w, h, shell)
    : st.screen === 'customize' ? customizeScreen(st, shell) : st.screen === 'newworld' ? newWorldScreen(st, shell) : st.screen === 'worlds' ? worldsStub(st, shell) : modifyScreen(st, shell);
  const modal = modalHtml(st);
  const label = { modify: T.modify, customize: T.customize, newworld: T.newWorld, worlds: 'Worlds' }[st.screen];
  return `<div class="uix-iface-window uix-we" data-uix-style="card" data-we="${st.id}" data-w="${w}" data-h="${h}" tabindex="-1" aria-label="Worlds window: ${esc(label)}" style="width:${w}px;height:${h}px;${styleVars()}">`
    + titleBarHtml(w) + `<div class="uix-we-layer">${screen}</div>`
    + (modal ? `<div class="uix-we-scrim" data-uix-style="worlds.scrim" style="left:0;top:${D.titleBarHeight}px;width:${w}px;height:${h - D.titleBarHeight}px">${modal}</div>` : '')
    + '<div class="uix-we-tip" data-uix-style="worlds.tooltip" data-we-tip hidden></div></div>';
}

// ---------- section ----------

const SIDEBAR = 303;
const FLOW_SIZES = [
  { w: 1920, h: 1080, scale: 2, label: '1920 x 1080, GUI scale 2' },
  { w: 1280, h: 720, scale: 1.25, label: '1280 x 720, GUI scale 1.25' },
  { w: 1280, h: 720, scale: 1, label: '1280 x 720' },
  { w: 1920, h: 1080, scale: 1, label: '1920 x 1080' },
];
let flowSize = 1;

const windowSize = (z) => {
  const r = E.worldEditWindowRect(z.w, z.h, z.scale, SIDEBAR * z.scale, I.MAIN_MENU_SCREEN.barHeight * z.scale);
  return { w: Math.round(r.w), h: Math.round(r.h) };
};

function flowFrame() {
  const z = FLOW_SIZES[flowSize];
  const { w, h } = windowSize(z);
  const st = instance('flow', { screen: 'worlds' });
  sizes.set('flow', { w, h });
  const pills = `<div class="uix-tabs uix-tabs--pill"><div class="uix-tabs__list" role="tablist">`
    + FLOW_SIZES.map((s, i) => `<button type="button" class="uix-tab" role="tab" aria-selected="${i === flowSize}" data-we-size="${i}">${s.label}</button>`).join('') + '</div></div>';
  return `<figure class="uix-iface-item uix-we-flow"><figcaption>Interactive: open Modify World or Create New World, go into Customize and back. Escape (or the back button) goes one level up, X closes the window. ${w} x ${h} GUI units for ${z.label}.</figcaption>`
    + `<div class="uix-we-flow__bar">${pills}</div><div class="uix-we-demo" data-we-host="flow" style="width:${w}px;height:${h}px">${windowHtml(st, w, h)}</div></figure>`;
}

function demo(id, caption, init) {
  const { w, h } = windowSize(FLOW_SIZES[1]);
  const st = instance(id, init);
  sizes.set(id, { w, h });
  return `<figure class="uix-iface-item"><figcaption>${caption}</figcaption><div class="uix-we-demo" data-we-host="${id}" style="width:${w}px;height:${h}px">${windowHtml(st, w, h)}</div></figure>`;
}

export function worldEditSection(theme) {
  // The labels are measured against this theme (button and nav widths as in C#); the view re-renders the section on a theme change.
  if (theme) lastTheme = theme;
  const { w, h } = windowSize(FLOW_SIZES[1]);
  const note = 'Approved and built in C# (decision 12; WorldEdit*View, key ReplaceMainMenuWorldEdit, needs ReplaceMainMenuWorlds):the screens reached from the Worlds window, in the Worlds window itself. '
    + 'Leaving Modify World or Customize with edits asks first (Discard changes?); BetterMods\' Save / Delete playstyle buttons sit where BetterMods puts them, on the "Select A Playstyle" row. '
    + 'In the welcome screen mock above, the Worlds window\'s pen and Create New World open these screens in place. '
    + 'Same window and size policy, title bar "Worlds" + close (= home); the Singleplayer | Multiplayer tab slot becomes a header row (back button = Escape, one level up; screen title; context) on the same hairline (worldedit.header). '
    + 'Footer as in the Worlds window: utilities left (collapse to icon buttons when narrow), secondary + primary right. Confirmations use the Worlds modal (worlds.scrim + dialog). '
    + 'Form rows follow the in-game settings window: label + short description left (hover for the full help), the control in a right column (worldedit.row / .disabled / .mod); Customize has the settings window\'s page list with search. '
    + '<b>Modify World</b>: world name and file name (editable), the read-only facts (seed + copy, time played, created with / by, playstyle + copy of the full configuration, world size; worldedit.facts), maintenance rows (backup, new world with this seed, repair mode), Delete left, Customize + Save right. '
    + '<b>Customize Playstyle</b> opens as a modal dialog over the frozen New World / Modify World window (key CustomizePlaystyleAsDialog, default on; worlds.scrim + card.raised, 800 x 600 clamped to the window; title + context as subtitle, X / Cancel / Escape go back, Apply applies); the page list fits its longest label (clamped), longer labels are ellipsized with the full name on hover and the count badges sit right-aligned in one column. Page 1 holds vanilla\'s top fields (playstyle, world height, seed), then the five world config categories with every vanilla row (64 + a stand-in mod\'s 3 rows: label in the mod colour, badge); in an existing world the rows vanilla locks are dimmed with a lock and the note sits above the rows. '
    + '<b>Create New World</b>: name + dice, the seed (new here; same value as Customize), playstyle cards with descriptions (worldedit.playstyle / .selected / .disabled; hover for vanilla\'s settings summary) incl. BetterMods\' custom presets and its Save / Delete playstyle buttons; Create asks first for unusual world heights (vanilla). '
    + `Galleries at ${w} x ${h} (1280 x 720, GUI scale 1.25). Only reports what the game would do.`;
  const modRow = '<div class="uix-iface-row"><h4 class="uix-we-gallery-title">Modify World</h4>'
    + demo('g-modify', 'Modify World (existing world; unsaved name change)', { modify: { name: 'Rivermouth (spring)', file: WORLD.file, status: null, dirty: true } })
    + demo('g-modify-delete', 'Delete confirmation', { modal: { kind: 'delete' } })
    + demo('g-modify-backup', 'After Create a backup (vanilla "Ok, backup created")', { modify: { name: WORLD.name, file: WORLD.file, status: `Saved as ${E.backupFileName(WORLD.file, NOW)}`, dirty: false } })
    + demo('g-modify-corrupt', 'Corrupt save (vanilla: message, Delete, Back)', { world: CORRUPT })
    + '</div>';
  const czRow = '<div class="uix-iface-row"><h4 class="uix-we-gallery-title">Customize Playstyle</h4>'
    + demo('g-cz-existing', 'Existing world: World generation (locked rows + note)', { screen: 'customize', cz: { from: 'modify', page: 4 } })
    + demo('g-cz-existing-top', 'Existing world: Playstyle and world (all locked)', { screen: 'customize', cz: { from: 'modify', page: 0 } })
    + demo('g-cz-new', 'New world: Survival challenges (switches, a stand-in mod\'s slider)', { screen: 'customize', nw: { height: 320 }, cz: { from: 'newworld', page: 2 }, scroll: 'end' })
    + demo('g-cz-new-top', 'New world: Playstyle and world', { screen: 'customize', nw: { seed: '' }, cz: { from: 'newworld', page: 0, height: 448 } })
    + demo('g-cz-search', 'Search across pages ("temporal")', { screen: 'customize', cz: { from: 'newworld', page: 0, query: 'temporal' } })
    + demo('g-cz-page', 'CustomizePlaystyleAsDialog off: the full-page layout inside the Worlds window', { screen: 'customize', czDialog: false, cz: { from: 'newworld', page: 1 } })
    + '</div>';
  const nwRow = '<div class="uix-iface-row"><h4 class="uix-we-gallery-title">Create New World</h4>'
    + demo('g-nw', 'New world: Standard selected, hover text pinned', { screen: 'newworld', nw: { pinTip: 'surviveandbuild' } })
    + demo('g-nw-custom', 'BetterMods preset selected (Delete playstyle enabled), seed typed', { screen: 'newworld', nw: { playstyle: 'bettermods:cozy-homestead', height: 320, seed: '1734563912' } })
    + demo('g-nw-height', 'Create with world height 512: vanilla asks first', { screen: 'newworld', nw: { height: 512 }, modal: { kind: 'height', warning: 'survival-large' } })
    + '</div>';
  const body = `<div class="uix-iface-row" data-we-flow-root>${flowFrame()}</div>${modRow}${czRow}${nwRow}`;
  return section('Worlds sub-screens (Modify World, Customize Playstyle, Create New World: showcase)', note, body);
}

// ---------- welcome mock (Interfaces "Main menu welcome screen", Worlds state) ----------

/**
 * In the welcome mock the Worlds window (views/mainmenu-worlds.js, instance 'mm') opens these screens IN PLACE, like the game:
 * its pen opens Modify World (a corrupt save: the corrupt variant), Create New World opens the new-world screen. Back / Save /
 * Delete / X return to the Worlds window (restored as it was). No edit of the Worlds module: wireWorldEdit catches the two clicks.
 */
const WELCOME_ID = 'mm-we';
const welcome = { host: null, html: '' };

function openWelcome(host, screen, row) {
  const win = host.querySelector('[data-wd]');
  if (!win) return false;
  const w = Number(win.dataset.w);
  const h = Number(win.dataset.h);
  if (!(w > 0 && h > 0)) return false;
  const name = row?.querySelector('.uix-wd-row__name b')?.textContent;
  const file = row?.dataset.wdRow;
  const corrupt = !!row && row.classList.contains('is-error') && /corrupt/i.test(row.textContent ?? '');
  const world = corrupt ? { ...CORRUPT, file: file ?? CORRUPT.file } : name && file ? { ...WORLD, name, file } : WORLD;
  welcome.host = host;
  welcome.html = host.innerHTML;
  instances.delete(WELCOME_ID);
  const st = instance(WELCOME_ID, { screen, world });
  sizes.set(WELCOME_ID, { w, h });
  host.innerHTML = `<div class="uix-we-demo" data-we-host="${WELCOME_ID}" style="width:${w}px;height:${h}px">${windowHtml(st, w, h)}</div>`;
  initWidgets(host);
  afterRender(WELCOME_ID);
  say(screen === 'modify' ? `pen on "${world.name || world.file}": Modify World in the Worlds window` : 'Create New World in the Worlds window');
  return true;
}

function closeWelcome() {
  const host = welcome.host;
  welcome.host = null;
  if (!host || !host.isConnected) return;
  host.innerHTML = welcome.html;
  initWidgets(host);
}

// ---------- behaviour ----------

const reports = { fn: () => {} };
const say = (msg) => reports.fn(`Worlds: ${msg} (preview only)`);

function rerender(id, focus) {
  const st = instances.get(id);
  const host = document.querySelector(`[data-we-host="${id}"]`);
  const size = sizes.get(id);
  if (!st || !host || !size) return;
  const scroll = host.querySelector('[data-we-scroll]');
  const keepScroll = focus && scroll ? scroll.scrollTop : 0;
  host.innerHTML = windowHtml(st, size.w, size.h);
  initWidgets(host);
  afterRender(id);
  const el = focus ? host.querySelector(focus) : host.querySelector('.uix-we');
  if (el) {
    el.focus({ preventScroll: true });
    if (el.setSelectionRange && typeof el.value === 'string') el.setSelectionRange(el.value.length, el.value.length);
  }
  const sc = host.querySelector('[data-we-scroll]');
  if (sc && keepScroll) sc.scrollTop = keepScroll;
}

const scaleOf = (win) => win.getBoundingClientRect().width / Number(win.dataset.w) || 1;

/** The playstyle hover text (vanilla WorldConfig.ToRichText; the selected card includes the customizations). */
function tipHtml(st, code) {
  const p = playstyleOf(code);
  const on = code === st.nw.playstyle;
  if (p.unusable) return `<div class="uix-we-tip__title">${esc(p.title)}</div><div>${esc(p.desc)}</div>`;
  const lines = E.configSummary(ATTRS, p.config, on ? st.nw.custom : null, on ? st.nw.height : (p.height ?? E.WORLD_HEIGHT.defaultHeight), on ? st.nw.seed : '');
  const shown = lines.slice(0, 14);
  const more = lines.length - shown.length;
  return `<div class="uix-we-tip__title">${esc(p.title)}</div>`
    + shown.map(([k, v]) => `<div><span class="uix-we-tip__dim">${esc(k)}</span> ${esc(v)}</div>`).join('')
    + (more > 0 ? `<div class="uix-we-tip__dim">... ${more} more</div>` : '')
    + `<div class="uix-we-tip__dim uix-we-tip__foot">All other configurations are default values</div>`;
}

function showTip(id, card) {
  const st = instances.get(id);
  const win = card.closest('.uix-we');
  const tip = win?.querySelector('[data-we-tip]');
  if (!st || !tip) return;
  tip.innerHTML = tipHtml(st, card.dataset.wePs);
  tip.hidden = false;
  const k = scaleOf(win);
  const wr = win.getBoundingClientRect();
  const cr = card.getBoundingClientRect();
  const tw = tip.offsetWidth;
  const th = tip.offsetHeight;
  const W0 = Number(win.dataset.w);
  const H0 = Number(win.dataset.h);
  const { tipGap, tipEdgeMargin } = L;
  let x = (cr.right - wr.left) / k + tipGap;
  if (x + tw > W0 - tipEdgeMargin) x = (cr.left - wr.left) / k - tw - tipGap;
  x = Math.max(tipEdgeMargin, Math.min(W0 - tw - tipEdgeMargin, x));
  const y = Math.max(30, Math.min(H0 - th - tipEdgeMargin, (cr.top - wr.top) / k));
  tip.style.left = `${x}px`;
  tip.style.top = `${y}px`;
}

function hideTip(win) {
  const tip = win?.querySelector('[data-we-tip]');
  if (tip) tip.hidden = true;
}

function afterRender(id) {
  const st = instances.get(id);
  const win = document.querySelector(`[data-we="${id}"]`);
  if (!st || !win) return;
  W.stackModalButtons(win.querySelector('.uix-we-modal__buttons'));
  if (st.scroll != null) {
    const sc = win.querySelector('[data-we-scroll]');
    const apply = () => {
      if (!sc || !sc.clientHeight || st.scroll == null) return;
      sc.scrollTop = st.scroll === 'end' ? sc.scrollHeight : st.scroll;
      st.scroll = null;
    };
    apply();
    // The page may hide the view while it loads (no size yet): apply once it has one.
    if (st.scroll != null && sc && typeof ResizeObserver !== 'undefined') {
      const ro = new ResizeObserver(() => { apply(); if (st.scroll == null) ro.disconnect(); });
      ro.observe(sc);
    }
  }
  if (st.screen === 'newworld') {
    const pin = st.nw.pinTip && win.querySelector(`[data-we-ps="${CSS.escape(st.nw.pinTip)}"]`);
    const sel = win.querySelector('.uix-we-card.is-selected');
    const sc = win.querySelector('[data-we-scroll]');
    if (sel && sc && sel.offsetTop + sel.offsetHeight > sc.clientHeight) sc.scrollTop = Math.max(0, sel.offsetTop - 60);
    if (pin) {
      pin.classList.add('is-hover');
      requestAnimationFrame(() => showTip(id, pin));
    }
  }
}

function go(id, screen, focus) {
  const st = instances.get(id);
  st.screen = screen;
  st.modal = null;
  rerender(id, focus);
}

/** Unsaved edits on the current screen (decision 6: leaving asks first). */
const hasEdits = (st) => (st.screen === 'customize' && czDirty(st.cz)) || (st.screen === 'modify' && !st.world.corrupt && st.modify.dirty);

/** Back one level: modal -> Customize (cancel) -> Modify / New World -> Worlds list -> home. With edits it asks first (decision 6). */
function back(id, force = false) {
  const st = instances.get(id);
  if (st.modal) { st.modal = null; rerender(id); return; }
  if (!force && hasEdits(st)) { st.modal = { kind: 'discard', then: 'back' }; rerender(id, '[data-we-act="modal-cancel"]'); return; }
  if (st.screen === 'customize') {
    const from = st.cz.from;
    st.cz = null;
    say('Customize: back without applying (didApply false)');
    go(id, from);
    return;
  }
  if (st.screen === 'modify' || st.screen === 'newworld') {
    say(`${st.screen === 'modify' ? 'Modify World' : 'Create New World'}: back to the Worlds list (singleplayer)${st.screen === 'modify' && st.modify.dirty ? ', unsaved changes discarded' : ''}`);
    if (id === 'flow') { go(id, 'worlds'); return; }
    if (id === WELCOME_ID) { closeWelcome(); return; }
    return;
  }
  say('Escape on the Worlds window: closes it (home screen)');
}

/** X (= home): nothing is saved; with edits it asks first (decision 6). */
function close(id, force = false) {
  const st = instances.get(id);
  if (!force && hasEdits(st)) { st.modal = { kind: 'discard', then: 'close' }; rerender(id, '[data-we-act="modal-cancel"]'); return; }
  say('X: closes the Worlds window (home screen); nothing is saved');
  if (id === WELCOME_ID) closeWelcome();
}

function resetModify(st, world) {
  st.world = { ...world, custom: { ...(world.custom ?? {}) } };
  st.modify = { name: world.name, file: world.file, status: null, dirty: false };
}

function onAction(id, act, el) {
  const st = instances.get(id);
  const nw = st.nw;
  switch (act) {
    case 'close': close(id); return;
    case 'back': case 'modal-cancel': back(id); return;
    case 'discard-confirm': {
      const then = st.modal?.then;
      st.modal = null;
      if (then === 'close') close(id, true); else back(id, true);
      return;
    }
    case 'open-modify': resetModify(st, WORLD); go(id, 'modify'); return;
    case 'open-corrupt': resetModify(st, CORRUPT); go(id, 'modify'); return;
    case 'open-newworld': st.nw = newWorldState(); go(id, 'newworld', '[data-we-field="nw-name"]'); return;
    // Modify World
    case 'copy-seed': say(`seed ${st.world.seed} copied to the clipboard`); return;
    case 'copy-playstyle': case 'copy-settings': say('playstyle + full world configuration copied as JSON (vanilla wcu.ToJson())'); return;
    case 'delete': st.modal = { kind: 'delete' }; rerender(id, '[data-we-act="modal-cancel"]'); return;
    case 'delete-confirm':
      say(`${st.world.file} moved to the recycle bin; back to the Worlds list`);
      if (id === 'flow') go(id, 'worlds'); else if (id === WELCOME_ID) closeWelcome(); else { st.modal = null; rerender(id); }
      return;
    case 'backup': st.modal = { kind: 'backup' }; rerender(id, '[data-we-act="backup-confirm"]'); return;
    case 'backup-confirm':
      st.modal = null;
      st.modify.status = `Saved as ${E.backupFileName(st.world.file, NOW)}`;
      say(`backup ${E.backupFileName(st.world.file, NOW)} written to the BackupSaves folder`);
      rerender(id);
      return;
    case 'repair': st.modal = { kind: 'repair' }; rerender(id, '[data-we-act="repair-confirm"]'); return;
    case 'repair-confirm': st.modal = null; rerender(id); say(`starts ${st.world.file} in repair mode (ConnectToSingleplayer, RepairMode = true; upgrade / no-write-access prompts as vanilla)`); return;
    case 'new-with-seed':
      st.nw = newWorldState({ seed: String(st.world.seed), playstyle: st.world.playstyle });
      say(`Create New World with seed ${st.world.seed} and the playstyle ${playstyleOf(st.world.playstyle).title} selected`);
      go(id, 'newworld', '[data-we-field="nw-name"]');
      return;
    case 'save': {
      const issue = E.fileNameProblem(st.modify.file);
      if (issue === 'empty' || issue === 'invalid') { say('Save: fix the file name first'); return; }
      say(`saved: name "${st.modify.name}"${st.modify.file !== st.world.file ? `, file renamed to ${st.modify.file}` : ''}${Object.keys(st.world.custom).length ? ', world config written' : ''}; back to the Worlds list (vanilla)`);
      st.world.name = st.modify.name;
      st.world.file = st.modify.file;
      st.modify.dirty = false;
      if (id === 'flow') go(id, 'worlds'); else if (id === WELCOME_ID) closeWelcome(); else rerender(id);
      return;
    }
    case 'customize':
      st.cz = st.screen === 'newworld' ? customizeState('newworld', nw) : customizeState('modify', st.world);
      go(id, 'customize');
      return;
    // Customize
    case 'apply': {
      const cz = st.cz;
      if (cz.from === 'newworld') {
        Object.assign(nw, { playstyle: cz.playstyle, height: cz.height, seed: cz.seed, custom: { ...cz.custom } });
      } else {
        st.world.custom = { ...cz.custom };
        st.modify.dirty = true;
      }
      say(`Customize applied (${Object.keys(cz.custom).length} custom values)${cz.from === 'modify' ? '; written when Modify World is saved' : ''}`);
      st.cz = null;
      go(id, cz.from);
      return;
    }
    case 'paste-settings': say('pasted world config from the clipboard (vanilla wcu.FromJson; locked rows of an existing world stay)'); return;
    case 'clear-search': st.cz.query = ''; rerender(id, '.uix-we-search input'); return;
    // New World
    case 'dice': nw.name = E.randomWorldName(PLAYER, nw.playstyle === 'creativebuilding'); nw.nameCustom = false; rerender(id, '[data-we-field="nw-name"]'); return;
    case 'save-playstyle': st.modal = { kind: 'save-playstyle' }; rerender(id, '.uix-we-modal input'); return;
    case 'save-playstyle-confirm': st.modal = null; rerender(id); say('BetterMods: playstyle saved (Custom preset, appears in the list)'); return;
    case 'delete-playstyle': st.modal = { kind: 'delete-playstyle' }; rerender(id, '[data-we-act="modal-cancel"]'); return;
    case 'delete-playstyle-confirm': st.modal = null; nw.playstyle = 'surviveandbuild'; rerender(id); say('BetterMods: playstyle file deleted; selection back to its base'); return;
    case 'create': {
      const warning = E.createWorldWarning(nw.playstyle, nw.height);
      if (warning) { st.modal = { kind: 'height', warning }; rerender(id, '[data-we-act="create-confirm"]'); return; }
      onAction(id, 'create-confirm', el);
      return;
    }
    case 'create-confirm': {
      st.modal = null;
      rerender(id);
      const name = nw.name.trim() || E.randomWorldName(PLAYER, nw.playstyle === 'creativebuilding');
      say(`creates "${name}" (${E.worldSaveFileName(name)}), ${playstyleOf(nw.playstyle).title}, height ${nw.height}, seed ${nw.seed || 'random'} (ConnectToSingleplayer; BetterMods' profile gate runs)`);
      return;
    }
    default: say(act);
  }
}

export function wireWorldEdit(root, report) {
  const flowRoot = root.querySelector('[data-we-flow-root]');
  if (!flowRoot) return;
  reports.fn = report;
  const idOf = (el) => el.closest?.('[data-we]')?.dataset.we;
  root.querySelectorAll('[data-we]').forEach((w) => afterRender(w.dataset.we));
  // The button and nav widths are measured at the theme's web fonts: lay the galleries out again once they are loaded.
  // (No focus moves: unlike rerender, nothing was interacted with; a gallery holding the focus is skipped.)
  relayoutWhenFontsReady(() => root.querySelectorAll('[data-we-host]'), (host) => {
    const id = host.dataset.weHost;
    const st = instances.get(id);
    const size = sizes.get(id);
    if (!st || !size) return;
    host.innerHTML = windowHtml(st, size.w, size.h);
    initWidgets(host);
    afterRender(id);
  });

  // The welcome mock's Worlds window: pen / Create New World open these screens in place (capture: before the Worlds module).
  root.addEventListener('click', (e) => {
    const host = e.target.closest?.('[data-wd-host="mm"]');
    if (!host || e.target.closest('[data-we]')) return;
    const pen = e.target.closest('[data-wd-edit]');
    const create = e.target.closest('[data-wd-act="new-world"]');
    if (!pen && !create) return;
    const row = pen?.closest('[data-wd-row]');
    // In-use saves keep the Worlds window's own "no write access" message.
    if (row?.classList.contains('is-error') && !/corrupt/i.test(row.textContent ?? '')) return;
    if (openWelcome(host, pen ? 'modify' : 'newworld', row)) {
      e.stopPropagation();
      e.preventDefault();
    }
  }, true);

  root.addEventListener('click', (e) => {
    const size = e.target.closest('[data-we-size]');
    if (size && flowRoot.contains(size)) {
      flowSize = Number(size.dataset.weSize);
      flowRoot.innerHTML = flowFrame();
      initWidgets(flowRoot);
      afterRender('flow');
      return;
    }
    const id = idOf(e.target);
    if (!id) return;
    const st = instances.get(id);
    const act = e.target.closest('[data-we-act]');
    if (act && !act.disabled) { onAction(id, act.dataset.weAct, act); return; }
    if (e.target.closest('.uix-we-scrim') && !e.target.closest('.uix-we-modal')) { back(id); return; }
    const page = e.target.closest('[data-we-page]');
    if (page) {
      st.cz.page = Number(page.dataset.wePage);
      st.cz.query = '';
      rerender(id, `[data-we-page="${st.cz.page}"]`);
      return;
    }
    const card = e.target.closest('[data-we-ps]');
    if (card) {
      const p = playstyleOf(card.dataset.wePs);
      if (p.unusable) { say(`${p.title} is unavailable (BetterMods refuses the click)`); return; }
      if (p.code !== st.nw.playstyle) {
        // Vanilla keeps the customizations across clicks; BetterMods clears them when moving onto / off a preset.
        if (p.custom || p.readOnly || playstyleOf(st.nw.playstyle).custom || playstyleOf(st.nw.playstyle).readOnly) st.nw.custom = {};
        st.nw.playstyle = p.code;
        st.nw.height = p.height ?? (st.nw.height > E.worldHeightRange(p.code).max ? E.WORLD_HEIGHT.defaultHeight : st.nw.height);
        if (!st.nw.nameCustom) st.nw.name = E.randomWorldName(PLAYER, p.code === 'creativebuilding');
        st.nw.pinTip = null;
        rerender(id, `[data-we-ps="${CSS.escape(p.code)}"]`);
      }
    }
  });

  root.addEventListener('dblclick', (e) => {
    const card = e.target.closest('[data-we-ps]');
    const id = idOf(e.target);
    if (card && id && !card.classList.contains('is-disabled')) onAction(id, 'create', card);
  });

  root.addEventListener('input', (e) => {
    const id = idOf(e.target);
    if (!id) return;
    const st = instances.get(id);
    const f = e.target.dataset.weField;
    if (f === 'world-name' || f === 'file-name') {
      if (f === 'world-name') st.modify.name = e.target.value; else st.modify.file = e.target.value;
      const dirty = st.modify.name !== st.world.name || st.modify.file !== st.world.file || st.modify.dirty;
      if (f === 'file-name' || dirty !== st.modify.dirty) { st.modify.dirty = dirty; rerender(id, `[data-we-field="${f}"]`); }
      return;
    }
    if (f === 'nw-name') { st.nw.name = e.target.value; st.nw.nameCustom = true; const c = e.target.closest('.uix-we').querySelector('.uix-we-header__context .uix-we-ellipsis'); if (c) c.textContent = E.worldSaveFileName(st.nw.name); return; }
    if (f === 'nw-seed') { st.nw.seed = e.target.value.trim(); return; }
    if (f === 'cz-seed') { st.cz.seed = e.target.value.trim(); return; }
    if (e.target.closest('.uix-we-search') && st.cz) { st.cz.query = e.target.value; rerender(id, '.uix-we-search input'); return; }
    const num = e.target.closest('[data-we-number]');
    if (num && st.cz) { st.cz.custom[num.dataset.weNumber] = String(Math.round(Number(e.target.value) || 0)); }
  });

  root.addEventListener('change', (e) => {
    const id = idOf(e.target);
    const code = e.target.dataset?.weConfig;
    if (!id || !code) return;
    const st = instances.get(id);
    st.cz.custom[code] = e.target.checked ? 'true' : 'false';
    say(`${ATTR[code].label}: ${e.target.checked ? 'On' : 'Off'}`);
  });

  root.addEventListener('uix-change', (e) => {
    const id = idOf(e.target);
    if (!id) return;
    const st = instances.get(id);
    if (!st.cz) return;
    if (e.target.closest('[data-we-playstyle]')) {
      // Vanilla onPlayStyleChanged: WorldConfigsCustom cleared, the height slider re-ranged (BetterMods: a preset's height).
      const code = e.detail.value;
      st.cz.playstyle = code;
      st.cz.custom = {};
      const range = E.worldHeightRange(code);
      st.cz.height = PS[code]?.height ?? Math.min(range.max, st.cz.height);
      say(`playstyle ${playstyleOf(code).title}: the other pages reset to its values`);
      rerender(id, '[data-we-playstyle] .uix-select__trigger');
      return;
    }
    const sel = e.target.closest('[data-we-select]');
    if (sel) { st.cz.custom[sel.dataset.weSelect] = String(e.detail.value); say(`${ATTR[sel.dataset.weSelect].label}: ${E.configValueName(ATTR[sel.dataset.weSelect], String(e.detail.value))}`); return; }
    const sl = e.target.closest('[data-we-slider]');
    if (sl && e.detail.values) {
      const v = e.detail.values[0];
      if (sl.dataset.weSlider === '__height') st.cz.height = v; else st.cz.custom[sl.dataset.weSlider] = String(v);
    }
  });

  root.addEventListener('pointerover', (e) => {
    const card = e.target.closest?.('[data-we-ps]');
    const id = idOf(e.target);
    if (!card || !id) return;
    const win = card.closest('.uix-we');
    win.querySelectorAll('.uix-we-card.is-hover').forEach((c) => c !== card && c.classList.remove('is-hover'));
    showTip(id, card);
  });
  root.addEventListener('pointerout', (e) => {
    const card = e.target.closest?.('[data-we-ps]');
    if (!card || card.contains(e.relatedTarget)) return;
    const st = instances.get(idOf(card));
    if (st?.nw.pinTip === card.dataset.wePs) return;
    hideTip(card.closest('.uix-we'));
  });

  root.addEventListener('keydown', (e) => {
    const id = idOf(e.target);
    if (!id || e.key !== 'Escape') return;
    // An open dropdown closes first (its own handler); a focused text field is blurred first (the menu's Escape postfix).
    if (e.target.closest('.uix-select') && e.target.closest('.uix-select').querySelector('[aria-expanded="true"]')) return;
    e.preventDefault();
    e.stopPropagation();
    if (e.target.matches('input:not([type=checkbox])') && !instances.get(id).modal) { e.target.blur(); e.target.closest('.uix-we')?.focus({ preventScroll: true }); return; }
    back(id);
  });
}
