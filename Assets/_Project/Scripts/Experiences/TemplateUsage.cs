using System.Collections.Generic;
using System.Reflection;
using Newtonsoft.Json.Linq;
using VrBaseline.Behaviours.Catalog;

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
                string type = behaviour.Value.Value<string>("type");
                if (string.IsNullOrEmpty(type))
                    type = behaviour.Name;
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
