// CI localization validator for the Terraria RPG Mod.
//
// Why this script exists:
//   tools/task-a-validation/validate-localization.ps1 loads Hjson.dll from an
//   installed tModLoader (Libraries/hjson/3.0.0/lib/netstandard1.3/Hjson.dll).
//   A public GitHub Actions runner has no tModLoader installation, so that
//   validator cannot run in CI.
//
//   This script re-implements the same checks with the reference JavaScript
//   implementation of the HJSON format (npm package "hjson", pinned in
//   tools/ci/package-lock.json). Both implementations follow the same HJSON
//   specification, so the parsed structure is equivalent.
//
// Checks (identical to validate-localization.ps1):
//   1. Both Localization/en-US_Mods.RPGMod.hjson and
//      Localization/ru-RU_Mods.RPGMod.hjson parse as valid HJSON.
//   2. Nodes contains exactly 75 localized nodes.
//   3. Stats contains exactly 7 localized stats.
//   4. Awakening.rogue has the Name, Effect and Bonus keys.
//   5. The sets of non-empty leaf keys of EN and RU are identical.
//
// Usage: node tools/ci/check-localization.js [--dir <localization directory>]

'use strict';

const fs = require('node:fs');
const path = require('node:path');
const Hjson = require('hjson');

const root = path.resolve(__dirname, '../..');
const dirIndex = process.argv.indexOf('--dir');
const localizationDir = dirIndex !== -1 && process.argv[dirIndex + 1]
  ? path.resolve(process.argv[dirIndex + 1])
  : path.join(root, 'Localization');
const languages = ['en-US', 'ru-RU'];
const EXPECTED_NODES = 75;
const EXPECTED_STATS = 7;
const ROGUE_AWAKENING_KEYS = ['Name', 'Effect', 'Bonus'];

const failures = [];

// Collects every leaf path of an HJSON tree. Leaf values that are empty
// strings are ignored, exactly like the PowerShell validator does.
function leafKeys(node, prefix = '', out = []) {
  if (node && typeof node === 'object' && !Array.isArray(node)) {
    for (const key of Object.keys(node)) leafKeys(node[key], prefix + key + '.', out);
    return out;
  }
  if (node !== '' && node !== null && node !== undefined) out.push(prefix.replace(/\.$/, ''));
  return out;
}

function load(language) {
  const file = path.join(localizationDir, `${language}_Mods.RPGMod.hjson`);
  const text = fs.readFileSync(file, 'utf8').replace(/^\uFEFF/, '');
  try {
    return Hjson.parse(text);
  } catch (error) {
    failures.push(`${language}: invalid HJSON (${error.message})`);
    return null;
  }
}

const keySets = {};

for (const language of languages) {
  const value = load(language);
  if (!value) continue;

  const nodes = value.Nodes;
  const stats = value.Stats;
  const rogue = value.Awakening && value.Awakening.rogue;

  if (!nodes || typeof nodes !== 'object' || Array.isArray(nodes)) {
    failures.push(`${language}: missing or malformed Nodes section`);
  } else if (Object.keys(nodes).length !== EXPECTED_NODES) {
    failures.push(`${language}: must have ${EXPECTED_NODES} localized nodes, found ${Object.keys(nodes).length}`);
  }

  if (!stats || typeof stats !== 'object' || Array.isArray(stats)) {
    failures.push(`${language}: missing or malformed Stats section`);
  } else if (Object.keys(stats).length !== EXPECTED_STATS) {
    failures.push(`${language}: must have ${EXPECTED_STATS} localized stats, found ${Object.keys(stats).length}`);
  }

  if (!rogue || typeof rogue !== 'object') {
    failures.push(`${language}: missing Awakening.rogue section`);
  } else {
    for (const key of ROGUE_AWAKENING_KEYS) {
      if (!Object.prototype.hasOwnProperty.call(rogue, key)) failures.push(`${language}: missing rogue awakening ${key}`);
    }
  }

  const keys = leafKeys(value).sort();
  keySets[language] = keys;
  console.log(`${language}: valid HJSON, ${Object.keys(nodes || {}).length} nodes, ${Object.keys(stats || {}).length} stats, ${keys.length} translated strings`);
}

const en = keySets['en-US'];
const ru = keySets['ru-RU'];
if (en && ru) {
  const onlyEn = en.filter(key => !ru.includes(key));
  const onlyRu = ru.filter(key => !en.includes(key));
  for (const key of onlyEn) failures.push(`key missing in ru-RU: ${key}`);
  for (const key of onlyRu) failures.push(`key missing in en-US: ${key}`);
}

if (failures.length) {
  console.error(failures.join('\n'));
  console.error(`FAIL: ${failures.length} localization problem(s)`);
  process.exit(1);
}
console.log('PASS: RU/EN nonempty localization key sets match.');
