# BlueShift — Feedback

Package Unity qui donne du « juice » à un objet sans écrire de code : il s'étire avec sa vitesse, s'écrase et fait du bruit au choc, change de couleur.
Tout se règle dans l'Inspector, sur un seul composant.

- Unity **6000.0** ou plus récent.
- Le sample de démo utilise **URP** (le package lui-même marche avec tous les pipelines pour la déformation et le son).

## Installation (une ligne)

Dans Unity : **Window > Package Manager > + > Install package from git URL…**, puis coller :

```
https://github.com/Saiti91/BlueShift_Package.git?path=/com.blueshift.feedback
```

Pour une version précise, ajouter `#v0.1.0` à la fin.
Le `?path=` est nécessaire : le dépôt contient aussi notre projet de test.

## Démarrage rapide (2 minutes)

1. **Préparer l'objet**
   - La **racine** porte le Rigidbody et le collider.
   - Un **enfant nommé `Visual`** porte le mesh. C'est lui qui est déformé : le collider, lui, ne bouge pas.
2. **Ajouter le composant** : *Add Component > BlueShift > Feedback Controller* sur la racine.
3. **Créer un signal** (ce qu'on mesure) dans la liste *Signals* :
   - nom `Vitesse`, source `RigidbodyVelocitySource`.
4. **Créer une sortie** (ce qui réagit) dans la liste *Outputs* :
   - `StretchOutput`, signal `Vitesse`, axe `Velocity`, amount `0.05`.
5. **Play** : l'objet s'allonge dans la direction de son mouvement.

Pour l'écrasement et le son au rebond : un deuxième signal `Choc` (source `ImpactSource` + mapping `ThresholdMapping` à 1),
puis une sortie `SquashOutput` et une sortie `ImpactSoundOutput` qui lisent `Choc`.

Le sample **Balls** (Package Manager > BlueShift > Samples > Import) contient exactement cette configuration.

## Les briques

| Type | Classes | Rôle |
|---|---|---|
| Sources | `RigidbodyVelocitySource`, `FrameDeltaSource`, `ImpactSource`, `ManualSource` | Mesurer une valeur (vitesse, choc…), avec ou sans Rigidbody |
| Mappings | `ThresholdMapping`, `NormalizeMapping` | Transformer la valeur (seuil, mise à l'échelle) |
| Sorties | `StretchOutput`, `SquashOutput`, `ColorOutput`, `EmissionOutput`, `ImpactSoundOutput` | Réagir au signal |

**Sans Rigidbody** (objet animé, `CharacterController`…) : utiliser `FrameDeltaSource` pour la vitesse et `ImpactSource` avec `usePhysics` décoché.

## Étendre le package

Une nouvelle source, un mapping ou une sortie = une classe `[Serializable]` qui implémente `ISignalSource`, `IValueMapping` ou hérite de `FeedbackOutput`.
Elle apparaît toute seule dans le menu de choix de l'Inspector : rien à modifier dans l'éditeur.

## Licence

MIT — voir [LICENSE.md](LICENSE.md).
