using System.Collections;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace BlueShift.Feedback.Tests
{
    public class FeedbackControllerTests
    {
        [UnityTest]
        public IEnumerator Stretch_FollowsRigidbodySpeed()
        {
            Assert.Ignore("Couvert par la scène de test Assets/Tests/BlueShift_TestScene (balle physique réelle).");
            yield return null;
        }

        [UnityTest]
        public IEnumerator Disable_RestoresOriginalState()
        {
            Assert.Ignore("Couvert par la scène de test Assets/Tests/BlueShift_TestScene.");
            yield return null;
        }

        [UnityTest]
        public IEnumerator Trigger_UnknownName_LogsError()
        {
            // Racine + enfant Visual, pour éviter l'avertissement "aucun Visual".
            var root = new GameObject("TestBall");
            new GameObject("Visual").transform.SetParent(root.transform, false);
            var controller = root.AddComponent<FeedbackController>();
            yield return null;

            // Un nom inconnu ne doit pas planter : il produit une erreur claire dans la console.
            LogAssert.Expect(LogType.Error, new Regex("Inexistant"));
            controller.Trigger("Inexistant");

            Object.Destroy(root);
        }
    }
}
