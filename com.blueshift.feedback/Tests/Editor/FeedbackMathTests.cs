using NUnit.Framework;
using UnityEngine;

namespace BlueShift.Feedback.Editor.Tests
{
    public class FeedbackMathTests
    {
        [Test]
        public void AxisScale_PreserveVolume_KeepsProductAtOne()
        {
            Vector3 scale = FeedbackMath.AxisScale(AxisMode.Z, 2f, true);

            Assert.AreEqual(2f, scale.z, 0.0001f);
            Assert.AreEqual(1f, scale.x * scale.y * scale.z, 0.0001f);
        }

        [Test]
        public void WeightScale_ZeroWeight_ReturnsNeutral()
        {
            Vector3 scale = FeedbackMath.WeightScale(new Vector3(0.5f, 0.5f, 2f), 0f);

            Assert.AreEqual(Vector3.one, scale);
        }
    }
}
