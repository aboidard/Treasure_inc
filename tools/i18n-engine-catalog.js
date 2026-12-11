// Reads the French catalog of the engine: nouns, adjectives, descriptions, monsters, characters, tutorial item ids.
// The engine is expected next to this repository (../TreasureIncENGINE_rebirth), or in the ENGINE variable.
const fs = require('fs');
const path = require('path');
const E = path.join(process.env.ENGINE || path.join(__dirname, '..', '..', 'TreasureIncENGINE_rebirth'),
  'src/main/java/org/bogomips/treasureInc/engine') + '/';
const read = f => fs.readFileSync(E + f, 'utf8').replace(/\r/g, '');
const strings = s => [...s.matchAll(/"((?:[^"\\]|\\.)*)"/g)].map(m => m[1].replace(/\\"/g, '"'));

function list(src, name) {
  const m = src.match(new RegExp('\\b' + name + '\\s*=\\s*List\\.of\\(([\\s\\S]*?)\\);'));
  if (!m) throw new Error('no ' + name);
  return strings(m[1]);
}

const cat = read('item/ItemCatalog.java');
const eq = read('item/Equipment.java');
const out = { nouns: [], adjectives: [], descriptions: {}, monsters: [], characters: [], tutorial: [] };

const nouns = new Map();
for (const e of [...list(cat, 'COMMON_ITEM'), ...list(cat, 'RARE_ITEM')]) { const [n, g] = e.split(','); nouns.set(n, g); }
const kinds = eq.match(/enum Kind \{([\s\S]*?);\s*\n\s*final/)[1];
for (const e of strings(kinds).filter(s => /,[MF]$/.test(s))) { const [n, g] = e.split(','); nouns.set(n, g); }
for (const m of eq.matchAll(/also\(icons, Kind\.\w+, List\.of\(([^)]*)\)/g)) for (const e of strings(m[1])) { const [n, g] = e.split(','); nouns.set(n, g); }
out.nouns = [...nouns].map(([fr, g]) => ({ fr, g }));

const adjs = new Map();
for (const r of ['COMMON', 'UNCOMMON', 'RARE', 'EPIC', 'LEGENDARY'])
  for (const e of list(cat, r + '_ADJECTIVE')) { const [m, f] = e.split(','); adjs.set(m, f || null); }
out.adjectives = [...adjs].map(([m, f]) => ({ m, f }));

for (const r of ['COMMON', 'UNCOMMON', 'RARE', 'EPIC', 'LEGENDARY']) out.descriptions[r.toLowerCase()] = list(cat, r + '_DESCRIPTION');

for (const m of read('combat/Monster.java').matchAll(/new Kind\("(\w+)", "([^"]+)"/g)) out.monsters.push({ id: m[1], fr: m[2] });
for (const m of read('character/CharacterCatalog.java').matchAll(/character\((\d+), "([^"]+)"/g)) out.characters.push({ num: +m[1], fr: m[2] });
// the items of the tutorial are keys: "item.tutorial.<id>.name" and ".desc"; their texts are in i18n-names.js
for (const m of read('tutorial/Tutorial.java').matchAll(/trinket\("(\w+)"/g)) out.tutorial.push(m[1]);

module.exports = out;
if (require.main === module) console.log(JSON.stringify(out, null, 1));
