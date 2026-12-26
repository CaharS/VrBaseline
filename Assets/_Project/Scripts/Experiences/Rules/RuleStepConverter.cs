using System;
using System.Collections;
using System.Reflection;
using Newtonsoft.Json;

namespace VrBaseline.Experiences.Rules
{
    // Writes only what is different from a new step: most of what a step can say is about other kinds of steps.
    // Lists are compared as a whole, so this cannot hide a change from a template.
    sealed class RuleStepConverter : JsonConverter
    {
        public override bool CanRead => false;

        public override bool CanConvert(Type type) => typeof(RuleStep).IsAssignableFrom(type);

        public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer)
        {
            object fresh = Activator.CreateInstance(value.GetType());
            writer.WriteStartObject();
            foreach (FieldInfo field in value.GetType().GetFields())
            {
                object now = field.GetValue(value);
                if (IsSame(now, field.GetValue(fresh)))
                    continue;
                writer.WritePropertyName(field.Name);
                serializer.Serialize(writer, now);
            }
            writer.WriteEndObject();
        }

        public override object ReadJson(JsonReader reader, Type type, object existing, JsonSerializer serializer) =>
            throw new NotSupportedException();

        static bool IsSame(object a, object b)
        {
            if (!(a is IList first) || !(b is IList second))
                return Equals(a, b);
            if (first.Count != second.Count)
                return false;
            for (int i = 0; i < first.Count; i++)
            {
                if (!Equals(first[i], second[i]))
                    return false;
            }
            return true;
        }
    }
}
