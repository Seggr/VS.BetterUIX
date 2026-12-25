// Sample data and texts of the in-game BetterMods mock-ups (bettermods-ingame.js). The interface texts are BetterMods' own, copied from
// its sources and language files ("Installed mods", "All", "Close", "Movable" are the game's keys); mods and profiles are samples.

/** Sample mods. versions: 2+ = picker; actions = has the "more" menu; on = in the viewed profile; older = release for an older game. */
export const MODS = [
  { id: 'bettermods', name: 'BetterMods', type: 'Code', author: 'BetterMods', desc: 'Mod profiles, mod DB browser and config editor', version: '1.9.2', icon: 'layers', hue: 38, on: true, actions: true },
  { id: 'carry', name: 'Carry Baskets', type: 'Code', author: 'copperkeg', desc: 'Carry chests and baskets on your back', version: '1.8.0', versions: 2, icon: 'folder', hue: 26, on: true, actions: true },
  { id: 'creative', name: 'Creative Mode', type: 'Content', author: 'Tyron', desc: 'Contains all content for the creative game mode', version: '1.22.8', icon: 'compass', hue: 210, on: true, core: true },
  { id: 'hearth', name: 'Hearth & Kiln', type: 'Code', author: 'Marla Stone', desc: 'More ovens, kilns and ways to keep warm', version: '1.4.0', versions: 3, icon: 'flame', hue: 14, on: true, actions: true, update: '1.5.0' },
  { id: 'lantern', name: 'Lantern Lights', type: 'Content', author: 'tallowworks', desc: 'Twelve lanterns with glass in every colour', version: '2.0.1', icon: 'sun', hue: 46, on: false, actions: true },
  { id: 'orchard', name: 'Orchard Keeper', type: 'Content', author: 'Fen, Birch, Rowan', desc: 'Graft, prune and harvest eleven new fruit trees', version: '0.9.4', versions: 2, icon: 'apple', hue: 96, on: true, actions: true, older: '0.10.1 (1.21)' },
  { id: 'prospect', name: 'prospectors-almanac_2.1.0.zip', type: '', version: '', icon: 'file', hue: 30, on: false, error: 'Dependency' },
  { id: 'river', name: 'River Mills', type: 'Code', author: 'weir', desc: 'Water wheels for querns, helve hammers and pulverizers', version: '1.1.3', icon: 'droplet', hue: 200, on: true, actions: true, retracted: true },
  { id: 'survival', name: 'Survival Mode', type: 'Content', author: 'Tyron', desc: 'Contains all content for the survival game mode', version: '1.22.8', icon: 'pickaxe', hue: 120, on: true, core: true },
  { id: 'wool', name: 'Wool & More', type: 'Content', author: 'loomkeeper', desc: 'Shearing, spinning and woven clothes', version: '1.7.0', versions: 2, icon: 'star', hue: 320, on: false, actions: true },
  { id: 'zoom', name: 'Zoom Button', type: 'Code', author: 'farsight', desc: 'Hold a key to look closer', version: '1.2.0', icon: 'eye', hue: 180, on: true, actions: true },
];

export const LONG_MODS = [
  { ...MODS[0] },
  { id: 'long1', name: 'Immersive Medieval Architecture, Masonry and Stonework Expansion (Community Continued)', type: 'Content', author: 'The Guild of Very Patient Stonemasons', desc: 'Adds arches, vaults, flying buttresses, crenellations and four hundred carved blocks', version: '10.12.103-rc.4', versions: 2, icon: 'home', hue: 30, on: true, actions: true, update: '10.13.0-rc.1' },
  { id: 'long2', name: 'WWWWWWWW and mmmmmmmm: the widest letters that the font has to offer', type: 'Code', author: 'wide', desc: 'One line only', version: '1.0.0', icon: 'type', hue: 280, on: false, actions: true, retracted: true },
  ...MODS.slice(2, 7),
];

export const PROFILES = [{ name: 'Default', applied: true }, { name: 'Hollow Oak server' }, { name: 'Building' }, { name: 'Testing' }];
export const LONG_PROFILES = [{ name: 'Default' }, { name: 'Weekend server with Anna, Ben and the rest of the crew', applied: true }, { name: 'Building' }, { name: 'Hardcore wilderness run, second attempt' },
  { name: 'Testing' }, { name: 'Old world 1.21' }, { name: 'Creative' }, { name: 'Winter start' }, { name: 'Map making' }, { name: 'Screenshots' }, { name: 'LAN party' }, { name: 'Vanilla' }];

export const TEXT = {
  en: {
    title: 'Mod Profiles', heading: 'Installed mods', browse: 'Find New Mods', configs: 'Other configs', profiles: 'Profiles', add: '+ New profile', export: 'Export profile', apply: 'Apply Profile', close: 'Close',
    chips: ['All', 'Enabled', 'Disabled', 'Updates', 'Code', 'Content'], filter: 'Filter mods', sorts: ['Sort: Name', 'Sort: Enabled first', 'Sort: Updates first'],
    count: '{0} of {1} on', shown: '{0} shown', on: '{1} of {0} mods on', updates: ['{0} update available', '{0} updates available'], applied: '{0} applied', viewing: 'Viewing the applied profile: changes take effect in the next world.',
    viewingOther: 'Viewing {0}: changes apply on Apply Profile.', notice: 'Toggles edit this profile; BetterMods is shared by all. Apply Profile affects the next world.',
    done: 'Applied "{0}". It takes effect the next time you load a world.', update: 'Update {0}', core: 'Core', Code: 'Code', Content: 'Content', retracted: 'Retracted', error: 'This mod could not be loaded ({0}).',
    hint: '{0} mod update available (+{1} for game 1.21.7) - install it from the Mods screen in the main menu.',
    hintMany: '{0} mod updates available (+{1} for game 1.21.7) - install them from the Mods screen in the main menu.',
    movable: 'Movable', names: ['Default', 'Building'],
  },
  de: {
    title: 'Mod-Profile', heading: 'Installierte Mods', browse: 'Neue Mods finden', configs: 'Andere Konfigs', profiles: 'Profile', add: '+ Neues Profil', export: 'Profil exportieren', apply: 'Profil anwenden', close: 'Schließen',
    chips: ['Alle', 'Aktiviert', 'Deaktiviert', 'Updates', 'Code', 'Inhalt'], filter: 'Mods filtern', sorts: ['Sort.: Name', 'Sort.: Aktivierte zuerst', 'Sort.: Updates zuerst'],
    count: '{0} von {1} an', shown: '{0} angezeigt', on: '{1} von {0} Mods aktiviert', updates: ['{0} Update verfügbar', '{0} Updates verfügbar'], applied: '{0} angewendet', viewing: 'Angewendetes Profil: Änderungen wirken in der nächsten Welt.',
    viewingOther: '{0} wird angezeigt: Änderungen wirken mit "Profil anwenden".', notice: 'Schalter gelten für dieses Profil, BetterMods für alle. "Profil anwenden" wirkt ab nächster Welt.',
    done: '"{0}" angewendet. Es wirkt, sobald du das nächste Mal eine Welt lädst.', update: 'Update {0}', core: 'Basis', Code: 'Code', Content: 'Inhalt', retracted: 'Zurückgezogen',
    error: 'Diese Mod konnte nicht geladen werden ({0}).', hint: '{0} Mod-Update verfügbar (+{1} für Spielversion 1.21.7) - unter "Mods" im Hauptmenü installieren.',
    movable: 'Beweglich', names: ['Standard', 'Bauen'],
  },
  ru: {
    title: 'Профили модов', heading: 'Установленные моды', browse: 'Найти новые моды', configs: 'Другие конфиги', profiles: 'Профили', add: '+ Новый профиль', export: 'Экспорт профиля', apply: 'Применить профиль', close: 'Закрыть',
    chips: ['Все', 'Включённые', 'Выключенные', 'Обновления', 'Код', 'Контент'], filter: 'Фильтр модов', sorts: ['Порядок: имя', 'Порядок: включённые', 'Порядок: обновления'],
    count: 'включено {0} из {1}', shown: 'показано: {0}', on: 'Включено модов: {1} из {0}', updates: ['Доступно {0} обновление', 'Доступно {0} обновления'], applied: 'Применён: {0}', viewing: 'Это применённый профиль: изменения подействуют в следующем мире.',
    viewingOther: 'Просмотр профиля {0}: изменения подействуют после «Применить профиль».', notice: 'Вы меняете этот профиль; BetterMods общий для всех. «Применить профиль» действует на следующий мир.',
    done: 'Применён профиль «{0}». Он подействует при следующей загрузке мира.', update: 'Обновление {0}', core: 'Базовый', Code: 'Код', Content: 'Контент', retracted: 'Отозвано',
    error: 'Этот мод не удалось загрузить ({0}).', hint: 'Доступно {0} обновление модов (+{1} для игры 1.21.7) - установите его из менеджера модов в главном меню.',
    movable: 'Открепить', names: ['Основной', 'Стройка'],
  },
};

/** Version menu entries: [text, hint, flags]. flags: sel (chosen), db (mod DB only, muted), warn (hint in the warning tone), more. */
export const VERSIONS = [['1.6.0-rc.1', '', 'db'], ['1.5.0', '', 'db'], ['1.4.0', '', 'sel'], ['1.3.2', '', ''], ['1.2.0', '(Retracted)', 'warn'], ['1.1.0', '(1.21)', 'db warn'], ['Show all 14 versions', '', 'more']];

/** Mod DB browser rows: name, author, summary, downloads, hue, icon, installed. */
export const DB = [
  ['Hearth & Kiln', 'Marla Stone', 'More ovens, kilns and ways to keep warm through the winter', '412.6k', 14, 'flame', true],
  ['Carry Baskets', 'copperkeg', 'Carry chests, baskets and more on your back', '389.1k', 26, 'folder', true],
  ['Orchard Keeper', 'Fen, Birch, Rowan', 'Graft, prune and harvest eleven new fruit trees', '96.4k', 96, 'apple', true],
  ['Immersive Medieval Architecture, Masonry and Stonework Expansion (Community Continued)', 'The Guild of Very Patient Stonemasons', 'Adds arches, vaults, flying buttresses, crenellations and four hundred carved blocks to every kind of rock', '71.2k', 30, 'home', false],
  ['River Mills', 'weir', 'Water wheels for querns, helve hammers and pulverizers', '58k', 200, 'droplet', true],
  ['Night Sky', 'farsight', 'Real constellations, a moon calendar and a star chart to craft', '44.7k', 240, 'moon', false],
  ['Trail Signs', 'waymark', 'Small signs that point to your waypoints', '31.9k', 40, 'map', false],
  ['Smithing Ledger', 'anvilkeep', 'Shows how much metal a work item still needs', '27.3k', 0, 'hammer', false],
];

export const SORTS = ['Downloads (most)', 'Follows (most)', 'Trending', 'Updated (newest)', 'Comments (most)', 'Name A-Z'];
export const TAGS = ['Cooking', 'Crafting', 'Creatures', 'Food', 'Library', 'Weapons', 'Worldgen'];
/** Entries of the version drop-down in the detail view (BuildVersionOptions). */
export const RELEASES = ['1.5.0', '1.4.0', '1.3.2  (for 1.21)', '1.2.0  (untested)'];

export const DESC = [
  ['Hearth & Kiln', ['Winter is long. This mod adds five ovens, two kilns and a tiled stove that keeps a whole room warm until morning.', 'Everything can be built with what the game already has: clay, stone and a little copper.']],
  ['What you get', ['- Clay dome oven: bakes eight loaves at once', '- Bottle kiln: burns less firewood than a pit kiln', '- Tiled stove: warms a room for a full night']],
  ['Settings', ['Burn times and warmth can be changed in the config file, or in the game with a config editor.']],
  ['Known problems', ['Smoke is not drawn when the chimney passes a trapdoor.']],
  ['Credits', ['Models and sounds by the author.']],
];

/** Config editor rows (every control kind of ConfigEditor). c: switch | slider | number | dropdown | text | list | json; d = default. */
export const SETTINGS = [
  { heading: 'Warmth' },
  { t: 'Ovens warm the room', c: 'switch', v: true, d: true },
  { t: 'Show smoke', c: 'switch', v: false, d: true },
  { t: 'Warmth radius', c: 'slider', v: 9, min: 1, max: 16, unit: ' blocks', d: 6 },
  { t: 'Burn time multiplier', c: 'number', v: '1.5', d: '1', note: 'Range 0.1 to 10' },
  { t: 'Fuel', c: 'dropdown', v: 'Firewood and charcoal', d: 'Firewood and charcoal' },
  { sub: 'Messages' },
  { t: 'Message when the fire goes out', c: 'text', v: 'The hearth is cold', d: 'The hearth is cold' },
  { t: 'Blocks that count as a chimney', c: 'list', v: 'brickruined-*, claybricks-*', d: 'brickruined-*', note: 'Comma-separated' },
  { t: 'Recipes', c: 'json', v: '{ "loaves": 8, "minutes": 40 }' },
];
