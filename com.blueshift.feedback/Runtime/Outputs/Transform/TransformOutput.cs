using System;
using UnityEngine;

namespace BlueShift.Feedback
{
    /// <summary>
    /// Base des sorties de déformation par transform (scale + offset de position du Visual).
    /// Les sous-classes calculent un facteur ; cette base l'applique sur le bon axe.
    /// </summary>
    [Serializable]
    public abstract class TransformOutput : FeedbackOutput
    {
        public AxisMode axis = AxisMode.Z;
        public bool preserveVolume = true;

        /// <summary>
        /// Envoie un facteur d'échelle sur l'axe choisi au TransformApplier.
        /// Partagée par Stretch, Squash et les futures sorties transform : axe, volume et poids ne sont gérés qu'ici.
        /// </summary>
        protected void ApplyFactor(float factor, Vector3 direction, FeedbackAppliers appliers)
        {
            // Sécurité : pas d'applier si le controller ne l'a pas créé.
            if (appliers.Transform == null) return;

            // Facteur sur l'axe choisi ; avec preserveVolume, les deux autres axes s'amincissent.
            var scale = FeedbackMath.AxisScale(axis, factor, preserveVolume);

            // Poids 0 = aucun effet (1,1,1), poids 1 = effet complet.
            scale = FeedbackMath.WeightScale(scale, weight);

            // On ne modifie pas le Visual ici : l'applier combine toutes les sorties puis écrit une seule fois.
            appliers.Transform.AddScale(scale);
        }
    }
}
