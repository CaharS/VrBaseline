using System;
using System.Globalization;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Linq;
using UnityEngine;
using VrBaseline.Experiences.Rules;

namespace VrBaseline.Experiences
{
    // JSON rules for everything saved: enums by name, vectors as [x, y, z], colours as "#RRGGBB".
    // Fields missing from a file keep the defaults of their class.
    public static class ExperienceJson
    {
        static readonly JsonSerializer s_Serializer = CreateSerializer();

        public static T Parse<T>(string json) where T : new() =>
            string.IsNullOrWhiteSpace(json) ? new T() : To<T>(JObject.Parse(json));

        public static T ParseFile<T>(string json) where T : new()
        {
            JObject file = JObject.Parse(json);
            ExperienceFormat.Upgrade(file);
            return To<T>(file);
        }

        public static string Write(object value)
        {
            using var text = new StringWriter(CultureInfo.InvariantCulture);
            using var writer = new JsonTextWriter(text) { Formatting = Formatting.Indented };
            s_Serializer.Serialize(writer, value);
            return text.ToString();
        }

        public static T To<T>(JObject json) => json.ToObject<T>(s_Serializer);

        public static object To(JObject json, Type type) => json.ToObject(type, s_Serializer);

        public static JObject From(object value) => JObject.FromObject(value, s_Serializer);

        static JsonSerializer CreateSerializer()
        {
            var serializer = new JsonSerializer
            {
                Culture = CultureInfo.InvariantCulture,
                NullValueHandling = NullValueHandling.Ignore,
                ObjectCreationHandling = ObjectCreationHandling.Replace,
            };
            serializer.Converters.Add(new StringEnumConverter());
            serializer.Converters.Add(new VectorConverter());
            serializer.Converters.Add(new ColorConverter());
            serializer.Converters.Add(new RuleStepConverter());
            return serializer;
        }

        sealed class VectorConverter : JsonConverter<Vector3>
        {
            public override void WriteJson(JsonWriter writer, Vector3 value, JsonSerializer serializer)
            {
                writer.WriteStartArray();
                writer.WriteValue(value.x);
                writer.WriteValue(value.y);
                writer.WriteValue(value.z);
                writer.WriteEndArray();
            }

            public override Vector3 ReadJson(JsonReader reader, Type objectType, Vector3 existing, bool hasExisting, JsonSerializer serializer)
            {
                JArray values = JArray.Load(reader);
                if (values.Count != 3)
                    throw new JsonSerializationException($"A vector needs 3 numbers, found {values.Count} at {reader.Path}.");
                return new Vector3(values[0].Value<float>(), values[1].Value<float>(), values[2].Value<float>());
            }
        }

        sealed class ColorConverter : JsonConverter<Color>
        {
            public override void WriteJson(JsonWriter writer, Color value, JsonSerializer serializer) =>
                writer.WriteValue("#" + (value.a < 1f ? ColorUtility.ToHtmlStringRGBA(value) : ColorUtility.ToHtmlStringRGB(value)));

            public override Color ReadJson(JsonReader reader, Type objectType, Color existing, bool hasExisting, JsonSerializer serializer)
            {
                if (reader.Value is string text && ColorUtility.TryParseHtmlString(text, out Color color))
                    return color;
                throw new JsonSerializationException($"'{reader.Value}' is not a colour like \"#FF8800\" at {reader.Path}.");
            }
        }
    }
}
