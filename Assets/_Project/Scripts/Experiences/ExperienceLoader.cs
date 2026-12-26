using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using VrBaseline.Behaviours.Catalog;
using VrBaseline.Experiences.Models;
using VrBaseline.Experiences.Rules;

namespace VrBaseline.Experiences
{
    // Builds an experience into the scene, to be played or to be edited. The data is only read.
    public class ExperienceLoader : MonoBehaviour
    {
        const int MaxParts = 20000;

        [SerializeField] ObjectPalette _palette;
        [Tooltip("Built-in experience to load at the start, for test scenes. Empty when something else decides.")]
        [SerializeField] string _experience;
        [Tooltip("What rules do to the player and the game. Empty in test scenes.")]
        [SerializeField] RulePlayer _rulePlayer;

        readonly Dictionary<string, ExperienceObject> _objects = new Dictionary<string, ExperienceObject>();
        readonly Dictionary<string, string> _ruleProblems = new Dictionary<string, string>();
        readonly SceneryMerger _scenery = new SceneryMerger();
        // The base objects and the things made of them.
        Dictionary<string, JObject> _platform = new Dictionary<string, JObject>();
        Dictionary<string, JObject> _things = new Dictionary<string, JObject>();
        ModelStore _models;
        ExperienceData _data;
        TemplateResolver _resolver;
        TeleportSurfaces _surfaces;
        GameObject _root;
        int _parts;
        bool _full;

        public event Action Loaded;

        public IReadOnlyDictionary<string, ExperienceObject> Objects => _objects;
        // What was wrong with rules the last time the experience was played, by their address: "door/lock:open" is the
        // rule "open" of a part, ":goal" one of the experience itself.
        public IReadOnlyDictionary<string, string> RuleProblems => _ruleProblems;
        // Null while editing.
        public RuleRunner Rules { get; private set; }
        public ObjectBuilder Builder { get; private set; }
        public PersonalShelf Personal { get; private set; } = new PersonalShelf(new TemplateLibrary(), new Dictionary<string, JObject>(), WritePersonal);
        // Others ask for them before this wakes up.
        public ModelStore Models => _models ??= new ModelStore(ContentFiles.ModelsFolder, destroyCancellationToken);
        public bool IsLoaded => _root != null;
        public bool Editing { get; private set; }

        async void Start()
        {
            Models.LookSoon();
            if (string.IsNullOrEmpty(_experience))
                return;
            try
            {
                await Load(_experience);
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
            }
        }

        void OnDestroy() => _models?.KeepOnly(Array.Empty<string>());

        public async Awaitable Load(string builtIn)
        {
            await LoadTemplates();
            string file = await ContentFiles.ReadBuiltIn(ContentFiles.ExperienceFile(builtIn));
            destroyCancellationToken.ThrowIfCancellationRequested();
            if (file == null)
            {
                Debug.LogError($"There is no built-in experience named '{builtIn}'.", this);
                return;
            }
            var data = ExperienceJson.ParseFile<ExperienceData>(file);
            await LoadModels(data);
            Build(data);
        }

        // Before Build: nothing changes its shape while it is played.
        public async Awaitable LoadModels(ExperienceData data) => await Models.Load(ModelNames.Collect(data, ResolverFor(data)));

        // Those that were only looked at take a lot of room.
        public void ForgetOtherModels() => Models.KeepOnly(_data != null && IsLoaded ? ModelNames.Collect(_data, _resolver) : new HashSet<string>());

        // Needed once before Build, and again when the player's own templates changed outside the app.
        public async Awaitable LoadTemplates()
        {
            Dictionary<string, JObject> platform = await ReadTemplates(ContentFiles.PlatformTemplates);
            _things = await ReadTemplates(ContentFiles.ThingTemplates);
            foreach (KeyValuePair<string, JObject> thing in _things)
                platform.Add(thing.Key, thing.Value);
            _platform = platform;
            Personal = new PersonalShelf(ReadPersonal(), _platform, WritePersonal);
        }

        async Awaitable<Dictionary<string, JObject>> ReadTemplates(string path)
        {
            string file = await ContentFiles.ReadBuiltIn(path);
            destroyCancellationToken.ThrowIfCancellationRequested();
            return file != null ? ExperienceJson.ParseFile<TemplateLibrary>(file).templates : new Dictionary<string, JObject>();
        }

        TemplateLibrary ReadPersonal()
        {
            string personal = ContentFiles.ReadPersonal(ContentFiles.PersonalTemplates);
            if (personal == null)
                return new TemplateLibrary();
            try
            {
                return ExperienceJson.ParseFile<TemplateLibrary>(personal);
            }
            catch (Exception exception) when (exception is JsonException || exception is InvalidOperationException || exception is NotSupportedException)
            {
                // The next object that is kept would write over it.
                Debug.LogWarning($"The player's own objects could not be read: {exception.Message}", this);
                ContentFiles.SetAside(ContentFiles.PersonalTemplates);
                return new TemplateLibrary();
            }
        }

        static void WritePersonal(TemplateLibrary library) => ContentFiles.WritePersonal(ContentFiles.PersonalTemplates, ExperienceJson.Write(library));

        // The experience's own templates win over the player's, the player's over the platform's.
        public TemplateResolver ResolverFor(ExperienceData data) =>
            new TemplateResolver(data.templates, Personal.Templates, Personal.Gone, _platform);

        // What can be added to the open experience.
        public List<ObjectShelf.Section> Shelf() => ObjectShelf.Build(_platform, _things, _data.templates, Personal.Templates, Models.Known);

        // Every word that is in use as a tag or as a kind of resource, in the experience or in any template.
        public List<string> KnownTags() => WordList.Tags(Everything());

        public List<string> KnownResources() => WordList.Resources(Everything());

        public List<string> Materials() => _palette.Names;

        IEnumerable<JObject> Everything() =>
            _platform.Values.Concat(Personal.Templates.Values).Concat(_data.templates.Values).Concat(_data.objects.Values);

        // Puts something from the open experience on the player's own shelf, and its models into their folder.
        public void Keep(string name, ObjectData data)
        {
            var models = new HashSet<string>();
            JObject whole = ExperienceJson.From(data);
            ModelNames.Collect(whole, models);
            foreach (string id in TemplateUsage.Collect(whole, _resolver))
            {
                if (_resolver.TryGetTemplate(id, out JObject template))
                    ModelNames.Collect(template, models);
            }
            Models.Keep(models);
            Personal.Keep(name, data, _resolver);
        }

        // Everything its templates bring filled in.
        public ObjectData Resolve(JObject changes) => _resolver.Resolve(changes);

        // The looks of something that is not part of the experience.
        public ExperienceObject BuildSample(JObject changes, Transform parent)
        {
            var builder = new ObjectBuilder(_resolver, _palette, parent, true) { Models = Models };
            ExperienceObject sample = builder.Build("Sample", _resolver.Resolve(changes));
            sample.gameObject.SetActive(true);
            builder.MakeReachable(sample);
            return sample;
        }

        // While playing, or in the hub, where only the platform's and the player's own templates are known.
        public GameObject Spawn(string template, Vector3 position, Quaternion rotation)
        {
            ObjectBuilder builder = Builder ?? new ObjectBuilder(ResolverFor(new ExperienceData()), _palette, transform) { Models = Models };
            return builder.Spawn(template, position, rotation);
        }

        // As it is now, ready to be written to a file: the player's own templates and models in use go along.
        public async Awaitable<ExperiencePackage> Pack(ExperienceData data)
        {
            TemplateResolver resolver = ResolverFor(data);
            var package = new ExperiencePackage
            {
                manifest = new ExperienceManifest { behaviours = TemplateUsage.CollectBehaviours(data, resolver) },
                data = TemplateUsage.Include(Personal.Gone, TemplateUsage.Include(Personal.Templates, data, resolver), resolver),
            };
            package.models = await Models.Collect(ModelNames.Collect(package.data, resolver));
            return package;
        }

        // While editing, the experience stands still and single objects can be rebuilt after a change.
        public void Build(ExperienceData data, bool editing = false)
        {
            Unload();
            // Those of the last game are for whoever edits it.
            if (!editing || data != _data)
                _ruleProblems.Clear();
            _data = data;
            Editing = editing;
            _resolver = ResolverFor(data);
            _root = new GameObject("Experience " + data.name);
            _root.transform.SetParent(transform, false);
            Builder = new ObjectBuilder(_resolver, _palette, _root.transform, editing) { Models = Models };
            Builder.ModelArrived += () => _surfaces?.Refresh();
            foreach (KeyValuePair<string, GameValueData> value in data.values)
                GameValues.Get(value.Key).Set(value.Value.start);
            if (!editing)
            {
                Rules = _root.AddComponent<RuleRunner>();
                Rules.Stopped += (address, problem) => _ruleProblems[address] = problem;
                Builder.Runner = Rules;
                Builder.RulePlayer = _rulePlayer;
            }

            foreach (string id in data.objects.Keys)
            {
                // Working out thousands of objects that will not fit either would only take time.
                if (!BuildObject(id) && _full)
                    break;
            }
            var changed = new Dictionary<ExperienceObject, bool>();
            if (!editing)
            {
                ObjectBuilder.Link(_root, path => FindObject(_objects, path), data.links);
                Builder.StartRules(changed);
                foreach (KeyValuePair<string, RuleData> rule in data.rules)
                    Builder.AddRule(":" + rule.Key, null, rule.Value, path => FindObject(_objects, path), changed);
            }
            ApplySettings(data.settings);
            foreach (ExperienceObject built in _objects.Values)
                Show(built);
            // Objects being edited have to be moved one by one.
            if (!editing)
                _scenery.Merge(_objects.Values, _root.transform, changed);
            _surfaces = new TeleportSurfaces(_root.transform);
            ForgetOtherModels();
            Loaded?.Invoke();
        }

        // Brings the objects with these ids in line with the data: added, changed or gone.
        public void Rebuild(IReadOnlyCollection<string> ids)
        {
            if (!Editing)
                throw new InvalidOperationException("Objects are linked while playing and can only be rebuilt all together.");
            foreach (string id in ids)
            {
                RemoveObject(id);
                if (_data.objects.ContainsKey(id) && BuildObject(id))
                    Show(_objects[id]);
            }
            _surfaces.Refresh();
        }

        void Show(ExperienceObject built)
        {
            built.gameObject.SetActive(true);
            if (Editing)
                Builder.MakeReachable(built);
        }

        // The placed object this collider is a part of; null when it does not belong to the experience.
        public ExperienceObject ObjectOf(Collider collider)
        {
            var part = collider.GetComponentInParent<ExperienceObject>();
            while (part != null)
            {
                Transform parent = part.transform.parent;
                if (parent == null || _root == null)
                    return null;
                if (parent == _root.transform)
                    return part;
                part = parent.GetComponentInParent<ExperienceObject>();
            }
            return null;
        }

        bool BuildObject(string id)
        {
            try
            {
                ObjectData resolved = _resolver.Resolve(_data.objects[id]);
                if (!resolved.enabled)
                    return false;
                int parts = resolved.CountParts();
                if (_parts + parts > MaxParts)
                {
                    _full = true;
                    Debug.LogError($"The experience has more than {MaxParts} parts, '{id}' is left out.", this);
                    return false;
                }
                _objects.Add(id, Builder.Build(id, resolved));
                _parts += parts;
                return true;
            }
            catch (Exception exception)
            {
                // One broken object must not take the rest of the experience with it.
                Debug.LogError($"Object '{id}' could not be built: {exception.Message}", this);
                return false;
            }
        }

        void RemoveObject(string id)
        {
            if (!_objects.Remove(id, out ExperienceObject built))
                return;
            _parts -= built.Data.CountParts();
            // Destroying takes until the end of the frame, by when its replacement is already there.
            built.gameObject.SetActive(false);
            built.transform.SetParent(null);
            Destroy(built.gameObject);
        }

        // A copy: what the player changes on the wrist while playing is not an edit.
        static void ApplySettings(ExperienceSettings settings)
        {
            var source = settings != null ? FindAnyObjectByType<ExperienceSettingsSource>() : null;
            if (source != null)
                source.Replace(settings.Copy());
        }

        public void Unload()
        {
            _objects.Clear();
            _parts = 0;
            _full = false;
            _scenery.Release();
            if (_root != null)
            {
                // Held and seated objects are not under the root: XRI unparents them while selected.
                foreach (ExperienceObject built in FindObjectsByType<ExperienceObject>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    if (built.TryGetComponent(out XRGrabInteractable grab))
                        grab.retainTransformParent = false;
                    if (built.transform.parent == null)
                        Destroy(built.gameObject);
                }
                Destroy(_root);
            }
            _root = null;
            _surfaces = null;
            Builder = null;
            // It takes until the end of the frame to go.
            if (Rules != null)
                Rules.IsOver = true;
            Rules = null;
            GameValues.Clear();
            Editing = false;
        }

        // The rule is another one now.
        public void ForgetProblem(string address) => _ruleProblems.Remove(address);

        // An object or a part by its path; null when there is none.
        public ExperienceObject Find(string path) => FindObject(_objects, path);

        // The parts of an object, also those without a shape.
        public void MakePartsReachable(ExperienceObject built, float markerSize)
        {
            foreach (ExperienceObject part in built.Parts.Values)
                Builder.MakeReachable(part, markerSize);
        }

        // Splits off the object's id: "car/wheel" is the part "wheel" of the object "car".
        internal static ExperienceObject FindObject(IReadOnlyDictionary<string, ExperienceObject> objects, string path)
        {
            int slash = path.IndexOf('/');
            string id = slash < 0 ? path : path.Substring(0, slash);
            if (!objects.TryGetValue(id, out ExperienceObject built))
                return null;
            return slash < 0 ? built : built.FindPart(path.Substring(slash + 1));
        }
    }
}
