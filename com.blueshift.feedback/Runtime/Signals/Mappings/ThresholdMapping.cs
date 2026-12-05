using System;
using UnityEngine;

namespace BlueShift.Feedback
{
    /// <summary>
    /// Ignore les valeurs sous un seuil (ex. ne réagir qu'aux vrais chocs).
    /// </summary>
    [Serializable]
    public class ThresholdMapping : IValueMapping
    {
        public float threshold = 3f;
        [Tooltip("Vrai : soustrait le seuil (la sortie démarre à 0 au seuil). Faux : 0 sous le seuil, valeur brute au-dessus.")]
        public bool subtract = true;

        public float Map(float input, float deltaTime)
        {
            // Sous le seuil : on ignore (ex. le petit Δv de la gravité à chaque pas).
            if (input < threshold) return 0f;
            // Au-dessus : soit on enlève le seuil (la sortie démarre à 0), soit on garde la valeur brute.
            if (subtract) return input - threshold;
            return input;
        }

        public void Reset()
        {
        }
    }
}
