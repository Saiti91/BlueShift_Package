# BlueShift — Feedback

**Donnez du « juice » à vos objets Unity sans écrire une ligne de code.**
L'objet s'étire avec sa vitesse, s'écrase et fait du bruit quand il heurte quelque chose, change de couleur quand il accélère. Tout se règle dans l'Inspector, sur un seul composant.

![Balles BlueShift : étirement, écrasement et couleur selon la vitesse](Documentation~/images/demo-balls.gif)

| | |
|---|---|
| **Déformation** | Étirement dans la direction du mouvement, écrasement au choc, volume conservé |
| **Matériaux** | Couleur et émission pilotées par la vitesse ou les chocs, sans modifier le matériau d'origine |
| **Son** | Son d'impact dont le volume suit la violence du choc |
| **Sans code** | Un composant, des listes à remplir dans l'Inspector avec un menu de choix |
| **Avec code** | Une API pour déclencher un effet ou piloter une valeur depuis vos scripts |

- Unity **6000.0** ou plus récent.
- Le sample de démo utilise **URP**. La déformation et le son marchent avec tous les pipelines ; pour les matériaux, le nom des propriétés dépend du shader (voir [Matériaux](#matériaux)).

## Installation

Dans Unity : **Window > Package Manager > + > Install package from git URL…**, puis coller :

```
https://github.com/Saiti91/BlueShift_Package.git?path=/com.blueshift.feedback
```

Pour une version précise, ajouter `#v0.1.0` à la fin. Le `?path=` est nécessaire : le dépôt contient aussi notre projet de test.

**Voir la démo :** dans le Package Manager, sélectionner **BlueShift**, onglet **Samples**, **Import** sur *Balls*, puis ouvrir la scène `Balls` et lancer Play.

## Démarrage rapide (2 minutes)

1. **Préparer l'objet**
   - La **racine** porte le Rigidbody et le collider.
   - Un **enfant nommé `Visual`** porte le mesh. C'est lui qui est déformé et coloré : le collider ne bouge pas, la physique reste juste.
2. **Ajouter le composant** : *Add Component > BlueShift > Feedback Controller* sur la racine.
3. **Créer un signal** (ce qu'on mesure) dans la liste *Signals* : nom `Vitesse`, source *Rigidbody Velocity Source*.
4. **Créer une sortie** (ce qui réagit) dans la liste *Outputs* : *Stretch Output*, signal `Vitesse`, axe `Velocity`.
5. **Play** : l'objet s'allonge dans la direction de son mouvement.

Chaque champ « type » propose un menu avec toutes les classes disponibles :

![Ajout d'un mapping depuis l'Inspector](Documentation~/images/inspector-config.gif)

**Les recettes du sample *Balls*** :

| Effet | Signal | Sortie |
|---|---|---|
| S'allonger en allant vite | `Vitesse` = *Rigidbody Velocity Source* | *Stretch Output* (axe `Velocity`) |
| S'écraser au choc | `Choc` = *Impact Source* + *Threshold Mapping* (seuil 1) | *Squash Output* |
| Faire du bruit au choc | `Choc` | *Impact Sound Output* (clips audio) |
| Rougir en allant vite | `VitesseNorm` = *Rigidbody Velocity Source* + *Normalize Mapping* (0 à 10) | *Color Output* (dégradé bleu → rouge) |

## Comment ça marche

```mermaid
flowchart LR
    subgraph Signaux["Signaux (mesurent)"]
        S1["Vitesse<br/>RigidbodyVelocity"]
        S2["Choc<br/>Impact + Threshold"]
        S3["VitesseNorm<br/>RigidbodyVelocity + Normalize"]
    end
    subgraph Sorties["Sorties (réagissent)"]
        O1[Stretch]
        O2[Squash]
        O3[Son d'impact]
        O4[Couleur]
    end
    subgraph Appliers["Appliers (écrivent une fois par frame)"]
        A1[TransformApplier]
        A2[MaterialApplier]
    end
    S1 --> O1
    S2 --> O2
    S2 --> O3
    S3 --> O4
    O1 --> A1
    O2 --> A1
    O4 --> A2
    A1 --> V["Enfant Visual"]
    A2 --> V
```

- Un **signal** = une **source** (ce qu'on mesure) suivie de **mappings** (ce qui transforme la mesure : seuil, mise entre 0 et 1). Il est calculé une seule fois par frame, et autant de sorties que voulu peuvent le lire, par son nom.
- Une **sortie** ne modifie jamais l'objet elle-même : elle dépose sa contribution auprès d'un **applier**.
- Les **appliers** combinent toutes les contributions (les échelles se multiplient, les décalages s'additionnent, les couleurs se mélangent) et écrivent **une seule fois** par frame. Quand le composant est désactivé, ils rendent à l'objet sa forme et ses couleurs d'origine.
- Les sources physiques sont mesurées en `FixedUpdate`, tout le reste en `LateUpdate`, après tous les déplacements de la frame.

Détails de chaque classe : [Documentation](Documentation~/index.md).

## Les briques

| Type | Classes | Rôle |
|---|---|---|
| Sources | `RigidbodyVelocitySource`, `FrameDeltaSource`, `ImpactSource`, `ManualSource` | Mesurer une valeur (vitesse, choc…), avec ou sans Rigidbody |
| Mappings | `ThresholdMapping`, `NormalizeMapping` | Transformer la valeur (seuil, mise entre 0 et 1) |
| Sorties | `StretchOutput`, `SquashOutput`, `ColorOutput`, `EmissionOutput`, `ImpactSoundOutput` | Réagir au signal |

**Sans Rigidbody** (objet animé, `CharacterController`…) : `FrameDeltaSource` pour la vitesse, et `ImpactSource` avec `usePhysics` décoché.

## Matériaux

- Les sorties `ColorOutput` et `EmissionOutput` passent par un **`MaterialPropertyBlock`** : le fichier `.mat` n'est **jamais modifié**, et les autres objets qui partagent le matériau ne changent pas.
- `ColorOutput` évalue un **dégradé** avec la valeur du signal : normalisez le signal entre 0 et 1 avec un `NormalizeMapping`.
- Le nom de la propriété dépend du shader. En **URP Lit** : `_BaseColor` (couleur), `_EmissionColor` (émission). Un nom absent du matériau affiche un avertissement au lancement.
- Pour `EmissionOutput`, cochez **Emission** sur le matériau, et ajoutez un **Bloom** dans un Volume pour voir la lueur.

## Piloter depuis le code

Les sorties et les signaux se retrouvent par leur **nom** :

```csharp
using BlueShift.Feedback;

var feedback = GetComponent<FeedbackController>();

feedback.Trigger("Squash", 0.8f);          // déclenche un effet ponctuel (Squash, son d'impact)
feedback.SetWeight("Couleur", 0.5f);       // effet à moitié (0 = aucun, 1 = complet)
feedback.SetOutputEnabled("Son", false);   // coupe une sortie
feedback.SetSignalValue("Stress", 0.7f);   // fixe la valeur d'un signal ManualSource
float v = feedback.GetSignalValue("Vitesse");
feedback.ResetAll();                       // retour à la forme et aux couleurs d'origine
feedback.Paused = true;                    // fige l'effet
```

Un nom inconnu ne plante pas : la console affiche une erreur claire avec la liste des noms disponibles. L'événement `onTriggered` (visible dans l'Inspector) est appelé à chaque `Trigger`.

## Étendre le package

Une nouvelle source, un mapping ou une sortie = une classe `[Serializable]` qui implémente `ISignalSource`, `IValueMapping` ou hérite de `FeedbackOutput`.
Elle apparaît toute seule dans le menu de choix de l'Inspector : rien à modifier dans l'éditeur.

```csharp
[Serializable]
public class InvertMapping : IValueMapping
{
    public float Map(float input, float deltaTime) => 1f - input;
    public void Reset() { }
}
```

## Tests

*Window > General > Test Runner* (ajouter `"testables": ["com.blueshift.feedback"]` au `manifest.json` du projet pour voir les tests du package).

- **EditMode** : sources (vitesse moyennée, détection de choc), mappings (seuil, normalisation), calculs de déformation.
- **PlayMode** : API du `FeedbackController` (nom inconnu → erreur claire).

## Et ensuite (v0.2)

Déformation des sommets du mesh (flexion, vague, gelée), tremblement et battement de cœur, profils réutilisables (ScriptableObject) et assistant de création. Le travail préparatoire est sur la branche `v0.2`.

## Auteurs et licence

Stéphane Vella et Aymeric Dieudonné — hackathon ESGI 4A RVJV.
Licence MIT, voir [LICENSE.md](LICENSE.md).
