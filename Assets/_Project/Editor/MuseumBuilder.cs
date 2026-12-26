using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using VrBaseline.Experiences;
using VrBaseline.Experiences.Rules;

namespace VrBaseline.Editor
{
    // Writes the museum experience from the platform templates: a stand for every base with its variants beside
    // it. Run it after changing platform.json; a test fails when a template is missing from the museum.
    public static class MuseumBuilder
    {
        const string PalettePath = "Assets/_Project/Config/ObjectPalette.asset";
        const float WallX = 4f;
        const float WallHeight = 3.2f;
        const float FirstStand = 2f;
        const float StandGap = 1.2f;
        const float PedestalHeight = 0.85f;
        const float TallItem = 1.6f;
        const float LabelWidth = 0.95f;
        const float BackWall = -3f;
        const float YardDepth = 40f;
        const float YardWidth = 36f;

        const string FloorColor = "#A9B1BA";
        const string WallColor = "#E1E5E9";
        const string PedestalColor = "#33373D";

        // These are looked at from the side they face, unlike tools, which point away from the hand.
        static readonly HashSet<string> s_FacingVisitor = new HashSet<string>
            { "goal", "ball-launcher", "seat", "chair", "holster", "sign", "score-board", "mirror", "rc-car" };

        static readonly HashSet<string> s_OnFloor = new HashSet<string>
            { "static", "door", "ladder", "pole", "pressure-plate", "table", "seat", "chair", "goal", "crate", "barrel", "physical", "load", "mirror", "rc-car" };

        // These fall over when they stand.
        static readonly HashSet<string> s_LyingDown = new HashSet<string> { "stick", "bow", "hunting-bow" };

        // Things an item needs to be tried out.
        static readonly Dictionary<string, string[]> s_Extras = new Dictionary<string, string[]>
        {
            ["juicer"] = new[] { "apple", "apple" },
            ["charging-station"] = new[] { "battery" },
            ["ammo-loader"] = new[] { EmptyMagazine },
            ["blaster"] = new[] { "magazine" },
            ["goal"] = new[] { "ball", "ball" },
            ["hunting-bow"] = new[] { "quiver" },
            ["pressure-plate"] = new[] { "crate" },
            ["drone"] = new[] { "drone-remote" },
            ["camera-drone"] = new[] { "drone-remote" },
            ["rc-car"] = new[] { "car-remote" },
        };

        // Belongs in a hand, even when what it is for stands on the floor.
        const string RaisedExtra = "car-remote";
        const float RaisedWidth = 0.24f;
        const float ExtraGap = 0.12f;

        // Not a template: a magazine with nothing in it, so that there is something to load.
        const string EmptyMagazine = "magazine:empty";

        // Too big for a stand; they wait in the yard behind the hall. Its jib must not reach the hall.
        const string Platform = "hover-platform";
        const float PlatformAt = 6f;
        const string Crane = "crane";
        const float CraneAt = 20f;

        sealed class Side
        {
            public float X;
            public float LookYaw;
            public float End = FirstStand;

            public Vector3 Outward => X < 0f ? Vector3.right : Vector3.left;
        }

        [MenuItem("VrBaseline/Build Museum")]
        public static void Build()
        {
            string templates = Path.Combine(Application.streamingAssetsPath, ContentFiles.PlatformTemplates);
            var platform = ExperienceJson.ParseFile<TemplateLibrary>(File.ReadAllText(templates));
            var palette = AssetDatabase.LoadAssetAtPath<ObjectPalette>(PalettePath);
            var holder = new GameObject("Museum Measuring") { hideFlags = HideFlags.HideAndDontSave };
            try
            {
                ExperienceData museum = Generate(platform.templates, palette, holder.transform);
                string path = Path.Combine(Application.streamingAssetsPath, ContentFiles.ExperienceFile("museum"));
                File.WriteAllText(path, InlineNumbers(ExperienceJson.Write(museum)) + "\n");
                AssetDatabase.Refresh();
                Debug.Log($"Museum written with {museum.objects.Count} objects.");
            }
            finally
            {
                Object.DestroyImmediate(holder);
            }
        }

        static ExperienceData Generate(Dictionary<string, JObject> templates, ObjectPalette palette, Transform holder)
        {
            var museum = new ExperienceData { name = "Museum" };
            var resolver = new TemplateResolver(templates);
            var builder = new ObjectBuilder(resolver, palette, holder);
            var left = new Side { X = -WallX, LookYaw = 270f };
            var right = new Side { X = WallX, LookYaw = 90f };

            foreach (KeyValuePair<string, List<string>> stand in CollectStands(templates))
            {
                Side side = left.End <= right.End ? left : right;
                AddStand(museum, resolver, builder, side, stand.Key, stand.Value);
            }

            float end = Mathf.Max(left.End, right.End) + 1f;
            AddYard(museum, resolver, end);
            AddRoom(museum, end);
            AddRules(museum);
            return museum;
        }

        // Every template that is not based on another one, or that others are based on, gets its own stand.
        static Dictionary<string, List<string>> CollectStands(Dictionary<string, JObject> templates)
        {
            var parents = new HashSet<string>();
            foreach (JObject template in templates.Values)
                parents.Add(template.Value<string>("template") ?? "");

            var stands = new Dictionary<string, List<string>>();
            foreach (string id in templates.Keys)
            {
                if (IsStand(id, templates, parents) && id != Crane)
                    stands.Add(id, new List<string>());
            }
            foreach (string id in templates.Keys)
            {
                if (IsStand(id, templates, parents) || id == Crane)
                    continue;
                string parent = id;
                while (!stands.ContainsKey(parent))
                    parent = templates[parent].Value<string>("template");
                stands[parent].Add(id);
            }
            return stands;
        }

        // A variant of a variant (steering wheel) stays with its family instead of starting a stand.
        static bool IsStand(string id, Dictionary<string, JObject> templates, HashSet<string> parents)
        {
            string parent = templates[id].Value<string>("template") ?? "";
            bool addsAbility = templates[id]["behaviours"] is JObject;
            return parent.Length == 0 || parents.Contains(id) && addsAbility && parent == "grabbable";
        }

        static void AddStand(ExperienceData museum, TemplateResolver resolver, ObjectBuilder builder, Side side, string id, List<string> variants)
        {
            float start = side.End;
            var items = new List<string> { id };
            items.AddRange(variants);
            items.Remove(Platform);
            float at = start;
            foreach (string item in items)
                at = AddItem(museum, resolver, builder, side, item, at);
            at = Mathf.Max(at, start + 1.6f);

            float center = (start + at) * 0.5f;
            ObjectData data = resolver.ResolveTemplate(id);
            var board = new Vector3(side.X, 2.65f, center) + side.Outward * 0.12f;
            float width = Mathf.Min(at - start, 2.6f);
            museum.objects["board-" + id] = Board(board, side.LookYaw + 180f, new Vector2(width, 0.62f), data.name, data.description, 0.13f, 0.075f);
            side.End = at + StandGap;
        }

        static float AddItem(ExperienceData museum, TemplateResolver resolver, ObjectBuilder builder, Side side, string id, float at)
        {
            ObjectData data = resolver.ResolveTemplate(id);
            float yaw = side.LookYaw + (s_FacingVisitor.Contains(id) ? 180f : 0f);
            var rotation = new Vector3(0f, yaw % 360f, s_LyingDown.Contains(id) ? 90f : 0f);
            if (!TryMeasure(builder, id, data, rotation, out Bounds bounds))
                return at;

            string[] extras = s_Extras.TryGetValue(id, out string[] needed) ? needed : new string[0];
            var extraBounds = new Bounds[extras.Length];
            float extraWidth = 0f;
            for (int i = 0; i < extras.Length; i++)
            {
                string template = TemplateOf(extras[i]);
                TryMeasure(builder, template, resolver.ResolveTemplate(template), Vector3.zero, out extraBounds[i]);
                extraWidth += extraBounds[i].size.z + ExtraGap;
            }
            float width = Mathf.Max(0.75f, bounds.size.z + extraWidth + 0.3f);
            float center = at + width * 0.5f;
            bool onFloor = s_OnFloor.Contains(id);
            // Would hide a label above it, so the label goes beside it.
            bool tall = onFloor && bounds.size.y > TallItem;
            float ground = onFloor ? 0.005f : PedestalHeight + 0.005f;
            float depth = Mathf.Max(0.45f, bounds.size.x + 0.1f);
            float x = side.X + side.Outward.x * (0.35f + depth * 0.5f);

            if (!onFloor)
            {
                museum.objects["pedestal-" + id] = Block(new Vector3(x, PedestalHeight * 0.5f, center),
                    new Vector3(depth, PedestalHeight, Mathf.Max(0.45f, bounds.size.z + extraWidth + 0.1f)), PedestalColor);
            }

            var position = new Vector3(x - bounds.center.x, ground - bounds.min.y, center - extraWidth * 0.5f - bounds.center.z);
            var placed = new JObject
            {
                ["template"] = id,
                ["position"] = Vector(position),
                ["rotation"] = Vector(rotation),
            };
            if (id == "sign")
                placed["children"] = Words("words", "Edit me", 0.12f, 0.9f, true);
            museum.objects["item-" + id] = placed;
            AddLamp(museum, id, data, new Vector3(side.X + side.Outward.x * 0.2f, 0f, center), Mathf.Max(ground + bounds.size.y + 0.15f, 1.25f));

            float z = center + (bounds.size.z - extraWidth) * 0.5f;
            for (int i = 0; i < extras.Length; i++)
            {
                Bounds extra = extraBounds[i];
                z += ExtraGap + extra.size.z * 0.5f;
                bool raised = onFloor && extras[i] == RaisedExtra;
                float below = raised ? PedestalHeight + 0.005f : ground;
                // Against the wall, out of the way of a car.
                float extraX = raised ? side.X + side.Outward.x * (RaisedWidth * 0.5f + 0.03f) : onFloor ? x + side.Outward.x * 0.5f : x;
                if (raised)
                    museum.objects[$"pedestal-{id}-{i + 1}"] = Block(new Vector3(extraX, PedestalHeight * 0.5f, z), new Vector3(RaisedWidth, PedestalHeight, RaisedWidth), PedestalColor);
                var companion = new JObject
                {
                    ["template"] = TemplateOf(extras[i]),
                    ["position"] = Vector(new Vector3(extraX - extra.center.x, below - extra.min.y + 0.01f, z - extra.center.z)),
                };
                if (extras[i] == EmptyMagazine)
                    companion["behaviours"] = JObject.Parse("{ \"resource\": { \"settings\": { \"amount\": 0 } } }");
                museum.objects[$"extra-{id}-{i + 1}"] = companion;
                z += extra.size.z * 0.5f;
            }

            float labelY = Mathf.Clamp(ground + bounds.size.y + 0.5f, 1.55f, 1.95f);
            float labelWidth = Mathf.Min(width - 0.06f, LabelWidth);
            if (tall)
            {
                labelY = 1.55f;
                labelWidth = LabelWidth;
                width += LabelWidth;
            }
            Vector3 label = new Vector3(side.X, labelY, tall ? at + width - LabelWidth * 0.5f : center) + side.Outward * 0.06f;
            museum.objects["label-" + id] = Board(label, side.LookYaw + 180f, new Vector2(labelWidth, 0.4f), data.name, data.description, 0.06f, 0.04f);
            return at + width;
        }

        static string TemplateOf(string extra) => extra == EmptyMagazine ? "magazine" : extra;

        // Controls light a lamp, so there is something to control.
        static void AddLamp(ExperienceData museum, string id, ObjectData data, Vector3 wall, float height)
        {
            string output = data.behaviours.ContainsKey("mechanism") ? "mechanism.value"
                : data.behaviours.ContainsKey("pressable") ? "pressable.value"
                : data.behaviours.ContainsKey("joystick") ? "joystick.forward" : null;
            if (output == null)
                return;
            museum.objects["lamp-" + id] = new JObject
            {
                ["template"] = "lamp",
                ["position"] = Vector(new Vector3(wall.x, Mathf.Min(height, 2.1f), wall.z + 0.3f)),
            };
            museum.links["lamp-" + id] = new LinkData { from = $"item-{id}:{output}", to = $"lamp-{id}:light.intensity" };
        }

        static void AddYard(ExperienceData museum, TemplateResolver resolver, float end)
        {
            AddYardItem(museum, resolver, Platform, new Vector3(0f, 0.05f, end + PlatformAt), new Vector3(-2.2f, 1.4f, end + PlatformAt));
            AddYardItem(museum, resolver, Crane, new Vector3(0f, 0f, end + CraneAt), new Vector3(-2.6f, 1.4f, end + CraneAt - 3.5f));
            AddLoad(museum, 1, new Vector3(-3f, 0.505f, end + CraneAt + 8f), "#C8372D");
            AddLoad(museum, 2, new Vector3(2.5f, 0.505f, end + CraneAt + 10f), "#4C7DB8");
        }

        static void AddYardItem(ExperienceData museum, TemplateResolver resolver, string id, Vector3 position, Vector3 label)
        {
            ObjectData data = resolver.ResolveTemplate(id);
            museum.objects["item-" + id] = new JObject { ["template"] = id, ["position"] = Vector(position) };
            museum.objects["label-" + id] = Board(label, 180f, new Vector2(1.4f, 0.6f), data.name, data.description, 0.1f, 0.05f);
        }

        // Something for the crane to lift.
        static void AddLoad(ExperienceData museum, int number, Vector3 position, string color)
        {
            museum.objects[$"extra-{Crane}-{number}"] = new JObject
            {
                ["template"] = "load",
                ["position"] = Vector(position),
                ["color"] = color,
            };
        }

        static void AddRoom(ExperienceData museum, float end)
        {
            float depth = end - BackWall;
            float middle = (end + BackWall) * 0.5f;
            museum.objects["floor"] = Block(new Vector3(0f, -0.1f, (BackWall + end + YardDepth) * 0.5f), new Vector3(YardWidth, 0.2f, depth + YardDepth), FloorColor);
            museum.objects["wall-left"] = Block(new Vector3(-WallX - 0.1f, WallHeight * 0.5f, middle), new Vector3(0.2f, WallHeight, depth), WallColor);
            museum.objects["wall-right"] = Block(new Vector3(WallX + 0.1f, WallHeight * 0.5f, middle), new Vector3(0.2f, WallHeight, depth), WallColor);
            museum.objects["wall-back"] = Block(new Vector3(0f, WallHeight * 0.5f, BackWall - 0.1f), new Vector3(WallX * 2f + 0.4f, WallHeight, 0.2f), WallColor);
            museum.objects["welcome"] = Board(new Vector3(0f, 2.75f, 4.5f), 180f, new Vector2(3f, 0.8f), "Museum",
                "Every base object and what can be made from it. Pick things up, press them, climb them. Nothing here can break.", 0.2f, 0.07f);
        }

        // Behind the visitor: what templates cannot show, because rules belong to the experience.
        static void AddRules(ExperienceData museum)
        {
            museum.objects["board-rules"] = Board(new Vector3(0f, 2.65f, BackWall + 0.12f), 0f, new Vector2(3.4f, 0.62f), "Rules",
                "When something happens, do something. Hold B to edit, then open Rules to see how these work.", 0.13f, 0.075f);

            museum.values["presses"] = new GameValueData();
            AddRuleStand(museum, "count", -1.5f, "Count", "Every press counts. The third one is worth a party.");
            museum.objects["count"] = Placed("button", new Vector3(-1.5f, PedestalHeight + 0.015f, BackWall + 0.4f));
            museum.objects["count-board"] = Board(new Vector3(-1.5f, 1.2f, BackWall + 0.06f), 0f, new Vector2(0.6f, 0.22f), "", "", 0.1f, 0.05f);
            museum.objects["count-board"]["children"] = Words("words", "Presses #", 0.09f, 0.54f, true);
            museum.objects["count-board"]["children"]["words"]["behaviours"]["text"]["settings"]["value"] = "presses";
            museum.objects["count-party"] = new JObject { ["position"] = Vector(new Vector3(-1.5f, 1.4f, BackWall + 0.4f)), ["behaviours"] = new JObject { ["confetti"] = new JObject() } };
            AddRule(museum, "count", "{ 'name': 'Count the presses', 'when': [{ 'target': 'count', 'port': 'pressable.pressed' }], 'do': [{ 'kind': 'Value', 'value': 'presses' }] }");
            AddRule(museum, "party", @"{ 'name': 'Every third press', 'when': [{ 'kind': 'Value', 'value': 'presses', 'number': 3 }],
                'do': [{ 'target': 'count-party', 'port': 'confetti.play' }, { 'kind': 'Wait' }, { 'kind': 'Value', 'value': 'presses', 'change': 'SetTo', 'number': 0 }] }");

            AddRuleStand(museum, "view", 0f, "Look around", "Changes how you see, for a few seconds. Never the same twice in a row.");
            museum.objects["view"] = Placed("button", new Vector3(0f, PedestalHeight + 0.015f, BackWall + 0.4f));
            AddRule(museum, "view", @"{ 'name': 'Another view', 'when': [{ 'target': 'view', 'port': 'pressable.pressed' }], 'random': true, 'do': [
                { 'kind': 'Edges', 'target': '@player', 'edges': 'Blood', 'strength': 0.7, 'lasts': 4 }, { 'kind': 'Edges', 'target': '@player', 'edges': 'Dark', 'strength': 0.7, 'lasts': 4 },
                { 'kind': 'Edges', 'target': '@player', 'edges': 'Toxic', 'strength': 0.7, 'lasts': 4 }, { 'kind': 'Edges', 'target': '@player', 'edges': 'Radiation', 'strength': 0.7, 'lasts': 4 },
                { 'kind': 'Filter', 'target': '@player', 'filter': 'NightVision', 'strength': 1, 'lasts': 5 }, { 'kind': 'Filter', 'target': '@player', 'filter': 'Pixels', 'strength': 1, 'lasts': 5 },
                { 'kind': 'Filter', 'target': '@player', 'filter': 'BlackAndWhite', 'strength': 1, 'lasts': 5 }, { 'kind': 'Filter', 'target': '@player', 'filter': 'HueShift', 'strength': 1, 'lasts': 5 },
                { 'kind': 'Filter', 'target': '@player', 'filter': 'HueCycle', 'strength': 1, 'lasts': 5 }, { 'kind': 'Filter', 'target': '@player', 'filter': 'Fisheye', 'strength': 1, 'lasts': 5 },
                { 'kind': 'Filter', 'target': '@player', 'filter': 'XRay', 'strength': 1, 'lasts': 5 }] }");

            AddRuleStand(museum, "shy", 1.5f, "Shy", "Turns red while you look at it.");
            museum.objects["shy"] = new JObject
            {
                ["name"] = "Shy ball", ["shape"] = "Sphere", ["size"] = Vector(new Vector3(0.24f, 0.24f, 0.24f)), ["color"] = "#4C7DB8",
                ["position"] = Vector(new Vector3(1.5f, PedestalHeight + 0.12f, BackWall + 0.4f)), ["behaviours"] = new JObject { ["gaze"] = new JObject() },
            };
            AddRule(museum, "shy", "{ 'name': 'Seen', 'when': [{ 'target': 'shy', 'port': 'gaze.seen' }], 'do': [{ 'kind': 'Paint', 'target': 'shy', 'color': '#D8453A' }] }");
            AddRule(museum, "shy-again", "{ 'name': 'Alone again', 'when': [{ 'target': 'shy', 'port': 'gaze.lost' }], 'do': [{ 'kind': 'Paint', 'target': 'shy', 'color': '#4C7DB8' }] }");
        }

        static void AddRuleStand(ExperienceData museum, string id, float x, string title, string text)
        {
            museum.objects["pedestal-" + id] = Block(new Vector3(x, PedestalHeight * 0.5f, BackWall + 0.4f), new Vector3(0.5f, PedestalHeight, 0.5f), PedestalColor);
            museum.objects["label-" + id] = Board(new Vector3(x, 1.7f, BackWall + 0.06f), 0f, new Vector2(LabelWidth, 0.4f), title, text, 0.06f, 0.04f);
        }

        static JObject Placed(string template, Vector3 position) => new JObject { ["template"] = template, ["position"] = Vector(position) };

        static void AddRule(ExperienceData museum, string id, string json) => museum.rules[id] = ExperienceJson.To<RuleData>(JObject.Parse(json));

        static JObject Block(Vector3 position, Vector3 size, string color) => new JObject
        {
            ["template"] = "static",
            ["position"] = Vector(position),
            ["size"] = Vector(size),
            ["color"] = color,
        };

        static JObject Board(Vector3 position, float yaw, Vector2 size, string title, string text, float titleSize, float textSize)
        {
            float titleY = size.y * 0.5f - titleSize * 0.95f;
            var children = Words("words", title, titleSize, size.x - 0.06f, true, titleY);
            float textY = (titleY - titleSize * 0.6f - size.y * 0.5f) * 0.5f;
            children["text"] = Words("text", text, textSize, size.x - 0.06f, false, textY)["text"];
            return new JObject
            {
                ["template"] = "sign",
                ["position"] = Vector(position),
                ["rotation"] = Vector(new Vector3(0f, yaw % 360f, 0f)),
                ["size"] = Vector(new Vector3(size.x, size.y, 0.02f)),
                ["solid"] = false,
                ["children"] = children,
            };
        }

        static JObject Words(string part, string text, float size, float width, bool bold, float y = 0f) => new JObject
        {
            [part] = new JObject
            {
                ["position"] = Vector(new Vector3(0f, y, 0.012f)),
                ["behaviours"] = new JObject
                {
                    ["text"] = new JObject
                    {
                        ["settings"] = new JObject { ["text"] = text, ["size"] = Round(size), ["width"] = Round(width), ["bold"] = bold },
                    },
                },
            },
        };

        // Size as it will stand in the museum. Text is left out; false when there is nothing to see.
        static bool TryMeasure(ObjectBuilder builder, string id, ObjectData data, Vector3 rotation, out Bounds bounds)
        {
            bounds = default;
            GameObject built = builder.Build(id, data).gameObject;
            built.transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(rotation));
            bool any = false;
            foreach (MeshFilter shape in built.GetComponentsInChildren<MeshFilter>(true))
            {
                if (shape.sharedMesh == null || shape.GetComponent<TMPro.TMP_Text>() != null)
                    continue;
                Bounds local = shape.sharedMesh.bounds;
                for (int corner = 0; corner < 8; corner++)
                {
                    var sign = new Vector3((corner & 1) * 2 - 1, (corner & 2) - 1, (corner >> 1 & 2) - 1);
                    Vector3 point = shape.transform.TransformPoint(local.center + Vector3.Scale(local.extents, sign));
                    if (any)
                        bounds.Encapsulate(point);
                    else
                        bounds = new Bounds(point, Vector3.zero);
                    any = true;
                }
            }
            Object.DestroyImmediate(built);
            return any;
        }

        static JArray Vector(Vector3 value) => new JArray(Round(value.x), Round(value.y), Round(value.z));

        static double Round(float value) => System.Math.Round(value, 3);

        // [x, y, z] on one line, as in the files written by hand.
        static string InlineNumbers(string json) =>
            Regex.Replace(json, @"\[\s+([-\d.E,\s]+?)\s+\]", match => "[" + Regex.Replace(match.Groups[1].Value, @"\s+", " ") + "]");
    }
}
