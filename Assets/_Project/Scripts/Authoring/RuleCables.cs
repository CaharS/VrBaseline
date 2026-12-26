using System;
using System.Collections.Generic;
using UnityEngine;
using VrBaseline.Experiences;
using VrBaseline.Experiences.Rules;

namespace VrBaseline.Authoring
{
    // Rules or links seen in the world: a cable from every object that sets one off to every object it does something with, and a
    // plug beside the selected object to pull a new one from.
    sealed class RuleCables
    {
        // A press on a cable is a press on its rule.
        public Action<string> Pressed;
        // Both are paths.
        public Action<string, string> Connected;

        sealed class Cable
        {
            public string Address;
            public ObjectMark From;
            public ObjectMark To;
            public bool IsLit;
            public bool CanPress;
            public Color32 Color;
            // Where it is in this frame.
            public Vector3 Start;
            public Vector3 End;
            public bool IsShown;
        }

        // More would hide the objects rather than explain them.
        const int MostCables = 150;
        const int Pieces = 10;
        // How far up the middle is, in parts of the length.
        const float Rise = 0.18f;
        const float LitWidth = 3f;
        const float FaintWidth = 1.2f;
        // In sizes of a handle at the same distance.
        const float Reach = 1.5f;
        const float TipSize = 1.3f;
        const float PlugAside = 7f;
        const float PlugAbove = 5f;
        const float PlugSize = 1.5f;

        static readonly Color32 s_LitColor = new Color32(255, 200, 60, 255);
        static readonly Color32 s_FaintColor = new Color32(255, 200, 60, 45);
        static readonly Color32 s_LinkColor = new Color32(110, 230, 150, 255);
        static readonly Color32 s_FaintLinkColor = new Color32(110, 230, 150, 60);
        static readonly Color32 s_BrokenColor = new Color32(255, 80, 70, 255);
        static readonly Color32 s_OffColor = new Color32(150, 155, 165, 120);
        static readonly Color32 s_AimedColor = new Color32(255, 255, 255, 255);

        readonly List<Cable> _cables = new List<Cable>();
        ObjectMark _plug;
        Vector3 _plugFrom;
        Vector3 _plugAt;
        float _plugRadius;
        bool _hasPlug;

        public void Clear()
        {
            _cables.Clear();
            _plug = null;
            _hasPlug = false;
        }

        // open: the address of the rule whose card is open, or null. selected: one that gets a plug, or null.
        public void Show(IReadOnlyDictionary<string, RuleData> rules, IReadOnlyDictionary<string, string> problems, ICollection<string> ids, string open, string selected)
        {
            _cables.Clear();
            _plug = selected != null ? new ObjectMark(selected) : null;
            _hasPlug = false;
            var known = new HashSet<(string, string)>();
            // With nothing selected all of them are faint, so that a big scene stays readable, but each can be pressed.
            bool pressAll = open == null && ids.Count == 0;
            // What it is about right now comes first, in case there are too many.
            for (int pass = 0; pass < 2; pass++)
            {
                foreach (KeyValuePair<string, RuleData> entry in rules)
                {
                    string address = ":" + entry.Key;
                    bool isLit = open != null ? open == address : RuleEdits.IsAbout(entry.Value, ids);
                    if (isLit != (pass == 0))
                        continue;
                    known.Clear();
                    Color32 color = !entry.Value.enabled ? s_OffColor : problems.ContainsKey(address) ? s_BrokenColor : isLit ? s_LitColor : s_FaintColor;
                    foreach (TriggerData trigger in entry.Value.when)
                    {
                        if (!RuleEdits.HasTarget(trigger) || !RuleTargets.IsObject(trigger.target))
                            continue;
                        foreach (ActionData action in entry.Value.actions)
                        {
                            if (RuleEdits.HasTarget(action) && RuleTargets.IsObject(action.target))
                                Add(address, trigger.target, action.target, isLit, pressAll, color, known);
                            if (action.kind == ActionKind.Move && action.to.Length > 0)
                                Add(address, RuleTargets.IsObject(action.target) ? action.target : trigger.target, action.to, isLit, pressAll, color, known);
                        }
                    }
                }
            }
        }

        public void Show(IReadOnlyDictionary<string, LinkData> links, ICollection<string> ids, string open, string selected)
        {
            _cables.Clear();
            _plug = selected != null ? new ObjectMark(selected) : null;
            _hasPlug = false;
            var known = new HashSet<(string, string)>();
            bool pressAll = open == null && ids.Count == 0;
            for (int pass = 0; pass < 2; pass++)
            {
                foreach (KeyValuePair<string, LinkData> entry in links)
                {
                    string address = ":" + entry.Key;
                    string from = PathOf(entry.Value.from), to = PathOf(entry.Value.to);
                    bool isLit = open != null ? open == address : ids.Contains(ExperienceDocument.ObjectOf(from)) || ids.Contains(ExperienceDocument.ObjectOf(to));
                    if (isLit == (pass == 0))
                        Add(address, from, to, isLit, pressAll, !entry.Value.enabled ? s_OffColor : isLit ? s_LinkColor : s_FaintLinkColor, known);
                    known.Clear();
                }
            }
        }

        static string PathOf(string end) => end.Substring(0, Mathf.Max(0, end.IndexOf(':')));

        void Add(string address, string from, string to, bool isLit, bool canPress, Color32 color, HashSet<(string, string)> known)
        {
            // Within one object there is nothing to see.
            if (_cables.Count >= MostCables || ExperienceDocument.ObjectOf(from) == ExperienceDocument.ObjectOf(to) || !known.Add((from, to)))
                return;
            _cables.Add(new Cable { Address = address, From = new ObjectMark(from), To = new ObjectMark(to), IsLit = isLit, CanPress = isLit || canPress, Color = color });
        }

        // Once a frame, before anything is asked or drawn.
        public void Place(IReadOnlyDictionary<string, ExperienceObject> objects, Vector3 eye)
        {
            foreach (Cable cable in _cables)
            {
                cable.IsShown = cable.From.Find(objects) && cable.To.Find(objects);
                if (!cable.IsShown)
                    continue;
                cable.Start = cable.From.Center;
                cable.End = cable.To.Center;
            }
            _hasPlug = _plug != null && _plug.Find(objects);
            if (!_hasPlug)
                return;
            Bounds bounds = _plug.Bounds;
            Matrix4x4 toWorld = _plug.ToWorld;
            _plugFrom = _plug.Center;
            float top = float.MinValue;
            for (int i = 0; i < 8; i++)
                top = Mathf.Max(top, toWorld.MultiplyPoint3x4(ObjectBounds.Corner(bounds, i)).y);
            // Beside the handles and arrows, on the right as seen from here. Turning the head does not move it.
            Vector3 way = _plugFrom - eye;
            Vector3 side = Vector3.Cross(Vector3.up, new Vector3(way.x, 0f, way.z)).normalized;
            _plugRadius = EditOverlay.HandleSizeAt(way.magnitude);
            _plugAt = new Vector3(_plugFrom.x, top + _plugRadius * PlugAbove, _plugFrom.z) + side * (_plugRadius * PlugAside);
        }

        public bool AimsAtPlug(Ray ray, float touchRadius, out float distance)
        {
            distance = 0f;
            return _hasPlug && Misses(ray, _plugAt, touchRadius, out distance) < PlugSize * Reach * _plugRadius;
        }

        // The rule of the closest cable that can be pressed in front of whatever is farther than this; null for none.
        public string FindCable(Ray ray, float touchRadius, float before, Vector3 eye, out float distance)
        {
            string found = null;
            distance = 0f;
            float best = 1f;
            foreach (Cable cable in _cables)
            {
                if (!cable.IsShown || !cable.CanPress)
                    continue;
                Vector3 last = cable.Start;
                for (int i = 1; i <= Pieces; i++)
                {
                    Vector3 next = PointOn(cable, i / (float)Pieces);
                    float miss = MissesPiece(ray, last, next, touchRadius, out float along, out Vector3 at) / (Reach * EditOverlay.HandleSizeAt(Vector3.Distance(eye, at)));
                    last = next;
                    if (miss >= best || along >= before)
                        continue;
                    best = miss;
                    distance = along;
                    found = cable.Address;
                }
            }
            return found;
        }

        // How far the ray goes past a point, and how far along it that is. 0 for what the hand itself is at.
        static float Misses(Ray ray, Vector3 point, float touchRadius, out float along)
        {
            Vector3 offset = point - ray.origin;
            along = 0f;
            if (offset.magnitude < touchRadius)
                return 0f;
            along = Vector3.Dot(offset, ray.direction);
            return along > 0f ? (offset - ray.direction * along).magnitude : float.MaxValue;
        }

        static float MissesPiece(Ray ray, Vector3 from, Vector3 to, float touchRadius, out float along, out Vector3 at)
        {
            Vector3 piece = to - from;
            Vector3 offset = from - ray.origin;
            float slope = Vector3.Dot(piece, ray.direction);
            float length = piece.sqrMagnitude;
            float across = length - slope * slope;
            // Where the piece comes closest to the line of the ray.
            float t = across > 1e-8f ? Mathf.Clamp01((slope * Vector3.Dot(offset, ray.direction) - Vector3.Dot(offset, piece)) / across) : 0f;
            at = from + piece * t;
            float miss = Misses(ray, at, 0f, out along);
            float near = length > 0f ? Mathf.Clamp01(-Vector3.Dot(offset, piece) / length) : 0f;
            if ((offset + piece * near).magnitude >= touchRadius)
                return miss;
            along = 0f;
            return 0f;
        }

        static Vector3 PointOn(Cable cable, float t) => PointBetween(cable.Start, cable.End, t);

        static Vector3 PointBetween(Vector3 from, Vector3 to, float t) =>
            Vector3.LerpUnclamped(from, to, t) + Vector3.up * (4f * t * (1f - t) * Rise * Vector3.Distance(from, to));

        // aimed: the rule a hand points at, or null.
        public void Draw(EditOverlay overlay, Vector3 eye, string aimed, bool aimsAtPlug)
        {
            foreach (Cable cable in _cables)
            {
                bool isAimed = cable.Address == aimed;
                if (cable.IsShown)
                    DrawCable(overlay, eye, cable.Start, cable.End, cable.IsLit || isAimed ? LitWidth : FaintWidth, isAimed ? s_AimedColor : cable.Color);
            }
            if (_hasPlug)
                overlay.AddHandle(_plugAt, Quaternion.Euler(45f, 0f, 45f), _plugRadius * (aimsAtPlug ? PlugSize * 1.4f : PlugSize), aimsAtPlug ? s_AimedColor : s_LitColor);
        }

        // While a new one is pulled.
        public void DrawPulled(EditOverlay overlay, Vector3 eye, Vector3 to)
        {
            if (_hasPlug)
                DrawCable(overlay, eye, _plugFrom, to, LitWidth, s_AimedColor);
        }

        public string PlugPath => _plug?.Path;

        static void DrawCable(EditOverlay overlay, Vector3 eye, Vector3 from, Vector3 to, float width, Color32 color)
        {
            Vector3 last = from;
            for (int i = 1; i <= Pieces; i++)
            {
                Vector3 next = PointBetween(from, to, i / (float)Pieces);
                overlay.AddCable(last, next, width, color);
                last = next;
            }
            // In the middle, where no object hides it, it shows which way the rule goes.
            Vector3 middle = PointBetween(from, to, 0.5f);
            Vector3 way = to - from;
            if (way.sqrMagnitude > 1e-6f)
                overlay.AddCableTip(middle, way.normalized, EditOverlay.HandleSizeAt(Vector3.Distance(eye, middle)) * TipSize, color);
        }
    }
}
