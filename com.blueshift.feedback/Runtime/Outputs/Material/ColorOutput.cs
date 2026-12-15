using System;
using UnityEngine;

namespace BlueShift.Feedback
{
    /// <summary>
    /// Couleur évaluée dans un dégradé selon le signal (0 → début, 1 → fin). Normaliser le signal avant.
    /// </summary>
    [Serializable]
    public class ColorOutput : MaterialOutput
    {
        public Gradient gradient = new Gradient();

        public override void Apply(float value, Vector3 direction, in FeedbackContext ctx, FeedbackAppliers appliers)
        {
            // Sécurité : pas d'applier si le controller ne l'a pas créé.
            if (appliers.Material == null) return;

            // Le dégradé attend une valeur entre 0 et 1 : normaliser le signal avant (NormalizeMapping).
            Color color = gradient.Evaluate(Mathf.Clamp01(value));

            // On ne touche pas au matériau ici : l'applier combine toutes les sorties puis écrit une seule fois.
            appliers.Material.SetColor(materialIndex, PropertyId, color, blend, weight);
        }
    }
}
