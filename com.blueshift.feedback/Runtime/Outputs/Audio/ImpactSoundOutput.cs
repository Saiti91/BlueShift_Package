using System;
using UnityEngine;

namespace BlueShift.Feedback
{
    /// <summary>
    /// Joue un son quand le signal dépasse un seuil (ex. signal ImpactSource).
    /// Volume selon la force du choc, pitch légèrement aléatoire, temps minimum entre deux sons.
    /// Le son ne modifie pas le Visual : pas besoin d'applier.
    /// </summary>
    [Serializable]
    public class ImpactSoundOutput : FeedbackOutput, ITriggerable
    {
        [Tooltip("Un clip est choisi au hasard à chaque son.")]
        public AudioClip[] clips;
        [Tooltip("Valeur du signal en dessous de laquelle aucun son n'est joué (ex. Δv en m/s).")]
        public float minImpact = 2f;
        [Tooltip("Valeur du signal qui donne le volume maximum.")]
        public float maxImpact = 15f;
        [Range(0f, 1f)] public float volume = 1f;
        [Tooltip("Variation aléatoire du pitch (0.1 = entre 0.9 et 1.1).")]
        [Range(0f, 0.5f)] public float pitchVariation = 0.1f;
        [Tooltip("Temps minimum entre deux sons (secondes).")]
        public float cooldown = 0.1f;

        AudioSource _audio;
        float _lastPlayTime = -1000f;

        public override void Initialize(in FeedbackContext ctx)
        {
            // On utilise l'AudioSource de la racine, ou on en ajoute une.
            _audio = ctx.Root.GetComponent<AudioSource>();
            if (_audio == null)
            {
                _audio = ctx.Root.gameObject.AddComponent<AudioSource>();
                _audio.playOnAwake = false;
                _audio.spatialBlend = 1f; // son en 3D
            }

            if (clips == null || clips.Length == 0)
            {
                Debug.LogWarning(
                    $"[BlueShift] {ctx.Root.name} : la sortie \"{name}\" (ImpactSoundOutput) n'a aucun clip. " +
                    "Aucun son ne sera joué. Ajoutez au moins un AudioClip dans la liste clips.",
                    ctx.Root);
            }
        }

        public override void Apply(float value, Vector3 direction, in FeedbackContext ctx, FeedbackAppliers appliers)
        {
            if (value < minImpact) return;
            // Plus le choc est fort, plus le son est fort (1 à partir de maxImpact).
            Play(Mathf.Clamp01(value / maxImpact));
        }

        public void Trigger(float intensity)
        {
            Play(Mathf.Clamp01(intensity));
        }

        void Play(float force)
        {
            if (_audio == null) return;
            if (clips == null || clips.Length == 0) return;
            // Le choc reste visible plusieurs frames : sans cooldown, le son serait joué plusieurs fois.
            if (Time.time - _lastPlayTime < cooldown) return;

            AudioClip clip = clips[UnityEngine.Random.Range(0, clips.Length)];
            if (clip == null) return;

            _lastPlayTime = Time.time;
            _audio.pitch = 1f + UnityEngine.Random.Range(-pitchVariation, pitchVariation);
            _audio.PlayOneShot(clip, volume * weight * force);
        }

        public override void Reset()
        {
            _lastPlayTime = -1000f;
        }
    }
}
