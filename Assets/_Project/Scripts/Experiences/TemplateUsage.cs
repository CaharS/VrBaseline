using System.Collections.Generic;
using System.Reflection;
using Newtonsoft.Json.Linq;
using VrBaseline.Behaviours.Catalog;
using VrBaseline.Experiences.Rules;

namespace VrBaseline.Experiences
{
    // Finds every template an experience needs, so personal ones can travel inside its file.
    public static class TemplateUsage
    {
        public static HashSet<string> Collect(ExperienceData experience, TemplateResolver resolver)
        {
            var used = new HashSet<string>();
            foreach (JObject node in experience.objects.Values)
                Visit(node, resolver, used);
            return used;
        }

        // What a single template needs.
        public static HashSet<string> Collect(JObject template, TemplateResolver resolver)
        {
            var used = new HashSet<string>();
            Visit(template, resolver, used);
            return used;
        }

        // The same experience together with the templates of this library it uses. Later edits do not reach it.
        public static ExperienceData Include(IReadOnlyDictionary<string, JObject> library, ExperienceData experience, TemplateResolver resolver)
        {
            var templates = new Dictionary<string, JObject>(experience.templates);
            foreach (string id in Collect(experience, resolver))
            {
                if (!templates.ContainsKey(id) && library.TryGetValue(id, out JObject template))
                    templates.Add(id, template);
            }
            return new ExperienceData
            {
                name = experience.name,
                settings = experience.settings,
                spawn = experience.spawn,
                environment = experience.environment,
                templates = templates,
                objects = new Dictionary<string, JObject>(experience.objects),
                links = new Dictionary<string, LinkData>(experience.links),
                rules = new Dictionary<string, RuleData>(experience.rules),
                values = new Dictionary<string, GameValueData>(experience.values),
            };
        }

        // Every behaviour the experience needs, with the version it is made for. Ones this platform does not
        // know are listed too, so another player's library can warn before opening it.
        public static Dictionary<string, int> CollectBehaviours(ExperienceData experience, TemplateResolver resolver)
        {
            var used = new SortedDictionary<string, int>(System.StringComparer.Ordinal);
            foreach (JObject node in experience.objects.Values)
                VisitBehaviours(node, used);
            foreach (string id in Collect(experience, resolver))
            {
                if (resolver.TryGetTemplate(id, out JObject template))
                    VisitBehaviours(template, used);
            }
            return new Dictionary<string, int>(used);
        }

        static void VisitBehaviours(JObject node, SortedDictionary<string, int> used)
        {
            if (node["behaviours"] is JObject behaviours)
            {
                foreach (JProperty behaviour in behaviours.Properties())
                {
                    string type = TypeOf(behaviour);
                    int version = BehaviourCatalog.TryGet(type, out BehaviourDefinition definition)
                        ? definition.Version
                        : behaviour.Value.Value<int?>("version") ?? 1;
                    if (!used.TryGetValue(type, out int known) || known < version)
                        used[type] = version;
                }
            }
            if (!(node["children"] is JObject children))
                return;
            foreach (JProperty child in children.Properties())
                VisitBehaviours((JObject)child.Value, used);
        }

        static string TypeOf(JProperty behaviour)
        {
            string type = behaviour.Value.Value<string>("type");
            return string.IsNullOrEmpty(type) ? behaviour.Name : type;
        }

        static void Visit(JObject node, TemplateResolver resolver, HashSet<string> used)
        {
            Use(node.Value<string>("template"), resolver, used);
            if (node["children"] is JObject children)
            {
                foreach (JProperty child in children.Properties())
                    Visit((JObject)child.Value, resolver, used);
            }
            if (!(node["behaviours"] is JObject behaviours))
                return;
            foreach (JProperty behaviour in behaviours.Properties())
            {
                string type = TypeOf(behaviour);
                if (!(behaviour.Value["settings"] is JObject settings) || !BehaviourCatalog.TryGet(type, out BehaviourDefinition definition))
                    continue;
                foreach (FieldInfo field in definition.SettingsType.GetFields())
                {
                    if (field.IsDefined(typeof(TemplateIdAttribute)))
                        Use(settings.Value<string>(field.Name), resolver, used);
                }
            }
        }

        static void Use(string id, TemplateResolver resolver, HashSet<string> used)
        {
            if (string.IsNullOrEmpty(id) || !used.Add(id))
                return;
            if (resolver.TryGetTemplate(id, out JObject template))
                Visit(template, resolver, used);
        }
    }
}
