// Writes the words of the nicknames of the engine (src/main/resources/pseudos.csv: type,cle,fr,en) into
// Assets/Localization/strings.csv: nickname.title.<key> and nickname.word.<key>. The other keys of the file are kept.
//   node tools/i18n-nicknames.js           rewrites these keys (then menu Treasure Inc > Importer les textes in Unity)
//   node tools/i18n-nicknames.js --check   fails if the file is not up to date with the engine
// The engine is expected next to this repository (../TreasureIncENGINE_rebirth), or in the ENGINE variable.
const fs = require('fs');
const path = require('path');
const CSV = path.join(__dirname, '..', 'Assets', 'Localization', 'strings.csv');
const SOURCE = path.join(process.env.ENGINE || path.join(__dirname, '..', '..', 'TreasureIncENGINE_rebirth'),
  'src/main/resources/pseudos.csv');
const TYPES = { titre: 'title', mot: 'word' };

const lines = text => text.replace(/^\uFEFF/, '').replace(/\r/g, '').split('\n').filter(l => l);
const words = lines(fs.readFileSync(SOURCE, 'utf8')).slice(1).map(line => {
  const cells = line.split(',');
  if (cells.length !== 4 || cells.some(c => !c || c.includes('"')) || !TYPES[cells[0]]) throw new Error('unexpected line: ' + line);
  const [type, key, fr, en] = cells;
  return `nickname.${TYPES[type]}.${key},${en},${fr}`;
});
const before = fs.readFileSync(CSV, 'utf8').replace(/\r/g, '');
const after = lines(before).filter(l => !/^nickname\.(title|word)\./.test(l)).concat(words).join('\n') + '\n';
if (process.argv.includes('--check')) {
  if (before !== after) {
    console.error('strings.csv is not up to date with the engine: run node tools/i18n-nicknames.js');
    process.exit(1);
  }
  console.log('strings.csv is up to date with the engine (' + words.length + ' words)');
  process.exit(0);
}
fs.writeFileSync(CSV, after);
console.log(words.length, 'words');
