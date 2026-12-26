using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.Rendering;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit.UI;
using VrBaseline.Authoring;
using VrBaseline.Experiences;
using VrBaseline.Player;

namespace VrBaseline.Admin
{
    // Everything on the monitor of a PC. Off, it shows what the player sees and costs nothing. On, it has a camera of
    // its own that watches a game, and edits with mouse and keyboard: the same tools as in the headset, with the mouse
    // as the hand. It sets itself up, so that no scene knows about it.
    // Runs before the panels, which have to know who pressed them.
    [DefaultExecutionOrder(-1100)]
    public sealed class MonitorDesk : MonoBehaviour
    {
        const float HintTime = 8f;
        // A headset may wake up a moment after the game.
        const float HeadsetWait = 0.5f;
        const float FrameRateInterval = 0.5f;
        const float EyeHeight = 1.6f;
        // Of the height of the screen, while someone plays in the headset and the picture only has to be good enough.
        const float WatchingScale = 0.6f;
        const float HubDistance = 1.9f;
        const string StartHint = "Click selects, drag moves. Keys shows the rest";

        ExperienceSession _session;
        ExperienceLoader _loader;
        ExperienceSaver _saver;
        ExperienceSettingsSource _source;
        EditTools _tools;
        PromptPanel _prompt;
        PlayerBody _body;
        RealFurniture _furniture;
        Camera _eyes;
        InputAction _controllers;

        MonitorScreen _screen;
        MonitorView _view;
        MousePointer _pointer;
        MouseHand _hand;
        EditPanels _panels;
        SettingsPages _settings;
        RenderTexture _picture;
        LibraryEntry _place;
        bool _placed;
        bool _on;
        // Pressed last, which decides where things are asked and who gets the tools.
        bool _isUsed;
        bool _editsHere;
        bool _showsSettings;
        bool _showsFog = true;
        bool _fogBefore;
        float _hintUntil;
        float _decideAt;
        int _frames;
        float _frameTime;

        public bool IsOn => _on;

        static bool HasHeadset => XRSettings.isDeviceActive;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void SetUp()
        {
            var session = FindAnyObjectByType<ExperienceSession>();
            var tools = FindAnyObjectByType<EditTools>(FindObjectsInactive.Include);
            if (session != null && tools != null)
                new GameObject("Monitor").AddComponent<MonitorDesk>();
        }

        void Awake()
        {
            _session = FindAnyObjectByType<ExperienceSession>();
            _loader = FindAnyObjectByType<ExperienceLoader>();
            _saver = FindAnyObjectByType<ExperienceSaver>();
            _source = FindAnyObjectByType<ExperienceSettingsSource>();
            _tools = FindAnyObjectByType<EditTools>(FindObjectsInactive.Include);
            _prompt = FindAnyObjectByType<PromptPanel>(FindObjectsInactive.Include);
            _body = FindAnyObjectByType<PlayerBody>();
            _furniture = FindAnyObjectByType<RealFurniture>();
            _eyes = Camera.main;
            _view = new MonitorView(transform, _eyes);
            _pointer = new MousePointer(transform);
            _hand = new MouseHand(_view, _pointer, _tools);
            _screen = new MonitorScreen(transform, new MonitorStripView.Actions
            {
                Headset = () => Switch(false),
                Hub = _saver.Leave,
                Restart = _session.Restart,
                Edit = SwitchMode,
                Settings = ToggleSettings,
                Fog = ToggleFog,
                Keys = ToggleKeys,
            });
            _controllers = new InputAction("Controllers", InputActionType.PassThrough);
            _controllers.AddBinding("<XRController>/{TriggerButton}");
            _controllers.AddBinding("<XRController>/{GripButton}");
            _controllers.AddBinding("<XRController>/{PrimaryButton}");
            _controllers.AddBinding("<XRController>/{SecondaryButton}");
        }

        void OnEnable()
        {
            _session.Changing += OnSessionChanging;
            _session.Changed += OnSessionChanged;
            _tools.Changed += ShowTools;
            _controllers.performed += OnController;
            _controllers.Enable();
            if (Keyboard.current != null)
                Keyboard.current.onTextInput += OnText;
        }

        void Start()
        {
            Switch(false);
            _decideAt = Time.unscaledTime + HeadsetWait;
        }

        // Without a headset there is nothing else to see.
        void Decide()
        {
            if (!HasHeadset && Time.unscaledTime < _decideAt)
                return;
            if (HasHeadset)
                _hintUntil = Time.unscaledTime + HintTime;
            Switch(!HasHeadset);
        }

        void OnDisable()
        {
            _session.Changing -= OnSessionChanging;
            _session.Changed -= OnSessionChanged;
            _tools.Changed -= ShowTools;
            _controllers.performed -= OnController;
            _controllers.Disable();
            if (Keyboard.current != null)
                Keyboard.current.onTextInput -= OnText;
            Watch(false);
        }

        void OnDestroy()
        {
            _panels?.Dispose();
            ReleasePicture();
        }

        void Update()
        {
            Keyboard keys = Keyboard.current;
            Mouse mouse = Mouse.current;
            if (keys == null || mouse == null)
                return;
            if (keys.f1Key.wasPressedThisFrame)
                Switch(!_on);
            if (_decideAt > 0f)
                Decide();
            if (!_on)
            {
                if (_hintUntil > 0f && Time.unscaledTime > _hintUntil)
                {
                    _hintUntil = 0f;
                    _screen.Show(false, false);
                }
                // Typing helps with a name that is asked for in the headset, too.
                Answer(keys);
                return;
            }

            _pointer.Update();
            if (mouse.leftButton.isPressed || mouse.rightButton.isPressed || keys.anyKey.isPressed)
                _isUsed = true;
            _prompt.Screen = _isUsed ? _screen.Question : null;
            // A button that was pressed would answer the keyboard from then on.
            if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null)
                EventSystem.current.SetSelectedGameObject(null);
            bool asks = _prompt.IsOpen;
            Answer(keys);
            Move(mouse, keys, asks);
            if (!asks)
                Shortcut(keys);
            _view.TakeSky(_eyes);
            if (_picture != null && _picture.height != WatchingHeight)
                SetPicture(true);
            if (_panels != null && _editsHere)
                _panels.Update();
            CountFrame();
        }

        // ---- On and off

        void Switch(bool on)
        {
            _on = on;
            _decideAt = 0f;
            if (on)
            {
                _isUsed = true;
                _hintUntil = 0f;
                TakePlace();
            }
            else
            {
                // Nobody could answer it any more.
                if (_screen.Question.gameObject.activeSelf)
                    _prompt.Cancel();
                _prompt.Screen = null;
            }
            _screen.Show(on, _hintUntil > 0f);
            Watch(on);
            UseTools(on && _session.Editing);
            Show();
        }

        void Watch(bool on)
        {
            if (_view.Camera == null)
                return;
            _view.Camera.enabled = on;
            RenderPipelineManager.beginCameraRendering -= HideFog;
            RenderPipelineManager.endCameraRendering -= BringFogBack;
            if (on)
            {
                RenderPipelineManager.beginCameraRendering += HideFog;
                RenderPipelineManager.endCameraRendering += BringFogBack;
            }
        }

        void UseTools(bool here)
        {
            if (here)
                _tools.Use(_view, _hand);
            else if (_tools.IsElsewhere)
                _tools.Use(null, null);
        }

        void OnController(InputAction.CallbackContext context)
        {
            if (context.ReadValueAsButton())
                _isUsed = false;
        }

        // Whoever asked for it gets the tools.
        void OnSessionChanging() => UseTools(_on && _isUsed);

        void OnSessionChanged()
        {
            if (!_on)
                return;
            TakePlace();
            Show();
        }

        // In front of the wall of the hub, or where the player starts. Going back and forth between playing and
        // editing it stays where it is.
        void TakePlace()
        {
            foreach (TrackedDeviceGraphicRaycaster panel in FindObjectsByType<TrackedDeviceGraphicRaycaster>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                MonitorRaycaster.Add(panel.GetComponent<Canvas>(), _view.Camera);
            if (_placed && _place == _session.Current)
                return;
            _placed = true;
            _place = _session.Current;
            if (_session.InHub)
            {
                var wall = FindAnyObjectByType<HubPanel>();
                if (wall != null)
                    _view.Stand(wall.transform.position - wall.transform.forward * HubDistance, wall.transform.eulerAngles.y, wall.transform.eulerAngles.x, HubDistance);
                return;
            }
            SpawnData start = _session.Document.Data.spawn;
            _view.Stand(start.position + Vector3.up * EyeHeight, start.facing, 10f, 4f);
        }

        void Show()
        {
            _screen.Strip.Show(_session.InHub, _session.Editing, !_tools.IsElsewhere);
            ShowTools();
            ShowSettings();
            SetPicture(_on && HasHeadset && !_session.InHub && !_session.Editing);
            // In front of the wall of the hub, and without a headset anywhere, a body is only in the way.
            _view.ShowPlayer(HasHeadset && !_session.InHub);
        }

        void ShowTools()
        {
            bool here = _on && _session.Editing && _tools.IsElsewhere;
            if (here && _panels == null)
            {
                _panels = new EditPanels(_session, _loader, _saver, _tools, _prompt, new EditPanels.Place
                {
                    Bar = _screen.CreateBar(),
                    Panel = _screen.CreatePanel,
                    Pointer = _pointer,
                    Hint = StartHint,
                });
            }
            if (here && _editsHere)
            {
                _panels.Refresh();
                return;
            }
            if (here != _editsHere)
                _screen.Strip.Show(_session.InHub, _session.Editing, !_tools.IsElsewhere);
            _editsHere = here;
            _panels?.Show(here);
        }

        static int WatchingHeight => Mathf.Max(1, Mathf.RoundToInt(Screen.height * WatchingScale));

        // Smaller while someone is playing, or drawn straight to the screen.
        void SetPicture(bool small)
        {
            ReleasePicture();
            if (small)
            {
                int height = WatchingHeight;
                int width = Mathf.Max(1, Mathf.RoundToInt(Screen.width * WatchingScale));
                _picture = new RenderTexture(width, height, 24) { name = "Monitor", antiAliasing = 2 };
            }
            _view.Camera.targetTexture = _picture;
            _screen.ShowPicture(_picture);
        }

        void ReleasePicture()
        {
            if (_picture == null)
                return;
            if (_view.Camera != null)
                _view.Camera.targetTexture = null;
            _picture.Release();
            Destroy(_picture);
            _picture = null;
        }

        void HideFog(ScriptableRenderContext context, Camera camera)
        {
            if (camera != _view.Camera)
                return;
            _fogBefore = RenderSettings.fog;
            RenderSettings.fog &= _showsFog;
        }

        void BringFogBack(ScriptableRenderContext context, Camera camera)
        {
            if (camera == _view.Camera)
                RenderSettings.fog = _fogBefore;
        }

        // ---- The strip

        void SwitchMode()
        {
            if (_session.InHub)
                return;
            if (_session.Editing && !_tools.IsElsewhere)
                UseTools(true);
            else
                _session.SetEditing(!_session.Editing);
        }

        void ToggleSettings()
        {
            _showsSettings = !_showsSettings;
            _screen.ShowsKeys = false;
            ShowSettings();
        }

        void ShowSettings()
        {
            bool shown = _on && _showsSettings;
            if (shown && _settings == null)
                _settings = new SettingsPages(_screen.Settings, 1f, null, _pointer, _source, _session, _body, _furniture, new SettingsPages.Actions
                {
                    Leave = _saver.Leave,
                    Restart = _session.Restart,
                    Edit = SwitchMode,
                });
            _settings?.Show(shown);
            _screen.Strip.ShowOpen(_showsSettings, _showsFog, _screen.ShowsKeys);
        }

        void ToggleFog()
        {
            _showsFog = !_showsFog;
            ShowSettings();
        }

        void ToggleKeys()
        {
            bool shown = !_screen.ShowsKeys;
            _showsSettings = false;
            _screen.ShowsKeys = shown;
            ShowSettings();
        }

        void CountFrame()
        {
            _frames++;
            _frameTime += Time.unscaledDeltaTime;
            if (_frameTime < FrameRateInterval)
                return;
            int rate = Mathf.RoundToInt(_frames / _frameTime);
            _screen.Strip.SetFrameRate(rate);
            _settings?.SetFrameRate(rate);
            _frames = 0;
            _frameTime = 0f;
        }

        // ---- Mouse and keyboard

        void Move(Mouse mouse, Keyboard keys, bool asks)
        {
            bool alt = keys.altKey.isPressed;
            bool looks = mouse.rightButton.isPressed;
            bool orbits = alt && mouse.leftButton.isPressed;
            bool pans = mouse.middleButton.isPressed;
            bool moves = !asks && (looks || orbits || pans);
            // A move that began over a panel is none.
            if (!moves || !_hand.MovesCamera && _pointer.PointsAtPanel)
            {
                _hand.MovesCamera = alt && !asks;
                if (!asks && !_pointer.PointsAtPanel && !_hand.IsCarrying)
                    _view.Zoom(Mathf.Clamp(mouse.scroll.ReadValue().y, -1f, 1f));
                return;
            }
            _hand.MovesCamera = true;
            Vector2 pixels = mouse.delta.ReadValue();
            if (looks)
            {
                _view.Look(pixels);
                _view.Fly(new Vector3(Axis(keys.dKey, keys.aKey), Axis(keys.eKey, keys.qKey), Axis(keys.wKey, keys.sKey)), keys.shiftKey.isPressed, Time.unscaledDeltaTime);
            }
            else if (orbits)
            {
                _view.Orbit(pixels);
            }
            else
            {
                _view.Pan(pixels);
            }
        }

        static float Axis(ButtonControl more, ButtonControl less) => (more.isPressed ? 1f : 0f) - (less.isPressed ? 1f : 0f);

        void Shortcut(Keyboard keys)
        {
            if (keys.f5Key.wasPressedThisFrame)
                SwitchMode();
            if (!_editsHere || _hand.MovesCamera)
                return;
            // On a Mac the other key does the same.
            if (keys.ctrlKey.isPressed || keys.leftCommandKey.isPressed || keys.rightCommandKey.isPressed)
            {
                if (keys.zKey.wasPressedThisFrame && !keys.shiftKey.isPressed)
                    _tools.Undo();
                else if (keys.zKey.wasPressedThisFrame || keys.yKey.wasPressedThisFrame)
                    _tools.Redo();
                else if (keys.dKey.wasPressedThisFrame)
                    _tools.Copy();
                else if (keys.sKey.wasPressedThisFrame && _session.HasUnsavedChanges)
                    _saver.Save();
                return;
            }
            if (keys.deleteKey.wasPressedThisFrame || keys.backspaceKey.wasPressedThisFrame)
                _tools.Delete();
            else if (keys.escapeKey.wasPressedThisFrame)
                _tools.Deselect();
            else if (keys.leftBracketKey.wasPressedThisFrame)
                _tools.ChangeStep(-1);
            else if (keys.rightBracketKey.wasPressedThisFrame)
                _tools.ChangeStep(1);
            else if (keys.fKey.wasPressedThisFrame && _tools.TryGetSelected(out Vector3 centre, out float longest))
                _view.LookAt(centre, longest);
        }

        void Answer(Keyboard keys)
        {
            if (!_prompt.IsOpen)
                return;
            if (keys.backspaceKey.wasPressedThisFrame)
                _prompt.Erase();
            else if (keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame)
                _prompt.Accept();
            else if (keys.escapeKey.wasPressedThisFrame)
                _prompt.Cancel();
        }

        void OnText(char letter)
        {
            if (!char.IsControl(letter))
                _prompt.Type(letter);
        }
    }
}
