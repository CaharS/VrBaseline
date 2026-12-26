using System;
using System.Collections.Generic;
using System.Text;
using Newtonsoft.Json.Linq;
using UnityEngine;
using VrBaseline.Experiences.Rules;

namespace VrBaseline.Experiences
{
    // An experience being edited. Every edit is a step here that can be undone, whichever interface it comes
    // from. JSON in the data is replaced and never changed in place, because the steps keep the old values.
    public sealed class ExperienceDocument
    {
        internal const int MaxSteps = 200;

        sealed class Step
        {
            public string Label;
            public List<EditChange> Changes = new List<EditChange>();
            // Of the experience with this step done.
            public int Revision;
        }

        sealed class GroupScope : IDisposable
        {
            ExperienceDocument _document;

            public GroupScope(ExperienceDocument document) => _document = document;

            public void Dispose()
            {
                _document?.CloseGroup();
                _document = null;
            }
        }

        readonly TemplateResolver _resolver;
        readonly List<Step> _done = new List<Step>();
        readonly List<Step> _undone = new List<Step>();
        Step _group;
        int _groupDepth;
        int _lastRevision;
        // Before the oldest step that can still be undone.
        int _oldestRevision;
        int _savedRevision;

        public ExperienceDocument(ExperienceData data, TemplateResolver resolver)
        {
            Data = data;
            _resolver = resolver;
            data.settings ??= new ExperienceSettings();
        }

        // After every edit, undo and redo, with what is different now.
        public event Action<IReadOnlyList<EditChange>> Changed;

        // For reading only.
        public ExperienceData Data { get; }

        // Every state has its own number, and undoing brings the old one back.
        public int Revision => _done.Count > 0 ? _done[_done.Count - 1].Revision : _oldestRevision;
        public bool HasUnsavedChanges => Revision != _savedRevision;

        // Null when there is nothing to undo or redo.
        public string UndoLabel => _done.Count > 0 ? _done[_done.Count - 1].Label : null;
        public string RedoLabel => _undone.Count > 0 ? _undone[_undone.Count - 1].Label : null;

        // The object with everything its templates bring. A copy: use Change to edit it.
        // The path of a part, "car/wheel", reads only that; null when there is none.
        public ObjectData Read(string path)
        {
            RuleEdits.SplitPath(path, out string id, out string part);
            return _resolver.Resolve(Data.objects[id]).FindPart(part);
        }

        // As it can stand anywhere else: with the links and rules around it that are about nothing but itself.
        public ObjectData ReadAlone(string path)
        {
            RuleEdits.SplitPath(path, out string id, out string part);
            ObjectData whole = Read(id);
            ObjectData data = whole.FindPart(part);
            Gather(data, path, Data.links, Data.rules);
            for (string owner = part; owner.Length > 0;)
            {
                owner = OwnerOf(owner, out _);
                ObjectData above = whole.FindPart(owner);
                Gather(data, owner.Length > 0 ? part.Substring(owner.Length + 1) : part, above.links, above.rules);
            }
            if (part.Length > 0)
                ObjectBehaviours.MakeWhole(data, null);
            return data;
        }

        // path: of the object, as these links and rules call it.
        static void Gather(ObjectData data, string path, Dictionary<string, LinkData> links, Dictionary<string, RuleData> rules)
        {
            foreach (KeyValuePair<string, LinkData> entry in links)
            {
                if (!entry.Value.enabled || !RuleEdits.TryEnter(entry.Value.from, path, out string from) || !RuleEdits.TryEnter(entry.Value.to, path, out string to))
                    continue;
                LinkData link = ExperienceJson.To<LinkData>(ExperienceJson.From(entry.Value));
                link.from = from;
                link.to = to;
                data.links.Add(FreeKey(entry.Key, data.links.ContainsKey), link);
            }
            foreach (KeyValuePair<string, RuleData> entry in rules)
            {
                if (RuleEdits.Attached(entry.Value, path) is RuleData rule)
                    data.rules.Add(FreeKey(entry.Key, data.rules.ContainsKey), rule);
            }
        }

        // What an object or a part is without its own changes: all of this can only be switched off, not removed.
        // Null when it has nothing from a template.
        public ObjectData ReadInherited(string path)
        {
            RuleEdits.SplitPath(path, out string id, out string part);
            ObjectData data = Read(id);
            string template = data.template;
            ObjectData inherited = template.Length > 0 ? _resolver.ResolveTemplate(template) : null;
            if (string.IsNullOrEmpty(part))
                return inherited;
            // A part that was given another template has nothing left of the one before.
            template = data.FindPart(part).template;
            inherited = inherited?.FindPart(part);
            return inherited != null && inherited.template == template ? inherited
                : template.Length > 0 ? _resolver.ResolveTemplate(template) : null;
        }

        // What to call it in front of the player: "Crate" for "crate-2", but "Floor" for a floor that is only
        // known as "Static" by its template.
        public string NameOf(string path)
        {
            RuleEdits.SplitPath(path, out string id, out string part);
            if (part.Length > 0)
            {
                string own = Read(path)?.name;
                return string.IsNullOrEmpty(own) ? Words(path.Substring(path.LastIndexOf('/') + 1)) : own;
            }
            JObject placed = Data.objects[id];
            string name = placed.Value<string>("name");
            if (!string.IsNullOrEmpty(name))
                return name;
            string template = placed.Value<string>("template");
            if (string.IsNullOrEmpty(template) || !id.Contains(template))
                return Words(id);
            try
            {
                name = _resolver.ResolveTemplate(template).name;
            }
            catch (Exception exception) when (exception is KeyNotFoundException || exception is InvalidOperationException)
            {
                // An object whose template is missing can still be talked about, and deleted.
            }
            return string.IsNullOrEmpty(name) ? Words(id) : name;
        }

        public string AddFromTemplate(string template, Vector3 position, Vector3 rotation)
        {
            ObjectData data = _resolver.ResolveTemplate(template);
            data.position = position;
            data.rotation = rotation;
            return Add(data);
        }

        // Returns the new object's id, which never changes.
        public string Add(ObjectData data)
        {
            CheckRoomFor(1);
            data.position = RoundPosition(data.position);
            data.rotation = RoundRotation(data.rotation);
            string id = FreeId(IdFor(data), null);
            Commit("Add " + (data.name.Length > 0 ? data.name : Words(id)), new List<EditChange> { new EditChange(EditTarget.Object, id, null, _resolver.Reduce(data)) });
            return id;
        }

        // The same into an object: one more part of it. Returns its path.
        public string AddPart(string owner, ObjectData data)
        {
            data.position = RoundPosition(data.position);
            data.rotation = RoundRotation(data.rotation);
            ObjectBehaviours.MakePart(data);
            string key = null;
            Rearrange("Add " + (data.name.Length > 0 ? data.name : Words(IdFor(data))), owner, null, set => key = set.Add(IdFor(data), data));
            return owner + "/" + key;
        }

        // Several things side by side become one, with the others as its parts. Returns its path.
        public string Join(IReadOnlyList<string> paths)
        {
            string owner = OwnerOf(paths[0], out _);
            string whole = null;
            Rearrange($"Join {paths.Count} objects", owner, paths, set => whole = set.Join(KeysOf(paths)));
            return Under(owner, whole);
        }

        // The other way round. Returns the paths of what were its parts.
        public IReadOnlyList<string> Split(string path)
        {
            string owner = OwnerOf(path, out string key);
            List<string> pieces = null;
            Rearrange("Split " + NameOf(path), owner, new[] { path }, set => pieces = set.Split(key));
            return pieces.ConvertAll(piece => Under(owner, piece));
        }

        // "car/wheel" is the part "wheel" of "car". Nothing owns the objects of the experience.
        internal static string OwnerOf(string path, out string key)
        {
            int slash = path.LastIndexOf('/');
            key = path.Substring(slash + 1);
            return slash < 0 ? "" : path.Substring(0, slash);
        }

        static string Under(string owner, string key) => owner.Length == 0 ? key : owner + "/" + key;

        static List<string> KeysOf(IEnumerable<string> paths)
        {
            var keys = new List<string>();
            foreach (string path in paths)
            {
                OwnerOf(path, out string key);
                keys.Add(key);
            }
            return keys;
        }

        // Changes which things there are among those of the owner, "" for the experience itself. paths: the ones it is
        // about. Everything that names one of them follows.
        void Rearrange(string label, string owner, IReadOnlyCollection<string> paths, Action<PartSet> edit)
        {
            var links = new Dictionary<string, LinkData>(Data.links);
            var rules = new Dictionary<string, RuleData>(Data.rules);
            var changes = new List<EditChange>();
            if (owner.Length == 0)
            {
                var objects = new Dictionary<string, ObjectData>();
                foreach (string id in paths)
                    objects.Add(id, Read(id));
                var set = new PartSet(objects, links, rules, Data.objects.ContainsKey);
                edit(set);
                set.Follow("", links, rules);
                CheckRoomFor(objects.Count - paths.Count);
                foreach (string id in paths)
                {
                    if (!objects.ContainsKey(id))
                        changes.Add(new EditChange(EditTarget.Object, id, Data.objects[id], null));
                }
                foreach (KeyValuePair<string, ObjectData> entry in objects)
                {
                    entry.Value.position = RoundPosition(entry.Value.position);
                    entry.Value.rotation = RoundRotation(entry.Value.rotation);
                    changes.Add(new EditChange(EditTarget.Object, entry.Key, Data.objects.TryGetValue(entry.Key, out JObject before) ? before : null, ReduceWhole(entry.Value)));
                }
            }
            else
            {
                RuleEdits.SplitPath(owner, out string id, out string part);
                ObjectData whole = Read(id);
                JObject before = _resolver.Reduce(whole);
                ObjectData holder = whole.FindPart(part);
                var set = new PartSet(holder.children, holder.links, holder.rules);
                edit(set);
                set.Follow("", holder.links, holder.rules, holder.behaviours);
                for (string inner = part, prefix = ""; inner.Length > 0;)
                {
                    inner = OwnerOf(inner, out string key);
                    prefix = key + "/" + prefix;
                    ObjectData above = whole.FindPart(inner);
                    set.Follow(prefix, above.links, above.rules, above.behaviours);
                }
                set.Follow(owner + "/", links, rules);
                foreach (ObjectData child in holder.children.Values)
                {
                    child.position = RoundPosition(child.position);
                    child.rotation = RoundRotation(child.rotation);
                }
                changes.Add(new EditChange(EditTarget.Object, id, before, ReduceWhole(whole)));
            }
            AddChanges(EditTarget.Link, Data.links, links, changes);
            AddChanges(EditTarget.Rule, Data.rules, rules, changes);
            Commit(label, changes);
        }

        JObject ReduceWhole(ObjectData data)
        {
            if (data.CountParts() > TemplateResolver.MaxParts || data.CountLevels() > TemplateResolver.MaxDepth)
                throw new InvalidOperationException("That is too much for one object.");
            return _resolver.Reduce(data);
        }

        static void AddChanges<T>(EditTarget target, Dictionary<string, T> before, Dictionary<string, T> after, List<EditChange> changes) where T : class
        {
            foreach (KeyValuePair<string, T> entry in before)
            {
                after.TryGetValue(entry.Key, out T now);
                if (now != entry.Value)
                    changes.Add(new EditChange(target, entry.Key, ExperienceJson.From(entry.Value), now != null ? ExperienceJson.From(now) : null));
            }
            foreach (KeyValuePair<string, T> entry in after)
            {
                if (!before.ContainsKey(entry.Key))
                    changes.Add(new EditChange(target, entry.Key, null, ExperienceJson.From(entry.Value)));
            }
        }

        // Links between the copied objects are copied too. The new ids are in the order of the old ones.
        public IReadOnlyList<string> Duplicate(IReadOnlyCollection<string> ids, Vector3 offset)
        {
            CheckRoomFor(ids.Count);
            var changes = new List<EditChange>();
            var copies = new Dictionary<string, string>();
            var added = new List<string>();
            foreach (string id in ids)
            {
                ObjectData data = Read(id);
                data.position = RoundPosition(data.position + offset);
                string copy = FreeId(id, changes);
                changes.Add(new EditChange(EditTarget.Object, copy, null, _resolver.Reduce(data)));
                copies.Add(id, copy);
                added.Add(copy);
            }
            foreach (KeyValuePair<string, LinkData> entry in Data.links)
            {
                LinkData link = entry.Value;
                if (!copies.TryGetValue(ObjectOf(link.from), out string from) || !copies.TryGetValue(ObjectOf(link.to), out string to))
                    continue;
                JObject copy = ExperienceJson.From(link);
                copy["from"] = from + link.from.Substring(ObjectOf(link.from).Length);
                copy["to"] = to + link.to.Substring(ObjectOf(link.to).Length);
                changes.Add(new EditChange(EditTarget.Link, FreeKey(entry.Key, key => Data.links.ContainsKey(key) || Contains(changes, EditTarget.Link, key)), null, copy));
            }
            foreach (KeyValuePair<string, RuleData> entry in Data.rules)
                AddCopies(entry.Key, entry.Value, copies, changes);
            Commit("Duplicate " + Describe(ids), changes);
            return added;
        }

        // Parts of the same object, which get copies beside them there. The offset is along the axes of that object.
        public IReadOnlyList<string> DuplicateParts(IReadOnlyList<string> paths, Vector3 offset)
        {
            string owner = OwnerOf(paths[0], out _);
            var added = new List<string>();
            Rearrange("Duplicate " + Describe(paths), owner, paths, set =>
            {
                foreach (string key in KeysOf(paths))
                {
                    ObjectData copy = _resolver.Resolve(_resolver.Reduce(set.Parts[key]));
                    copy.position += offset;
                    added.Add(Under(owner, set.Add(key, copy)));
                }
            });
            return added;
        }

        public void DeleteParts(IReadOnlyList<string> paths) => Rearrange("Delete " + Describe(paths), OwnerOf(paths[0], out _), paths, set =>
        {
            foreach (string key in KeysOf(paths))
                set.Remove(key);
        });

        // Links to the deleted objects go with them, and come back when this is undone.
        public void Delete(IReadOnlyCollection<string> ids)
        {
            var deleted = new HashSet<string>(ids);
            var changes = new List<EditChange>();
            foreach (string id in deleted)
                changes.Add(new EditChange(EditTarget.Object, id, Data.objects[id], null));
            foreach (KeyValuePair<string, LinkData> entry in Data.links)
            {
                if (deleted.Contains(ObjectOf(entry.Value.from)) || deleted.Contains(ObjectOf(entry.Value.to)))
                    changes.Add(new EditChange(EditTarget.Link, entry.Key, ExperienceJson.From(entry.Value), null));
            }
            foreach (KeyValuePair<string, RuleData> entry in Data.rules)
            {
                if (!RuleEdits.IsAbout(entry.Value, deleted))
                    continue;
                RuleData rest = RuleEdits.Without(entry.Value, deleted);
                changes.Add(new EditChange(EditTarget.Rule, entry.Key, ExperienceJson.From(entry.Value), rest != null ? ExperienceJson.From(rest) : null));
            }
            Commit("Delete " + Describe(deleted), changes);
        }

        // A copy of something that sets a rule off does the same. A rule that is only about others stays as it is.
        void AddCopies(string key, RuleData rule, IReadOnlyDictionary<string, string> copies, List<EditChange> changes)
        {
            RuleData copy = RuleEdits.ForCopies(rule, copies, out bool isNew);
            if (copy == null)
                return;
            if (isNew)
                changes.Add(new EditChange(EditTarget.Rule, FreeRuleKey(key, changes), null, ExperienceJson.From(copy)));
            else
                changes.Add(new EditChange(EditTarget.Rule, key, ExperienceJson.From(rule), ExperienceJson.From(copy)));
        }

        // ---- Rules. Their address says what keeps them: ":goal" is one of the experience itself, "door/lock:open" the one
        // called "open" of a part.
        public RuleData ReadRule(string address)
        {
            string key = RuleEdits.Split(address, out string id, out string part);
            Dictionary<string, RuleData> rules = id.Length == 0 ? Data.rules
                : Data.objects.ContainsKey(id) ? Read(id).FindPart(part)?.rules : null;
            return rules != null && rules.TryGetValue(key, out RuleData rule) ? ExperienceJson.To<RuleData>(ExperienceJson.From(rule)) : null;
        }

        // Returns its address.
        public string AddRule(RuleData rule)
        {
            string key = FreeRuleKey("rule", null);
            Commit("Add rule", new List<EditChange> { new EditChange(EditTarget.Rule, key, null, ExperienceJson.From(rule)) });
            return ":" + key;
        }

        public void ChangeRule(string address, string label, Action<RuleData> edit)
        {
            string key = RuleEdits.Split(address, out string id, out string part);
            if (id.Length > 0)
            {
                Change(id, label, data => edit(data.FindPart(part).rules[key]));
                return;
            }
            RuleData rule = ReadRule(address);
            JObject before = ExperienceJson.From(rule);
            edit(rule);
            Commit(label, new List<EditChange> { new EditChange(EditTarget.Rule, key, before, ExperienceJson.From(rule)) });
        }

        // One that a template brings along can only be switched off.
        public void RemoveRule(string address)
        {
            string key = RuleEdits.Split(address, out string id, out string part);
            if (id.Length > 0)
                Change(id, "Remove rule", data => data.FindPart(part).rules.Remove(key));
            else
                Commit("Remove rule", new List<EditChange> { new EditChange(EditTarget.Rule, key, ExperienceJson.From(Data.rules[key]), null) });
        }

        // ---- Links, with the same addresses.
        public LinkData ReadLink(string address)
        {
            string key = RuleEdits.Split(address, out string id, out string part);
            Dictionary<string, LinkData> links = id.Length == 0 ? Data.links
                : Data.objects.ContainsKey(id) ? Read(id).FindPart(part)?.links : null;
            return links != null && links.TryGetValue(key, out LinkData link) ? ExperienceJson.To<LinkData>(ExperienceJson.From(link)) : null;
        }

        // Returns its address.
        public string AddLink(LinkData link)
        {
            string key = FreeKey("link", Data.links.ContainsKey);
            Commit("Add link", new List<EditChange> { new EditChange(EditTarget.Link, key, null, ExperienceJson.From(link)) });
            return ":" + key;
        }

        public void ChangeLink(string address, string label, Action<LinkData> edit)
        {
            string key = RuleEdits.Split(address, out string id, out string part);
            if (id.Length > 0)
            {
                Change(id, label, data => edit(data.FindPart(part).links[key]));
                return;
            }
            LinkData link = ReadLink(address);
            JObject before = ExperienceJson.From(link);
            edit(link);
            Commit(label, new List<EditChange> { new EditChange(EditTarget.Link, key, before, ExperienceJson.From(link)) });
        }

        // One that a template brings along can only be switched off.
        public void RemoveLink(string address)
        {
            string key = RuleEdits.Split(address, out string id, out string part);
            if (id.Length > 0)
                Change(id, "Remove link", data => data.FindPart(part).links.Remove(key));
            else
                Commit("Remove link", new List<EditChange> { new EditChange(EditTarget.Link, key, ExperienceJson.From(Data.links[key]), null) });
        }

        // The numbers of the game. A new one, or another beginning for one that is there.
        public void SetValue(string name, float start) =>
            Commit(Data.values.ContainsKey(name) ? "Change " + name : "Add " + name, new List<EditChange>
            {
                new EditChange(EditTarget.Value, name, Data.values.TryGetValue(name, out GameValueData value) ? ExperienceJson.From(value) : null,
                    ExperienceJson.From(new GameValueData { start = start })),
            });

        public void RemoveValue(string name) =>
            Commit("Remove " + name, new List<EditChange> { new EditChange(EditTarget.Value, name, ExperienceJson.From(Data.values[name]), null) });

        string FreeRuleKey(string wish, List<EditChange> pending) =>
            FreeKey(wish, key => Data.rules.ContainsKey(key) || pending != null && Contains(pending, EditTarget.Rule, key));

        public void Change(string id, string label, Action<ObjectData> edit) =>
            Change(new[] { id }, label, (_, data) => edit(data));

        // Several objects or parts in one step.
        public void Change(IEnumerable<string> paths, string label, Action<string, ObjectData> edit)
        {
            var objects = new Dictionary<string, (JObject Before, ObjectData Data)>();
            foreach (string path in paths)
            {
                RuleEdits.SplitPath(path, out string id, out string part);
                if (!objects.TryGetValue(id, out (JObject Before, ObjectData Data) whole))
                {
                    whole.Data = Read(id);
                    // Not as the file has it: that can be written differently and mean the same.
                    whole.Before = _resolver.Reduce(whole.Data);
                    objects.Add(id, whole);
                }
                ObjectData data = whole.Data.FindPart(part);
                Vector3 position = data.position;
                Vector3 rotation = data.rotation;
                edit(path, data);
                if (!data.position.Equals(position))
                    data.position = RoundPosition(data.position);
                if (!data.rotation.Equals(rotation))
                    data.rotation = RoundRotation(data.rotation);
            }
            var changes = new List<EditChange>();
            foreach (KeyValuePair<string, (JObject Before, ObjectData Data)> entry in objects)
                changes.Add(new EditChange(EditTarget.Object, entry.Key, entry.Value.Before, _resolver.Reduce(entry.Value.Data)));
            Commit(label, changes);
        }

        public void Place(string label, IReadOnlyDictionary<string, Pose> poses) => Change(poses.Keys, label, (id, data) =>
        {
            data.position = poses[id].position;
            data.Turn(poses[id].rotation);
        });

        public void ChangeSettings(string label, Action<ExperienceSettings> edit) =>
            ChangeWhole(EditTarget.Settings, label, Data.settings, edit);

        public void ChangeSpawn(string label, Action<SpawnData> edit) =>
            ChangeWhole(EditTarget.Spawn, label, Data.spawn, edit);

        public void ChangeEnvironment(string label, Action<EnvironmentData> edit) =>
            ChangeWhole(EditTarget.Environment, label, Data.environment, edit);

        // Everything until the returned scope is disposed is undone as one step: a slider being dragged, or
        // several objects being moved.
        public IDisposable Group(string label)
        {
            _group ??= new Step { Label = label };
            _groupDepth++;
            return new GroupScope(this);
        }

        // Like Group, but adds to the last step: what follows from an edit by itself is undone with it.
        public IDisposable GroupWithLast(string label)
        {
            if (_group == null && _done.Count > 0)
                _group = TakeLast(_done);
            return Group(label);
        }

        // Saving takes a moment, so it says which state is in the file now.
        public void MarkSaved(int revision) => _savedRevision = revision;

        public bool Undo()
        {
            if (_group != null || _done.Count == 0)
                return false;
            Step step = TakeLast(_done);
            var reversed = new List<EditChange>(step.Changes.Count);
            for (int i = step.Changes.Count - 1; i >= 0; i--)
                reversed.Add(step.Changes[i].Reversed());
            Apply(reversed);
            _undone.Add(step);
            Changed?.Invoke(reversed);
            return true;
        }

        public bool Redo()
        {
            if (_group != null || _undone.Count == 0)
                return false;
            Step step = TakeLast(_undone);
            Apply(step.Changes);
            _done.Add(step);
            Changed?.Invoke(step.Changes);
            return true;
        }

        void ChangeWhole<T>(EditTarget target, string label, T value, Action<T> edit)
        {
            JObject before = ExperienceJson.From(value);
            var copy = ExperienceJson.To<T>(before);
            edit(copy);
            Commit(label, new List<EditChange> { new EditChange(target, "", before, ExperienceJson.From(copy)) });
        }

        void Commit(string label, List<EditChange> changes)
        {
            changes.RemoveAll(change => change.ChangesNothing);
            if (changes.Count == 0)
                return;
            ReachDown(changes);
            Apply(changes);
            if (_group != null)
            {
                foreach (EditChange change in changes)
                    AddToGroup(change);
            }
            else
            {
                Push(new Step { Label = label, Changes = changes });
            }
            Changed?.Invoke(changes);
        }

        // What is built far below the start can be fallen onto.
        void ReachDown(List<EditChange> changes)
        {
            float lowest = float.MaxValue;
            foreach (EditChange change in changes)
            {
                if (change.Target == EditTarget.Object && change.After?["position"] is JArray position)
                    lowest = Mathf.Min(lowest, (float)position[1]);
            }
            if (Data.spawn.ReachesDownTo(lowest))
                return;
            JObject before = ExperienceJson.From(Data.spawn);
            SpawnData spawn = ExperienceJson.To<SpawnData>(before);
            spawn.ReachDownTo(lowest);
            changes.Add(new EditChange(EditTarget.Spawn, "", before, ExperienceJson.From(spawn)));
        }

        void AddToGroup(EditChange change)
        {
            List<EditChange> changes = _group.Changes;
            for (int i = 0; i < changes.Count; i++)
            {
                if (changes[i].SameValueAs(change))
                {
                    changes[i] = new EditChange(change.Target, change.Key, changes[i].Before, change.After);
                    return;
                }
            }
            changes.Add(change);
        }

        void CloseGroup()
        {
            if (--_groupDepth > 0)
                return;
            Step group = _group;
            _group = null;
            group.Changes.RemoveAll(change => change.ChangesNothing);
            if (group.Changes.Count > 0)
                Push(group);
        }

        void Push(Step step)
        {
            _undone.Clear();
            step.Revision = ++_lastRevision;
            _done.Add(step);
            if (_done.Count <= MaxSteps)
                return;
            _oldestRevision = _done[0].Revision;
            _done.RemoveAt(0);
        }

        void Apply(List<EditChange> changes)
        {
            foreach (EditChange change in changes)
            {
                JObject value = change.After;
                switch (change.Target)
                {
                    case EditTarget.Object when value == null:
                        Data.objects.Remove(change.Key);
                        break;
                    case EditTarget.Object:
                        Data.objects[change.Key] = value;
                        break;
                    case EditTarget.Link when value == null:
                        Data.links.Remove(change.Key);
                        break;
                    case EditTarget.Link:
                        Data.links[change.Key] = ExperienceJson.To<LinkData>(value);
                        break;
                    case EditTarget.Rule when value == null:
                        Data.rules.Remove(change.Key);
                        break;
                    case EditTarget.Rule:
                        Data.rules[change.Key] = ExperienceJson.To<RuleData>(value);
                        break;
                    case EditTarget.Value when value == null:
                        Data.values.Remove(change.Key);
                        break;
                    case EditTarget.Value:
                        Data.values[change.Key] = ExperienceJson.To<GameValueData>(value);
                        break;
                    case EditTarget.Settings:
                        Data.settings = ExperienceJson.To<ExperienceSettings>(value);
                        break;
                    case EditTarget.Spawn:
                        Data.spawn = ExperienceJson.To<SpawnData>(value);
                        break;
                    case EditTarget.Environment:
                        Data.environment = ExperienceJson.To<EnvironmentData>(value);
                        break;
                }
            }
        }

        void CheckRoomFor(int count)
        {
            if (Data.objects.Count + count > VrbFile.MaxObjects)
                throw new InvalidOperationException($"An experience may have at most {VrbFile.MaxObjects} objects.");
        }

        string FreeId(string wish, List<EditChange> pending) =>
            FreeKey(wish, id => Data.objects.ContainsKey(id) || pending != null && Contains(pending, EditTarget.Object, id));

        // "ball", "ball-2", "ball-3"; a copy of "ball-2" is a ball as well.
        internal static string FreeKey(string wish, Predicate<string> taken)
        {
            if (!taken(wish))
                return wish;
            int dash = wish.LastIndexOf('-');
            string stem = dash > 0 && int.TryParse(wish.Substring(dash + 1), out _) ? wish.Substring(0, dash) : wish;
            for (int i = 2; ; i++)
            {
                string key = stem + "-" + i;
                if (!taken(key))
                    return key;
            }
        }

        static bool Contains(List<EditChange> changes, EditTarget target, string key)
        {
            foreach (EditChange change in changes)
            {
                if (change.Target == target && change.Key == key)
                    return true;
            }
            return false;
        }

        string Describe(IReadOnlyCollection<string> ids)
        {
            if (ids.Count != 1)
                return ids.Count + " objects";
            foreach (string id in ids)
                return NameOf(id);
            return "";
        }

        internal static string Words(string id)
        {
            string words = id.Replace('-', ' ');
            return words.Length > 0 ? char.ToUpperInvariant(words[0]) + words.Substring(1) : words;
        }

        static string IdFor(ObjectData data) => IdFor(!string.IsNullOrEmpty(data.template) ? data.template
            : !string.IsNullOrEmpty(data.name) ? data.name : data.shape.ToString());

        // Ids are part of link paths, so only characters without a meaning there are used.
        internal static string IdFor(string source)
        {
            var id = new StringBuilder(source.Length);
            foreach (char c in source.ToLowerInvariant())
            {
                if (c >= 'a' && c <= 'z' || c >= '0' && c <= '9')
                    id.Append(c);
                else if (id.Length > 0 && id[id.Length - 1] != '-')
                    id.Append('-');
            }
            string trimmed = id.ToString().Trim('-');
            return trimmed.Length > 0 ? trimmed : "object";
        }

        // "car/wheel:mechanism.value" belongs to "car".
        internal static string ObjectOf(string end)
        {
            int stop = end.IndexOfAny(new[] { '/', ':' });
            return stop < 0 ? end : end.Substring(0, stop);
        }

        static Step TakeLast(List<Step> steps)
        {
            Step last = steps[steps.Count - 1];
            steps.RemoveAt(steps.Count - 1);
            return last;
        }

        // Hands and arithmetic leave noise in the last digits, which would fill files with meaningless numbers.
        static Vector3 RoundPosition(Vector3 metres) => Round(metres, 10000f);

        static Vector3 RoundRotation(Vector3 degrees) => Round(degrees, 100f);

        static Vector3 Round(Vector3 value, float steps) => new Vector3(
            Mathf.Round(value.x * steps) / steps,
            Mathf.Round(value.y * steps) / steps,
            Mathf.Round(value.z * steps) / steps);
    }
}
