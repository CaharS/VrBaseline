using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using VrBaseline.Behaviours.Catalog;
using VrBaseline.Experiences.Rules;

namespace VrBaseline.Experiences
{
    // Things side by side, the objects of an experience or the parts of one object, with the links and rules they
    // are in. Joins and splits them, and keeps everything that names one of them pointing at the right thing.
    sealed class PartSet
    {
        const string GroupId = "group";
        const string GroupName = "Group";

        readonly Predicate<string> _taken;
        // Old path to new path, seen from here; null for what is gone.
        readonly Dictionary<string, string> _moves = new Dictionary<string, string>();

        // taken: names that are in use without being among the parts.
        public PartSet(Dictionary<string, ObjectData> parts, Dictionary<string, LinkData> links, Dictionary<string, RuleData> rules, Predicate<string> taken = null)
        {
            Parts = parts;
            Links = links;
            Rules = rules;
            _taken = taken;
        }

        public Dictionary<string, ObjectData> Parts { get; }
        public Dictionary<string, LinkData> Links { get; }
        public Dictionary<string, RuleData> Rules { get; }

        // Returns the key of the one that has the others as its parts now. That is the first one that moves about by
        // itself, so a box put on a hammer is held with it; the first loose bundle; or a new object without a shape.
        public string Join(IReadOnlyList<string> keys)
        {
            string whole = Find(keys, ObjectBehaviours.MovesFreely) ?? Find(keys, IsBundle);
            if (whole == null)
            {
                whole = Free(GroupId);
                Parts.Add(whole, new ObjectData { name = GroupName, position = Parts[keys[0]].position });
            }
            ObjectData target = Parts[whole];
            Quaternion back = Quaternion.Inverse(Quaternion.Euler(target.rotation));
            foreach (string key in keys)
            {
                if (key == whole)
                    continue;
                ObjectData part = Parts[key];
                part.position = back * (part.position - target.position);
                part.Turn(back * Quaternion.Euler(part.rotation));
                ObjectBehaviours.MakePart(part);
                string name = ExperienceDocument.FreeKey(key, target.children.ContainsKey);
                target.children.Add(name, part);
                Parts.Remove(key);
                _moves.Add(key, whole + "/" + name);
            }
            return whole;
        }

        // Its parts stand on their own again. The rest stays when there is anything left of it. Returns their keys.
        public List<string> Split(string key)
        {
            ObjectData whole = Parts[key];
            bool stays = whole.shape != ObjectShape.None || DoesSomething(whole);
            Quaternion turn = Quaternion.Euler(whole.rotation);
            var pieces = new List<string>();
            foreach (string name in new List<string>(whole.children.Keys))
            {
                ObjectData piece = whole.children[name];
                if (!piece.enabled)
                    continue;
                whole.children.Remove(name);
                piece.position = whole.position + turn * piece.position;
                piece.Turn(turn * Quaternion.Euler(piece.rotation));
                ObjectBehaviours.MakeWhole(piece, stays ? null : whole);
                string id = Free(name);
                Parts.Add(id, piece);
                pieces.Add(id);
                _moves.Add(key + "/" + name, id);
            }
            TakeOut(key, whole, stays);
            if (!stays)
                Remove(key);
            return pieces;
        }

        public void Remove(string key)
        {
            Parts.Remove(key);
            _moves[key] = null;
        }

        public string Add(string wish, ObjectData data)
        {
            string key = Free(wish);
            Parts.Add(key, data);
            return key;
        }

        // What an object keeps about parts that left it is for all to know now.
        void TakeOut(string key, ObjectData whole, bool stays)
        {
            foreach (KeyValuePair<string, LinkData> entry in new Dictionary<string, LinkData>(whole.links))
            {
                LinkData link = ExperienceJson.To<LinkData>(ExperienceJson.From(entry.Value));
                link.from = Outside(key, link.from);
                link.to = Outside(key, link.to);
                if (stays && Moved(link.from) == link.from && Moved(link.to) == link.to)
                    continue;
                whole.links.Remove(entry.Key);
                Links.Add(ExperienceDocument.FreeKey(entry.Key, Links.ContainsKey), link);
            }
            foreach (KeyValuePair<string, RuleData> entry in new Dictionary<string, RuleData>(whole.rules))
            {
                RuleData rule = RuleEdits.Detached(entry.Value, key);
                if (stays && RuleEdits.Moved(rule, Moved) == rule)
                    continue;
                whole.rules.Remove(entry.Key);
                Rules.Add(ExperienceDocument.FreeKey(entry.Key, Rules.ContainsKey), rule);
            }
        }

        static string Outside(string key, string end) => end.StartsWith(":") ? key + end : key + "/" + end;

        // ---- Paths

        // Everything that names something from this set. Above it, their paths begin with the prefix, "car/".
        public void Follow(string prefix, Dictionary<string, LinkData> links, Dictionary<string, RuleData> rules, Dictionary<string, BehaviourData> behaviours = null)
        {
            if (_moves.Count == 0)
                return;
            string Now(string path)
            {
                if (!path.StartsWith(prefix, StringComparison.Ordinal))
                    return path;
                string inside = path.Substring(prefix.Length);
                string moved = Moved(inside);
                return moved == null ? null : moved == inside ? path : prefix + moved;
            }

            foreach (KeyValuePair<string, LinkData> entry in new Dictionary<string, LinkData>(links))
            {
                string from = Now(entry.Value.from), to = Now(entry.Value.to);
                if (from == null || to == null)
                {
                    links.Remove(entry.Key);
                }
                else if (from != entry.Value.from || to != entry.Value.to)
                {
                    LinkData link = ExperienceJson.To<LinkData>(ExperienceJson.From(entry.Value));
                    link.from = from;
                    link.to = to;
                    links[entry.Key] = link;
                }
            }
            foreach (KeyValuePair<string, RuleData> entry in new Dictionary<string, RuleData>(rules))
            {
                RuleData rule = RuleEdits.Moved(entry.Value, Now);
                if (rule == null)
                    rules.Remove(entry.Key);
                else
                    rules[entry.Key] = rule;
            }
            if (behaviours != null)
                FollowInSettings(behaviours, Now);
        }

        static void FollowInSettings(Dictionary<string, BehaviourData> behaviours, Func<string, string> now)
        {
            foreach (KeyValuePair<string, BehaviourData> entry in behaviours)
            {
                if (!BehaviourCatalog.TryGet(entry.Value.TypeFor(entry.Key), out BehaviourDefinition definition))
                    continue;
                foreach (FieldInfo field in definition.SettingsType.GetFields())
                {
                    if (field.GetCustomAttribute<WordAttribute>()?.Kind != WordKind.Part)
                        continue;
                    var before = (string)field.GetValue(entry.Value.ReadSettings(definition));
                    string after = now(before) ?? "";
                    if (after != before)
                        entry.Value.ChangeSettings(definition, settings => field.SetValue(settings, after));
                }
            }
        }

        // "car/wheel:mechanism.value" is about "car/wheel", and so about "car" as well. The same when nothing moved.
        string Moved(string path)
        {
            int colon = path.IndexOf(':');
            string end = colon < 0 ? path : path.Substring(0, colon);
            for (string part = end; part.Length > 0; part = part.Substring(0, Mathf.Max(0, part.LastIndexOf('/'))))
            {
                if (_moves.TryGetValue(part, out string now))
                    return now != null ? now + path.Substring(part.Length) : null;
            }
            return path;
        }

        // ---- What things are

        string Free(string wish) => ExperienceDocument.FreeKey(wish, key => Parts.ContainsKey(key) || _taken != null && _taken(key));

        string Find(IReadOnlyList<string> keys, Predicate<ObjectData> wanted)
        {
            foreach (string key in keys)
            {
                if (wanted(Parts[key]))
                    return key;
            }
            return null;
        }

        static bool IsBundle(ObjectData data) => data.shape == ObjectShape.None && data.children.Count > 0 && !DoesSomething(data);

        // Apart from being carried around.
        static bool DoesSomething(ObjectData data)
        {
            foreach (KeyValuePair<string, BehaviourData> entry in data.behaviours)
            {
                if (entry.Value.enabled && !(BehaviourCatalog.TryGet(entry.Value.TypeFor(entry.Key), out BehaviourDefinition definition) && definition.Motion == ObjectMotion.Free))
                    return true;
            }
            return false;
        }
    }
}
