// CI-safe version of tools/icons/check-v2.js.
//
// tools/icons/check-v2.js additionally validates the 17 raw 512x512 source
// images in tools/icons/_raw/. That directory is listed in .gitignore, so it is
// not part of a fresh clone and the original script cannot pass on a public
// runner.
//
// This script performs every check of check-v2.js that does not depend on the
// gitignored raw sources:
//   * 91 unique manifest entries in docs/icons.json
//   * 17 unique v2 IDs in tools/icons/v2-ids.json
//   * the expected group for every v2 ID
//   * no v2 output path overlaps a v1 baseline path
//   * every v1 PNG still matches its SHA-256 hash in baseline-v1.json
// When tools/icons/_raw/ is present (local runs) the raw 512x512 sources are
// validated as well.
//
// Usage: node tools/ci/check-icons-v2.js

'use strict';

const fs = require('node:fs');
const path = require('node:path');
const crypto = require('node:crypto');
const { root, entries, read } = require('../../tools/icons/common');
const v2Ids = require('../../tools/icons/v2-ids.json');
const baseline = require('../../tools/icons/baseline-v1.json');

let failed = 0;
const fail = message => { failed++; console.error(message); };

if (entries.length !== 91 || new Set(entries.map(e => e.id)).size !== 91) fail('Expected 91 unique manifest IDs');
if (v2Ids.length !== 17 || new Set(v2Ids).size !== 17) fail('Expected 17 unique v2 IDs');

for (const id of v2Ids) {
  const entry = entries.find(e => e.id === id);
  if (!entry) { fail('Missing ID ' + id); continue; }
  const expected = id === 'stat_cun' ? 'stat' : id === 'awaken_rogue' ? 'awakening' : 'rogue';
  if (entry.group !== expected) fail('Wrong group ' + id);
  if (baseline[entry.output]) fail('v2 path overlaps v1: ' + id);
}

for (const [file, hash] of Object.entries(baseline)) {
  const absolute = path.join(root, file);
  if (!fs.existsSync(absolute)) { fail('Missing baseline PNG: ' + file); continue; }
  const now = crypto.createHash('sha256').update(fs.readFileSync(absolute)).digest('hex');
  if (now !== hash) fail('Existing PNG changed: ' + file);
}

const rawDir = path.join(__dirname, '..', 'icons', '_raw');
if (fs.existsSync(rawDir)) {
  for (const id of v2Ids) {
    try {
      const png = read(path.join(rawDir, id + '.png'));
      if (png.width !== 512 || png.height !== 512) fail('Raw not 512x512: ' + id);
    } catch (error) {
      fail(id + ': ' + error.message);
    }
  }
} else {
  console.log('note: tools/icons/_raw/ is absent (gitignored), raw 512x512 sources are not verified in CI.');
}

if (failed) {
  console.error(`FAIL: ${failed} icon problem(s)`);
  process.exit(1);
}
console.log(`PASS: 17 v2 IDs; 91 unique entries; all ${Object.keys(baseline).length} v1 PNG hashes unchanged.`);
