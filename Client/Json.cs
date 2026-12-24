using System.ComponentModel;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace HideoutInteriors
{
    /// <summary>The kept files' JSON, written and read so files from the SPT 4 versions (made with Newtonsoft.Json) still load.</summary>
    internal static class Json
    {
        private static readonly JsonSerializerOptions compact = Options(false), indented = Options(true);

        public static string Write(object value, bool indent = false) => JsonSerializer.Serialize(value, indent ? indented : compact);

        // Nothing in it (an empty file): the default, as Newtonsoft gave.
        public static T Read<T>(string text) => string.IsNullOrWhiteSpace(text) ? default : JsonSerializer.Deserialize<T>(text, compact);

        private static JsonSerializerOptions Options(bool indent) => new JsonSerializerOptions
        {
            WriteIndented = indent,
            IncludeFields = true,
            PropertyNameCaseInsensitive = true,
            AllowTrailingCommas = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            NumberHandling = JsonNumberHandling.AllowReadingFromString | JsonNumberHandling.AllowNamedFloatingPointLiterals,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            TypeInfoResolver = new DefaultJsonTypeInfoResolver { Modifiers = { LeaveOutDefaults } },
        };

        // System.Text.Json only leaves out default(T): a [DefaultValue(1f)] of 1 is left out here.
        private static void LeaveOutDefaults(JsonTypeInfo type)
        {
            foreach (JsonPropertyInfo property in type.Properties)
                if (property.AttributeProvider?.GetCustomAttributes(typeof(DefaultValueAttribute), true) is { Length: > 0 } found)
                {
                    object usual = ((DefaultValueAttribute)found[0]).Value;
                    property.ShouldSerialize = (_, value) => !Equals(value, usual);
                }
        }
    }
}
