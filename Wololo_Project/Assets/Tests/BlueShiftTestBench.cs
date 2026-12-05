using System.Collections;
using System.Collections.Generic;
using BlueShift.Feedback;
using UnityEngine;

/// <summary>
/// Banc de test du package : lance chaque cas l'un après l'autre, mesure le résultat
/// et affiche OK / ÉCHEC à l'écran et dans la console. Lancer la scène BlueShift_TestScene en Play.
/// </summary>
public class BlueShiftTestBench : MonoBehaviour
{
    [Tooltip("Balle avec Rigidbody (BallFeedback).")]
    public GameObject ballPrefab;
    [Tooltip("Cube sans Rigidbody (NoRigidbodyCube).")]
    public GameObject cubePrefab;

    readonly List<string> _results = new List<string>();
    int _passed;
    int _failed;
    int _errors;
    string _current = "";

    // Mesures de la phase en cours (remplies par Watch).
    float _minZ;
    float _maxZ;
    bool _soundPlayed;
    bool _orientedOk;

    void OnEnable()
    {
        // On compte toutes les erreurs de la console pendant les tests.
        Application.logMessageReceived += OnLog;
    }

    void OnDisable()
    {
        Application.logMessageReceived -= OnLog;
        Time.timeScale = 1f;
    }

    void OnLog(string message, string stackTrace, LogType type)
    {
        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
        {
            _errors++;
        }
    }

    IEnumerator Start()
    {
        yield return TestBall();
        yield return TestCube();

        Check("Aucune erreur dans la console", _errors == 0, _errors + " erreur(s)");
        _results.Add("NON TESTÉ  Couleur / émission (sorties matériau pas encore faites)");

        _current = "terminé : " + _passed + " OK, " + _failed + " échec(s)";
        Debug.Log("[BlueShift Test] Terminé : " + _passed + " OK, " + _failed + " échec(s).");
    }

    // ------------------------------------------------------------------ Balle avec Rigidbody

    IEnumerator TestBall()
    {
        _current = "balle avec Rigidbody";
        GameObject ball = Instantiate(ballPrefab, new Vector3(-3f, 4f, 0f), Quaternion.identity);
        Rigidbody rb = ball.GetComponent<Rigidbody>();
        Transform visual = ball.transform.Find("Visual");
        AudioSource audio = ball.GetComponent<AudioSource>();
        Vector3 baseScale = visual.localScale;
        Quaternion baseRotation = visual.localRotation;

        // Vitesse donnée tout de suite, comme dans BallSpawnScript.
        rb.linearVelocity = new Vector3(4f, 3f, 0f);

        // 1. Les premiers instants : la balle vole, aucun choc ne doit être vu.
        yield return Watch(visual, audio, rb, null, Vector3.zero, 0.15f, baseScale.z);
        Check("Balle : pas de faux choc au lancement", _minZ > 0.97f && !_soundPlayed,
              "z min = " + _minZ.ToString("0.00"));

        // 2. Vol puis atterrissage.
        yield return Watch(visual, audio, rb, null, Vector3.zero, 2.5f, baseScale.z);
        Check("Balle : étirement en vol (Stretch)", _maxZ > 1.1f, "z max = " + _maxZ.ToString("0.00"));
        Check("Balle : orientée dans le sens du mouvement (axe Velocity)", _orientedOk);
        Check("Balle : écrasement au choc (ImpactSource + Squash)", _minZ < 0.85f, "z min = " + _minZ.ToString("0.00"));
        Check("Balle : son au choc", _soundPlayed);

        // 3. Désactiver le composant rend au Visual sa forme d'origine.
        ball.GetComponent<FeedbackController>().enabled = false;
        bool restored = visual.localScale == baseScale && Quaternion.Angle(visual.localRotation, baseRotation) < 0.1f;
        Check("Balle : forme d'origine rendue à la désactivation", restored);

        Destroy(ball);
        yield return null;
    }

    // ------------------------------------------------------------------ Cube sans Rigidbody

    IEnumerator TestCube()
    {
        _current = "cube sans Rigidbody";
        GameObject cube = Instantiate(cubePrefab, new Vector3(-3f, 2.5f, 3f), Quaternion.identity);
        Transform visual = cube.transform.Find("Visual");
        AudioSource audio = cube.GetComponent<AudioSource>();
        Vector3 baseScale = visual.localScale;

        // 1. Avance à 6 m/s : FrameDeltaSource doit l'étirer.
        yield return Watch(visual, audio, null, cube.transform, Vector3.right * 6f, 1f, baseScale.z);
        Check("Cube : étirement sans Rigidbody (FrameDeltaSource)", _maxZ > 1.1f, "z max = " + _maxZ.ToString("0.00"));

        // 2. Demi-tour brutal : ImpactSource (sans physique) doit voir un choc.
        yield return Watch(visual, audio, null, cube.transform, Vector3.left * 6f, 0.6f, baseScale.z);
        Check("Cube : écrasement au demi-tour (ImpactSource sans physique)", _minZ < 0.85f, "z min = " + _minZ.ToString("0.00"));
        Check("Cube : son au choc", _soundPlayed);

        // 3. Pause (timeScale = 0) puis reprise : aucun faux choc.
        Time.timeScale = 0f;
        yield return new WaitForSecondsRealtime(0.3f);
        Time.timeScale = 1f;
        yield return Watch(visual, audio, null, cube.transform, Vector3.left * 6f, 0.5f, baseScale.z);
        Check("Cube : pas de faux choc après une pause", _minZ > 0.9f, "z min = " + _minZ.ToString("0.00"));

        // 4. Le cube a aussi une sortie qui lit un signal inexistant : elle ne doit rien casser
        //    (vérifié par le test « Aucune erreur dans la console »).

        cube.GetComponent<FeedbackController>().enabled = false;
        Check("Cube : forme d'origine rendue à la désactivation", visual.localScale == baseScale);

        Destroy(cube);
        yield return null;
    }

    // ------------------------------------------------------------------ Outils

    /// <summary>
    /// Pendant "duration" secondes : déplace "mover" à la vitesse donnée (si non null),
    /// puis mesure l'échelle Z du Visual, le son et l'orientation, après l'écriture du package.
    /// </summary>
    IEnumerator Watch(Transform visual, AudioSource audio, Rigidbody rb, Transform mover, Vector3 velocity,
                      float duration, float baseZ)
    {
        _minZ = 999f;
        _maxZ = 0f;
        _soundPlayed = false;
        _orientedOk = false;

        float time = 0f;
        while (time < duration)
        {
            if (mover != null)
            {
                mover.position += velocity * Time.deltaTime;
            }

            // Fin de frame : le package a écrit le Visual (LateUpdate).
            yield return new WaitForEndOfFrame();
            time += Time.deltaTime;

            float z = visual.localScale.z / baseZ;
            _minZ = Mathf.Min(_minZ, z);
            _maxZ = Mathf.Max(_maxZ, z);

            if (audio != null && audio.isPlaying)
            {
                _soundPlayed = true;
            }

            // Orientation : en vol rapide, le Z du Visual doit suivre la vitesse.
            if (rb != null && rb.linearVelocity.magnitude > 2f)
            {
                if (Vector3.Dot(visual.forward, rb.linearVelocity.normalized) > 0.95f)
                {
                    _orientedOk = true;
                }
            }
        }
    }

    void Check(string testName, bool ok, string detail = "")
    {
        string line = (ok ? "OK      " : "ÉCHEC   ") + testName;
        if (detail != "")
        {
            line += "  (" + detail + ")";
        }
        _results.Add(line);

        if (ok)
        {
            _passed++;
            Debug.Log("[BlueShift Test] " + line);
        }
        else
        {
            _failed++;
            // Warning et pas Error : sinon le test « Aucune erreur » échouerait aussi.
            Debug.LogWarning("[BlueShift Test] " + line);
        }
    }

    void OnGUI()
    {
        GUILayout.BeginArea(new Rect(10, 10, 700, 600));
        GUILayout.Label("BlueShift — test du package : " + _current);
        foreach (string line in _results)
        {
            if (line.StartsWith("OK")) GUI.color = Color.green;
            else if (line.StartsWith("ÉCHEC")) GUI.color = Color.red;
            else GUI.color = Color.yellow;
            GUILayout.Label(line);
        }
        GUI.color = Color.white;
        GUILayout.EndArea();
    }
}
