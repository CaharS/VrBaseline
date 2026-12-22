using System;
using UnityEngine;
using VrBaseline.Core;

namespace VrBaseline.Experiences
{
    // Moves the player between the hub and experiences. Playing always builds from the file, so nothing that
    // happens while playing can change it.
    public class ExperienceSession : MonoBehaviour
    {
        [SerializeField] ExperienceLoader _loader;
        [SerializeField] ExperienceSettingsSource _settings;
        [SerializeField] EnvironmentView _environment;
        [SerializeField] Respawner _respawner;
        [SerializeField] ScreenFader _fader;
        [Tooltip("Moved to where the experience starts; the respawner brings the player here.")]
        [SerializeField] Transform _spawnPoint;
        [SerializeField] float _fadeTime = 0.25f;

        [Header("Hub")]
        [SerializeField] GameObject _hub;
        [SerializeField] SpawnData _hubSpawn = new SpawnData();
        [SerializeField] ExperienceSettings _hubSettings = new ExperienceSettings();
        [SerializeField] EnvironmentData _hubEnvironment = new EnvironmentData();

        bool _busy;

        // The player arrived somewhere else, or an experience could not be opened.
        public event Action Changed;

        public ExperienceLibrary Library { get; private set; }
        // Null in the hub.
        public LibraryEntry Current { get; private set; }
        public bool InHub => Current == null;

        void Awake()
        {
            Library = new ExperienceLibrary(ContentFiles.LibraryFolder, PlayerProfile.Load(Application.persistentDataPath));
        }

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

        public void Play(LibraryEntry entry) => Go(entry);

        public void Restart()
        {
            if (!InHub)
                Go(Current);
        }

        public void ReturnToHub()
        {
            if (!InHub)
                Go(null);
        }

        // Fades out, swaps the world and fades in. The screen always comes back, whatever goes wrong.
        async void Go(LibraryEntry entry)
        {
            if (_busy)
                return;
            _busy = true;
            try
            {
                _fader.FadeTo(1f, _fadeTime);
                await Awaitable.WaitForSecondsAsync(_fadeTime, destroyCancellationToken);

                if (entry == null)
                {
                    await Library.Refresh();
                    destroyCancellationToken.ThrowIfCancellationRequested();
                    EnterHub();
                }
                else
                {
                    await Enter(entry);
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

        async Awaitable Enter(LibraryEntry entry)
        {
            // Read first: until this has worked, the player stays where the floor is.
            ExperiencePackage package = await Library.Open(entry);
            destroyCancellationToken.ThrowIfCancellationRequested();
            ExperienceData data = package.data;
            data.settings ??= new ExperienceSettings();

            _hub.SetActive(false);
            _loader.Build(data);
            _environment.Apply(data.environment);
            Current = entry;
            Place(data.spawn);
        }

        void EnterHub()
        {
            _loader.Unload();
            Current = null;
            _hub.SetActive(true);
            // A copy, so changes made on the wrist panel in the hub do not stick.
            _settings.Replace(ExperienceSettings.FromJson(_hubSettings.ToJson()));
            _environment.Apply(_hubEnvironment);
            Place(_hubSpawn);
        }

        void Place(SpawnData spawn)
        {
            _spawnPoint.SetPositionAndRotation(spawn.position, Quaternion.Euler(0f, spawn.facing, 0f));
            _respawner.FallResetHeight = spawn.resetHeight;
            _respawner.PlaceAtSpawn();
        }
    }
}
