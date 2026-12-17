const fs = require('node:fs');
const path = require('node:path');

const root = path.resolve(__dirname, '../..');
const source = fs.readFileSync(path.join(root, 'Common/Data/SkillTree.cs'), 'utf8');

// Class colors and the highlighted sample build used by the illustrations.
const classes = {
  warrior: { name: 'Warrior', color: '#e8604c', path: [0, 1, 3, 7] },
  ranger: { name: 'Ranger', color: '#5cc461', path: [0, 1, 4, 9] },
  mage: { name: 'Mage', color: '#a77bf0', path: [0, 2, 5, 11] },
  summoner: { name: 'Summoner', color: '#3cc8d0', path: [0, 2, 6, 14] },
  rogue: { name: 'Rogue', color: '#d46bb0', path: [0, 1, 4, 10] },
};

// Skill trees come from the code registry, so the illustrations and both
// README tables always match the shipped node IDs.
const trees = Object.fromEntries(Object.keys(classes).map(id => {
  const registry = source.match(new RegExp('string\\[\\] ' + id + '\\s*=\\s*\\{([^}]+)\\}'));
  if (!registry) throw new Error('Missing skill tree: ' + id);
  const nodes = Array.from(registry[1].matchAll(/"([a-z_]+)"/g), match => match[1]);
  if (nodes.length !== 15 || nodes[0] !== id || new Set(nodes).size !== nodes.length)
    throw new Error('Invalid skill tree: ' + id);
  return [id, nodes];
}));

function readLocale(language) {
  const path_ = path.join(root, `Localization/${language}_Mods.RPGMod.hjson`);
  return fs.readFileSync(path_, 'utf8');
}

// Reads a `{ key: { Field: value } }` section from a localization file.
function readSection(locale, name) {
  const section = locale.match(new RegExp('^' + name + ': \\{\r?\n([\\s\\S]*?)^}', 'm'));
  if (!section) throw new Error('Missing localization section: ' + name);
  return Object.fromEntries(Array.from(section[1].matchAll(/^\t([a-z_]+): \{\r?\n([\s\S]*?)^\t\}/gm), ([, key, body]) => [
    key, Object.fromEntries(Array.from(body.matchAll(/^\t\t(Name|Effect|Bonus): (.+)$/gm), ([, field, value]) => [
      field, value.startsWith('"') ? JSON.parse(value) : value,
    ])),
  ]));
}

// Localized display names for the classes, used by the Russian README.
function readClassNames(locale) {
  const section = locale.match(new RegExp('^Classes: \\{\r?\n([\\s\\S]*?)^}', 'm'));
  if (!section) throw new Error('Missing localization section: Classes');
  const names = {};
  for (const [key, body] of section[1].matchAll(/^\t([a-z_]+): \{\r?\n([\s\S]*?)^\t\}/gm)) {
    const name = body.match(/^\t\tName: (.+)$/m);
    if (name) names[key] = name[1];
  }
  return names;
}

function loadLocalization(language) {
  const locale = readLocale(language);
  return {
    nodes: readSection(locale, 'Nodes'),
    awakenings: readSection(locale, 'Awakening'),
    classNames: readClassNames(locale),
  };
}

module.exports = { root, classes, trees, loadLocalization };
