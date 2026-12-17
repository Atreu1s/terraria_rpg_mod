const fs = require('node:fs');
const path = require('node:path');
const { root, classes, trees, loadLocalization } = require('./data');

const escapeCell = text => text.replaceAll('|', '\\|');
const icon = id => '<img src="Assets/SkillIcons/' + id + '.png" width="32" alt=""/>';
const tiers = ['Class', 'I', 'II', 'III'];

// Localized tier labels keep the Russian README readable.
const tierLabels = {
  en: ['Class', 'I', 'II', 'III'],
  ru: ['Класс', 'I', 'II', 'III'],
};

function entry(section, id, fields) {
  const value = section[id];
  if (!value || fields.some(field => !value[field])) throw new Error('Missing localization for ' + id);
  return value;
}

function buildTables(language) {
  const { nodes, awakenings, classNames } = loadLocalization(language);
  const labels = tierLabels[language === 'ru-RU' ? 'ru' : 'en'];

  const nodeTables = Object.entries(classes).map(([id, info]) => {
    const className = language === 'ru-RU' ? (classNames[id] ?? info.name) : info.name;
    const title = className + (id === 'rogue' ? (language === 'ru-RU' ? ' (Calamity)' : ' (Calamity)') : '') + ' — all 15 nodes';
    const rows = trees[id].map((skill, index, tree) => {
      const { Name, Effect } = entry(nodes, skill, ['Name', 'Effect']);
      const parent = index === 0 ? '—' : entry(nodes, tree[Math.floor((index - 1) / 2)], ['Name']).Name;
      return '| ' + [
        icon(skill),
        labels[Math.floor(Math.log2(index + 1))],
        '**' + escapeCell(Name) + '**',
        escapeCell(parent),
        escapeCell(Effect),
      ].join(' | ') + ' |';
    });

    return [
      '<details>',
      '<summary><b>' + title + '</b></summary>',
      '',
      '| Icon | Tier | Node | Requires | Effect |',
      '| :---: | :---: | --- | --- | --- |',
      ...rows,
      '',
      '</details>',
    ].join('\n');
  }).join('\n\n');

  const awakeningTable = [
    '| Icon | Class | Awakening | Effect | Specialization bonus |',
    '| :---: | --- | --- | --- | --- |',
    ...Object.entries(classes).map(([id, info]) => {
      const { Name, Effect, Bonus } = entry(awakenings, id, ['Name', 'Effect', 'Bonus']);
      const className = language === 'ru-RU' ? (classNames[id] ?? info.name) : info.name;
      return '| ' + [icon('awaken_' + id), className, '**' + escapeCell(Name) + '**', escapeCell(Effect), escapeCell(Bonus)].join(' | ') + ' |';
    }),
  ].join('\n');

  return { nodeTables, awakeningTable };
}

require('./render');
const template = fs.readFileSync(path.join(__dirname, 'README.template.md'), 'utf8');
const en = buildTables('en-US');
const output = template.replace('{{NODES}}', () => en.nodeTables).replace('{{AWAKENINGS}}', () => en.awakeningTable);
fs.writeFileSync(path.join(root, 'README.md'), output);
console.log('README.md generated.');

// Russian README: same structure, tables built from the Russian localization.
const ruTemplate = fs.readFileSync(path.join(__dirname, 'README.template.ru.md'), 'utf8');
const ru = buildTables('ru-RU');
const ruOutput = ruTemplate.replace('{{NODES}}', () => ru.nodeTables).replace('{{AWAKENINGS}}', () => ru.awakeningTable);
fs.writeFileSync(path.join(root, 'README.ru.md'), ruOutput);
console.log('README.ru.md generated.');
