# Guide du code BlueShift

Ce guide sert à **relire le code et comprendre qui fait quoi**. Il suit l'ordre dans lequel Unity exécute les choses : on part du composant, on descend jusqu'à l'écriture sur l'objet.

Pour chaque étape :
- le **fichier** concerné, avec un lien ;
- les **lignes importantes**, raccourcies ;
- l'**explication** ;
- **à retenir** en une ligne ;
- deux ou trois **questions** pour vérifier, avec les réponses repliées (clic sur « Réponse »).

Tous les chemins partent de [`com.blueshift.feedback/`](com.blueshift.feedback/).

---

## 0. La carte en 30 secondes

```
                 ┌──────────── FeedbackController (le composant) ────────────┐
                 │                                                           │
  Rigidbody ──►  SIGNAUX : Source ─► Mappings ─► Value     (mesurer)         │
                 │                       │                                   │
                 │                       ▼  lu par son nom                   │
                 │   SORTIES : Stretch, Squash, Color, Son  (réagir)         │
                 │                       │  déposent leur contribution       │
                 │                       ▼                                   │
                 │   APPLIERS : TransformApplier, MaterialApplier (écrire)   │
                 └───────────────────────┬───────────────────────────────────┘
                                         ▼
                             Enfant "Visual" (le mesh)
```

| Famille | Dossier | Fichiers |
|---|---|---|
| Le composant | `Runtime/` | `FeedbackController` |
| Les contrats et outils | `Runtime/Core/` | `Signal`, `FeedbackOutput`, `ISignalSource`, `IValueMapping`, `IApplier`, `ITriggerable`, `FeedbackContext`, `FeedbackAppliers`, `FeedbackMath`, `AxisMode`, `BlendMode`, `SubclassSelectorAttribute` |
| Les sources | `Runtime/Signals/Sources/` | `RigidbodyVelocitySource`, `FrameDeltaSource`, `ImpactSource`, `ManualSource` |
| Les mappings | `Runtime/Signals/Mappings/` | `ThresholdMapping`, `NormalizeMapping` |
| Les sorties | `Runtime/Outputs/` | `TransformOutput` → `StretchOutput`, `SquashOutput` · `MaterialOutput` → `ColorOutput`, `EmissionOutput` · `ImpactSoundOutput` |
| Les appliers | `Runtime/Appliers/` | `TransformApplier`, `MaterialApplier` |
| L'éditeur | `Editor/Drawers/` | `SubclassSelectorDrawer` |
| Les tests | `Tests/` | `SourceTests`, `MappingTests`, `FeedbackMathTests`, `FeedbackControllerTests` |

---

## Étape 1 — La mise en place : `FeedbackController.Awake`

**Fichier :** [`Runtime/FeedbackController.cs`](com.blueshift.feedback/Runtime/FeedbackController.cs)

`Awake` est appelé **une seule fois**, quand l'objet apparaît. Il prépare tout pour que la boucle n'ait plus rien à chercher.

```csharp
[SerializeField] Transform visual;
[SerializeField] List<Signal> signals = new List<Signal>();
[SerializeReference, SubclassSelector] List<FeedbackOutput> outputs = new List<FeedbackOutput>();

void Awake()
{
    ResolveVisual();                      // ① trouver l'objet à déformer
    _body = GetComponent<Rigidbody>();    // ② garder le Rigidbody

    foreach (Signal signal in signals)    // ③ index nom → signal
        _signalsByName.Add(signal.name, signal);   // (+ doublons signalés)

    WarnMissingSignals();                 // ④ fautes de frappe dans les noms
    CreateAppliers();                     // ⑤ seulement ceux qui servent

    FeedbackContext ctx = BuildContext(Time.deltaTime);   // ⑥ tout initialiser
    _appliers.Transform?.Initialize(ctx);
    _appliers.Material?.Initialize(ctx);
    foreach (Signal signal in signals)         signal?.Initialize(ctx);
    foreach (FeedbackOutput output in outputs) output?.Initialize(ctx);
}
```

- **① `ResolveVisual`** : prend le champ `visual` de l'Inspector, sinon un enfant nommé `"Visual"`, sinon la racine (avec un avertissement : le collider serait déformé aussi).
- **② Le Rigidbody** est lu une fois et gardé ; les sources physiques s'en servent à chaque pas.
- **③ `_signalsByName`** est un `Dictionary<string, Signal>` : retrouver `"Vitesse"` est instantané, au lieu de parcourir la liste à chaque frame.
- **④ `WarnMissingSignals`** affiche un avertissement si une sortie lit un signal qui n'existe pas.
- **⑤ `CreateAppliers`** crée un `TransformApplier` seulement s'il y a une sortie qui **hérite** de `TransformOutput` (test `output is TransformOutput`), pareil pour `MaterialApplier`.
- **⑥ `?.`** veut dire « seulement si ce n'est pas `null` » : pas de `MaterialApplier` → la ligne ne fait rien.

> **À retenir :** `Awake` prépare (Visual, index des noms, appliers utiles, initialisation) ; la boucle n'aura plus qu'à exécuter.

**Questions**

1. Une balle n'a qu'un `StretchOutput` et un `ImpactSoundOutput`. Quels appliers sont créés ?
   <details><summary>Réponse</summary>Seulement un <code>TransformApplier</code> (Stretch hérite de <code>TransformOutput</code>). Le son ne passe par aucun applier : il joue directement sur une <code>AudioSource</code>.</details>
2. Pourquoi `signals` est en `[SerializeField]` mais `outputs` en `[SerializeReference]` ?
   <details><summary>Réponse</summary><code>Signal</code> est toujours la même classe : la sérialisation normale suffit. Une liste de sorties contient des classes <b>différentes</b> (Stretch, Color…) : seul <code>[SerializeReference]</code> sait garder le vrai type de chaque élément. Même chose pour le champ <code>source</code> et la liste <code>mappings</code> dans <code>Signal</code>.</details>

---

## Étape 2 — La boucle : `FixedUpdate` et `LateUpdate`

**Fichier :** [`Runtime/FeedbackController.cs`](com.blueshift.feedback/Runtime/FeedbackController.cs)

```csharp
void FixedUpdate()                        // à chaque pas de physique
{
    FeedbackContext ctx = BuildContext(Time.fixedDeltaTime);
    foreach (Signal signal in signals)
    {
        if (signal?.source == null || !signal.source.UsesPhysicsStep) continue;
        signal.source.Sample(ctx);        // seules les sources physiques mesurent ici
    }
}

void LateUpdate()                         // à chaque frame, après tous les Update
{
    if (Paused) return;
    FeedbackContext ctx = BuildContext(Time.deltaTime);

    foreach (Signal signal in signals) signal?.Evaluate(ctx);      // 1. signaux

    _appliers.BeginFrame();                                         // 2. compteurs à neutre

    foreach (FeedbackOutput output in outputs)                      // 3. sorties
    {
        if (output == null || !output.enabled) continue;
        float value = 0f; Vector3 direction = Vector3.zero;
        if (_signalsByName.TryGetValue(output.signal, out Signal s))
        { value = s.Value; direction = s.Direction; }
        output.Apply(value, direction, ctx, _appliers);
    }

    _appliers.EndFrame(ctx);                                        // 4. écriture unique
}

void OnDisable() => _appliers.Restore();   // forme et couleurs d'origine
```

- **Pourquoi deux méthodes ?** La vitesse d'un Rigidbody ne change qu'aux pas de physique (`FixedUpdate`). Il peut y avoir 0, 1 ou plusieurs pas entre deux frames. On **mesure** donc en `FixedUpdate`, et on **applique** en `LateUpdate`, après tous les scripts qui ont déplacé l'objet.
- **`TryGetValue`** : si le nom du signal n'existe pas, la sortie reçoit 0. Ça ne fait rien, mais ça ne plante pas.
- **Les 4 temps** de `LateUpdate` sont le cœur du package : évaluer → remettre à zéro → déposer → écrire.

> **À retenir :** mesurer en `FixedUpdate`, puis en `LateUpdate` : signaux → `BeginFrame` → sorties → `EndFrame`.

**Questions**

1. Que se passe-t-il si une sortie lit le signal `"Vitese"` (faute de frappe) ?
   <details><summary>Réponse</summary>Un avertissement au lancement (<code>WarnMissingSignals</code>), puis la sortie reçoit 0 à chaque frame : elle n'a aucun effet, mais rien ne plante.</details>
2. Pourquoi `Paused` n'arrête pas `FixedUpdate` ?
   <details><summary>Réponse</summary>Pour que les sources continuent de mesurer. Sinon, à la reprise, <code>ImpactSource</code> comparerait la vitesse actuelle à une vitesse très ancienne et verrait un faux choc.</details>

---

## Étape 3 — Les signaux : `Signal`, une source, un mapping

**Fichiers :** [`Runtime/Core/Signal.cs`](com.blueshift.feedback/Runtime/Core/Signal.cs), [`Runtime/Signals/Sources/ImpactSource.cs`](com.blueshift.feedback/Runtime/Signals/Sources/ImpactSource.cs), [`Runtime/Signals/Mappings/ThresholdMapping.cs`](com.blueshift.feedback/Runtime/Signals/Mappings/ThresholdMapping.cs)

### `Signal.Evaluate` : la chaîne

```csharp
public void Evaluate(in FeedbackContext ctx)
{
    if (source == null) { Value = 0; return; }

    if (!source.UsesPhysicsStep) source.Sample(ctx);  // les sources physiques ont déjà mesuré

    float value = source.Value;
    foreach (IValueMapping mapping in mappings)
    {
        if (mapping == null) continue;
        value = mapping.Map(value, ctx.DeltaTime);     // la sortie de l'un = l'entrée du suivant
    }
    Value = value;
}
```

La variable `value` « voyage » dans la chaîne : `12` → Threshold → `11` → (autre mapping) → … → `Value`.

### `ImpactSource.Sample` : détecter un choc

```csharp
Vector3 velocity = ctx.Body.linearVelocity;          // (ou calculée par le déplacement si usePhysics = false)

if (!_hasPrevious) { _previousVelocity = velocity; _hasPrevious = true; Value = 0f; return; }

Vector3 delta = velocity - _previousVelocity;       // changement de vitesse
Value = delta.magnitude;                            // Δv en m/s, PAS divisé par dt
Direction = delta.normalized;
_previousVelocity = velocity;                       // à la fin, sinon delta vaudrait 0
```

- **Δv sans diviser par dt** : un choc arrive en un seul pas. Divisé par dt, le même rebond paraîtrait plus fort avec un pas plus court. Le Δv donne la même valeur quel que soit le pas.
- **Vecteur, pas norme** : un rebond parfait garde la même vitesse en norme mais change de sens. Le Δv vectoriel le détecte (+8 → −8 donne 16).
- **Premier pas** : rien à comparer, donc pas de choc.

### `ThresholdMapping.Map` : ignorer les petits contacts

```csharp
if (input < threshold) return 0f;            // sous le seuil : ce n'est pas un choc
return subtract ? input - threshold : input;
```

> **À retenir :** un signal = source → mappings en chaîne → `Value`. Le choc = Δv vectoriel entre deux pas, filtré par un seuil.

**Questions**

1. La balle passe de +8 m/s à −4 m/s. Que vaut `ImpactSource.Value` ? Et après un `ThresholdMapping` à 1 avec `subtract` ?
   <details><summary>Réponse</summary>Δv = |−4 − 8| = 12. Après le seuil : 12 − 1 = 11.</details>
2. Pourquoi `_previousVelocity = velocity` est la dernière ligne et pas la première ?
   <details><summary>Réponse</summary>Si on l'écrivait avant le calcul, on soustrairait la vitesse à elle-même : delta vaudrait toujours 0.</details>

---

## Étape 3 bis — Sans Rigidbody : `FrameDeltaSource` et `ImpactSource` sans physique

**Fichiers :** [`Runtime/Signals/Sources/FrameDeltaSource.cs`](com.blueshift.feedback/Runtime/Signals/Sources/FrameDeltaSource.cs), [`Runtime/Signals/Sources/ImpactSource.cs`](com.blueshift.feedback/Runtime/Signals/Sources/ImpactSource.cs)

Un objet animé, déplacé par script ou par un `CharacterController` n'a pas de `linearVelocity` à lire. On **déduit** donc la vitesse de la position : `vitesse = déplacement / temps écoulé`. Les sorties et les appliers ne voient aucune différence : ils reçoivent toujours une valeur et une direction.

| Besoin | Avec Rigidbody | Sans Rigidbody |
|---|---|---|
| Vitesse | `RigidbodyVelocitySource` | `FrameDeltaSource` |
| Choc | `ImpactSource`, `usePhysics` coché | `ImpactSource`, `usePhysics` décoché |
| Mesuré en | `FixedUpdate` (`UsesPhysicsStep => true`) | `LateUpdate`, via `Signal.Evaluate` (`UsesPhysicsStep => false`) |

### `FrameDeltaSource` : une vitesse moyennée sur plusieurs frames

```csharp
[Min(1)] public int sampleCount = 5;     // nombre de frames pour la moyenne
public bool UsesPhysicsStep => false;    // mesuré chaque frame, pas aux pas physiques

Vector3[] _displacements;   // buffer circulaire : déplacement de chaque frame
float[]   _deltaTimes;      // et sa durée
int _index;                 // case où écrire la prochaine valeur
int _filled;                // nombre de cases déjà remplies

public void Sample(in FeedbackContext ctx)
{
    Vector3 position = ctx.Root.position;
    if (!_hasPosition) { _lastPosition = position; _hasPosition = true; return; }   // 1re frame : rien à comparer

    if (ctx.DeltaTime > 0f)                                   // frame de durée 0 (pause) : ignorée
    {
        _displacements[_index] = position - _lastPosition;
        _deltaTimes[_index]    = ctx.DeltaTime;
        _index  = (_index + 1) % _displacements.Length;       // on boucle sur le tableau
        _filled = Mathf.Min(_filled + 1, _displacements.Length);
    }
    _lastPosition = position;

    Vector3 totalDisplacement = Vector3.zero; float totalTime = 0f;
    for (int i = 0; i < _filled; i++) { totalDisplacement += _displacements[i]; totalTime += _deltaTimes[i]; }

    Vector3 velocity = totalDisplacement / totalTime;         // somme des déplacements ÷ somme des durées
    Value = velocity.magnitude;
    if (velocity.sqrMagnitude > 0.0001f) Direction = velocity.normalized;   // à l'arrêt : on garde la dernière
}
```

- **Le buffer circulaire** : un tableau de `sampleCount` cases. On écrit dans la case `_index`, puis on avance ; arrivé au bout, `% Length` revient au début et écrase la plus ancienne. Le tableau contient toujours les N dernières frames, sans rien allouer pendant le jeu.
- **`_filled`** : au début, le tableau n'est pas plein. On ne fait la moyenne que sur les cases remplies, sinon les zéros du départ feraient baisser la vitesse.
- **Somme ÷ somme, pas moyenne des vitesses** : une frame longue compte plus qu'une frame courte, ce qui donne la vraie vitesse moyenne même si le framerate varie.
- **Pourquoi moyenner ?** Mesurée sur une seule frame, la vitesse « tremble » (framerate irrégulier, animation par à-coups). La moyenne lisse ; `sampleCount` plus grand = plus lisse mais réagit plus lentement.

### `ImpactSource` avec `usePhysics` décoché

```csharp
if (usePhysics) velocity = ctx.Body.linearVelocity;
else
{
    if (ctx.DeltaTime <= 0f) return;                            // pause : pas de division par zéro
    Vector3 position = ctx.Root.position;
    if (!_hasPosition) { _previousPosition = position; _hasPosition = true; return; }
    velocity = (position - _previousPosition) / ctx.DeltaTime;  // vitesse instantanée, NON moyennée
    _previousPosition = position;
}
// puis le même calcul de Δv qu'avec la physique
```

Ici on **ne moyenne pas** : un choc est un pic d'une frame. Moyenné sur 5 frames, il serait divisé par 5 et arriverait en retard. D'où deux sources différentes : `FrameDeltaSource` (lisse, pour l'étirement) et `ImpactSource` (brute, pour le choc).

> **À retenir :** sans Rigidbody, la vitesse vient du déplacement de la racine. Moyennée pour l'étirement (`FrameDeltaSource`), brute pour le choc (`ImpactSource` sans physique). Le reste du package ne change pas.

**Questions**

1. Avec `sampleCount = 5`, que contient le buffer à la 8e frame ?
   <details><summary>Réponse</summary>Les déplacements des frames 4 à 8. Les frames 1, 2 et 3 ont été écrasées quand l'index est revenu au début du tableau.</details>
2. Pourquoi ne pas utiliser `FrameDeltaSource` pour détecter les chocs ?
   <details><summary>Réponse</summary>La moyenne étale le pic du choc sur plusieurs frames : il serait plus faible et en retard. Un choc se mesure sur une seule frame, avec <code>ImpactSource</code>.</details>
3. Où ces sources sont-elles testées ?
   <details><summary>Réponse</summary>Dans <code>Tests/Editor/SourceTests.cs</code> (moyenne, frame de durée 0, choc sans physique) et dans la scène de test du projet <code>Wololo</code>, avec le prefab <code>NoRigidbodyCube</code>.</details>

---

## Étape 4 — Les sorties de déformation

**Fichiers :** [`Runtime/Outputs/Transform/`](com.blueshift.feedback/Runtime/Outputs/Transform/) — `TransformOutput`, `StretchOutput`, `SquashOutput`

### La base commune : `TransformOutput.ApplyFactor`

```csharp
public AxisMode axis = AxisMode.Z;
public bool preserveVolume = true;

protected void ApplyFactor(float factor, Vector3 direction, FeedbackAppliers appliers)
{
    if (appliers.Transform == null) return;
    var scale = FeedbackMath.AxisScale(axis, factor, preserveVolume);   // facteur → échelle (x, y, z)
    scale = FeedbackMath.WeightScale(scale, weight);                    // poids 0 = (1,1,1)
    if (axis == AxisMode.Velocity)
        appliers.Transform.SetDirection(direction, Mathf.Abs(factor - 1f) * weight);
    appliers.Transform.AddScale(scale);                                  // on DÉPOSE, on n'écrit pas
}
```

Grâce à cette base, une sortie de déformation n'a qu'**un nombre** à calculer : le facteur (1 = normal, 2 = deux fois plus long, 0,5 = écrasé de moitié).

### `StretchOutput` : s'allonger avec la vitesse

```csharp
float factor = Mathf.Min(1f + value * amount, maxFactor);   // 4 m/s × 0,05 → 1,2
ApplyFactor(factor, direction, appliers);
```

### `SquashOutput` : s'écraser au choc, puis revenir

```csharp
float _squash;   // mémoire : l'écrasement en cours

if (value > 0f) _squash = Mathf.Max(_squash, Mathf.Min(value * amount, maxSquash));
_squash = Mathf.MoveTowards(_squash, 0f, recovery * ctx.DeltaTime);   // retour progressif
ApplyFactor(1f - _squash, direction, appliers);

public void Trigger(float intensity)   // ITriggerable : déclenchable par le code
    => _squash = Mathf.Max(_squash, Mathf.Clamp01(intensity) * maxSquash);
```

- **La mémoire `_squash`** est essentielle : le choc ne dure qu'un pas physique. Sans mémoire, l'écrasement serait invisible.
- **`Mathf.Max`** : un petit choc n'annule pas un gros choc en cours.
- **`SetDirection` avec une force** : Stretch et Squash proposent chacun une direction ; l'applier garde la plus forte (le choc gagne pendant l'impact).

> **À retenir :** une sortie calcule un facteur ; `TransformOutput` le transforme en échelle et le dépose chez l'applier. Squash garde une mémoire qui retombe.

**Questions**

1. Avec `recovery = 4`, combien de temps met un écrasement de 0,5 à disparaître ?
   <details><summary>Réponse</summary>0,5 / 4 = 0,125 s, soit environ 7 à 8 frames à 60 FPS.</details>
2. Pourquoi les sorties n'écrivent-elles pas directement `localScale` ?
   <details><summary>Réponse</summary>Stretch et Squash s'écraseraient mutuellement : le dernier qui écrit gagne. Elles déposent leur contribution, l'applier les multiplie et écrit une seule fois.</details>

---

## Étape 5 — Les maths et l'écriture : `FeedbackMath` et `TransformApplier`

**Fichiers :** [`Runtime/Core/FeedbackMath.cs`](com.blueshift.feedback/Runtime/Core/FeedbackMath.cs), [`Runtime/Appliers/TransformApplier.cs`](com.blueshift.feedback/Runtime/Appliers/TransformApplier.cs)

### `FeedbackMath.AxisScale` : un facteur devient une échelle

```csharp
factor = Mathf.Max(factor, 0.01f);                            // jamais 0 ni négatif
float side = preserveVolume ? 1f / Mathf.Sqrt(factor) : 1f;  // les deux autres axes
switch (axis)
{
    case AxisMode.X: return new Vector3(factor, side, side);
    case AxisMode.Y: return new Vector3(side, factor, side);
    case AxisMode.Z:
    case AxisMode.Velocity: return new Vector3(side, side, factor);
    case AxisMode.Uniform: return new Vector3(factor, factor, factor);
}
```

**Conserver le volume :** volume ∝ x × y × z. Avec f × (1/√f) × (1/√f) = 1, le volume ne change pas. C'est l'effet « cartoon » : écrasée, la balle s'élargit.

### `TransformApplier` : accumuler puis écrire une fois

```csharp
public void Initialize(in FeedbackContext ctx)       // "photo" de l'état d'origine
{ _visual = ctx.Visual; _baseScale = _visual.localScale; _basePosition = ...; _baseRotation = ...; }

public void BeginFrame()  { _scale = Vector3.one; _offset = Vector3.zero; _directionStrength = -1f; }
public void AddScale(Vector3 m) => _scale = Vector3.Scale(_scale, m);      // on MULTIPLIE
public void SetDirection(Vector3 d, float strength) { if (strength >= _directionStrength) { _direction = d; _directionStrength = strength; } }

public void EndFrame(in FeedbackContext ctx)
{
    _visual.localScale    = Vector3.Scale(_baseScale, _scale);   // origine × déformation de la frame
    _visual.localPosition = _basePosition + _offset;
    if (_direction == Vector3.zero) _visual.localRotation = _baseRotation;
    else _visual.rotation = Quaternion.LookRotation(_direction);  // axe Z du Visual = direction du mouvement
}

public void Restore() { /* remet échelle, position, rotation d'origine */ }
```

- **On multiplie** les échelles (×1,2 puis ×0,5 = ×0,6) ; on **additionnerait** des décalages.
- **On ne relit jamais** `localScale` pendant le jeu : seulement l'origine (prise une fois) et la frame en cours. Sinon l'effet se multiplierait de frame en frame et la balle disparaîtrait.
- **Étirer en diagonale** : on tourne le Visual vers la direction (`LookRotation`), puis on étire sur Z.

> **À retenir :** `BeginFrame` remet à neutre, `AddScale` multiplie, `EndFrame` écrit origine × frame, `Restore` remet l'origine.

**Questions**

1. Stretch dépose (0,91 ; 0,91 ; 1,2) et Squash (1,41 ; 1,41 ; 0,5). Que vaut `_scale` ?
   <details><summary>Réponse</summary>(0,91 × 1,41 ; 0,91 × 1,41 ; 1,2 × 0,5) ≈ (1,29 ; 1,29 ; 0,6).</details>
2. Pourquoi `BeginFrame` met `_scale` à (1, 1, 1) et pas à (0, 0, 0) ?
   <details><summary>Réponse</summary>On multiplie : 1 est l'élément neutre de la multiplication. Avec 0, tout produit vaudrait 0 et la balle disparaîtrait.</details>

---

## Étape 6 — Les matériaux : `MaterialOutput`, `ColorOutput`, `MaterialApplier`

**Fichiers :** [`Runtime/Outputs/Material/`](com.blueshift.feedback/Runtime/Outputs/Material/), [`Runtime/Appliers/MaterialApplier.cs`](com.blueshift.feedback/Runtime/Appliers/MaterialApplier.cs)

### La sortie : calculer une couleur

```csharp
// MaterialOutput (base) : quelle propriété, quel matériau, quel mélange
public string propertyName = "_BaseColor";   // URP Lit
public int materialIndex;
public BlendMode blend = BlendMode.Replace;
PropertyId = Shader.PropertyToID(propertyName);   // calculé une fois dans Initialize

// ColorOutput
Color color = gradient.Evaluate(Mathf.Clamp01(value));   // signal normalisé 0..1 → couleur du dégradé
appliers.Material.SetColor(materialIndex, PropertyId, color, blend, weight);
```

### L'applier : combiner et écrire sans toucher au `.mat`

```csharp
Dictionary<(int index, int property), Color> _colors;   // valeurs de la frame

public void SetColor(int index, int prop, Color color, BlendMode blend, float weight)
{
    if (!_colors.TryGetValue((index, prop), out Color current))
        current = OriginalColor(index, prop);            // couleur lue (pas modifiée) sur le matériau
    _colors[(index, prop)] = Blend(current, color, blend, weight);   // remplacer / multiplier / ajouter
}

public void EndFrame(in FeedbackContext ctx)
{
    // chaque bloc est vidé, rempli avec les valeurs de la frame, puis donné au renderer
    block.SetColor(property, value);
    _renderer.SetPropertyBlock(block, index);
}

public void Restore() => _renderer.SetPropertyBlock(null, index);   // retour au matériau tel quel
```

- **`MaterialPropertyBlock`** : surcharge des valeurs pour **un seul** renderer, sans créer de copie du matériau et sans modifier le fichier `.mat`. Les autres balles ne changent pas, et rien ne reste après le Play.
- **Les autres options et leur défaut** : `sharedMaterial` modifie le fichier (toutes les balles changent, la couleur reste) ; `renderer.material` crée une copie par objet qu'il faut détruire soi-même.
- **`Shader.PropertyToID`** : Unity identifie les propriétés par un entier, plus rapide qu'un texte à chaque frame.
- **`_materials` est mis en cache** dans `Initialize` : `renderer.sharedMaterials` crée un nouveau tableau à chaque appel.

> **À retenir :** les sorties matériau calculent une couleur ; l'applier la mélange et l'écrit dans un `MaterialPropertyBlock`, jamais dans le `.mat`.

**Questions**

1. Pourquoi un `NormalizeMapping` est-il indispensable avant un `ColorOutput` ?
   <details><summary>Réponse</summary><code>gradient.Evaluate</code> attend une valeur entre 0 et 1. Une vitesse brute de 7 m/s serait ramenée à 1 : la balle serait toujours de la couleur de fin du dégradé.</details>
2. Que se passe-t-il si on désactive la sortie Couleur en pleine partie ?
   <details><summary>Réponse</summary>Elle ne dépose plus rien. À la frame suivante, l'applier vide le bloc et ne le remplit plus pour cette propriété : la balle retrouve la couleur du matériau.</details>

---

## Étape 7 — L'Inspector et l'API publique

**Fichiers :** [`Runtime/Core/SubclassSelectorAttribute.cs`](com.blueshift.feedback/Runtime/Core/SubclassSelectorAttribute.cs), [`Editor/Drawers/SubclassSelectorDrawer.cs`](com.blueshift.feedback/Editor/Drawers/SubclassSelectorDrawer.cs), [`Runtime/FeedbackController.cs`](com.blueshift.feedback/Runtime/FeedbackController.cs)

### Le menu « choisir le type »

Unity sait **stocker** des objets de types différents dans une liste `[SerializeReference]`, mais ne propose **aucun menu** pour choisir le type. D'où :

- `[SubclassSelector]` : une étiquette vide posée sur le champ (dans Runtime).
- `SubclassSelectorDrawer` : le code qui la dessine (dans Editor, donc jamais dans un build).

```csharp
[CustomPropertyDrawer(typeof(SubclassSelectorAttribute))]
public class SubclassSelectorDrawer : PropertyDrawer
{
    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        if (EditorGUI.DropdownButton(buttonRect, new GUIContent(GetTypeLabel(property)), FocusType.Keyboard))
            ShowMenu(property, GetBaseType());               // bouton à droite du libellé
        EditorGUI.PropertyField(position, property, label, true);   // puis les réglages normaux
    }

    static Type[] GetConcreteTypes(Type baseType) =>
        TypeCache.GetTypesDerivedFrom(baseType)              // toutes les classes qui héritent du type
            .Where(t => !t.IsAbstract && t.IsDefined(typeof(SerializableAttribute), false) && ...)
            .ToArray();

    static void SetValue(SerializedObject so, string path, Type type)
        => /* ... */ property.managedReferenceValue = Activator.CreateInstance(type);   // nouvelle instance
}
```

- **`TypeCache.GetTypesDerivedFrom`** trouve toutes les classes qui héritent de `FeedbackOutput` (ou implémentent `ISignalSource`…). Une nouvelle classe écrite par l'utilisateur apparaît **toute seule** dans le menu : c'est ce qui rend le package extensible.
- **`Activator.CreateInstance`** crée une instance neuve à chaque choix : deux éléments ne partagent jamais le même objet.

### L'API publique

```csharp
public void Trigger(string outputName, float intensity = 1f)   // ITriggerable : Squash, son
public void SetWeight(string outputName, float weight)
public void SetOutputEnabled(string outputName, bool enabled)
public void SetSignalValue(string signalName, float value)     // pour un ManualSource
public float GetSignalValue(string signalName)
public void ResetAll()
public bool Paused { get; set; }
public UnityEvent<string, float> onTriggered;                  // branchable dans l'Inspector
```

Toutes retrouvent la sortie ou le signal **par son nom** (`FindOutput`, `FindSignal`). Un nom inconnu ne plante pas : erreur claire dans la console, avec la liste des noms disponibles.

> **À retenir :** `[SubclassSelector]` + `TypeCache` = menu automatique et package extensible ; l'API pilote tout par nom.

**Questions**

1. Pourquoi le drawer est-il dans `Editor/` et pas dans `Runtime/` ?
   <details><summary>Réponse</summary>Il utilise <code>UnityEditor</code>, qui n'existe pas dans un jeu compilé. L'assembly Editor n'est jamais incluse dans un build ; sinon le build échouerait.</details>
2. Que faut-il faire pour qu'une nouvelle sortie `ShakeOutput` apparaisse dans le menu ?
   <details><summary>Réponse</summary>Rien de plus que l'écrire : une classe <code>[Serializable]</code>, non abstraite, avec un constructeur sans paramètre, qui hérite de <code>FeedbackOutput</code>. <code>TypeCache</code> la trouve tout seul.</details>

---

## Ajouter une fonctionnalité : la recette

Exemple : une sortie qui fait **tourner** l'objet selon la vitesse.

```csharp
using System;
using UnityEngine;

namespace BlueShift.Feedback
{
    [Serializable]
    public class SpinOutput : FeedbackOutput
    {
        public float degreesPerUnit = 30f;
        float _angle;

        public override void Apply(float value, Vector3 direction, in FeedbackContext ctx, FeedbackAppliers appliers)
        {
            _angle += value * degreesPerUnit * ctx.DeltaTime * weight;
            // Ici il faudrait passer par un applier (ex. une méthode AddRotation dans TransformApplier),
            // pour rester compatible avec les autres sorties qui orientent le Visual.
        }

        public override void Reset() => _angle = 0f;
    }
}
```

1. Hériter de `FeedbackOutput` (ou `TransformOutput` / `MaterialOutput` pour profiter de leurs outils).
2. `[Serializable]`, champs publics = réglages dans l'Inspector.
3. Écrire `Apply` : calculer, puis **déposer** chez un applier.
4. Si l'effet doit pouvoir être déclenché par le code : implémenter `ITriggerable`.
5. C'est tout : la classe apparaît dans le menu de l'Inspector.

---

## Glossaire C# / Unity

| Terme | Sens dans le projet |
|---|---|
| `[Serializable]` | La classe peut être sauvegardée et affichée dans l'Inspector. |
| `[SerializeField]` | Un champ privé est quand même sauvegardé et affiché. |
| `[SerializeReference]` | Sauvegarde le **vrai type** de l'objet (indispensable pour une liste de sorties différentes). |
| `interface` | Un contrat : une liste de méthodes à fournir (`ISignalSource`, `IApplier`…). |
| `abstract` | Classe de base qu'on ne peut pas utiliser seule, seulement hériter (`FeedbackOutput`, `TransformOutput`). |
| `virtual` / `override` | Méthode de base qu'une classe fille peut remplacer (`Initialize`, `Reset`, `Apply`). |
| `in` (paramètre) | Passe le `FeedbackContext` sans le copier et sans pouvoir le modifier. |
| `?.` | Appelle seulement si l'objet n'est pas `null`. |
| `is` | Teste le type : `output is TransformOutput`, `signal.source is ManualSource manual`. |
| `{ get; private set; }` | Lisible par tous, modifiable seulement par la classe elle-même. |
| `Dictionary<K, V>` | Table de correspondance (nom → signal) à accès instantané. |
| `FixedUpdate` / `LateUpdate` | Appelés à chaque pas de physique / à chaque frame après tous les `Update`. |
| `MaterialPropertyBlock` | Surcharge des propriétés de matériau pour un seul renderer, sans copie. |
| `TypeCache` | API éditeur qui liste rapidement les classes dérivées d'un type. |
| asmdef | Assembly : `BlueShift.Feedback` (jeu), `BlueShift.Feedback.Editor` (éditeur seulement), plus deux pour les tests. |
