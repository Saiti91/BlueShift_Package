using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace BlueShift.Feedback
{
    /// <summary>
    /// Composant principal : calcule les signaux, évalue les sorties, fait écrire les appliers.
    /// À placer sur la racine de l'objet ; "visual" pointe sur l'enfant qui porte le mesh.
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("BlueShift/Feedback Controller")]
    public class FeedbackController : MonoBehaviour
    {
        [Tooltip("Enfant déformé et coloré. Si vide, cherche un enfant nommé \"Visual\".")]
        [SerializeField] Transform visual;

        [SerializeField] List<Signal> signals = new List<Signal>();
        [SerializeReference, SubclassSelector] List<FeedbackOutput> outputs = new List<FeedbackOutput>();

        [Tooltip("Appelé à chaque Trigger, avec le nom de la sortie et l'intensité.")]
        public UnityEvent<string, float> onTriggered = new UnityEvent<string, float>();

        readonly FeedbackAppliers _appliers = new FeedbackAppliers();
        readonly Dictionary<string, Signal> _signalsByName = new Dictionary<string, Signal>();
        Rigidbody _body;

        /// <summary>Met le feedback en pause : plus aucune mise à jour, l'objet garde son état courant.</summary>
        public bool Paused { get; set; }

        public IReadOnlyList<Signal> Signals => signals;
        public IReadOnlyList<FeedbackOutput> Outputs => outputs;

        void Awake()
        {
            //Récupère l'enfant "Visual" ou la racine si absent, et le Rigidbody s'il existe.
            ResolveVisual();
            _body = GetComponent<Rigidbody>();

            // Index des signaux par nom : les sorties retrouvent leur signal sans parcourir la liste à chaque frame.
            _signalsByName.Clear();
            foreach (Signal signal in signals)
            {
                if (signal == null)
                {
                    continue;
                }
                if (_signalsByName.ContainsKey(signal.name))
                {
                    Debug.LogWarning($"[BlueShift] {name} : deux signaux s'appellent \"{signal.name}\". Seul le premier sera lu.", this);
                    continue;
                }
                _signalsByName.Add(signal.name, signal);
            }

            WarnMissingSignals();

            // Les appliers sont les seuls à modifier le Visual : ils combinent les effets des sorties,
            // les écrivent une fois par frame et savent restaurer l'état d'origine.
            // On ne crée que ceux dont une sortie a besoin (pas de MaterialApplier sans sortie matériau).
            CreateAppliers();

            // Tout le monde est initialisé avec le même contexte.
            FeedbackContext ctx = BuildContext(Time.deltaTime);
            _appliers.Transform?.Initialize(ctx);
            _appliers.Material?.Initialize(ctx);
            foreach (Signal signal in signals)
            {
                signal?.Initialize(ctx);
            }
            foreach (FeedbackOutput output in outputs)
            {
                output?.Initialize(ctx);
            }
        }

        /// <summary>
        /// Trouve l'enfant à déformer : le champ "visual", sinon un enfant direct nommé "Visual",
        /// sinon la racine (avec un avertissement, car le collider serait déformé aussi).
        /// </summary>
        void ResolveVisual()
        {
            if (visual == null)
            {
                visual = transform.Find("Visual");
            }
            if (visual == null)
            {
                Debug.LogWarning($"[BlueShift] {name} : aucun enfant \"Visual\" trouvé. Le feedback s'applique à la racine.", this);
                visual = transform;
            }
            if (visual == transform)
            {
                Debug.LogWarning($"[BlueShift] {name} : Visual est la racine. Le collider sera déformé avec le mesh. " +
                                 "Mettez le mesh dans un enfant \"Visual\".", this);
            }
        }

        /// <summary>Crée seulement les appliers dont une sortie a besoin (pas de MaterialApplier sans sortie matériau).</summary>
        void CreateAppliers()
        {
            foreach (FeedbackOutput output in outputs)
            {
                if (output is TransformOutput && _appliers.Transform == null)
                {
                    _appliers.Transform = new TransformApplier();
                }
                else if (output is MaterialOutput && _appliers.Material == null)
                {
                    _appliers.Material = new MaterialApplier();
                }
            }
        }

        FeedbackContext BuildContext(float deltaTime)
        {
            return new FeedbackContext(Time.time, Time.unscaledTime, deltaTime, transform, visual, _body);
        }

        void FixedUpdate()
        {
            // Pas de test de Paused ici : les sources continuent de mesurer pour ne pas voir un faux choc à la reprise.
            FeedbackContext ctx = BuildContext(Time.fixedDeltaTime);
            foreach (Signal signal in signals)
            {
                if(signal==null) continue;
                if (signal.source==null)continue;
                if (!signal.source.UsesPhysicsStep) continue;
                signal.source.Sample(ctx);
            }
        }

        void LateUpdate()
        {
            if (Paused) return;
            //Si une sortie lit un signal qui n'existe pas, elle reçoit 0 : elle ne fait rien, mais ça ne plante pas.
            FeedbackContext ctx = BuildContext(Time.deltaTime);
            foreach (Signal signal in signals)
            {
                if (signal==null) continue;
                signal.Evaluate(ctx);
            }
            _appliers.BeginFrame();
            foreach (FeedbackOutput output in outputs)
            {
                if (output==null) continue;
                if (!output.enabled) continue;
                var value = 0f;
                var direction = Vector3.zero;

                if (!string.IsNullOrEmpty(output.signal) && _signalsByName.TryGetValue(output.signal, out Signal source))
                {
                    value = source.Value;
                    direction = source.Direction;
                }
                output.Apply(value,direction,ctx, _appliers);
            }
            _appliers.EndFrame(ctx);
        }

        void OnDisable()
        {
            _appliers.Restore();
        }

        // ------------------------------------------------------------------ API publique (phase 4)

        /// <summary>Déclenche une sortie ITriggerable par son nom (ex. Squash, son d'impact).</summary>
        public void Trigger(string outputName, float intensity = 1f)
        {
            FeedbackOutput output = FindOutput(outputName, nameof(Trigger));
            if (output == null) return;

            if (!(output is ITriggerable triggerable))
            {
                Debug.LogError($"[BlueShift] {name} : Trigger(\"{outputName}\") impossible, la sortie {output.GetType().Name} " +
                               "ne se déclenche pas (elle suit seulement son signal). Rien n'est fait. " +
                               "Déclenchez une sortie comme SquashOutput ou ImpactSoundOutput.", this);
                return;
            }

            triggerable.Trigger(intensity);
            onTriggered.Invoke(outputName, intensity);
        }

        /// <summary>Change le poids d'une sortie (0 = sans effet, 1 = plein effet).</summary>
        public void SetWeight(string outputName, float weight)
        {
            FeedbackOutput output = FindOutput(outputName, nameof(SetWeight));
            if (output == null) return;
            output.weight = Mathf.Clamp01(weight);
        }

        /// <summary>Active ou désactive une sortie.</summary>
        public void SetOutputEnabled(string outputName, bool enabled)
        {
            FeedbackOutput output = FindOutput(outputName, nameof(SetOutputEnabled));
            if (output == null) return;
            output.enabled = enabled;
        }

        /// <summary>Fixe la valeur d'un signal dont la source est ManualSource (vie, stress, charge…).</summary>
        public void SetSignalValue(string signalName, float value)
        {
            Signal signal = FindSignal(signalName, nameof(SetSignalValue));
            if (signal == null) return;

            if (!(signal.source is ManualSource manual))
            {
                string sourceType = signal.source != null ? signal.source.GetType().Name : "aucune";
                Debug.LogError($"[BlueShift] {name} : SetSignalValue(\"{signalName}\") impossible, la source du signal est {sourceType}. " +
                               "La valeur est ignorée. Choisissez \"Manual Source\" comme source de ce signal.", this);
                return;
            }
            manual.SetValue(value);
        }

        /// <summary>Lit la valeur courante d'un signal (après mappings), 0 s'il n'existe pas.</summary>
        public float GetSignalValue(string signalName)
        {
            Signal signal = FindSignal(signalName, nameof(GetSignalValue));
            return signal != null ? signal.Value : 0f;
        }

        /// <summary>Remet signaux et sorties à zéro et rend à l'objet sa forme et ses matériaux d'origine.</summary>
        public void ResetAll()
        {
            foreach (Signal signal in signals)
            {
                signal?.Reset();
            }
            foreach (FeedbackOutput output in outputs)
            {
                output?.Reset();
            }
            _appliers.Restore();
        }

        // ------------------------------------------------------------------ recherche par nom

        FeedbackOutput FindOutput(string outputName, string caller)
        {
            foreach (FeedbackOutput output in outputs)
            {
                if (output != null && output.name == outputName) return output;
            }
            Debug.LogError($"[BlueShift] {name} : {caller}(\"{outputName}\") : aucune sortie ne porte ce nom. Rien n'est fait. " +
                           $"Sorties disponibles : {ListNames(outputs)}.", this);
            return null;
        }

        Signal FindSignal(string signalName, string caller)
        {
            // Index construit dans Awake ; avant Awake (ou en éditeur), on parcourt la liste.
            if (signalName != null && _signalsByName.TryGetValue(signalName, out Signal found)) return found;
            foreach (Signal signal in signals)
            {
                if (signal != null && signal.name == signalName) return signal;
            }
            Debug.LogError($"[BlueShift] {name} : {caller}(\"{signalName}\") : aucun signal ne porte ce nom. Rien n'est fait. " +
                           $"Signaux disponibles : {ListNames(signals)}.", this);
            return null;
        }

        static string ListNames(List<FeedbackOutput> list)
        {
            var names = new List<string>();
            foreach (FeedbackOutput output in list)
            {
                if (output != null) names.Add($"\"{output.name}\"");
            }
            return names.Count > 0 ? string.Join(", ", names) : "aucune";
        }

        static string ListNames(List<Signal> list)
        {
            var names = new List<string>();
            foreach (Signal signal in list)
            {
                if (signal != null) names.Add($"\"{signal.name}\"");
            }
            return names.Count > 0 ? string.Join(", ", names) : "aucun";
        }

        /// <summary>
        /// Signale au lancement les sorties qui lisent un signal inexistant (faute de frappe la plus fréquente).
        /// Fait au lancement plutôt que dans OnValidate, qui préviendrait à chaque lettre tapée dans l'Inspector.
        /// </summary>
        void WarnMissingSignals()
        {
            foreach (FeedbackOutput output in outputs)
            {
                if (output == null || string.IsNullOrEmpty(output.signal)) continue;
                if (!_signalsByName.ContainsKey(output.signal))
                {
                    Debug.LogWarning($"[BlueShift] {name} : la sortie \"{output.name}\" lit le signal \"{output.signal}\", qui n'existe pas. " +
                                     $"Elle recevra 0 et n'aura aucun effet. Signaux disponibles : {ListNames(signals)}.", this);
                }
            }
        }
    }
}
