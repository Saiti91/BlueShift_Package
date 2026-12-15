using System;
using UnityEngine;

namespace BlueShift.Feedback
{
    /// <summary>
    /// Émission lumineuse pilotée par le signal. Le matériau doit avoir l'émission activée, et la scène un Bloom pour l'effet lumineux.
    /// </summary>
    [Serializable]
    public class EmissionOutput : MaterialOutput
    {
        [ColorUsage(false, true)] public Color color = Color.white;
        [Tooltip("Intensité HDR au signal maximal.")]
        public float maxIntensity = 4f;

        public EmissionOutput()
        {
            // Valeurs par défaut adaptées à l'émission (appelé aussi quand on choisit le type dans l'Inspector).
            propertyName = "_EmissionColor";
            blend = BlendMode.Add;
        }

        public override void Apply(float value, Vector3 direction, in FeedbackContext ctx, FeedbackAppliers appliers)
        {
            if (appliers.Material == null) return;

            // Signal normalisé (0 à 1) → intensité HDR : au-dessus de 1, la couleur "brille" avec un Bloom.
            Color emission = color * (Mathf.Clamp01(value) * maxIntensity);
            appliers.Material.SetColor(materialIndex, PropertyId, emission, blend, weight);
        }

        public override void Initialize(in FeedbackContext ctx)
        {
            // Sortie créée avant ce constructeur (ancienne scène) : on corrige la propriété par défaut.
            if (propertyName == "_BaseColor")
            {
                propertyName = "_EmissionColor";
            }
            base.Initialize(ctx);

            Material material = GetMaterial(ctx);
            if (material != null && material.HasProperty(PropertyId) && !material.IsKeywordEnabled("_EMISSION"))
            {
                Debug.LogWarning($"[BlueShift] {ctx.Root.name} / sortie \"{name}\" : l'émission n'est pas activée sur le matériau " +
                                 $"\"{material.name}\". La sortie n'aura aucun effet visible. Cochez \"Emission\" dans l'Inspector du matériau.", ctx.Root);
            }
        }
    }
}
