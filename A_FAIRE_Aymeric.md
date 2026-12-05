# Aymeric — ce qu'il reste à faire (au 05/12)

Salut ! Voici l'état du package et ce qu'il te reste. Tout est sur `master` (13 commits du 05/12, un par fonctionnalité : `git log` pour le détail).

**Soutenance : mercredi 16/12 après-midi.** Intégration ensemble prévue le **11/12** : l'idéal est que les parties 1 à 3 soient faites avant.

---

## Ce qui est fait (côté Stéphane)

- Sources : `RigidbodyVelocitySource`, `ImpactSource` (avec ou sans Rigidbody), `FrameDeltaSource`.
- Sorties : `StretchOutput`, `SquashOutput`, axe `Velocity`, `ImpactSoundOutput` (son d'impact).
- **`ThresholdMapping` est fait** (je l'ai repris, avec son test) : ne le refais pas.
- Tests EditMode : 10 OK. Scène de test `Wololo_Project/Assets/Tests/BlueShift_TestScene` : 12 OK.
- Conformité UPM : `Documentation~`, `LICENSE.md`, `package.json`, README, sample `Balls` dans `Samples~`.

---

## 1. `NormalizeMapping` — priorité haute (≈ 15 min)

Fichier : `Runtime/Signals/Mappings/NormalizeMapping.cs`. `ColorOutput` en a besoin (le dégradé attend une valeur entre 0 et 1).

- Si `min == max` : renvoyer 0 (sinon division par zéro).
- Sinon : `(input - min) / (max - min)`.
- Si `clamp` est vrai : `Mathf.Clamp01` sur le résultat.
- Remplacer les 2 `Assert.Ignore` de `Tests/Editor/MappingTests.cs` (`Normalize_MapsMinToZeroAndMaxToOne`, `Normalize_HandlesMinEqualsMax`). Exemple à suivre : `Threshold_ReturnsZeroBelowThreshold` dans le même fichier.

## 2. Sorties matériau — priorité haute (c'est le « majeur » du sujet)

Sans elles, il manque « animation de matériaux » : **c'est le plus important**.

### 2a. `MaterialOutput.Initialize` (`Runtime/Outputs/Material/MaterialOutput.cs`)
- `PropertyId = Shader.PropertyToID(propertyName);`
- Avertir si le matériau n'a pas la propriété : `renderer.sharedMaterials[materialIndex].HasProperty(PropertyId)`.
  Le renderer : `ctx.Visual.GetComponent<Renderer>()`.

### 2b. `MaterialApplier` (`Runtime/Appliers/MaterialApplier.cs`)
Même idée que `TransformApplier` : les sorties **contribuent**, l'applier **écrit une seule fois** par frame.

- `Initialize` : `_renderer = ctx.Visual.GetComponent<Renderer>()`. S'il est null : avertissement (où, quel problème, conséquence, comment corriger).
- `BeginFrame` : vider les valeurs de la frame précédente.
- `SetColor` / `SetFloat` :
  - valeur de départ = valeur d'origine du matériau (`_renderer.sharedMaterials[index].GetColor(propertyId)`) ;
  - `Replace` : `Color.Lerp(actuelle, color, weight)` ; `Multiply` : `actuelle * color` ; `Add` : `actuelle + color * weight`.
- `EndFrame` : pour chaque index touché, `block.SetColor(...)` / `SetFloat(...)` puis `_renderer.SetPropertyBlock(block, index)`.
- `Restore` : `_renderer.SetPropertyBlock(null, index)` pour chaque index.
- **Retirer la ligne `#pragma warning disable`** en haut du fichier une fois fini.

**Piège** : ne jamais utiliser `renderer.material` ni modifier `sharedMaterial`. L'ancien `MaterialChange` le fait : il modifie l'asset `Ball Material.mat` pendant le Play (on le voit dans git, le fichier est modifié après chaque test). C'est exactement ce qu'on évite avec le `MaterialPropertyBlock` : **bon exemple à dire au jury**.

### 2c. `ColorOutput` (`Runtime/Outputs/Material/ColorOutput.cs`)
Une ligne : `appliers.Material.SetColor(materialIndex, PropertyId, gradient.Evaluate(Mathf.Clamp01(value)), blend, weight);`
(+ vérifier `appliers.Material != null`, comme `ApplyFactor` le fait pour Transform.)

### 2d. `EmissionOutput` (`Runtime/Outputs/Material/EmissionOutput.cs`) — si le temps le permet
- `Initialize` : si `propertyName` vaut encore `_BaseColor`, le mettre à `_EmissionColor` ; avertir si le matériau n'a pas le mot-clé `_EMISSION` (`material.IsKeywordEnabled("_EMISSION")`).
- `Apply` : `SetColor(..., color * value * maxIntensity, blend, weight)`.

### Pour tester
Sur le prefab `BallFeedback` : signal « Vitesse » + un `NormalizeMapping` (min 0, max 20) dans un **nouveau** signal « VitesseNorm », puis une `ColorOutput` qui lit « VitesseNorm » (dégradé gris → rouge). La balle doit rougir en allant vite, **et `Ball Material.mat` ne doit plus apparaître modifié dans git**. Pense à retirer le composant `MaterialChange` du prefab à ce moment-là.

## 3. API du `FeedbackController` — priorité moyenne

Fichier : `Runtime/FeedbackController.cs`, section « API publique ». Pour chaque méthode, chercher la sortie / le signal par son `name` dans la liste (`outputs` ou `_signalsByName`).

| Méthode | À faire |
|---|---|
| `Trigger(nom, intensité)` | Trouver la sortie ; si elle est `ITriggerable`, appeler `Trigger(intensité)` puis `onTriggered.Invoke(nom, intensité)`. `SquashOutput` et `ImpactSoundOutput` sont déjà `ITriggerable`. |
| `SetWeight(nom, poids)` | `output.weight = Mathf.Clamp01(poids)` |
| `SetOutputEnabled(nom, actif)` | `output.enabled = actif` |
| `SetSignalValue(nom, valeur)` | Si la source est `ManualSource` : `SetValue(valeur)`. Sinon : erreur claire. |
| `GetSignalValue(nom)` | `signal.Value` (0 si introuvable) |
| `ResetAll()` | `Reset()` sur chaque signal et chaque sortie, puis `_appliers.Restore()` |

**Messages d'erreur (T11)** : nom introuvable ou sortie non déclenchable → `Debug.LogError` qui dit où, quel problème, quelle conséquence, comment corriger (modèle : les avertissements de `RigidbodyVelocitySource` et `ImpactSource`).

## 4. Finitions — si le temps le permet

- `OnValidate` (T11) : avertir dans l'Inspector si deux signaux ont le même nom ou si une sortie lit un signal qui n'existe pas.
- `ManualSource.Reset` (T5) : revenir à `initialValue` plutôt qu'à 0 (une ligne).
- Test `Trigger_UnknownName_LogsError` dans `Tests/Runtime/FeedbackControllerTests.cs` (`LogAssert.Expect(LogType.Error, ...)`). Les deux autres tests de ce fichier sont couverts par la scène de test : on verra ensemble.

---

## Règles pour que tout reste propre

- **Lancer la scène de test** (`Assets/Tests/BlueShift_TestScene`) et le **Test Runner > EditMode > Run All** avant chaque push : tout doit rester vert.
- **Un commit par fonctionnalité**, message en français qui explique quoi et pourquoi (voir les commits du 05/12).
- Ne pas commiter `Ball Material.mat` ni `Wololo_Scene.unity` s'ils sont modifiés par un test.
- Le `.gitattributes` gère les fins de ligne : pas besoin de s'en occuper.
- **Pousser souvent** (même un travail partiel sur une branche) : on n'a rien vu de toi depuis le 24/11, et c'est le plus gros risque du projet.

## J'ai besoin de toi pour

- Ton **nom de famille** : il manque dans `LICENSE.md` et `package.json` (auteur).
- Me dire **aujourd'hui** ce que tu penses finir avant le 11/12. Si `ColorOutput` bloque, dis-le tôt : je peux la reprendre, car c'est indispensable pour la soutenance.
