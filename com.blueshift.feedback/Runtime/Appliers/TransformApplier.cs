using UnityEngine;

namespace BlueShift.Feedback
{
    /// <summary>
    /// Combine les contributions des TransformOutput et écrit localScale / localPosition du Visual.
    /// Scales multipliés, offsets additionnés.
    /// </summary>
    public class TransformApplier : IApplier
    {
        Transform _visual;
        Vector3 _baseScale;
        Vector3 _basePosition;
        Quaternion _baseRotation;

        Vector3 _scale = Vector3.one;
        Vector3 _offset;

        // Axe Velocity : direction (monde) vers laquelle on oriente le Visual.
        // Elle est gardée d'une frame à l'autre : à l'arrêt, l'objet garde sa dernière orientation.
        Vector3 _direction;
        float _directionStrength;

        public void Initialize(in FeedbackContext ctx)
        {
            if (ctx.Visual==null)
            {
                return;
            }
            _visual = ctx.Visual;
            _basePosition = ctx.Visual.localPosition;
            _baseRotation = ctx.Visual.localRotation;
            _baseScale = ctx.Visual.localScale;
        }

        public void BeginFrame()
        {
            _scale = Vector3.one;
            _offset = Vector3.zero;
            // -1 : la première direction reçue dans la frame est toujours acceptée.
            _directionStrength = -1f;
        }

        /// <summary>Multiplie l'échelle (axes locaux du Visual).</summary>
        public void AddScale(Vector3 multiplier)
        {
            _scale = Vector3.Scale(_scale, multiplier);
        }

        /// <summary>
        /// Axe Velocity : propose une direction (espace monde) pour orienter le Visual.
        /// Un transform ne sait pas étirer en biais : on tourne le Visual pour que son Z suive la direction,
        /// puis les sorties étirent sur Z. Une seule orientation est possible : la plus forte déformation gagne.
        /// </summary>
        public void SetDirection(Vector3 direction, float strength)
        {
            if (direction == Vector3.zero) return;
            if (strength < _directionStrength) return;
            _direction = direction;
            _directionStrength = strength;
        }

        /// <summary>Ajoute un décalage de position (tremblement).</summary>
        public void AddOffset(Vector3 offset)
        {
            _offset += offset;
        }

        public void EndFrame(in FeedbackContext ctx)
        {
            if (_visual == null)
            {
                return;
            }
            _visual.localScale = Vector3.Scale(_baseScale, _scale);
            _visual.localPosition = _basePosition + _offset;

            if (_direction == Vector3.zero)
            {
                _visual.localRotation = _baseRotation;
            }
            else
            {
                // Le Z du Visual pointe vers la direction : l'étirement sur Z suit le mouvement.
                _visual.rotation = Quaternion.LookRotation(_direction);
            }
        }

        public void Restore()
        {
            _direction = Vector3.zero;
            if (_visual == null)
            {
                return;
            }
            _visual.localPosition = _basePosition;
            _visual.localRotation = _baseRotation;
            _visual.localScale = _baseScale;
        }
    }
}
