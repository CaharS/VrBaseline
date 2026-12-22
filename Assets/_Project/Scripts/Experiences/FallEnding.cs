using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using VrBaseline.Core;
using VrBaseline.Player;

namespace VrBaseline.Experiences
{
    // Where the experience asks for it, a hard landing ends the round: the screen goes dark at the impact, and
    // after a while words appear in the dark that tell which button starts again.
    public class FallEnding : MonoBehaviour
    {
        const float TextDistance = 1.6f;
        const float TextDrop = 0.1f;
        const float TextTurnTime = 0.25f;
        // Drawn after the dark, which is drawn after everything else.
        const int AfterFade = 4001;

        static readonly int s_ZTestId = Shader.PropertyToID("unity_GUIZTestMode");

        [SerializeField] ExperienceSession _session;
        [SerializeField] FallDetector _detector;
        [SerializeField] PlayerRig _rig;
        [SerializeField] Respawner _respawner;
        [SerializeField] ScreenFader _fader;
        [SerializeField] Transform _head;
        [SerializeField] float _promptDelay = 5f;
        [SerializeField] string _prompt = "You fell\n<size=60%>Press A to restart</size>";
        [SerializeField] InputAction _restartAction = new InputAction("Restart", InputActionType.Button,
            "<XRController>{RightHand}/{PrimaryButton}");

        TextMeshPro _text;
        Material _textMaterial;
        Vector3 _textDirection;
        float _promptTime;

        bool PromptVisible => _text != null && _text.gameObject.activeSelf;

        void OnEnable()
        {
            _detector.Landed += OnLanded;
            _respawner.Respawned += OnRespawned;
            _restartAction.performed += OnRestartPressed;
        }

        void OnDisable()
        {
            _detector.Landed -= OnLanded;
            _respawner.Respawned -= OnRespawned;
            _restartAction.performed -= OnRestartPressed;
            if (!_rig.IsDown)
                return;
            GetUp();
            _fader.FadeTo(0f, 0f);
        }

        void OnDestroy()
        {
            if (_textMaterial != null)
                Destroy(_textMaterial);
        }

        void LateUpdate()
        {
            if (!_rig.IsDown)
                return;
            if (PromptVisible)
                PlaceText(1f - Mathf.Exp(-Time.deltaTime / TextTurnTime));
            else if (Time.time >= _promptTime)
                ShowPrompt();
        }

        void OnLanded(float speed)
        {
            if (speed < FallDetector.HardLandingSpeed || !_rig.Settings.restartAfterFall || _session.Editing)
                return;
            _rig.SetDown(true);
            _fader.FadeTo(1f, 0f);
            _promptTime = Time.time + _promptDelay;
        }

        // However the player got back to the start; whoever brought them there also brings back the light.
        void OnRespawned()
        {
            if (_rig.IsDown)
                GetUp();
        }

        void GetUp()
        {
            _rig.SetDown(false);
            _restartAction.Disable();
            if (_text != null)
                _text.gameObject.SetActive(false);
        }

        void OnRestartPressed(InputAction.CallbackContext context)
        {
            if (_session.InHub)
                _respawner.Respawn();
            else
                _session.Restart();
        }

        void ShowPrompt()
        {
            if (_text == null)
                CreateText();
            _text.gameObject.SetActive(true);
            PlaceText(1f);
            _restartAction.Enable();
        }

        // Follows the view with a delay: words fixed to the head are tiring to read.
        void PlaceText(float follow)
        {
            Vector3 look = _head.forward;
            // Straight up or down there is no direction to follow.
            if (look.x * look.x + look.z * look.z > 0.05f)
                _textDirection = Vector3.Slerp(_textDirection, new Vector3(look.x, 0f, look.z).normalized, follow);
            else if (_textDirection == Vector3.zero)
                _textDirection = Vector3.forward;
            _text.transform.SetPositionAndRotation(
                _head.position + _textDirection * TextDistance + Vector3.down * TextDrop, Quaternion.LookRotation(_textDirection));
        }

        void CreateText()
        {
            var target = new GameObject("Fall Prompt");
            target.transform.SetParent(transform, false);
            _text = target.AddComponent<TextMeshPro>();
            _text.text = _prompt;
            _text.fontSize = 1.6f;
            _text.alignment = TextAlignmentOptions.Center;
            _text.color = PanelUi.TextColor;
            _text.rectTransform.sizeDelta = new Vector2(2f, 0.6f);
            // Its own material, so walls around the player do not hide the words and other texts stay as they are.
            _textMaterial = _text.fontMaterial;
            _textMaterial.SetFloat(s_ZTestId, (float)CompareFunction.Always);
            _textMaterial.renderQueue = AfterFade;
        }
    }
}
