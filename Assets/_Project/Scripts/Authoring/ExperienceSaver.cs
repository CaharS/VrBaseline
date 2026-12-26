using System;
using UnityEngine;
using VrBaseline.Experiences;
using VrBaseline.Player;

namespace VrBaseline.Authoring
{
    // Saves the open experience, asks for a name where one is needed, and asks before changes are left behind.
    public class ExperienceSaver : MonoBehaviour
    {
        // Whoever saves looks at a panel on the wrist. The cover looks ahead instead, or down at the model.
        const float HighestLook = 20f;
        const float LowestLook = 10f;
        const float LowestModelLook = 45f;

        [SerializeField] ExperienceSession _session;
        [SerializeField] EditTools _tools;
        [SerializeField] EditNavigation _navigation;
        [SerializeField] PromptPanel _prompt;
        [SerializeField] Camera _camera;

        bool _working;

        void OnEnable() => _session.Changed += _prompt.Close;

        void OnDisable() => _session.Changed -= _prompt.Close;

        public void Save() => Save(null);

        public void SaveAs()
        {
            if (Settle())
                AskForName(null);
        }

        // Back to the hub, with or without what was changed.
        public void Leave()
        {
            if (!Settle())
                return;
            if (!_session.HasUnsavedChanges)
                _session.ReturnToHub();
            else
                _prompt.Ask(_session.Current.Source == LibrarySource.Start ? "Save what you have built?" : $"Save your changes to {_session.Current.Manifest.name}?",
                    ("Save", () => Save(_session.ReturnToHub)), ("Don't save", _session.ReturnToHub), ("Cancel", null));
        }

        void Save(Action then)
        {
            if (!Settle())
                return;
            if (_session.OwnsCurrent)
                Write(null, then);
            else
                AskForName(then);
        }

        void AskForName(Action then)
        {
            string name = _session.Current.Manifest.name;
            bool isNew = _session.Current.Source == LibrarySource.Start;
            _prompt.AskForText(isNew ? "What is it called?" : "Name of your copy", _session.OwnsCurrent ? name + " 2" : "My " + name, VrbFile.MaxNameLength, "Save",
                text => Write(text, then));
        }

        // What the hands hold is put down first. False when there is nothing to save right now.
        bool Settle()
        {
            if (_working || _session.InHub)
                return false;
            if (_tools.enabled)
                _tools.Finish();
            return true;
        }

        async void Write(string name, Action then)
        {
            if (!Settle())
                return;
            _working = true;
            string error = null;
            try
            {
                await _session.Save(CoverImage.Take(_camera, CoverPose()), name);
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"The experience could not be saved: {exception.Message}", this);
                error = exception.Message;
            }
            _working = false;
            if (this == null)
                return;
            if (error != null)
            {
                _prompt.Ask("Could not be saved: " + error, ("OK", null));
                return;
            }
            if (_tools.enabled)
                _tools.Say("Saved as " + _session.Current.Manifest.name);
            then?.Invoke();
        }

        Pose CoverPose()
        {
            Transform eye = _camera.transform;
            Vector3 angles = eye.eulerAngles;
            float down = Mathf.Clamp(Mathf.DeltaAngle(0f, angles.x), -HighestLook, _navigation.ViewScale > 1f ? LowestModelLook : LowestLook);
            return new Pose(eye.position, Quaternion.Euler(down, angles.y, 0f));
        }
    }
}
