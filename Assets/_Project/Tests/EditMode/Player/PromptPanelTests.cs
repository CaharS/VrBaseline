using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.UI;
using VrBaseline.Core;
using VrBaseline.Player;

namespace VrBaseline.Tests.Player
{
    public class PromptPanelTests
    {
        GameObject _rig;
        PromptPanel _prompt;
        TrackedDeviceGraphicRaycaster _other;

        [SetUp]
        public void SetUp()
        {
            _rig = new GameObject("Rig");
            var eye = new GameObject("Eye", typeof(Camera));
            eye.transform.SetParent(_rig.transform, false);
            var prompt = new GameObject("Prompt");
            prompt.transform.SetParent(_rig.transform, false);
            _prompt = prompt.AddComponent<PromptPanel>();
            var data = new SerializedObject(_prompt);
            data.FindProperty("_pointer").objectReferenceValue = _rig.AddComponent<PanelPointer>();
            data.FindProperty("_camera").objectReferenceValue = eye.GetComponent<Camera>();
            data.ApplyModifiedPropertiesWithoutUndo();

            var panel = new GameObject("Other Panel");
            panel.transform.SetParent(_rig.transform, false);
            PanelUi.CreateCanvas(panel.transform, new Vector2(400f, 300f), 0.001f, eye.GetComponent<Camera>());
            _other = panel.GetComponentInChildren<TrackedDeviceGraphicRaycaster>();
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_rig);

        bool QuestionFeelsTheRay => _prompt.GetComponentInChildren<TrackedDeviceGraphicRaycaster>(true).enabled;

        [Test]
        public void OnlyTheOpenQuestionFeelsTheRay()
        {
            _prompt.Ask("Is there a table?", ("Measure it", null), ("No table", null));
            Assert.IsTrue(QuestionFeelsTheRay);
            Assert.IsFalse(_other.enabled);

            _prompt.Close();
            Assert.IsTrue(_other.enabled);
        }

        [Test]
        public void TheNextQuestionFeelsTheRayToo()
        {
            _prompt.Ask("Sit down.", ("Cancel", null));
            _prompt.Ask("Is there a table?", ("Measure it", null), ("No table", null));
            Assert.IsTrue(QuestionFeelsTheRay);
            Assert.IsFalse(_other.enabled);

            _prompt.Close();
            _prompt.Ask("Once more?", ("Yes", null));
            Assert.IsTrue(QuestionFeelsTheRay);
            Assert.IsFalse(_other.enabled);
        }
    }
}
