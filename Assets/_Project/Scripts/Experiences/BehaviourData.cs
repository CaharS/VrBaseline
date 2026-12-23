using System;
using Newtonsoft.Json.Linq;
using VrBaseline.Behaviours.Catalog;

namespace VrBaseline.Experiences
{
    // settings stay raw JSON: a behaviour this platform version does not know survives loading and saving.
    public class BehaviourData
    {
        // Empty: the key in ObjectData.behaviours is the type. Filled in only to have two of one type.
        public string type = "";
        public int version = 1;
        public bool enabled = true;
        public JObject settings = new JObject();

        public string TypeFor(string key) => string.IsNullOrEmpty(type) ? key : type;

        // A copy with every field filled in.
        public object ReadSettings(BehaviourDefinition definition) =>
            ExperienceJson.To(settings ?? new JObject(), definition.SettingsType);

        // Only what changed is written: settings this version does not know must survive.
        public void ChangeSettings(BehaviourDefinition definition, Action<object> edit)
        {
            object values = ReadSettings(definition);
            JObject before = ExperienceJson.From(values);
            edit(values);
            var changed = settings != null ? (JObject)settings.DeepClone() : new JObject();
            foreach (JProperty property in ExperienceJson.From(values).Properties())
            {
                if (!JToken.DeepEquals(before[property.Name], property.Value))
                    changed[property.Name] = property.Value.DeepClone();
            }
            settings = changed;
        }
    }
}
