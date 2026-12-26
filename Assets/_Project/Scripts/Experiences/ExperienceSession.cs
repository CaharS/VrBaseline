using System;
using System.Collections.Generic;
using UnityEngine;
using VrBaseline.Core;
using VrBaseline.Player;
using VrBaseline.Behaviours.Catalog;
using VrBaseline.Experiences.Rules;

namespace VrBaseline.Experiences
{
    // Moves the player between the hub and experiences, and between playing and editing one. Both build from
    // the document, which only edits can change: whatever happens while playing leaves no trace.
    public class ExperienceSession : MonoBehaviour
    {
        [SerializeField] ExperienceLoader _loader;
        [SerializeField] ExperienceSettingsSource _settings;
        [SerializeField] EnvironmentView _environment;
        [SerializeField] Respawner _respawner;
        [SerializeField] ScreenFader _fader;
        [SerializeField] PlayerBody _body;
        [SerializeField] RealFurniture _furniture;
        [Tooltip("Moved to where the experience starts; the respawner brings the player here.")]
        [SerializeField] Transform _spawnPoint;
        [SerializeField] float _fadeTime = 0.25f;

        [Header("Hub")]
        [SerializeField] GameObject _hub;
        [SerializeField] SpawnData _hubSpawn = new SpawnData();
        [SerializeField] ExperienceSettings _hubSettings = new ExperienceSettings();
        [SerializeField] EnvironmentData _hubEnvironment = new EnvironmentData();

        readonly HashSet<string> _editedObjects = new HashSet<string>();
        bool _busy;

        // The world is about to be swapped; the last moment for an edit.
        public event Action Changing;
        // The player arrived somewhere else, switched between playing and editing, or something could not be opened.
        public event Action Changed;

        public ExperienceLibrary Library { get; private set; }
        // Null in the hub.
        public LibraryEntry Current { get; private set; }
        public bool InHub => Current == null;
        // Where the experience the player was last in is kept; null when there was none.
        public string LastLocation { get; private set; }
        // Anything else can only be saved as a copy.
        public bool OwnsCurrent => Current != null && Current.Source == LibrarySource.Mine;
        public bool HasUnsavedChanges => Document != null && Document.HasUnsavedChanges;
        // The open experience with the edits made since; null in the hub.
        public ExperienceDocument Document { get; private set; }
        public bool Editing => _loader.Editing;

        void Awake()
        {
            Library = new ExperienceLibrary(ContentFiles.LibraryFolder, PlayerProfile.Load(Application.persistentDataPath));
            _body.SetLook(Library.Profile.body);
            Loudness.Volume = Library.Profile.volume;
            _furniture.Load(Library.Profile.room);
        }

        void OnEnable() => _furniture.Changed += SaveProfile;

        void OnDisable() => _furniture.Changed -= SaveProfile;

        void SaveProfile() => Library.Profile.Save();

        async void Start()
        {
            try
            {
                _respawner.SpawnPoint = _spawnPoint;
                EnterHub();
                await _loader.LoadTemplates();
                await Library.Refresh();
                destroyCancellationToken.ThrowIfCancellationRequested();
                Changed?.Invoke();
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
            }
        }

        public void Play(LibraryEntry entry) => Go(entry, false);

        public void Edit(LibraryEntry entry) => Go(entry, true);

        public void SetEditing(bool editing)
        {
            if (!InHub && editing != Editing)
                Go(Current, editing);
        }

        public void Restart()
        {
            if (!InHub)
                Go(Current, Editing);
        }

        public void ReturnToHub()
        {
            if (!InHub)
                Go(null, false);
        }

        // Without a name into the player's own file, with one into a new file that is the open one from then on.
        public async Awaitable Save(byte[] cover, string name = null)
        {
            ExperienceDocument document = Document;
            LibraryEntry entry = Current;
            int revision = document.Revision;
            ExperiencePackage package = await _loader.Pack(document.Data);
            package.cover = cover ?? entry.Cover;
            if (name == null)
                await Library.Save(entry, package);
            else
                entry = await Library.SaveAs(entry, package, name);
            document.MarkSaved(revision);
            if (Document == document)
                SetCurrent(entry);
        }

        // Fades out, swaps the world and fades in. The screen always comes back, whatever goes wrong.
        async void Go(LibraryEntry entry, bool editing)
        {
            if (_busy)
                return;
            _busy = true;
            try
            {
                _fader.FadeTo(1f, _fadeTime);
                await Awaitable.WaitForSecondsAsync(_fadeTime, destroyCancellationToken);
                Changing?.Invoke();

                if (entry == null)
                {
                    await Library.Refresh();
                    destroyCancellationToken.ThrowIfCancellationRequested();
                    EnterHub();
                }
                else
                {
                    await Enter(entry, editing);
                }
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"'{entry?.Manifest.name}' could not be opened: {exception.Message}", this);
                if (entry != null)
                    entry.Error = exception.Message;
                EnterHub();
            }
            finally
            {
                _busy = false;
            }

            _fader.FadeTo(0f, _fadeTime);
            Changed?.Invoke();
        }

        async Awaitable Enter(LibraryEntry entry, bool editing)
        {
            // Between playing and editing the player stays in place; everything else starts at the beginning.
            bool stay = entry == Current && editing != Editing;
            if (entry != Current)
            {
                // Read first: until this has worked, the player stays where the floor is.
                ExperiencePackage package = await Library.Open(entry);
                destroyCancellationToken.ThrowIfCancellationRequested();
                _loader.Models.Open(package.models);
                await _loader.LoadModels(package.data);
                SetDocument(new ExperienceDocument(package.data, _loader.ResolverFor(package.data)));
            }

            else
            {
                // Something may have been added since.
                await _loader.LoadModels(Document.Data);
            }

            ExperienceData data = Document.Data;
            _hub.SetActive(false);
            _loader.Build(data, editing);
            _environment.Apply(data.environment);
            SetCurrent(entry);
            SetSpawn(data.spawn);
            if (!stay)
                _respawner.PlaceAtSpawn();
        }

        void EnterHub()
        {
            _loader.Unload();
            _loader.Models.Open(null);
            _loader.ForgetOtherModels();
            SetDocument(null);
            Current = null;
            _hub.SetActive(true);
            // A copy, so changes made on the wrist panel in the hub do not stick.
            _settings.Replace(_hubSettings.Copy());
            _environment.Apply(_hubEnvironment);
            SetSpawn(_hubSpawn);
            _respawner.PlaceAtSpawn();
        }

        void SetCurrent(LibraryEntry entry)
        {
            Current = entry;
            LastLocation = entry.Location;
        }

        void SetSpawn(SpawnData spawn)
        {
            _spawnPoint.SetPositionAndRotation(spawn.position, Quaternion.Euler(0f, spawn.facing, 0f));
            _respawner.FallResetHeight = spawn.resetHeight;
        }

        void SetDocument(ExperienceDocument document)
        {
            if (Document != null)
                Document.Changed -= OnEdited;
            Document = document;
            if (Document != null)
                Document.Changed += OnEdited;
        }

        void OnEdited(IReadOnlyList<EditChange> changes)
        {
            // A running experience is not touched; it is built from the new data next time.
            if (!Editing)
                return;
            _editedObjects.Clear();
            foreach (EditChange change in changes)
            {
                switch (change.Target)
                {
                    case EditTarget.Object:
                        _editedObjects.Add(change.Key);
                        break;
                    case EditTarget.Settings:
                        _settings.Replace(Document.Data.settings.Copy());
                        break;
                    case EditTarget.Spawn:
                        SetSpawn(Document.Data.spawn);
                        break;
                    case EditTarget.Value:
                        // Words that show it follow.
                        GameValues.Get(change.Key).Set(Document.Data.values.TryGetValue(change.Key, out GameValueData value) ? value.start : 0f);
                        break;
                    case EditTarget.Environment:
                        _environment.Apply(Document.Data.environment);
                        break;
                }
            }
            if (_editedObjects.Count > 0)
                _loader.Rebuild(_editedObjects);
        }
    }
}
