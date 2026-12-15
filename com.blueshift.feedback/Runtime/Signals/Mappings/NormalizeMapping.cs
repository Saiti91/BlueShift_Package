using System;
using UnityEngine;

namespace BlueShift.Feedback
{
    /// <summary>
    /// Ramène la valeur entre 0 et 1 : min → 0, max → 1.
    /// </summary>
    [Serializable]
    public class NormalizeMapping : IValueMapping
    {
        public float min = 0f;
        public float max = 10f;
        public bool clamp = true;

        public float Map(float input, float deltaTime)
        {
            // min == max : pas de plage, on ne peut pas diviser par zéro.
            if (Mathf.Approximately(min, max)) return 0f;

            // Position de input dans la plage : min → 0, max → 1 (au-delà si clamp est faux).
            float t = (input - min) / (max - min);
            return clamp ? Mathf.Clamp01(t) : t;
        }

        public void Reset()
        {
        }
    }
}
