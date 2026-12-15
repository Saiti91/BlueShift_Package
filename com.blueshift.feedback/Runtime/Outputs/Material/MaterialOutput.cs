using System;
using UnityEngine;

namespace BlueShift.Feedback
{
    /// <summary>
    /// Base des sorties qui modifient une propriété de matériau via le MaterialApplier
    /// (MaterialPropertyBlock : l'asset du matériau n'est jamais modifié).
    /// </summary>
    [Serializable]
    public abstract class MaterialOutput : FeedbackOutput
    {
        [Tooltip("Nom de la propriété du shader. URP Lit : _BaseColor, _EmissionColor, _Smoothness…")]
        public string propertyName = "_BaseColor";

        [Tooltip("Index du matériau sur le renderer (0 pour un seul matériau).")]
        [Min(0)] public int materialIndex;

        public BlendMode blend = BlendMode.Replace;

        /// <summary>Identifiant de la propriété, calculé une fois (Shader.PropertyToID).</summary>
        protected int PropertyId { get; private set; }

        public override void Initialize(in FeedbackContext ctx)
        {
            // Calculé une fois : Unity identifie les propriétés de shader par un entier, plus rapide qu'un nom.
            PropertyId = Shader.PropertyToID(propertyName);

            Material material = GetMaterial(ctx);
            if (material != null && !material.HasProperty(PropertyId))
            {
                Debug.LogWarning($"[BlueShift] {ctx.Root.name} / sortie \"{name}\" : le matériau \"{material.name}\" " +
                                 $"(shader {material.shader.name}) n'a pas de propriété \"{propertyName}\". La sortie n'aura aucun effet. " +
                                 "Vérifiez le nom de la propriété (URP Lit : _BaseColor, _EmissionColor).", ctx.Root);
            }
        }

        /// <summary>Matériau ciblé (asset partagé, lu seulement), ou null s'il n'existe pas.</summary>
        protected Material GetMaterial(in FeedbackContext ctx)
        {
            if (ctx.Visual == null) return null;
            Renderer renderer = ctx.Visual.GetComponent<Renderer>();
            if (renderer == null) return null;
            Material[] materials = renderer.sharedMaterials;
            if (materialIndex >= materials.Length) return null;
            return materials[materialIndex];
        }
    }
}
