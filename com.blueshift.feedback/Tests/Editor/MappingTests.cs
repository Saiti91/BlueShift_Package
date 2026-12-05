using NUnit.Framework;

namespace BlueShift.Feedback.Editor.Tests
{
    public class MappingTests
    {
        [Test]
        public void Normalize_MapsMinToZeroAndMaxToOne()
        {
            Assert.Ignore("TODO [T6]");
        }

        [Test]
        public void Normalize_HandlesMinEqualsMax()
        {
            Assert.Ignore("TODO [T6]");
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
