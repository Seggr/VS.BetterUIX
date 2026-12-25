// Texts of the BetterMods windows (mainmenu-bettermods-windows.js): BetterMods' own wording, copied from its language files, plus
// invented sample data (mod names, licences, log lines, numbers). Nothing here is synced with anything.

/** The license window's strings (BetterMods src/Localization/lang/*.json; English = the keys). */
export const LICENSE_TEXT = {
  en: { title: 'Mod license', titleN: 'Mod license ({0} of {1})', decline: 'Decline', accept: 'Accept', later: 'Not now', cancel: 'Cancel',
    showLicense: 'Show license', showAgreement: 'Show agreement', prev: 'Previous page', next: 'Next page', page: 'Page {0} of {1}',
    license: 'License ({0})', agreement: 'End user license agreement ({0})', type: 'License type: {0}',
    changed: 'The license of this mod has changed since you last accepted it.',
    two: 'You are asked to accept two texts: the license ({0}) and the end user license agreement ({1}).',
    notInstalled: 'If you decline, it is not installed.', staysOff: 'If you decline, it stays switched off.', switchedOff: 'If you decline, it is switched off.',
    blocked: 'Accept is available once you have opened: {0}' },
  de: { title: 'Mod-Lizenz', decline: 'Ablehnen', accept: 'Akzeptieren', later: 'Nicht jetzt',
    showLicense: 'Lizenz zeigen', showAgreement: 'Vertrag zeigen', prev: 'Vorige Seite', next: 'Nächste Seite', page: 'Seite {0} von {1}',
    license: 'Lizenz ({0})', agreement: 'Endbenutzer-Lizenzvertrag ({0})', type: 'Lizenzart: {0}',
    changed: 'Die Lizenz dieser Mod hat sich geändert, seit du sie zuletzt akzeptiert hast.',
    two: 'Du sollst zwei Texte akzeptieren: die Lizenz ({0}) und den Endbenutzer-Lizenzvertrag ({1}).',
    notInstalled: 'Wenn du ablehnst, wird sie nicht installiert.',
    blocked: 'Akzeptieren ist möglich, sobald du dies geöffnet hast: {0}' },
  ru: { title: 'Лицензия мода', decline: 'Отклонить', accept: 'Принять', later: 'Не сейчас',
    showLicense: 'Открыть лицензию', showAgreement: 'Открыть соглашение', prev: 'Предыдущая страница', next: 'Следующая страница', page: 'Страница {0} из {1}',
    license: 'Лицензия ({0})', agreement: 'Лицензионное соглашение с конечным пользователем ({0})', type: 'Тип лицензии: {0}',
    changed: 'Лицензия этого мода изменилась с тех пор, как вы приняли её в последний раз.',
    two: 'Вам предлагается принять два текста: лицензию ({0}) и лицензионное соглашение с конечным пользователем ({1}).',
    notInstalled: 'Если вы отклоните, он не будет установлен.',
    blocked: 'Принять можно будет, когда вы откроете: {0}' },
  'zh-cn': { title: '模组许可', decline: '拒绝', accept: '接受', later: '暂不',
    showLicense: '查看许可', showAgreement: '查看协议', prev: '上一页', next: '下一页', page: '第 {0} / {1} 页',
    license: '许可（{0}）', agreement: '最终用户许可协议（{0}）', type: '许可类型：{0}',
    changed: '自你上次接受以来，此模组的许可已更改。',
    two: '需要你接受两份文本：许可（{0}）和最终用户许可协议（{1}）。',
    notInstalled: '如果拒绝，则不会安装。',
    blocked: '打开以下文本后才能接受：{0}' },
  ar: { title: 'ترخيص التعديل', decline: 'رفض', accept: 'قبول', later: 'ليس الآن',
    showLicense: 'عرض الترخيص', showAgreement: 'عرض الاتفاقية', prev: 'الصفحة السابقة', next: 'الصفحة التالية', page: 'الصفحة {0} من {1}',
    license: 'الترخيص ({0})', agreement: 'اتفاقية ترخيص المستخدم النهائي ({0})', type: 'نوع الترخيص: {0}',
    changed: 'تغير ترخيص هذا التعديل منذ آخر مرة قبلته فيها.',
    two: 'يطلب منك قبول نصين: الترخيص ({0}) واتفاقية ترخيص المستخدم النهائي ({1}).',
    notInstalled: 'إذا رفضت، فلن يتم تثبيته.',
    blocked: 'يمكنك القبول بعد فتح: {0}' },
};

/** An invented licence and agreement (no real mod's text). */
export const LICENSE_BODY = [
  'HEARTH & KILN - MOD LICENSE',
  'Version 2, sample text for this mock-up',
  '',
  '1. What you may do',
  'You may use this mod in your own worlds and on servers you run, for as long as you follow this license. You may include it in a mod pack that is free of charge, unchanged and with this file.',
  '',
  '2. What you may not do',
  'You may not sell the mod or any part of it, upload a changed copy under the same name, or remove the notices in its files.',
  '',
  '3. Sources and assets',
  'The source code may be read and changed for your own use. Models, textures and sounds belong to their makers, who are named in CREDITS.txt; ask them before you use an asset anywhere else.',
  '',
  '4. No warranty',
  'The mod is provided as it is. Its makers are not liable for damaged worlds, lost progress or anything else that follows from using it. Make a backup of your world first.',
];

export const AGREEMENT_BODY = [
  'END USER LICENSE AGREEMENT',
  '',
  'By playing with this mod you agree to the following. If you do not agree, decline and do not use it.',
  '',
  '1. Online features',
  'The shared recipe book sends the recipes you publish to a server of the makers. Nothing is sent before you publish a recipe for the first time.',
  '',
  '2. Your content',
  'You keep every right to the recipes you publish. You allow other players to read them and to cook with them.',
  '',
  '3. Ending this agreement',
  'The agreement ends when you remove the mod. Recipes you published stay online until you delete them in the recipe book.',
];

/** A long licence (invented): its second page, taller than the well. */
export const LONG_BODY = [
  ['Definitions', '"Mod" means the files of this package in the form in which they were first published, and every later version the makers publish under the same name.'],
  ['Grant of rights', 'The makers grant you a free, non-exclusive right to use the mod, to copy it, and to give unchanged copies to others together with this text.'],
  ['Changed versions', 'A changed version must carry another name, state clearly that it was changed, and name this mod and its makers as its origin.'],
  ['Assets of third parties', 'Some sounds and textures come from other people. Their own terms apply to them; the file CREDITS.txt lists every one of them with its source.'],
  ['Servers', 'A server may require the mod and may offer it for download to the players who join, as long as nothing has to be paid for it.'],
  ['Translations', 'Translations sent to the makers may be used in every later version of the mod. Translators are named in the credits.'],
  ['Support', 'There is no right to support, to updates or to a version for a newer game. The makers answer questions as their time allows.'],
  ['Liability', 'The makers are liable only for damage they caused on purpose. Keep a backup of worlds you care about.'],
  ['Final terms', 'Should one of these terms be invalid, the others stay in force. A later version of this license applies to later versions of the mod only.'],
].flatMap(([head, text], i) => [`${i + 4}. ${head}`, text, '']);

/** Install queue entries; box: true / false = ticked or not, null = finished (no box, as BetterMods). */
export const QUEUE = [
  { name: 'Hearth & Kiln', sub: '1.4.0', status: 'Installed 1.4.0', box: null, icon: 'flame', hue: 15 },
  { name: 'Riverfolk', sub: '0.9.2', status: 'Installing 0.9.2...', box: true, icon: 'droplet', hue: 205 },
  { name: 'Lantern Roads', sub: 'newest for 1.22.8', status: 'Looking up on the mod DB...', box: true, icon: 'sun', hue: 45 },
  { name: 'Wild Orchards', sub: '2.1.0', status: 'Waiting - from the mod DB link', box: true, icon: 'leaf', hue: 110 },
  { name: 'Old World Maps', sub: '1.0.3 - not tagged for 1.22.8', status: 'Not selected - leaves the queue when you install', box: false, icon: 'map', hue: 35 },
  { name: 'Stone Quarry', sub: '3.0.1', status: 'Skipped - 3.0.1 is already installed', box: null, icon: 'pickaxe', hue: 220 },
  { name: 'Night Market', sub: '1.2.0', status: 'Could not install 1.2.0: you did not accept its license', box: null, icon: 'coin', hue: 280 },
  { name: 'Herb Garden', sub: '1.8.0', status: 'Failed: the mod DB did not answer (timed out)', box: null, error: true, icon: 'leaf', hue: 140 },
];
export const QUEUE_LONG = [
  { name: 'Copper Bells', sub: '1.1.0', status: 'Waiting - from the in-game browser', box: true, icon: 'bell', hue: 25 },
  { name: 'Wild Orchards', sub: '2.1.0', status: 'Waiting - from the mod DB link', box: true, icon: 'leaf', hue: 110 },
  { name: 'Lantern Roads', sub: 'newest for 1.22.8', status: 'Waiting - from the mod DB link', box: true, icon: 'sun', hue: 45 },
  { name: 'Old World Maps', sub: '1.0.3 - not tagged for 1.22.8', status: 'Not selected - leaves the queue when you install', box: false, icon: 'map', hue: 35 },
  { name: 'Riverfolk', sub: '0.9.2', status: 'Waiting', box: true, icon: 'droplet', hue: 205 },
  { name: 'Hearth & Kiln with every optional kitchen, bakery and pottery module', sub: '1.4.0', status: 'Waiting - from the in-game browser', box: true, icon: 'flame', hue: 15 },
  { name: 'Stone Quarry', sub: '3.0.1', status: 'Waiting', box: true, icon: 'pickaxe', hue: 220 },
  { name: 'Night Market', sub: '1.2.0', status: 'Waiting', box: true, icon: 'coin', hue: 280 },
];
export const QUEUE_NOTE = 'Install selected downloads each ticked mod into the profile you are viewing (Modded survival) and switches it on there; every other profile keeps what it has. Missing dependencies are added afterwards, and a mod already installed at that version is skipped. Unticked mods leave the queue when you install.';
export const QUEUE_EMPTY = 'The queue is empty. Use the 1-click install button on a mod\'s page on the mod DB website, or queue a release from the in-game mod browser.';

/** Log lines: [time, level, text] (OperationLogRules.FormatLine). */
export const LOG_SHORT = [
  ['21:14:05', '', '[BetterMods] Restore: the world Riverbend uses 3 mods that are not installed.'],
  ['21:14:05', '', '[BetterMods] Restore: riverfolk 0.9.2, lanternroads 1.3.0, herbgarden 1.8.0.'],
  ['21:14:06', '', '[BetterMods] Restore: looking up riverfolk on the mod DB...'],
  ['21:14:07', '', '[BetterMods] Restore: riverfolk 0.9.2 downloaded (1.8 MB).'],
  ['21:14:07', '', '[BetterMods] Restore: looking up lanternroads on the mod DB...'],
  ['21:14:08', 'WARN', '[BetterMods] Restore: lanternroads 1.3.0 is not tagged for 1.22.8; it is the version the world used.'],
  ['21:14:09', '', '[BetterMods] Restore: lanternroads 1.3.0 downloaded (640 KB).'],
  ['21:14:09', '', '[BetterMods] Restore: looking up herbgarden on the mod DB...'],
  ['21:14:39', 'ERROR', '[BetterMods] Restore: could not download herbgarden 1.8.0: the mod DB did not answer within 30 s.'],
  ['21:14:39', 'ERROR', '[BetterMods] Restore: 1 of 3 mods could not be restored. The world has not been started.'],
  ['21:14:39', '', '[BetterMods] Restore: switched on in the profile Modded survival: riverfolk 0.9.2, lanternroads 1.3.0.'],
];
export const LOG_LONG = Array.from({ length: 46 }, (_, i) => {
  if (i === 9) return ['21:20:19', 'WARN', '[BetterMods] Purge: stonequarry_2.1.4.zip is used by the profile Old frontier (1.21); kept.'];
  if (i === 17) return ['21:20:27', 'ERROR', '[BetterMods] Purge: could not remove stonequarry_2.3.2.zip: the file is in use by another process. Close the program that holds it, or restart the game, and purge again.'];
  return [`21:20:${String(10 + (i % 45)).padStart(2, '0')}`, '', `[BetterMods] Purge: stonequarry_2.${Math.floor(i / 5)}.${i % 5}.zip moved to the Recycle Bin.`];
});

/** Profiler table (invented numbers): method, client ms/s, total ms, calls, max ms, server ms/s, total ms, calls, max ms. */
export const TICKS = [
  ['riverfolk: BoatPhysics.OnTick', '3.42', '205.11', '3600', '4.90', '1.07', '64.20', '1200', '2.31'],
  ['lanternroads: LightSpread', '1.98', '118.90', '1200', '6.12', '0.31', '18.62', '240', '1.10'],
  ['survival: BlockEntityFirepit', '0.77', '46.30', '7200', '0.42', '0.92', '55.18', '7200', '0.51'],
  ['game: WeatherSimulation', '0.52', '31.16', '1200', '0.90', '0.48', '28.95', '1200', '0.77'],
  ['stonequarry: QuarryScan', '0.61', '36.72', '600', '1.92', '0.35', '21.04', '600', '2.07'],
  ['herbgarden: Growth.Every5s', '-', '-', '-', '-', '0.88', '52.90', '12', '9.84'],
  ['game: EntityBehaviorHealth', '0.18', '10.90', '14400', '0.06', '0.41', '24.66', '14400', '0.09'],
  ['nightmarket: StallRestock', '-', '-', '-', '-', '0.36', '21.47', '60', '1.75'],
  ['oldworldmaps: ChunkMapper', '0.34', '20.12', '300', '3.08', '-', '-', '-', '-'],
  ['wildorchards: Pollination', '-', '-', '-', '-', '0.29', '17.31', '30', '2.60'],
  ['hearthandkiln: OvenHeat', '0.04', '2.25', '1200', '0.03', '0.21', '12.70', '1200', '0.14'],
  ['betteruix: HudFade', '0.22', '13.05', '3600', '0.11', '-', '-', '-', '-'],
  ['copperbells: Schedule', '0.05', '3.10', '60', '0.21', '0.04', '2.66', '60', '0.18'],
];

/** Confirm questions that lost their icon and tone (BetterMods' own titles and texts; sample names). */
export const QUESTIONS = {
  purge: { title: 'Purge unused versions of Stone Quarry?', confirm: 'Purge',
    body: 'No profile or running game uses these copies of Stone Quarry:\n\n- 2.8.1: stonequarry_2.8.1.zip\n- 2.9.0: stonequarry_2.9.0.zip\n- 3.0.0: stonequarry_3.0.0.zip\n\nThey go to the Recycle Bin.\n\nKept: 3.0.1\n\nA copy that is in use (loaded this session) is left alone; restart the game and purge again.' },
  uninstall: { title: 'Uninstall Stone Quarry?', confirm: 'Uninstall',
    body: 'Stone Quarry is switched off in every profile and in the game\'s mod settings. This removes all 2 installed copies - the mod will be uninstalled:\n\n- 2.9.0: stonequarry_2.9.0.zip\n- 3.0.1: stonequarry_3.0.1.zip\n\nThey go to the Recycle Bin.\n\nA world that lists it offers to download it again when it starts.\n\nA copy that is in use (loaded this session) is left alone; restart the game and purge again.' },
  restore: { title: '3 mods this world uses are not installed', confirm: 'Download and play', extra: 'Play anyway',
    body: 'The world <strong>Riverbend</strong> last loaded with these mods, which are not installed any more:\n  - Riverfolk (riverfolk) 0.9.2\n  - Lantern Roads (lanternroads) 1.3.0\n  - Herb Garden (herbgarden) 1.8.0\n\n<strong>Download and play</strong> fetches exactly these versions from the mod DB, switches them on in the profile <strong>Modded survival</strong> and starts the world.\n<strong>Play anyway</strong> starts the world without them.' },
  failed: { title: 'Not every mod could be restored', confirm: 'Play anyway',
    body: 'Not restored:\n- Herb Garden 1.8.0: the mod DB did not answer\n\nRestored and switched on in <strong>Modded survival</strong>:\n- Riverfolk 0.9.2\n- Lantern Roads 1.3.0\n\nThe world has not been started. <strong>Play anyway</strong> starts it without what is missing; the details are in the BetterMods log (click the red notice).' },
  restart: { title: 'Restart needed', confirm: 'Play anyway', cancel: 'Back',
    body: 'Restored and switched on:\n- Riverfolk 0.9.2\n- Lantern Roads 1.3.0\n\nRestart the game to use the new version of Lantern Roads. This session already loaded another version, so the world would load without it now.\n<strong>Play anyway</strong> starts it regardless.' },
};
