using System;
using UnityEngine;

namespace BlueShift.Feedback
{
    /// <summary>
    /// Intensité d'impact : changement brutal du vecteur vitesse (Δv, en m/s) entre deux pas. Direction = direction du changement.
    /// </summary>
    [Serializable]
    public class ImpactSource : ISignalSource
    {
        [Tooltip("Vrai : lit le Rigidbody en FixedUpdate. Faux : mesure le déplacement par frame.")]
        public bool usePhysics = true;

        public float Value { get; private set; }
        public Vector3 Direction { get; private set; }
        public bool UsesPhysicsStep => usePhysics;

        Vector3 _previousVelocity;
        bool _hasPrevious;
        Vector3 _previousPosition;
        bool _hasPosition;

        public void Initialize(in FeedbackContext ctx)
        {
            _hasPrevious = false;
            _hasPosition = false;
            if(usePhysics && ctx.Body==null)
            {
                Debug.LogWarning(
                    $"[BlueShift] {ctx.Root.name} : ImpactSource (usePhysics) n'a pas trouvé de Rigidbody sur la racine. " +
                    "Le signal restera à 0. Ajoutez un Rigidbody ou décochez usePhysics.",
                    ctx.Root);
            }
        }

        public void Sample(in FeedbackContext ctx)
        {
            // 1. Obtenir la vitesse actuelle.
            Vector3 velocity;
            if(usePhysics)
            {
                if(ctx.Body==null) return;
                velocity = ctx.Body.linearVelocity;
            }
            else
            {
                // Pas de division par zéro quand le jeu est en pause (timeScale = 0).
                if(ctx.DeltaTime<=0f) return;
                Vector3 position = ctx.Root.position;
                // Première mesure : pas encore de vitesse.
                if(!_hasPosition)
                {
                    _previousPosition = position;
                    _hasPosition = true;
                    return;
                }
                velocity = (position - _previousPosition) / ctx.DeltaTime;
                _previousPosition = position;
            }

            // 2. Premier pas : rien à comparer, donc pas de choc.
            if(!_hasPrevious)
            {
                _previousVelocity = velocity;
                _hasPrevious = true;
                Value = 0f;
                return;
            }

            // 3. Δv, sans diviser par dt (même valeur quel que soit le pas).
            Vector3 delta = velocity - _previousVelocity;
            Value = delta.magnitude;
            Direction = delta.normalized;

            // À la fin, sinon delta vaudrait toujours 0.
            _previousVelocity = velocity;
        }

        public void Reset()
        {
            Value = 0f;
            Direction = Vector3.zero;
            _hasPrevious = false;
            _hasPosition = false;
        }
    }
}
