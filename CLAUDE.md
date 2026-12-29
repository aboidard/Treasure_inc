# Treasure_inc_app

Client du jeu Android : Unity 2022.3.62f3, C#. Parle uniquement à TreasureIncAPI ; les règles de jeu sont dans le
moteur, le client affiche et rejoue (ex. le mini-jeu d'expédition rejoue le `run` renvoyé par le moteur).

## Organisation
- `Assets/Scripts/` : `Manager`, `UI`, `Game`, `Entity`, `Tools`, `Audio`, `ScriptableObject`, `Exception`.
- `Assets/Scenes`, `Assets/Prefabs` : scènes et prefabs (YAML Unity, éviter de les éditer à la main).
- `README.md` : équipements, emplacements, skins, police, combats.
- Ne pas lire : `Library`, `Temp`, `Logs`, `obj`, `Build`, `UserSettings`, `*.csproj`, `Assets/Plugins`, `Assets/Tgz`,
  ni les fichiers `.meta` sauf besoin précis.

## Commandes
Pas de tests ni de script de build. Le build Android se fait depuis l'éditeur Unity.
Vérifier la compilation (éditeur fermé) :
```powershell
& "C:\Program Files\Unity\Hub\Editor\2022.3.62f3\Editor\Unity.exe" -batchmode -quit -projectPath . -logFile -
```
N'afficher que les lignes `error CS`.
Textes : `Assets/Localization/strings.csv` (`key,en,fr,pt`, portugais du Brésil), importé par le menu Treasure Inc > Importer les textes.
Les noms d'objets, descriptions, monstres et personnages du moteur y sont écrits par `node tools/i18n-names.js`
(anglais dans ce script, portugais dans `tools/i18n-names-pt.json`) ; `node tools/i18n-names.js --check` échoue si le moteur a un texte sans anglais ou sans portugais.
En portugais, un nom porte son genre (`espada|f`) et un adjectif ses deux formes (`opaco|opaca`) : voir `L.Agreed`.

## Règles
- Interface : priorité au WYSIWYG. Les éléments d'UI d'une fonctionnalité vivent dans la scène ou un prefab, avec des
  RectTransform réglables dans l'éditeur ; le code les retrouve (références sérialisées ou recherche par nom) et les
  remplit, sans les recréer ni écraser leurs positions et tailles. Ne pas éditer le YAML des scènes/prefabs à la main :
  passer par l'éditeur Unity, ou par le serveur MCP Unity (unity-mcp) quand il est installé (outil local optionnel :
  ne pas commiter son paquet dans `Packages/manifest.json`), puis enregistrer la scène/le prefab ; à défaut, un script
  d'éditeur ponctuel (`Assets/Scripts/Editor`), supprimé une fois appliqué et commité. Garder un repli par code si les
  objets manquent. Ne créer par code que les éléments dynamiques (listes, cases, objets instanciés). Exemple : la carte
  du mode histoire, sous `LocationGridPanel` de `MainScene` (`SendExpeditionPanel.BuildStoryLayout`).
  Police : `UIBuilder.ModelText`, `Assets/Font/Jersey15-Regular.ttf`.
- Skins : une couleur de texte ou de fond d'interface vient de la feuille du skin (`UISkins.Current`, `SkinImage`,
  `SkinText`, `SkinButton`, `SkinShadow`), pas d'un script ; les images d'un skin sont des PNG. Le skin `dossier` est
  clair : pas de texte blanc en dur. Voir « Skins de l'interface » du README.
- Numéros partagés avec le moteur (emplacements 1–9, `graphics` = rang dans `ItemManager.sprites`, skins `ItemArt`) :
  ne jamais réordonner ; n'ajouter qu'en accord avec le moteur.
- Les textes des compétences (`spe1`, `spe2`…) sont dans `Equipment.cs`.
- Version : `bundleVersion` et `AndroidBundleVersionCode` dans `ProjectSettings/ProjectSettings.asset`
  (version minimale exigée : voir `AGENTS.md` à la racine).
