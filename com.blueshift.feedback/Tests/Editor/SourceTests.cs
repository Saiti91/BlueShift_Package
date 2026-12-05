using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace BlueShift.Feedback.Editor.Tests
{
    /// <summary>
    /// Tests des sources sans physique : on déplace un objet à la main et on appelle Sample nous-mêmes.
    /// </summary>
    public class SourceTests
    {
        GameObject _go;

        [SetUp]
        public void SetUp()
        {
            _go = new GameObject("Test");
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_go);
        }

        // Contexte avec la racine de test, sans Rigidbody.
        FeedbackContext Ctx(float deltaTime)
        {
            return new FeedbackContext(0f, 0f, deltaTime, _go.transform, _go.transform, null);
        }

        // Place l'objet à la position donnée puis appelle Sample.
        void MoveAndSample(ISignalSource source, Vector3 position, float deltaTime = 0.1f)
        {
            _go.transform.position = position;
            source.Sample(Ctx(deltaTime));
        }

        // ---------------------------------------------------------------- FrameDeltaSource

        [Test]
        public void FrameDelta_AveragesOverSampleCount()
        {
            var source = new FrameDeltaSource { sampleCount = 2 };
            source.Initialize(Ctx(0.1f));

            MoveAndSample(source, new Vector3(0, 0, 0));
            MoveAndSample(source, new Vector3(1, 0, 0)); // 1 m en 0,1 s = 10 m/s
            MoveAndSample(source, new Vector3(3, 0, 0)); // 2 m en 0,1 s = 20 m/s

            // Moyenne sur 2 frames : 3 m en 0,2 s = 15 m/s.
            Assert.AreEqual(15f, source.Value, 0.001f);
            Assert.Less(Vector3.Distance(Vector3.right, source.Direction), 0.001f);
        }

        [Test]
        public void FrameDelta_IgnoresZeroDeltaTime()
        {
            var source = new FrameDeltaSource { sampleCount = 5 };
            source.Initialize(Ctx(0.1f));

            MoveAndSample(source, new Vector3(0, 0, 0));
            MoveAndSample(source, new Vector3(1, 0, 0));
            MoveAndSample(source, new Vector3(1, 0, 0), 0f); // jeu en pause : ignoré

            Assert.AreEqual(10f, source.Value, 0.001f);
        }

        // ---------------------------------------------------------------- ImpactSource

        [Test]
        public void Impact_NoImpactOnFirstSample()
        {
            var source = new ImpactSource { usePhysics = false };
            source.Initialize(Ctx(0.1f));

            // L'objet est déjà en mouvement à 10 m/s : ce n'est pas un choc.
            MoveAndSample(source, new Vector3(0, 0, 0));
            MoveAndSample(source, new Vector3(1, 0, 0));
            MoveAndSample(source, new Vector3(2, 0, 0));

            Assert.AreEqual(0f, source.Value, 0.001f);
        }

        [Test]
        public void Impact_DetectsBounce()
        {
            var source = new ImpactSource { usePhysics = false };
            source.Initialize(Ctx(0.1f));

            // Chute à 10 m/s puis rebond parfait à 10 m/s vers le haut.
            MoveAndSample(source, new Vector3(0, 0, 0));
            MoveAndSample(source, new Vector3(0, -1, 0));
            MoveAndSample(source, new Vector3(0, 0, 0));

            // Δv = (+10) - (-10) = 20 m/s, vers le haut.
            Assert.AreEqual(20f, source.Value, 0.001f);
            Assert.Less(Vector3.Distance(Vector3.up, source.Direction), 0.001f);
        }

        [Test]
        public void Impact_Reset_NoFakeShock()
        {
            var source = new ImpactSource { usePhysics = false };
            source.Initialize(Ctx(0.1f));

            MoveAndSample(source, new Vector3(0, 0, 0));
            MoveAndSample(source, new Vector3(1, 0, 0));
            source.Reset();

            // Après le Reset, l'objet est téléporté loin puis repart à 10 m/s.
            MoveAndSample(source, new Vector3(100, 0, 0));
            MoveAndSample(source, new Vector3(101, 0, 0));
            MoveAndSample(source, new Vector3(102, 0, 0));

            Assert.AreEqual(0f, source.Value, 0.001f);
        }

        [Test]
        public void Impact_WithoutRigidbody_WarnsAndStaysAtZero()
        {
            var source = new ImpactSource { usePhysics = true };
            LogAssert.Expect(LogType.Warning, new Regex("ImpactSource"));
            source.Initialize(Ctx(0.02f));

            source.Sample(Ctx(0.02f));

            Assert.AreEqual(0f, source.Value);
        }

        // ---------------------------------------------------------------- RigidbodyVelocitySource

        [Test]
        public void RigidbodyVelocity_WithoutRigidbody_WarnsAndStaysAtZero()
        {
            var source = new RigidbodyVelocitySource();
            LogAssert.Expect(LogType.Warning, new Regex("RigidbodyVelocitySource"));
            source.Initialize(Ctx(0.02f));

            source.Sample(Ctx(0.02f));

            Assert.AreEqual(0f, source.Value);
        }
    }
}
