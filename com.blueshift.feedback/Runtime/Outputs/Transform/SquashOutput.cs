using System;
using UnityEngine;

namespace BlueShift.Feedback
{
    /// <summary>
    /// Écrase l'objet lors d'un impact, puis le laisse revenir à sa forme. Déclenché par un signal (ImpactSource) ou par Trigger.
    /// </summary>
    [Serializable]
    public class SquashOutput : TransformOutput, ITriggerable
    {
        [Range(0f, 0.9f)] public float maxSquash = 0.5f;
        [Tooltip("Intensité par unité de signal au-dessus du seuil du mapping.")]
        public float amount = 0.05f;
        [Tooltip("Vitesse de retour à la normale (par seconde).")]
        public float recovery = 4f;

        // Écrasement en cours : 0 = forme normale, maxSquash = écrasé au maximum.
        float _squash;

        public override void Apply(float value, Vector3 direction, in FeedbackContext ctx, FeedbackAppliers appliers)
        {
            // Un choc ne peut qu'augmenter l'écrasement en cours (un petit choc n'annule pas un gros).
            if(value>0f)
            {
                float target = Mathf.Min(value * amount, maxSquash);
                _squash = Mathf.Max(_squash, target);
            }

            // Le pic de choc ne dure qu'un pas physique : on le fait retomber doucement pour qu'il soit visible.
            _squash = Mathf.MoveTowards(_squash, 0f, recovery * ctx.DeltaTime);

            ApplyFactor(1f - _squash, direction, appliers);
        }

        public void Trigger(float intensity)
        {
            float target = Mathf.Clamp01(intensity) * maxSquash;
            _squash = Mathf.Max(_squash, target);
        }

        public override void Reset()
        {
            _squash = 0f;
        }
    }
}
