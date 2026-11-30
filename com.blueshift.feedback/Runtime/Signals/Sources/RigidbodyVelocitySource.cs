using System;
using UnityEngine;

namespace BlueShift.Feedback
{
    /// <summary>
    /// Vitesse du Rigidbody de la racine (m/s). Direction = direction du mouvement.
    /// </summary>
    [Serializable]
    public class RigidbodyVelocitySource : ISignalSource
    {
        [Tooltip("Vrai : vitesse dans le repère local de la racine. Faux : repère monde.")]
        public bool localSpace;

        public float Value { get; private set; }
        public Vector3 Direction { get; private set; }
        public bool UsesPhysicsStep => true;

        public void Initialize(in FeedbackContext ctx)
        {
            if(ctx.Body==null)
            {
                Debug.LogWarning(
                    $"[BlueShift] {ctx.Root.name} : RigidbodyVelocitySource n'a pas trouvé de Rigidbody sur la racine. " +
                    "Le signal restera à 0. Ajoutez un Rigidbody ou utilisez FrameDeltaSource pour un objet sans physique.",
                    ctx.Root);
            }
        }

        public void Sample(in FeedbackContext ctx)
        {
            if(ctx.Body==null) return;
            Vector3 velocity = ctx.Body.linearVelocity;
            if(localSpace)
            {
                velocity = ctx.Root.InverseTransformDirection(velocity);
            }
            Value = velocity.magnitude;
            // Vitesse quasi nulle => on garde la dernière direction connue.
            if (velocity.sqrMagnitude>0.0001f)
            {
                Direction = velocity.normalized;
            }
        }

        public void Reset()
        {
            Value = 0f;
            Direction = Vector3.zero;

        }
    }
}
