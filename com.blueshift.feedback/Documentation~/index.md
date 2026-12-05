# BlueShift — Documentation

Démarrage rapide et installation : voir le [README](../README.md).

## Principe

```
Source (mesure) → Mappings (transforment) → Signal nommé → Sorties (réagissent) → Appliers (écrivent sur le Visual)
```

- Un `FeedbackController` sur la **racine** (Rigidbody + collider). Il agit sur l'enfant **Visual** (mesh).
- Une **sortie** lit un signal par son **nom**. Signal vide ou introuvable : la sortie reçoit 0 (pas d'erreur).
- Les **appliers** sont les seuls à modifier le Visual. Ils combinent toutes les sorties, écrivent une fois par frame
  et remettent l'objet dans son état d'origine quand le composant est désactivé.
- Les sources physiques sont mesurées en `FixedUpdate`, le reste en `LateUpdate` (après tous les déplacements).

## Sources

| Classe | Mesure | Rigidbody |
|---|---|---|
| `RigidbodyVelocitySource` | Vitesse (m/s), direction en repère monde | Oui |
| `FrameDeltaSource` | Vitesse à partir du déplacement, moyennée sur `sampleCount` frames | Non |
| `ImpactSource` | Changement brutal de vitesse Δv (m/s), sans diviser par dt | Au choix (`usePhysics`) |
| `ManualSource` | Valeur donnée par le code | Non |

`ImpactSource` ne détecte pas de choc au premier pas ni après un `Reset` : il n'y a encore rien à comparer.

## Mappings

| Classe | Effet |
|---|---|
| `ThresholdMapping` | 0 sous le seuil. Au-dessus : valeur − seuil (`subtract`) ou valeur brute. Ex. : ignorer le petit Δv de la gravité. |
| `NormalizeMapping` | Ramène une plage [min, max] vers [0, 1]. |

## Sorties

| Classe | Effet | Réglages principaux |
|---|---|---|
| `StretchOutput` | Étire selon le signal | `amount`, `maxFactor`, `axis` |
| `SquashOutput` | Écrase au choc puis revient (`recovery`) | `amount`, `maxSquash`, `recovery` |
| `ColorOutput` / `EmissionOutput` | Couleur / émission selon le signal (`MaterialPropertyBlock` : l'asset matériau n'est jamais modifié) | |
| `ImpactSoundOutput` | Son au-dessus de `minImpact`, volume selon la force, pitch aléatoire, `cooldown` | `clips`, `minImpact`, `maxImpact` |

Communs à toutes les sorties : `name`, `signal`, `enabled`, `weight` (0 = sans effet, 1 = effet complet).

**Axe `Velocity`** : le Visual est tourné pour que son Z suive la direction du signal, puis étiré sur Z.
Si plusieurs sorties donnent une direction, la déformation la plus forte choisit l'orientation.

## Sample « Balls »

Un lanceur envoie une balle toutes les 0,6 s. La balle (`BlueShiftBall.prefab`) a deux signaux :
`Vitesse` → `StretchOutput`, et `Choc` (`ImpactSource` + seuil 1 m/s) → `SquashOutput` + `ImpactSoundOutput`.

## Limites connues (v0.1)

- Un transform ne sait pas étirer en biais : l'axe `Velocity` tourne le Visual (déformation exacte du mesh prévue en v0.2).
- Le pic de `ImpactSource` dure un pas physique : il faut une sortie avec retour progressif (comme `SquashOutput`) pour le voir.
