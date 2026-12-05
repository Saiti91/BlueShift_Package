using UnityEngine;

namespace BlueShift.Feedback.Samples
{
    /// <summary>
    /// Scène de démo : lance une balle à intervalle régulier, dans une direction au hasard.
    /// Aucun code BlueShift ici : tout le feedback est réglé sur le prefab, dans l'Inspector.
    /// </summary>
    public class BallsDemoSpawner : MonoBehaviour
    {
        public GameObject ballPrefab;
        [Tooltip("Temps entre deux balles (secondes).")]
        public float interval = 0.6f;
        [Tooltip("Vitesse de lancement (m/s).")]
        public float launchSpeed = 7f;
        [Tooltip("Durée de vie d'une balle (secondes).")]
        public float lifetime = 6f;

        float _timer;

        void Update()
        {
            if (ballPrefab == null) return;

            _timer += Time.deltaTime;
            if (_timer < interval) return;
            _timer = 0f;

            GameObject ball = Instantiate(ballPrefab, transform.position, Quaternion.identity);

            // Vers le haut, un peu sur les côtés.
            Vector3 direction = new Vector3(Random.Range(-1f, 1f), 1.5f, Random.Range(-1f, 1f)).normalized;
            if (ball.TryGetComponent<Rigidbody>(out var rb))
            {
                // Vitesse donnée directement : pas de faux choc au lancement.
                rb.linearVelocity = direction * launchSpeed;
            }

            Destroy(ball, lifetime);
        }
    }
}
