#Treasure Inc.

www.treasure-inc.fr

## Navigation
`Navigation` (objet du même nom dans `MainScene`) est le seul à savoir quel écran et quelles fenêtres sont ouverts.
- **Barre** (`MenuPanel`) : cinq onglets, toujours visibles ; les écrans d'une famille sont aussi dans la rangée `SubTabs`,
  sous les boutons du haut.
  - Le premier appui ouvre le dernier écran consulté de la famille (`Tab.seen`, oublié à la fermeture du jeu) ; le premier
    de la liste pendant le tutoriel et les guides.
  - Chaque appui suivant passe au suivant, puis revient au premier. Il saute les écrans absents, et La mine quand elle
    afficherait un message ou reprendrait une partie (`Match3Panel.CanChoose`). Il ne fait rien pendant un message, une
    question, un chargement, le tutoriel ou un guide. Depuis le choix d'un équipement, il revient d'abord à l'équipe.
  - Les points sous l'icône (`Dots`) : un par écran, plein pour celui qui est ouvert, ou que l'onglet ouvrira.

  | Onglet | Écrans |
  |---|---|
  | Stock | Inventaire, Forge, Vitrine |
  | Équipe | Équipe, Recrutement |
  | Repaire | aucun : ferme tout, ou ouvre les tampons si celui du jour est à prendre |
  | Partir | Histoire, La mine, Évènements, Arène |
  | Boutique | Boutique |

- **Écran** (`GameScreen`) : un seul à la fois, la barre reste utilisable. **Fenêtre** (quêtes, cadeaux, nouveautés, journal, tampons,
  réglages, fiche d'objet, statistiques, choix du personnage) : par-dessus l'écran, qui revient quand elle se ferme.
- **Fermer** : la croix (`Resources/Prefabs/System/CloseCross`), un toucher à côté (`TouchBeside`), ou la touche Retour, un
  niveau à la fois. Au repaire, un second appui dans les deux secondes quitte le jeu. La mine et un combat d'arène
  demandent d'abord une confirmation. Retour ne fait rien pendant un chargement, une invocation ou le tutoriel.
- **Ajouter un écran** : un `Panel` avec son `ScreenId`, une valeur à la fin de `GameScreen`, son nom et son ouverture dans
  `Navigation`, sa place dans `tabs` (inspecteur). Ce qui n'est pas un `Panel` implémente `ILayer` et appelle
  `Navigation.Opening`.

## Le repaire (décor de l'écran principal)

Derrière l'interface de `MainScene`, le prefab `Prefabs/Repaire/Repaire` (images : `Sprites/Repaire`) : une maison en
coupe où vivent les personnages qui ne sont pas partis. Un centième d'unité = un pixel du dessin (428 x 926), l'origine
du prefab est son coin en haut à gauche.

- **Cadrage** (`Repaire.Frame`) : la caméra bouge, pas le dessin. Il remplit la largeur, le sol de la mine touche le haut
  du menu ; sur un écran court il rapetisse et le fond se prolonge sur les côtés.
- **Personnages** : 13 postes (`RepairePost`), remplis dans l'ordre de `Repaire.posts`, l'équipage étant tiré au sort à
  chaque ouverture. Qui part libère son poste, qui rentre prend le premier libre. Les planches sont dans
  `Sprites/Repaire/RepaireCrew.asset`, retrouvées par le nom du portrait : un nouveau personnage y ajoute la sienne et son
  dormeur ; sans planche, il n'est pas montré.
- **Ronde de la vitrine** (`RepaireTrip`, poste `grimpeur`) : le personnage met dans sa poche des gemmes de la salle du trésor,
  monte l'échelle, les range dans les tiroirs sous la vitrine, en reprend d'autres et les rapporte au tas. Les arrêts, les
  gemmes (posées là où elles reposent) et les tiroirs sont des objets du prefab, chaque arrêt à côté ou au-dessus du
  précédent ; attentes et vitesses se règlent sur le composant. Elle a son propre compte de temps, plus long que la boucle.
  C'est un décor : la vitrine du joueur ne change pas.
- **Mouvements** : `RepaireMover` (boucles, étincelles, ronflements), tous sur l'horloge de `Repaire` (0,12 s, 48 temps) ;
  arrêtés pendant la mine et les invocations.
- **Pièces à toucher** (`RepaireRooms`) : trophées → Vitrine, dortoir → Équipe, cantine → Recrutement, forge → Forge, salle
  d'armes → Arène (si elle est ouverte), salle du trésor → Inventaire sur l'onglet
  Trésors, mine → La mine, tableau de la cantine → Tampons. La première zone qui contient le doigt gagne : le tableau est
  avant la cantine. Rien sous l'interface, un panneau, un guide ou le tutoriel.

### Vitrine

Dix places où exposer équipements et trésors (`ShowcaseManager`, règles et requêtes dans le README du moteur). Un objet
exposé quitte l'inventaire, comme un objet équipé. Panneau : prefab `Resources/Prefabs/ShowcasePanel`. Dans le décor :
`RepaireShowcase`, objet entouré de la couleur de sa rareté. Avec un serveur qui ne la connaît pas, elle reste vide et
son panneau ne s'ouvre pas.

### Tampons et grande roue

Une récompense par jour : sept tampons sur un chemin, le septième lance la grande roue, puis un chemin sur la carte
suivante. Lots, chances, jour et tirage viennent du moteur (son README, « Tampons ») ; le client affiche ce qu'il reçoit.

- `StampsManager` : l'état lu après le tutoriel, relu à minuit (secondes données par le serveur). Avec un ancien
  serveur il n'y a ni tableau, ni pastille, ni fenêtre, ni message.
- `StampsPanel` (prefab `Resources/Prefabs/StampsPanel`, images `Sprites/Stamps`) : trois pages, le chemin, la roue et les
  chances. La roue tourne jusqu'à la part répondue : fermer pendant l'animation ne perd rien. La fenêtre s'ouvre seule une
  fois par jour, après les nouveautés, quand `Navigation.IsBusy` est faux.
- Le tampon tombé ou la roue arrêtée, `LootPanel.ShowItems` dit ce qui a été reçu, minerais compris. La fenêtre des
  tampons fermée avant la fin, elle s'ouvre dès qu'elle ne cache ni fenêtre, ni mine, ni combat. Ensuite rien ne ressemble
  à un bouton : une ligne « Récupéré : … » sans cadre (`taken`, `prize`) et l'heure du prochain tampon en texte (`next`).
- `RepaireStamps` (`Tampons` dans le prefab `Repaire`) : le tableau, ses tampons, et un halo et un « ! » tant que le
  tampon du jour est à prendre. L'onglet Repaire porte la même pastille (`Navigation.hideoutMark`), car les expéditions
  dépliées peuvent cacher le tableau.
- Une sorte de lot : son icône et son nom dans `StampLots`, ses textes `stamps.*` dans `strings.csv`.

### Expéditions en cours

Les panneaux se touchent, du haut de `ExpeditionGridPanel` (`MainScene`, `VerticalLayoutGroup` sans espace) vers le bas, sous
la barre de repli : aucun appui entre deux panneaux n'atteint le repaire. Quand une expédition se termine, celles du dessous
remontent (`ExpeditionGridPanel.Pack` range les emplacements pris avant les libres, sans changer leur ordre : les deux d'un
raid restent voisins). Un raid arrête aussi les appuis.

### Expéditions repliées

La barre `ExpeditionFoldBar` de `MainScene` (`ExpeditionFold`) est visible dès qu'une expédition est en cours : têtes des
personnages partis, total de coffres, flèche. Un appui replie ou déplie toutes les expéditions ; le choix est gardé sur
l'appareil. Repliées, elles continuent (`CanvasGroup` transparent, jamais désactivées), sans leurs sons :
un son d'expédition passe par `ExpeditionFold.Play`. Le tutoriel et les guides de Marius les déplient. Un envoi accepté
par le serveur (expédition, groupe, évènement, raid, « Renvoyer ») les déplie aussi, et ce choix est gardé
(`ExpeditionFold.Unfold`) ; reprendre une expédition à l'ouverture du jeu n'y change rien.

En haut à gauche du panneau d'une expédition (`ExpeditionRunPanel.prefab`) : les coffres trouvés, puis l'étage en cours
sur le total. Le gardien de fin d'étage et son nom sont à droite. Un raid n'a ni l'un ni l'autre.

## Équipements des personnages

Les règles (génération des objets équipables, caractéristiques, compétences) sont dans le moteur : voir la section
« Équipements et personnages » de son README. Le client affiche et envoie les demandes à l'API.

- Un objet équipable a des `stats` (JSON du serveur, ex. `{"slot": 3, "for": 5, "spe1": "finish_him"}`) : elles sont
  affichées dans l'écran de l'objet au-dessus de la description, et l'objet porte une icône « gear » dans l'inventaire.
- Les textes des compétences (`spe1`, `spe2`…) sont locaux au client : `strings.csv` (`skill.<famille>.name`, `skill.<famille>_<niveau>.effect`), lus par `Equipment.cs`.
  Une compétence est une famille et un niveau (`riposte_1` ; un id sans niveau vaut le niveau 1 ; les évènements des
  combats portent la famille). Les chiffres importants d'un effet sont entre `<y>` et `</y>` dans `strings.csv` :
  `L.Highlight` les passe en jaune. Une compétence dont le client n'a pas les textes (`breakable`, retirée) n'est pas affichée.
- La sélection automatique de la vente a une case « équipables », décochée par défaut : les objets équipables ne sont
  alors jamais sélectionnés.
- Écran d'équipe (`TeamPanel`) : un clic sur un emplacement ouvre l'inventaire sur les objets qui y vont, un clic sur
  l'un d'eux l'équipe (il quitte l'inventaire). « Retirer » remet l'objet porté dans l'inventaire.
- Les objets portés par les autres personnages sont en fin de liste, sous une barre (prefab `WornSeparator`, placée par
  `SplitGridLayoutGroup`), avec la tête du porteur (`WearerIcon`). Leur bulle
  (`EquipTooltip`) a un bouton « Équiper » qui retire l'objet au porteur, sauf s'il est en expédition ; un second appui
  sur l'objet ferme la bulle sans rien changer. Ni la vente ni « Meilleur choix » ne les prennent.
- À l'envoi d'une expédition, le joueur choisit le personnage qui la mène (`CharacterChooser`) : c'est lui qui marche
  dans le mini-jeu. Il est indisponible jusqu'à l'ouverture du coffre ; quand tous sont partis, on ne peut plus ni
  creuser ni envoyer d'expédition.

### Numéros des emplacements

Ce sont ceux du moteur. `TeamPanel` retrouve chaque emplacement par son nom dans la scène (`TeamPanel/Crew/Inventory`) :

| N° | Emplacement | Objet de la scène | Position |
|---|---|---|---|
| 1 | Tête | `GameObject` | haut |
| 2 | Armure | `GameObject_1` | centre |
| 3 | Arme | `GameObject_4` | gauche |
| 4 | Bouclier | `GameObject_3` | droite |
| 5 | Bottes | `GameObject_2` | bas |
| 6 | Gants | `GameObject_6` | bas gauche |
| 7 | Anneau | `GameObject_5` | bas droite |
| 8 | Amulette | `GameObject_7` | petit, haut gauche |
| 9 | Talisman | `GameObject_8` | petit, haut droite |

Les personnages sont numérotés à partir de 1, dans l'ordre des portraits de `TeamPanel/ListCrewMask/ListCrew`.
Les éléments ajoutés par cette fonctionnalité (case « équipables », bouton « Retirer », icône, choix du personnage)
sont créés par les scripts au lancement : la scène et les prefabs ne sont pas modifiés.


### Jeter son prix dans le portail

Une invocation commence par `SummonOffering` : le puits du portail en contrebas, et le joueur qui glisse l'écran du bas vers
le haut pour y jeter ses pièces ou ses gemmes (selon la monnaie du portail). Un toucher ne jette rien ; après le jet, il
écourte l'animation. Le serveur a déjà fait les tirages : le message et l'animation ne font que les annoncer, d'après le
meilleur rang tiré.

| Message | Promet au moins | | Animation | Promet au moins |
|---|---|---|---|---|
| « Jeter » | rien | | rien, rat, 1 à 5 fantômes | rien |
| « Jeter » doré | A | | grimoire, main de squelette | A |
| « Jeter » arc-en-ciel | S | | pentacle et flammes | S |
| « Balancer ! » arc-en-ciel | SS | | temps suspendu et éclair | SS |

Les chances, par meilleur rang tiré, se règlent dans `Resources/SummonOdds` ; quels que soient ses chiffres, le code
(`SummonOdds.Promise`) n'affiche jamais une promesse que le tirage ne tient pas. Les places, tailles, couleurs et durées
sont dans le prefab `Resources/Prefabs/SummonOffering` (images : `Sprites/Summon/Offering*`, décor qui brûle :
`Material/UIBurn.shader`). Une nouvelle animation s'ajoute à `OfferingOmen`, à `SummonOdds` et à `SummonOffering.Play`.

### Personnages vedettes d'un portail

Quand un personnage `featured` du portail (réglé dans l'admin, onglet « Portails ») est tiré, `SummonAnimation` joue
`FeaturedCutIn` juste avant le cercle de son rang : sa tête en ombre, puis ses yeux qui scintillent. Une fois par
personnage et par invocation ; un toucher l'écourte, « Passer » la saute. Tout se règle dans le prefab
`Resources/Prefabs/FeaturedCutIn` (places, tailles, couleurs, durées ; images : `Sprites/Summon`). La place et la couleur
des yeux sont dans `Resources/CharacterPortraits` (`eyes`, à partir du personnage 1, en pixels depuis le coin haut gauche
du portrait) : un nouveau personnage y ajoute les siens, sinon il n'est pas annoncé.

### Garantie et jetons du recrutement

Réglés portail par portail dans l'admin (onglet « Portails »), décidés par le serveur ; le client ne fait que les montrer.

- **Garantie** : `GET portals` donne `pity: {rank, draws}`, et la jauge de `RecruitPanel` le nombre de tirages restants.
  Pas de garantie sur le portail : pas de jauge. Le personnage garanti porte l'étiquette `GuaranteedBadge`.
- **Jetons** : chaque tirage en rapporte (`tokens` du portail). Le bouton « Échange » ouvre `SummonExchangePanel` : une ligne
  par personnage échangeable (`SummonExchangeRow`), une confirmation, puis sa révélation (`SummonAnimation.Show`). Le
  bouton est caché tant qu'aucun portail ne donne de jetons et que le joueur n'en a pas.
- Le solde et les compteurs (`CharacterManager.summons`) ne changent à l'écran qu'après le résultat, pour ne rien dévoiler.
- Avec un serveur qui ne connaît pas les jetons, rien ne s'affiche.
- **Probabilités** : les chances ne sont plus sur l'écran. Le bouton du même nom ouvre `SummonRatesPanel` : la chance de chaque
  rang, puis une ligne par personnage du portail (`SummonRateRow`) avec la sienne (`rate` de `GET portals`).
- **Promo du jour** : un portail en gemmes peut offrir un tirage simple par jour à `discountCost` (calculé par le serveur).
  Tant qu'elle reste à prendre (`discounts` de `GET summons`), le bouton « Invoquer x1 » montre ce prix et le ruban rouge
  `DiscountRibbon`, et le tirage est demandé avec `discount: true`. Le serveur la rend à minuit, heure de Paris ; l'écran la
  relit à chaque ouverture.

Places, tailles et couleurs : prefabs `SummonExtras` (probabilités, jauge, jetons gagnés, échange, ruban),
`SummonExchangePanel`, `SummonRatesPanel` et `GuaranteedBadge` de `Resources/Prefabs` ; images : `Resources/Sprites/summon_token`
et `Resources/Sprites/discount_ribbon` (les deux queues du ruban sont ses bords de découpe).

### Éveil par doublons

Les étoiles (4 au plus) sont calculées par le serveur à partir des paliers du personnage : `stars`, `starsAt` et
`nextStarIn` des personnages, des tirages et de l'échange, `stars` et `maxStars` des équipes d'arène. Le client ne fait que
les montrer (`Awakening`, classe de base de ces entités). Serveur qui ne les connaît pas : ni étoile ni cadre, et
l'affichage d'avant (« PALIER FRANCHI ! », « Doublon : déjà x3 »).

- **Résultat d'une invocation** (`SummonAnimation.Awaken`) : étoile gagnée, jauge vers la prochaine, éveil final avec son
  cadre doré, ou jetons d'un doublon en trop (`duplicateTokens`). En x10, une étiquette par carte (`SummonStarBadge`) et le
  total dessous (`SummonTotals`).
- **Ailleurs** : étoiles (`StarRow`) dans l'équipe, la fiche Stats, l'échange et l'arène ; cadre doré seul
  (`AwakenedFrame`) sur les très petits portraits. Le cadre ne remplace pas la couleur de sélection.
- **Anciens doublons** : le serveur les convertit une fois ; `CharacterManager.TellConversion` l'annonce, puis prévient le
  serveur que le message est lu.

Places, tailles et couleurs : prefabs de `Resources/Prefabs/Awakening` ; images : `star_on`, `star_off`, `heart` et
`awakened_frame` de `Resources/Sprites`.

### Skins des équipements

Le `graphics` d'un objet est son rang dans `ItemManager.sprites` : les 181 sprites de la planche `roguelikeitems`
(réglés dans la scène), puis 144 skins dessinés par le code (`ItemArt`), ajoutés au lancement : 16 par famille
d'équipement (épées, boucliers, armures, casques, bottes, gants, anneaux, amulettes, talismans), soit 4 formes peintes
chacune avec 4 jeux de couleurs. Le moteur connaît ces numéros (`Equipment.Kind`, `engine.items.graphics-count`) et un
objet en base garde le sien : on n'ajoute une famille, une forme ou un jeu de couleurs qu'en accord avec le moteur, et
on ne change jamais l'ordre des existants. Une forme est une grille de 16 × 16 caractères, décrite en tête d'`ItemArt.cs`.

## Police

Tous les textes utilisent `Assets/Font/Jersey15-Regular.ttf` (Jersey 15, licence OFL jointe), une police pixel lisible
à petite taille. Les textes créés par le code reprennent celle d'un texte de la scène (`UIBuilder.ModelText`).

## Obstacles et combats

Tout est décidé par le moteur à l'envoi de l'expédition (voir « Obstacles et combats » dans son README) : la réponse
contient `run`, le chemin du personnage étage par étage, que le mini-jeu (`ExpeditionRunPanel`) se contente de rejouer.

- **Barricade** : le personnage s'arrête et frappe le temps indiqué par le serveur, puis la barricade casse.
- **Monstre** : le combat est rejoué événement par événement (coups, critiques, soins, esquives, compétences), avec les
  barres de vie du personnage (celle du prefab `CrewMember`) et du monstre. Toucher l'écran n'accélère ni l'un ni l'autre.
- **Gardien** : il cache le coffre de fin d'étage, qui apparaît à sa mort.
- **Mort** : si la vie du personnage tombe à zéro, l'expédition revient aussitôt ; l'écran de retour dit à quel étage il
  est tombé, et le serveur ne donne que la part des étages terminés.
- Les monstres et la barricade sont dessinés par le code (`MonsterArt`, une forme par `kind` du serveur), comme les
  textes qui s'envolent (`EncounterView`, `FloatingText`) : ni la scène ni les prefabs ne sont modifiés.
- Les textes des compétences sont dans `Equipment.cs`. L'écran d'équipe ne montre que le nom, le rang et le niveau du
  personnage : son bouton « Stats » ouvre un écran défilant (`CharacterDetails`, construit par le code) avec ce qu'il
  vaut en combat (`combat` : PV, attaque, défense, vitesse, critique), ses caractéristiques et ses compétences propres
  avec celles de son équipement. Chaque compétence y a son encadré (`SkillBox`) : son nom en en-tête, son effet
  dessous ; un clic sur l'en-tête replie ou déplie l'encadré, ouvert par défaut.
- Le doigt qui invitait à toucher l'écran pendant le mini-jeu n'est plus affiché (l'objet `Touch` du prefab est
  désactivé par `ExpeditionRunPanel`).
- Nouvelle caractéristique : l'agilité (`agi`), surtout donnée par les bottes.

## Raids

Un évènement de type `raid` (ex. « Raid à Gardakan ») envoie un groupe de personnages différents (`partySize`, 3 pour
l'instant) contre un boss. Le moteur joue le combat à l'envoi (`POST /V1/user/{key}/events/{code}/raid`) ; le client le
rejoue dans `RaidPanel`, construit par code sur deux emplacements consécutifs de la grille des expéditions :
- les personnages arrivent par la gauche et se placent en ligne décalée, le boss attend à droite ;
- tous les `smashEvery` coups le boss charge un gros coup (`charge`, image massue levée qui clignote) qui frappe tout le
  groupe (`smash`) ; sous `ragePercent` % de vie il enrage (`rage`) ; il entrave un personnage (`fetter`, chaînes et
  teinte bleue pendant `amount` ms) ;
- le Crabe-coffre s'enferme (`shell`) : le coffre reste fermé, aucune autre image ne le remplace et les coups y
  rebondissent (dégâts en gris) ; il ressort (`unshell`) sonné pendant `amount` ms : il tangue, des étoiles tournent
  au-dessus de lui. Quelques pièces tombent sur un coup critique (`BossArt.DropsCoins`) ;
- les images du boss sont dans `Resources/Sprites/Bosses/<kind>.png`, découpées de haut en bas : repos, massue levée,
  coup, blessé (`BossArt.HURT`, montré sur un coup critique reçu) et, pour un boss à coquille, se cache et fermé (`HIDING`, `SHUT`) ; le nom vient de la clé `boss.<kind>` de `strings.csv`.
Le choix du groupe se fait dans `CharacterChooser.ShowParty` ; le coffre donne l'expérience à chaque membre (`xps`).

## Niveaux et expérience

Les règles (gain, longueur des niveaux, points de caractéristique) sont dans le moteur : voir « Niveaux et expérience »
dans son README. Le client ne calcule rien : il affiche ce que le serveur répond.

- Chaque personnage reçu de l'API a un `level` (1 à 100), l'expérience acquise dans ce niveau (`xp`) et ce que le niveau
  demande (`xpNext`, 0 au niveau 100). Ses `stats` sont déjà celles de son niveau.
- L'ouverture d'un coffre répond `{items, xp}`. L'écran de retour d'expédition (`LootPanel`) montre les objets puis, en
  dessous, ce que l'expédition a rapporté à son personnage (`XpGainView`) : l'expérience gagnée, une barre qui se
  remplit, le passage de niveau et les caractéristiques gagnées. Le contenu de l'écran défile quand il dépasse.
- Le niveau est affiché dans l'écran d'équipe, dans le choix du personnage d'une expédition et dans la collection du
  recrutement.

## Tris, filtres et favoris

Les trois écrans qui listent des personnages (équipe, choix du personnage d'une expédition, collection du recrutement)
ont la même rangée de boutons (`CharacterFilterBar`), de gauche à droite :

- **Tri** : un clic passe au suivant (numéro, rang, niveau, puissance, nom). La puissance est la somme des
  caractéristiques, équipement compris.
- **Flèche** : sens du tri.
- **Cœur** : n'afficher que les favoris.
- **Dispo** : n'afficher que les personnages qui ne sont pas en expédition (absent de la collection).
- **D … SSS** : masquer ou afficher les personnages d'un rang.

Chaque écran garde ses propres réglages (`CharacterListOptions`), conservés dans les préférences de l'appareil.

Un personnage devient **favori** par le cœur de son portrait (grand portrait de l'écran d'équipe, ou coin du portrait
dans le choix du personnage). Les favoris passent toujours en tête des listes, quel que soit le tri. Ils sont conservés
dans les préférences de l'appareil, par compte (`CharacterFavorites`) : le serveur ne les connaît pas.

## Quêtes quotidiennes et hebdomadaires

Chaque jour et chaque semaine, le serveur propose au joueur quelques quêtes (3 par défaut) : « Réalisez 5 expéditions »,
« Combattez 20 monstres », « Ramassez 100 objets », « Invoquez 20 personnages »… Le client ne décide de rien : il lit
les quêtes (`GET /V1/user/{id}/quests`), écrit leur phrase à partir de ce qu'elles comptent (`Quest.Describe`) et
demande la récompense d'une quête terminée (`POST /V1/user/{id}/quests/{quête}/claim`).

- **Bouton** (`QuestButton`) : une petite icône de liste, en haut à gauche de l'écran, à gauche du HUD. Une pastille
  rouge y compte les quêtes terminées dont la récompense attend.
- **Écran** (`QuestPanel`) : les quêtes quotidiennes puis les hebdomadaires, chacune avec sa progression, sa récompense
  et son **coffre**. Le coffre d'une quête terminée bat : un clic donne l'argent et les objets, montrés dans l'écran des
  objets trouvés (`LootPanel.ShowItems`). Le temps restant avant les prochaines quêtes est affiché ; une récompense non
  récupérée à ce moment-là est perdue.
- **Mise à jour** (`QuestManager`) : les quêtes sont relues, sans écran de chargement, après chaque action qui peut
  compter (coffre ouvert, invocation, vente, case creusée), à l'ouverture de l'écran et à la fin d'une période.

Le bouton et l'écran sont construits par code (`UIBuilder`), sans rien changer aux scènes : `QuestPanel.Create` est
appelé par `TeamPanel`, dont il reprend le cadre.

## Journal

Le journal de bord prend la suite du tutoriel : Marius impose la première expédition, l'ouverture de son coffre, la
machette et la vente des quatre babioles de ce coffre (elles seules, jamais un autre objet du joueur), puis il montre le
bouton du journal, l'ouvre et s'en va. Les étapes se cochent seules, dans n'importe quel ordre ; leur récompense se prend
dans le journal, et la dernière est un coffre. Les étapes, ce qui les valide et leurs récompenses sont dans le moteur
(« Journal » dans son README) : le client ne fait que les lire.

- **Données** (`JournalManager`) : relues sans écran de chargement après une action que le serveur compte
  (`PlayerActions.Counted`, qui relit aussi les quêtes) ; une étape nouvellement validée fait passer un bandeau. Avec un
  serveur plus ancien, le bouton reste caché.
- **Bouton, panneau, bandeau** : prefabs `Resources/Prefabs/JournalButton`, `JournalPanel` et `NotificationBanner`. Tout y est
  réglable dans l'éditeur ; le code copie les modèles (étape, chapitre, récompense) et les remplit.
- **« M'y emmener »** (`JournalGuide`) : Marius guide jusqu'au bon écran, et le joueur le quitte quand il veut. Une étape sans
  guide n'a pas de bouton. `MariusScript` contient ce que le tutoriel et ces guides ont en commun.
- **Présentation** : le moteur retient si le journal a été présenté ; un ancien joueur voit donc Marius une fois.
- **Point de départ** : 3/9 pour tous (coffre, machette, vente), trois récompenses à prendre. Pour un ancien joueur, c'est
  le moteur qui le dit. Le guide de la vente ne sert plus qu'aux journaux ouverts à 2/9 avant cette règle.

Ajouter un journal (des hauts faits, par exemple) :

1. Le décrire dans le moteur : le client l'affiche par son identifiant.
2. Ajouter ses textes dans `strings.csv` : `journal.<journal>.title`, `.chapter.<chapitre>`, `.<étape>`, `.<étape>.text`, et ses
   icônes dans `JournalTexts`.
3. L'ouvrir par `JournalPanel.Open("<journal>")`, ou par son bouton : une copie du prefab avec un autre `journalId` et une
   autre place, ajoutée à la liste de `JournalButton`.
4. Si besoin, ses guides dans la liste de `JournalGuide`.

`NotificationBanner.Show` annonce n'importe quoi d'autre : un titre, un sous-titre, une icône, et une file d'attente.

## Nouveautés

`NewsWindow` (scène `MainScene`, fiche `Prefabs/UI/NewsEntry`) affiche les articles de `GET /V1/news`, écrits et publiés
depuis /admin. Elle s'ouvre seule une fois par connexion, tutoriel fini, quand aucune autre fenêtre n'est ouverte ; rien ne
s'ouvre sans article ou si le serveur ne répond pas. Le bouton journal du HUD la rouvre.

Contenu (`NewsContent`, lu de la même façon par l'aperçu de TreasureIncWeb) : `## ` intertitre, `- ` puce, `**gras**`,
`![légende](image)` seule sur sa ligne. Une image est `upload:<id>` (servie par l'API), une adresse https ou un sprite de
`Resources/Sprites` ; absente, l'article se lit sans elle.

## Skins de l'interface

Un skin est une feuille `UISkin` de `Resources/Skins` (`coffre`, le skin par défaut, `temple`, `dossier`, et `bleu`,
l'ancien, réservé à l'éditeur et aux builds de développement) : ses images, par rôle (panneau, bouton, onglet, ligne, cadre de rareté,
décor…), et ses couleurs, par rôle aussi (texte sur panneau, sur bouton, fonds, raretés…). `UISkins` connaît le skin
choisi, gardé sur l'appareil (`PlayerPrefs`), et prévient quand il change : l'écran suit aussitôt. Le joueur en change
dans Configuration, bouton « Style de l'interface », qui passe au suivant (caché si un seul skin est proposé).

**Règle : une couleur de texte ou de fond d'interface vient de la feuille, pas d'un script**, et une image de skin est un
PNG du projet, jamais dessinée par code. Les effets, les monstres, les objets et les tuiles de la mine n'en font pas
partie.

- Dans une scène ou un prefab : `SkinImage` (rôle d'une image), `SkinText` (rôle d'un texte ou d'une icône d'une seule
  couleur), `SkinButton` (bouton principal ou secondaire, et ce qui est écrit dessus). Leur place et leur taille restent
  réglables dans l'éditeur.
- Par code : `UIBuilder.Panel`, `UIBuilder.Skinned`, `UIBuilder.Button`, `SkinText.Set`, ou `UISkins.Current.<couleur>`
  pour une couleur recalculée à chaque affichage.
- Le décor d'un grand panneau est le prefab `Resources/Prefabs/System/PanelDecor`, placé dans chaque panneau : plaque du
  titre, un décor de chaque côté (`deco eye` : yeux du coffre, torches du temple), bandes du haut et du bas, et un décor
  posé sur le bord du haut à gauche et à droite (`deco top left`, `deco top right` : trombone et perroquet du dossier).
  Un skin sans image pour un décor ne l'affiche pas. `SkinImage.pictureSize` donne au décor la taille de son image.
- **Un skin peut être clair** (`dossier`) : aucun texte blanc ou clair en dur. Sur une boîte sombre ou une jauge, `Shade`
  et `TextOnShade` ; sur le ciel de l'accueil, `TextOnSky` ; sur la barre d'une expédition, `TextOnTitleBar` ; le fond
  d'une jauge posée sur un panneau, `Groove`. Une ombre ou un contour de texte passe par `SkinShadow`, qui l'enlève
  quand le skin n'a pas d'ombre (`textShadow` transparent).
- Une rareté écrite sur un panneau prend `rarityText` ; sur une boîte sombre (`Shade`), `rarityOnShade`, claire dans
  tous les skins (ce que l'éclaireur a trouvé, sous la carte).
- Les rôles sont enregistrés par numéro : en ajouter à la fin de `SkinSprite` ou `SkinColor`, jamais au milieu.
- Une couleur posée par code sur un objet qui reste en place se remet à jour sur `UISkins.Changed` (voir
  `CharacterFilterBar`), sinon elle garde l'ancien skin après un changement.

Ajouter un skin :

1. Mettre ses PNG dans `Assets/Skins/<Nom>`, importés comme ceux de `Assets/Skins/Coffre` : 60 pixels par unité (le
   canvas est à 300 : un pixel de l'image fait 5 unités à l'écran), filtre Point, sans compression, bords de découpe.
2. Dupliquer `Resources/Skins/coffre`, puis changer `id` (unique, ne plus y toucher ensuite), `nameKey`, `order`, les
   images et les couleurs.
3. Ajouter le nom (`skin.<id>`) dans `strings.csv` et importer les textes. Aucun script à modifier.

## Forge

La forge rend équipable un objet ordinaire de l'inventaire, contre beaucoup d'or. Les règles (prix, caractéristiques)
sont dans le moteur : voir « Forge » dans la section « Équipements et personnages » de son README. Le client n'a aucun
prix en dur : il les lit (`GET /V1/forge/costs`) et demande la forge d'un objet (`POST /V1/user/{id}/items/{objet}/forge`).

- **Accès** : onglet « Stock », puis « Forge » (voir « Navigation »).
- **Écran** (`ForgePanel`) : l'or du joueur, puis les objets ordinaires de l'inventaire (les plus rares en tête), chacun
  avec son image dans la couleur de sa rareté, son nom, sa rareté et son coût, en rouge quand l'or manque.
- **Forger** : un clic demande confirmation (l'objet sur le feu de la forge, son coût). Pendant que le serveur répond,
  la forge frappe l'objet (il sursaute, le feu s'embrase, le marteau sonne de plus en plus aigu), puis l'équipement sort
  du feu dans la couleur de sa rareté, avec le son de révélation du recrutement. Il est ensuite montré dans l'écran des
  objets trouvés (`LootPanel`), avec par-dessus sa fiche et ses caractéristiques (`ItemInfoPanel`).
- **Inventaire et or** : l'objet forgé remplace l'ancien dans l'inventaire (même id), et le solde affiché devient celui
  que le serveur répond (`ForgeManager`). Sans assez d'or, la forge le dit avant même de demander au serveur ; un 402
  du serveur affiche le même message.

L'écran et le bouton sont construits par code (`UIBuilder`), sans rien changer aux scènes ni aux prefabs :
`ForgePanel.Create` est appelé par `TeamPanel`, dont il reprend le cadre.

© 2021 Arnaud Boidard

## Arène

Cinq personnages contre cinq, une équipe par semaine. Toutes les règles (combat, adversaires, points, coffres,
classement) sont dans le moteur : voir « Arène » dans son README. Le client affiche et rejoue ce qu'il répond ; il ne
reçoit jamais la puissance d'une équipe et n'annonce aucune chance de gagner.

- **Accès** : onglet « Partir », puis « Arène » ; le bouton est absent quand la connexion dit que l'arène est fermée
  (`User.arena`, `ArenaManager.IsOpen`).
- **Écran** : le prefab `Resources/Prefabs/ArenaPanel`, à régler dans l'éditeur. `ArenaPanel` montre une page à la fois
  (`ArenaHomePage`, `ArenaTeamPage`, `ArenaTrainingPage`, `ArenaFightPage`, `ArenaJournalPage`, `ArenaRankingPage`) et ses
  fenêtres (`ArenaSkillsWindow`, `ArenaStudyWindow`, `ArenaResultWindow`, `ArenaConfirmWindow`). Le code remplit les
  objets du prefab ; il ne crée que les lignes des listes, copies d'un modèle caché. Les textes français du prefab sont
  traduits à l'ouverture (`L.FromSource`) : les garder identiques à ceux de `strings.csv`.
- **Équipe** : `ArenaDraft` garde sur l'appareil l'équipe en cours de choix, qui sert aussi aux mannequins. Les deux
  premiers sont devant. Elle propose les cinq plus forts et leurs premières compétences.
- **Combat** : `ArenaFightPage` rejoue les évènements du moteur à leur heure (`by` et `target` : 0 à 4 pour l'attaque,
  5 à 9 pour la défense). Quitter l'écran ne change rien, le résultat est déjà compté.
- **Images** : `Assets/import/arena`. Les combattants de profil sont `CharacterPortraits.profiles`, du personnage 1 au
  dernier, tournés vers la droite ; la défense est retournée par l'échelle de son objet `Body`. Un nouveau personnage a
  besoin de son profil dans cette liste.
- **Compétences** : leurs effets en arène diffèrent des expéditions. Textes `skill.<famille>_<niveau>.arena`
  (`.arena_item` pour celle d'un objet) et `skill.<famille>.arena_use`, à tenir égaux aux valeurs du moteur.
