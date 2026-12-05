# Changelog

Toutes les modifications notables de ce package sont notées ici.
Format : [Keep a Changelog](https://keepachangelog.com/fr/1.1.0/), versions : [Semantic Versioning](https://semver.org/lang/fr/).

## [0.1.0] - 2026-12-16

### Ajouté
- `FeedbackController` : signaux nommés (source + mappings) qui pilotent des sorties.
- Sources : `RigidbodyVelocitySource`, `FrameDeltaSource` (sans Rigidbody), `ImpactSource` (avec ou sans Rigidbody), `ManualSource`.
- Mappings : `ThresholdMapping`, `NormalizeMapping`.
- Sorties : `StretchOutput`, `SquashOutput` (axe X, Y, Z, Uniform ou Velocity), `ColorOutput`, `EmissionOutput`, `ImpactSoundOutput`.
- Menu de choix du type dans l'Inspector (`[SubclassSelector]`).
- Sample « Balls ».
