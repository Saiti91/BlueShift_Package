using NUnit.Framework;

namespace BlueShift.Feedback.Editor.Tests
{
    public class MappingTests
    {
        [Test]
        public void Normalize_MapsMinToZeroAndMaxToOne()
        {
            var mapping = new NormalizeMapping { min = 0f, max = 20f, clamp = true };

            Assert.AreEqual(0f, mapping.Map(0f, 0.02f), 0.0001f);
            Assert.AreEqual(0.5f, mapping.Map(10f, 0.02f), 0.0001f);
            Assert.AreEqual(1f, mapping.Map(20f, 0.02f), 0.0001f);
            // clamp : au-delà de max on reste à 1.
            Assert.AreEqual(1f, mapping.Map(40f, 0.02f), 0.0001f);

            // Sans clamp : 40 sur une plage 0-20 donne 2.
            mapping.clamp = false;
            Assert.AreEqual(2f, mapping.Map(40f, 0.02f), 0.0001f);
        }

        [Test]
        public void Normalize_HandlesMinEqualsMax()
        {
            var mapping = new NormalizeMapping { min = 5f, max = 5f };

            // Plage nulle : 0, sans division par zéro (ni NaN ni infini).
            float result = mapping.Map(7f, 0.02f);
            Assert.AreEqual(0f, result);
            Assert.IsFalse(float.IsNaN(result) || float.IsInfinity(result));
        }

        [Test]
        public void Threshold_ReturnsZeroBelowThreshold()
        {
            var mapping = new ThresholdMapping { threshold = 1f, subtract = true };

            // Le petit Δv de la gravité (0,2 m/s par pas) est ignoré, un vrai choc passe.
            Assert.AreEqual(0f, mapping.Map(0.2f, 0.02f));
            Assert.AreEqual(9f, mapping.Map(10f, 0.02f), 0.0001f);
        }
    }
}
