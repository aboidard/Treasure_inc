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
Textes : `Assets/Localization/strings.csv` (`key,en,fr`), importé par le menu Treasure Inc > Importer les textes.
Les noms d'objets, descriptions, monstres et personnages du moteur y sont écrits par `node tools/i18n-names.js`
(anglais dans ce script) ; `node tools/i18n-names.js --check` échoue si le moteur a un texte sans anglais.

## Règles
- Ne pas modifier scènes ni prefabs pour une fonctionnalité : créer les éléments par script au lancement
  (police : `UIBuilder.ModelText`, `Assets/Font/Jersey15-Regular.ttf`).
- Numéros partagés avec le moteur (emplacements 1–9, `graphics` = rang dans `ItemManager.sprites`, skins `ItemArt`) :
  ne jamais réordonner ; n'ajouter qu'en accord avec le moteur.
- Les textes des compétences (`spe1`, `spe2`…) sont dans `Equipment.cs`.
- Version : `bundleVersion` et `AndroidBundleVersionCode` dans `ProjectSettings/ProjectSettings.asset`
  (version minimale exigée : voir `AGENTS.md` à la racine).
