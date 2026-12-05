using System;
using UnityEngine;

namespace BlueShift.Feedback
{
    /// <summary>
    /// Vitesse calculée à partir du déplacement de la racine, moyennée sur N frames. Pour les objets sans Rigidbody.
    /// </summary>
    [Serializable]
    public class FrameDeltaSource : ISignalSource
    {
        [Tooltip("Nombre de frames pour la moyenne. Plus grand = plus lisse, mais réagit plus lentement.")]
        [Min(1)] public int sampleCount = 5;

        public float Value { get; private set; }
        public Vector3 Direction { get; private set; }
        public bool UsesPhysicsStep => false;

        // Buffers circulaires : déplacement et durée de chaque frame.
        Vector3[] _displacements;
        float[] _deltaTimes;
        int _index;     // case où écrire la prochaine valeur
        int _filled;    // nombre de cases remplies (< taille du tableau au début)

        Vector3 _lastPosition;
        bool _hasPosition;

        public void Initialize(in FeedbackContext ctx)
        {
            _displacements = new Vector3[sampleCount];
            _deltaTimes = new float[sampleCount];
            Reset();
        }

        public void Sample(in FeedbackContext ctx)
        {
            if (_displacements == null) return;

            Vector3 position = ctx.Root.position;

            // Première mesure : pas encore de déplacement.
            if (!_hasPosition)
            {
                _lastPosition = position;
                _hasPosition = true;
                return;
            }

            // 1. Enregistrer le déplacement de cette frame (on ignore les frames de durée 0 : pause).
            if (ctx.DeltaTime > 0f)
            {
                _displacements[_index] = position - _lastPosition;
                _deltaTimes[_index] = ctx.DeltaTime;

                _index = (_index + 1) % _displacements.Length;  // on boucle sur le tableau
                _filled = Mathf.Min(_filled + 1, _displacements.Length);
            }
            _lastPosition = position;

            // 2. Moyenne sur les frames enregistrées.
            Vector3 totalDisplacement = Vector3.zero;
            float totalTime = 0f;
            for (int i = 0; i < _filled; i++)
            {
                totalDisplacement += _displacements[i];
                totalTime += _deltaTimes[i];
            }
            if (totalTime <= 0f) return;

            Vector3 velocity = totalDisplacement / totalTime;
            Value = velocity.magnitude;
            // Vitesse quasi nulle => on garde la dernière direction connue.
            if (velocity.sqrMagnitude > 0.0001f)
            {
                Direction = velocity.normalized;
            }
        }

        public void Reset()
        {
            Value = 0f;
            Direction = Vector3.zero;
            _index = 0;
            _filled = 0;
            _hasPosition = false;
        }
    }
}
