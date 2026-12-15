using System.Collections.Generic;
using UnityEngine;

namespace BlueShift.Feedback
{
    /// <summary>
    /// Combine les sorties matériau et les écrit dans un MaterialPropertyBlock par index de matériau.
    /// L'asset du matériau n'est jamais modifié, les autres objets ne sont pas affectés.
    /// Même principe que TransformApplier : les sorties contribuent, l'applier écrit une seule fois par frame.
    /// </summary>
    public class MaterialApplier : IApplier
    {
        Renderer _renderer;
        Material[] _materials;   // copie lue une fois : renderer.sharedMaterials alloue un tableau à chaque appel
        string _ownerName;

        // Un bloc par index de matériau : ce sont eux qu'on passe au renderer.
        readonly Dictionary<int, MaterialPropertyBlock> _blocks = new Dictionary<int, MaterialPropertyBlock>();

        // Valeurs de la frame en cours, par (index de matériau, propriété). Vidées à chaque BeginFrame.
        readonly Dictionary<(int index, int property), Color> _colors = new Dictionary<(int, int), Color>();
        readonly Dictionary<(int index, int property), float> _floats = new Dictionary<(int, int), float>();

        // Index qui ont reçu au moins une valeur : ceux à nettoyer dans Restore.
        readonly HashSet<int> _touchedIndices = new HashSet<int>();

        // Index invalides déjà signalés, pour ne pas répéter l'avertissement à chaque frame.
        readonly HashSet<int> _warnedIndices = new HashSet<int>();

        public void Initialize(in FeedbackContext ctx)
        {
            _ownerName = ctx.Root != null ? ctx.Root.name : "?";
            _renderer = ctx.Visual != null ? ctx.Visual.GetComponent<Renderer>() : null;
            _materials = _renderer != null ? _renderer.sharedMaterials : new Material[0];
            if (_renderer == null)
            {
                Debug.LogWarning($"[BlueShift] {_ownerName} : aucun Renderer sur le Visual. Les sorties matériau n'auront aucun effet. " +
                                 "Mettez le MeshRenderer sur l'enfant \"Visual\".", ctx.Root);
            }
        }

        public void BeginFrame()
        {
            // Chaque frame repart des valeurs d'origine du matériau : on oublie les contributions précédentes.
            _colors.Clear();
            _floats.Clear();
        }

        /// <summary>Contribue une couleur à une propriété.</summary>
        public void SetColor(int materialIndex, int propertyId, Color color, BlendMode blend, float weight)
        {
            if (!IsValidIndex(materialIndex)) return;

            var key = (materialIndex, propertyId);

            // Valeur de départ : celle déjà déposée par une autre sortie cette frame, sinon celle du matériau.
            if (!_colors.TryGetValue(key, out Color current))
            {
                current = OriginalColor(materialIndex, propertyId);
            }

            _colors[key] = Blend(current, color, blend, weight);
            _touchedIndices.Add(materialIndex);
        }

        /// <summary>Contribue une valeur numérique à une propriété.</summary>
        public void SetFloat(int materialIndex, int propertyId, float value, BlendMode blend, float weight)
        {
            if (!IsValidIndex(materialIndex)) return;

            var key = (materialIndex, propertyId);
            if (!_floats.TryGetValue(key, out float current))
            {
                current = OriginalFloat(materialIndex, propertyId);
            }

            switch (blend)
            {
                case BlendMode.Multiply:
                    _floats[key] = Mathf.Lerp(current, current * value, weight);
                    break;
                case BlendMode.Add:
                    _floats[key] = current + value * weight;
                    break;
                default:
                    _floats[key] = Mathf.Lerp(current, value, weight);
                    break;
            }
            _touchedIndices.Add(materialIndex);
        }

        public void EndFrame(in FeedbackContext ctx)
        {
            if (_renderer == null) return;

            // On reconstruit chaque bloc à partir de zéro : une propriété qui n'a plus de contribution
            // (sortie désactivée) retrouve d'elle-même la valeur du matériau.
            foreach (int index in _touchedIndices)
            {
                GetBlock(index).Clear();
            }
            foreach (KeyValuePair<(int index, int property), Color> entry in _colors)
            {
                GetBlock(entry.Key.index).SetColor(entry.Key.property, entry.Value);
            }
            foreach (KeyValuePair<(int index, int property), float> entry in _floats)
            {
                GetBlock(entry.Key.index).SetFloat(entry.Key.property, entry.Value);
            }
            foreach (int index in _touchedIndices)
            {
                _renderer.SetPropertyBlock(GetBlock(index), index);
            }
        }

        public void Restore()
        {
            if (_renderer == null) return;

            // Sans bloc, le renderer affiche à nouveau le matériau tel quel.
            foreach (int index in _touchedIndices)
            {
                _renderer.SetPropertyBlock(null, index);
            }
            _touchedIndices.Clear();
            _colors.Clear();
            _floats.Clear();
        }

        // ------------------------------------------------------------------ utilitaires

        static Color Blend(Color current, Color color, BlendMode blend, float weight)
        {
            switch (blend)
            {
                case BlendMode.Multiply:
                    return Color.Lerp(current, current * color, weight);
                case BlendMode.Add:
                    return current + color * weight;
                default:
                    return Color.Lerp(current, color, weight);
            }
        }

        bool IsValidIndex(int materialIndex)
        {
            if (_renderer == null) return false;
            if (materialIndex >= 0 && materialIndex < _materials.Length) return true;

            if (_warnedIndices.Add(materialIndex))
            {
                Debug.LogWarning($"[BlueShift] {_ownerName} : index de matériau {materialIndex} invalide " +
                                 $"(le renderer en a {_materials.Length}). La sortie est ignorée. " +
                                 "Mettez 0 pour un objet à un seul matériau.", _renderer);
            }
            return false;
        }

        Color OriginalColor(int materialIndex, int propertyId)
        {
            // Lecture seule de l'asset : on ne le modifie jamais (pas de renderer.material).
            Material material = _materials[materialIndex];
            return material != null && material.HasProperty(propertyId) ? material.GetColor(propertyId) : Color.black;
        }

        float OriginalFloat(int materialIndex, int propertyId)
        {
            Material material = _materials[materialIndex];
            return material != null && material.HasProperty(propertyId) ? material.GetFloat(propertyId) : 0f;
        }

        MaterialPropertyBlock GetBlock(int index)
        {
            if (!_blocks.TryGetValue(index, out MaterialPropertyBlock block))
            {
                block = new MaterialPropertyBlock();
                _blocks.Add(index, block);
            }
            return block;
        }
    }
}
