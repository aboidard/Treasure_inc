// Writes the engine catalog (item names, descriptions, monsters, characters) and the random expedition names of the
// client into Assets/Localization/strings.csv, with the English below and the Portuguese of tools/i18n-names-pt.json (by
// key). The other keys of the file are kept.
//   node tools/i18n-names.js           rewrites these keys (then menu Treasure Inc > Importer les textes in Unity)
//   node tools/i18n-names.js --check   fails if the engine has a text without English or Portuguese, or the file is not
//                                      up to date
// The engine stores keys of strings.csv, never text (see ItemInfo): a new noun, adjective, description, monster or
// character in its catalogue needs its English here and its Portuguese in the other file, or the check fails. In
// Portuguese a noun is followed by its gender ("espada|f") and an adjective has its two forms when they differ
// ("opaco|opaca"): see L.Agreed. Never reorder the descriptions of the engine
// (their index is stored).
const fs = require('fs');
const path = require('path');
const c = require('./i18n-engine-catalog.js');
const CSV = path.join(__dirname, '..', 'Assets', 'Localization', 'strings.csv');
const CHECK = process.argv.includes('--check');
const PORTUGUESE = require('./i18n-names-pt.json');

const NOUNS = {
  'babiole': 'trinket', 'breloque': 'charm', 'bibelot': 'knick-knack', 'broutille': 'trifle', 'bijou': 'jewel',
  'porte-bonheur': 'lucky charm', 'bricole': 'gizmo', 'bronze': 'bronze', 'curiosité': 'curio', 'étrangeté': 'oddity',
  'ornement': 'ornament', 'bizarrerie': 'peculiarity', 'décoration': 'decoration', "chef-d'oeuvre": 'masterpiece',
  'épée': 'sword', 'lame': 'blade', 'glaive': 'glaive', 'bouclier': 'shield', 'écu': 'escutcheon', 'targe': 'targe',
  'armure': 'armor', 'cuirasse': 'cuirass', 'plastron': 'breastplate', 'casque': 'helmet', 'heaume': 'helm',
  'paire de bottes': 'pair of boots', 'paire de gants': 'pair of gloves', 'gantelet': 'gauntlet', 'anneau': 'ring',
  'bague': 'band', 'amulette': 'amulet', 'pendentif': 'pendant', 'collier': 'necklace', 'talisman': 'talisman',
  'gri-gri': 'gris-gris', 'couronne': 'crown', 'diadème': 'circlet', 'hache': 'axe', 'hache de guerre': 'battle axe',
  'faux': 'scythe', 'lance': 'spear', 'pique': 'pike', 'masse': 'mace', 'fléau': 'flail',
  'marteau de guerre': 'war hammer', 'arc': 'bow', 'bâton': 'staff', 'sceptre': 'scepter',
};

const ADJECTIVES = {
  'insignifiant': 'insignificant', 'inintéressant': 'uninteresting', 'terne': 'dull', 'fade': 'bland',
  'livide': 'pallid', 'quelconque': 'nondescript', 'usé': 'worn', 'grisâtre': 'greyish', 'délavé': 'faded',
  'banal': 'banal', 'ordinaire': 'ordinary', 'courant': 'common', 'habituel': 'usual', 'original': 'original',
  'étonnant': 'astonishing', 'étrange': 'strange', 'atypique': 'atypical', 'inhabituel': 'unusual',
  'singulier': 'singular', 'anormal': 'abnormal', 'inusuel': 'uncommon', 'insolite': 'quirky',
  'intéressant': 'interesting', 'brillant': 'shiny', 'admirable': 'admirable', 'précieux': 'precious',
  'remarquable': 'remarkable', 'surprenant': 'surprising', 'rare': 'rare', 'rarissime': 'extremely rare',
  'incroyable': 'incredible', 'étincelant': 'sparkling', 'exceptionnel': 'exceptional',
  'spectaculaire': 'spectacular', "d'exception": 'outstanding', 'sans pareil': 'peerless', 'parfait': 'perfect',
  'sensationnel': 'sensational', 'prodigieux': 'prodigious', 'légendaire': 'legendary', 'fabuleux': 'fabulous',
  'mithique': 'mythical', 'fantastique': 'fantastic', 'transcendant': 'transcendent',
};

const DESCRIPTIONS = {
  "Objet bien mais pas top, il aurait été inventé il y a longtemps avant JC.": 'Nice but not great. It was supposedly invented long before Christ.',
  "Mais qu'est ce que c'est que cette matière ? mais c'est... c'est...": 'What on earth is this material? Why, it is... it is...',
  "De fabrication artisanale, il a été réalisé grace à un mouvement manuel rotatif en s'aidant de la région axillaire.": 'Handcrafted, made with a rotating manual motion with the help of the armpit area.',
  "Mais commençons par le début, qu'est-ce qu'un pont suspendu ?": "But let's start at the beginning: what is a suspension bridge?",
  "C'est un objet qui a été fabriqué par un artisan, et qui a été utilisé par un artisan.": 'An object made by a craftsman, and used by a craftsman.',
  "Bon sang mais c'est bien sûr !": 'Good heavens, of course!',
  "2,21 gigawatts !": '1.21 gigawatts!',
  "Il y a une etiquette : 'Made in Mordak'": "There is a label: 'Made in Mordak'",
  "Il y a une inscription : 'frottez moi'": "There is an inscription: 'rub me'",
  "Il y a une inscription : 'mangez moi'": "There is an inscription: 'eat me'",
  "Il y a une inscription : 'Lavage à la main uniquement'": "There is an inscription: 'Hand wash only'",
  "Il y a une inscription : 'ne pas mettre au micro-ondes'": "There is an inscription: 'do not microwave'",
  "Il y a une inscription : 'ne pas mettre au four'": "There is an inscription: 'not oven safe'",
  "Il y a une inscription : 'ne pas mettre au lave-vaisselle'": "There is an inscription: 'not dishwasher safe'",
  "Il y a une inscription : 'lavage 40 degrés maximum'": "There is an inscription: 'wash at 40 degrees maximum'",
  "J'ai trouvé ça dans un grenier, je ne sais pas ce que c'est...": "I found this in an attic, I don't know what it is...",
  "J'ai dépensé 1000 euros pour ça, c'est une arnaque !": "I paid 1000 euros for this, it's a scam!",
  "J'ai dépensé sans compter !": 'Money was no object!',
  "On en aprend pas plus sur le lore avec cette description, on est pas dans dans Dark Souls !": "This description tells you nothing about the lore. This isn't Dark Souls!",
  "Semble onereux, mais en réalité très bon marché.": 'Looks expensive, but is actually very cheap.',
  "Il y a une inscription : 'ne pas mettre au congélateur'": "There is an inscription: 'do not freeze'",
  "Il y a une inscription : 'ne pas mettre au réfrigérateur'": "There is an inscription: 'do not refrigerate'",
  "Ma grand-mère m'a donné ça, elle l'a trouvé dans un grenier.": 'My grandmother gave me this. She found it in an attic.',
  "Mon grand-père en utilisait pour faire des crêpes.": 'My grandfather used one to make pancakes.',
  "Utilisé par les plus grands chefs.": 'Used by the greatest chefs.',
  "Utile dans certaines situations.": 'Useful in some situations.',
  "Parfaitement incassable regardez ! *crush* *crush* *crush*": 'Perfectly unbreakable, look! *crush* *crush* *crush*',
  "D'une solidité à toute épreuve.": 'Tough as nails.',
  "Incroyable, mais vrai !": 'Unbelievable, but true!',
  "Incroyablement léger.": 'Incredibly light.',
  "Incroyablement lourd.": 'Incredibly heavy.',
  "Il y une étiquette sur laquelle on trouve un lien vers un site de vente en ligne.": 'There is a label with a link to an online shop.',
  "Avez-vous projeté de mettre du gameplay dans ce jeu ?": 'Did you plan to put any gameplay in this game?',
  "Je vais vous faire une offre que vous ne pourrez refuser.": "I'm gonna make you an offer you can't refuse.",
  "Vous avez de la chance, c'est la dernière pièce de ce type.": "You're in luck, it's the last one of its kind.",
  "Un objet de collection.": "A collector's item.",
  "Elle se hâte trop, Burrhus, de triompher : J'embrasse mon rival, mais c'est pour l'étouffer.": 'She is too quick, Burrhus, to triumph: I embrace my rival, but only to smother him.',
  "Il faut cultiver son jardin.": 'We must cultivate our garden.',
  "Mais qu'est-ce que c'est que ça ?": 'What on earth is that?',
  "Ceci est absolument inutile.": 'This is absolutely useless.',
  "Je ne sais pas pourquoi j'ai acheté ça.": "I don't know why I bought this.",
  "Est-ce que quelqu'un peut m'expliquer à quoi ça sert ?": 'Can someone explain to me what this is for?',
  "Je parie que ça ne sert à rien.": "I bet it's good for nothing.",
  "C'est juste pour le style.": "It's just for style.",
  "Ça pourrait être utile un jour, peut-être.": 'It might come in handy one day. Maybe.',
  "Il y a une inscription : 'ne pas donner à manger après minuit'": "There is an inscription: 'do not feed after midnight'",
  "Il y a une inscription : 'garder hors de portée des enfants et des huissiers'": "There is an inscription: 'keep out of reach of children and bailiffs'",
  "Ça sent le fond de tiroir et la nostalgie.": 'It smells of old drawers and nostalgia.',
  "Mon chat l'a renversé de la table trois fois, donc il est solide.": 'My cat knocked it off the table three times, so it is sturdy.',
  "Il y a un post-it : 'à jeter, mais pas tout de suite'.": "There is a sticky note: 'throw away, but not just yet'.",
  "Garanti 2 ans, mais le magasin a fermé il y a 10 ans.": '2-year warranty, but the shop closed 10 years ago.',
  "Il manque la notice. Et le reste, aussi.": 'The manual is missing. And so is the rest.',
  "C'est un objet qui sort de l'ordinaire.": 'An object out of the ordinary.',
  "Il attire l'attention par sa singularité.": 'Its singularity draws the eye.',
  "On ne voit pas souvent ce genre d'objet.": "You don't see this kind of thing often.",
  "Il a quelque chose de spécial.": 'There is something special about it.',
  "Pas commun, mais pas extraordinaire non plus.": 'Not common, but not extraordinary either.',
  "Mon beau-frère jure qu'il en a vu un pareil, mais il dit ça de tout.": 'My brother-in-law swears he has seen one just like it, but he says that about everything.',
  "Il fait un petit bruit de hamster quand on le secoue.": 'It makes a little hamster noise when you shake it.',
  "Ni bon, ni mauvais : juste suspect.": 'Neither good nor bad: just suspicious.',
  "Un objet rare et précieux.": 'A rare and precious object.',
  "Il se distingue par sa qualité exceptionnelle.": 'It stands out for its exceptional quality.',
  "Peu d'exemplaires existent dans le monde.": 'Few of these exist in the world.',
  "Il est recherché par les collectionneurs.": 'Collectors are after it.',
  "Sa rareté en fait un objet de valeur.": 'Its rarity makes it valuable.',
  "Un expert l'a regardé longuement avant de dire « hmm ».": "An expert stared at it for a long time before saying 'hmm'.",
  "Il brille tellement que les pies font la queue devant ma fenêtre.": 'It shines so much that magpies queue outside my window.',
  "Certifié authentique par un monsieur très sûr de lui.": 'Certified genuine by a very confident gentleman.',
  "Un objet épique digne des légendes.": 'An epic object worthy of legends.',
  "Il possède des caractéristiques hors du commun.": 'It has remarkable properties.',
  "Sa puissance est reconnue par tous.": 'Its power is known to all.',
  "Il est au centre de nombreuses histoires.": 'It is at the heart of many stories.',
  "C'est une de mes plus belle pièce...": 'One of my finest pieces...',
  "J'ai dépeché un de mes meilleurs hommes pour aller chercher ça !": 'I sent one of my best men to fetch this!',
  "Un véritable chef-d'œuvre.": 'A true masterpiece.',
  "Les dragons eux-mêmes demandent à le voir en vitrine.": 'Even dragons ask to see it in the display case.',
  "Il a survécu à trois déménagements et une belle-mère.": 'It has survived three house moves and a mother-in-law.',
  "Si vous l'astiquez, une petite musique d'ascenseur épique se déclenche.": 'Polish it and a little epic elevator tune starts playing.',
  "Un objet légendaire, unique en son genre.": 'A legendary object, one of a kind.',
  "Il est entouré de mystère et de fascination.": 'It is shrouded in mystery and fascination.',
  "Sa renommée dépasse les frontières.": 'Its fame knows no borders.',
  "Il est convoité par les plus grands aventuriers.": 'The greatest adventurers covet it.',
  "Sa place est dans un musée !": 'It belongs in a museum!',
  "Un certain professeur Johanes l'a cherché toute sa vie.": 'A certain professor Johanes searched for it all his life.',
  "Nulle part dans le monde on ne trouve de tel objet.": 'Nowhere in the world will you find such an object.',
  "Un trésor inestimable.": 'A priceless treasure.',
  "Les bardes ont renoncé à rimer avec son nom.": 'Bards have given up finding a rhyme for its name.',
  "Il a été signé par Dieu, enfin je crois, l'écriture est illisible.": "It was signed by God. I think. The handwriting is illegible.",
  "On raconte qu'il fait automatiquement gagner aux jeux de société. On raconte.": 'They say it makes you win every board game. They say.',
};

const MONSTERS = {
  rat: 'Mine rat', bat: 'Bat', goblin: 'Pilfering goblin', spider: 'Giant spider', slime: 'Sticky slime',
  skeleton: 'Skeleton', mummy: 'Mummy', ghost: 'Wraith', troll: 'Cave troll', golem: 'Stone golem',
};

const CHARACTERS = {
  1: 'Kentucky Johanes', 2: 'Brok the quartermaster', 3: 'Vax the corporal', 4: 'Gnik the goblin',
  5: 'Maëlle the squire', 6: 'Durgan the dwarf porter', 7: 'Samir the desert explorer', 8: 'Grokk the orc',
  9: 'Velvet-Paws the feline', 10: 'Brann Copperbeard', 11: 'Dame Aurore the knight', 12: 'Cog the clockwork knight',
  13: 'Tariq the turquoise guardian', 14: 'Brunhilde the Northerner', 15: 'Sylvaëlle the crimson elf',
  16: 'Elwyn the silver elf', 17: 'Rakham the old paladin', 18: 'Aurélio the golden warrior',
  19: 'Baron Midnight the purple knight', 20: 'Malphas the Horned', 21: 'Corvina the raven countess',
};

// the items of the tutorial: id (see Tutorial.java), French name and description, English name and description
const TUTORIAL = [
  ['coins', 'Pièces de monnaie très anciennes',
    "Au moins 2003. Un numismate a pleuré en les voyant ; personne ne sait si c'était de joie.",
    'Very ancient coins', 'From 2003 at least. A coin collector cried when he saw them; nobody knows if it was joy.'],
  ['map', 'Carte au trésor du parking',
    "La croix rouge indique l'emplacement exact d'un trésor. Ou d'une Twingo, les avis divergent.",
    'Parking lot treasure map', 'The red cross marks the exact spot of a treasure. Or of a hatchback, opinions differ.'],
  ['machete', 'Machette émoussée de Kentucky',
    'Elle coupe surtout le beurre, mais avec une conviction rare. Kentucky la cherchait depuis 1987.',
    "Kentucky's blunt machete", 'It mostly cuts butter, but with rare conviction. Kentucky had been looking for it since 1987.'],
  ['worm', 'Gérard, ver de terre sacré',
    'Vénéré par une civilisation disparue. Lui, en revanche, est toujours là, et il a faim.',
    'Gérard, sacred earthworm', 'Worshipped by a lost civilization. He, on the other hand, is still here, and he is hungry.'],
  ['scroll', 'Parchemin maudit',
    'Malédiction ancestrale ou conditions générales de vente : les experts hésitent encore.',
    'Cursed scroll', 'Ancestral curse or terms and conditions of sale: experts are still undecided.'],
];

// the random expedition names of the client (StringGenerator): "Expédition,F" and "douloureux,douloureuse"
const EXPEDITION_NOUNS = [
  ['expedition', 'Expédition', 'F', 'expedition'], ['adventure', 'Aventure', 'F', 'adventure'],
  ['raid', 'Baroud', 'M', 'raid'], ['wandering', 'Errance', 'F', 'wandering'], ['episode', 'Épisode', 'M', 'episode'],
  ['ordeal', 'Épreuve', 'F', 'ordeal'], ['escapade', 'Péripétie', 'F', 'escapade'],
  ['folly', 'Imprudence', 'F', 'folly'], ['conquest', 'Conquête', 'F', 'conquest'],
  ['encounter', 'Rencontre', 'F', 'encounter'], ['mishap', 'Mésaventure', 'F', 'mishap'],
  ['venture', 'Équipée', 'F', 'venture'], ['destiny', 'Destin', 'M', 'destiny'],
  ['undertaking', 'Entreprise', 'F', 'undertaking'], ['odyssey', 'Odyssée', 'F', 'odyssey'],
  ['event', 'Événement', 'M', 'event'],
];
const EXPEDITION_ADJECTIVES = [
  ['painful', 'douloureux', 'douloureuse', 'painful'], ['incredible', 'incroyable', null, 'incredible'],
  ['fruitful', 'fructueux', 'fructueuse', 'fruitful'], ['enriching', 'enrichissant', 'enrichissante', 'enriching'],
  ['rewarding', 'rémunérateur', 'rémunératrice', 'rewarding'], ['lucrative', 'lucratif', 'lucrative', 'lucrative'],
  ['profitable', 'rentable', null, 'profitable'], ['salutary', 'salutaire', null, 'salutary'],
  ['fertile', 'fertile', null, 'fertile'], ['productive', 'productif', 'productive', 'productive'],
  ['interesting', 'intéressant', 'intéressante', 'interesting'], ['juicy', 'juteux', 'juteuse', 'juicy'],
  ['abundant', 'fécond', 'féconde', 'abundant'], ['inexhaustible', 'intarissable', null, 'inexhaustible'],
  ['generous', 'généreux', 'généreuse', 'generous'],
];

const slug = s => s.normalize('NFD').replace(/[\u0300-\u036f]/g, '').toLowerCase().replace(/[^a-z0-9]+/g, '_').replace(/^_|_$/g, '');
const rows = [];
const add = (key, en, fr) => {
  if (en === undefined) throw new Error('no English for ' + key + ' (' + fr + ')');
  const pt = PORTUGUESE[key];
  if (!pt) throw new Error('no Portuguese for ' + key + ' (' + fr + ') in tools/i18n-names-pt.json');
  if (/^(expedition\.)?noun\./.test(key) && !/^[^|]+\|[mf]$/.test(pt)) throw new Error('no gender in the Portuguese of ' + key);
  rows.push([key, en, fr, pt]);
};

// "{0}" the noun, "{1}" the adjective
add('item.name', '{1} {0}', '{0} {1}');
for (const n of c.nouns) add('noun.' + slug(n.fr), NOUNS[n.fr], n.fr);
for (const a of c.adjectives) {
  add('adj.' + slug(a.m), ADJECTIVES[a.m], a.m);
  if (a.f && a.f !== a.m) add('adj.' + slug(a.m) + '.f', ADJECTIVES[a.m], a.f);
}
for (const r in c.descriptions) c.descriptions[r].forEach((d, i) => add('item.desc.' + r + '.' + i, DESCRIPTIONS[d], d));
if (c.tutorial.join() !== TUTORIAL.map(t => t[0]).join()) throw new Error('tutorial items: ' + c.tutorial.join());
for (const [id, frName, frDesc, name, desc] of TUTORIAL) {
  add('item.tutorial.' + id + '.name', name, frName);
  add('item.tutorial.' + id + '.desc', desc, frDesc);
}
for (const m of c.monsters) add('monster.' + m.id, MONSTERS[m.id], m.fr);
add('monster.guardian', '{0}, guardian of the chest', '{0}, gardien du coffre');
for (const ch of c.characters) add('character.' + ch.num + '.name', CHARACTERS[ch.num], ch.fr);
// "{0}" the noun, "{1}" the adjective, first letter in capital
add('expedition.name', '{1} {0}', '{0} {1}');
for (const [id, fr, g, en] of EXPEDITION_NOUNS) add('expedition.noun.' + id + (g === 'F' ? '.f' : ''), en, fr);
for (const [id, m, f, en] of EXPEDITION_ADJECTIVES) {
  add('expedition.adj.' + id, en, m);
  if (f) add('expedition.adj.' + id + '.f', en, f);
}

// --- strings.csv: the generated keys replace the previous ones, where the first of them is (at the end when there is none)
function parse(text) {
  const out = []; let row = [], field = '', q = false;
  for (let i = 0; i < text.length; i++) {
    const ch = text[i];
    if (q) { if (ch === '"') { if (text[i + 1] === '"') { field += '"'; i++; } else q = false; } else field += ch; }
    else if (ch === '"') q = true;
    else if (ch === ',') { row.push(field); field = ''; }
    else if (ch === '\n') { row.push(field); out.push(row); row = []; field = ''; }
    else if (ch !== '\r') field += ch;
  }
  if (field || row.length) { row.push(field); out.push(row); }
  return out;
}
const cell = s => /[",\n]/.test(s) ? '"' + s.replace(/"/g, '""') + '"' : s;
const generated = new Set(rows.map(r => r[0]));
const GENERATED = /^(noun|adj|monster|item\.desc|item\.tutorial|expedition\.(noun|adj))\.|^(item\.name|expedition\.name|monster\.guardian)$|^character\.\d+\.name$/;
const isGenerated = (r, i) => i > 0 && (GENERATED.test(r[0]) || generated.has(r[0]));
const before = parse(fs.readFileSync(CSV, 'utf8'));
const kept = before.filter((r, i) => !isGenerated(r, i));
const first = before.findIndex(isGenerated);
const at = first < 0 ? kept.length : first;
const all = [...kept.slice(0, at), ...rows, ...kept.slice(at)];
const seen = new Set();
for (const r of all) { if (seen.has(r[0])) throw new Error('duplicate ' + r[0]); seen.add(r[0]); }
const text = all.map(r => r.map(cell).join(',')).join('\n') + '\n';
if (CHECK) {
  if (fs.readFileSync(CSV, 'utf8').replace(/\r/g, '') !== text) {
    console.error('strings.csv is not up to date with the engine: run node tools/i18n-names.js');
    process.exit(1);
  }
  console.log('strings.csv is up to date with the engine (' + rows.length + ' keys)');
  process.exit(0);
}
fs.writeFileSync(CSV, text);
console.log(kept.length - 1, 'kept,', rows.length, 'generated,', kept.length - 1 + rows.length, 'keys');
