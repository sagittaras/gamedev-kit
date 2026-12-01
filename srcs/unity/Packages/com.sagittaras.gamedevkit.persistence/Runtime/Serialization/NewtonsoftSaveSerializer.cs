#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Sagittaras.Persistence.Serialization;

namespace Sagittaras.Persistence.Unity.Serialization
{
    /// <summary>
    ///     Writes the saves as JSON through Newtonsoft.Json - the serializer the Unity package uses by default.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Newtonsoft.Json comes from Unity's own <c>com.unity.nuget.newtonsoft-json</c> package, so the
    ///         persistent types may use its attributes - <c>[JsonProperty]</c>, <c>[JsonIgnore]</c>, converters -
    ///         and the settings can be replaced as a whole through the constructor.
    ///     </para>
    ///     <para>
    ///         The default settings indent the JSON, so the files stay readable in the Save Inspector and in a text
    ///         editor; know the values of the common Unity structs through <see cref="UnityValueConverter"/>; and
    ///         leave strings looking like dates as they are, rather than turning them into dates and back into a
    ///         differently formatted string.
    ///     </para>
    /// </remarks>
    public class NewtonsoftSaveSerializer : ISaveSerializer
    {
        /// <summary>
        ///     Serializer configured by the settings.
        /// </summary>
        private readonly JsonSerializer _serializer;

        /// <summary>
        ///     Creates the serializer with <see cref="CreateDefaultSettings"/>.
        /// </summary>
        public NewtonsoftSaveSerializer() : this(CreateDefaultSettings())
        {
        }

        /// <summary>
        ///     Creates the serializer with the given settings.
        /// </summary>
        /// <remarks>
        ///     Start from <see cref="CreateDefaultSettings"/> to keep what the defaults take care of.
        /// </remarks>
        /// <param name="settings">Settings of Newtonsoft.Json.</param>
        public NewtonsoftSaveSerializer(JsonSerializerSettings settings)
        {
            _serializer = JsonSerializer.Create(settings);
        }

        /// <summary>
        ///     Creates the settings the parameterless constructor uses.
        /// </summary>
        /// <returns>Returns new settings, free to be adjusted.</returns>
        public static JsonSerializerSettings CreateDefaultSettings()
        {
            return new JsonSerializerSettings
            {
                Formatting = Formatting.Indented,
                DateParseHandling = DateParseHandling.None,
                Converters = { new UnityValueConverter() },
            };
        }

        /// <inheritdoc />
        public string Serialize(object? value, Type type)
        {
            using StringWriter writer = new(CultureInfo.InvariantCulture);
            _serializer.Serialize(writer, value, type);

            return writer.ToString();
        }

        /// <inheritdoc />
        public object? Deserialize(string data, Type type)
        {
            using JsonTextReader reader = new(new StringReader(data));

            return _serializer.Deserialize(reader, type);
        }

        /// <inheritdoc />
        public string SerializeMembers(IReadOnlyList<SaveMember> members)
        {
            JObject json = new();
            foreach (SaveMember member in members)
            {
                json[member.Name] = member.Value == null ? JValue.CreateNull() : JToken.FromObject(member.Value, _serializer);
            }

            return json.ToString(_serializer.Formatting);
        }

        /// <inheritdoc />
        public ISaveMemberReader DeserializeMembers(string data)
        {
            using JsonTextReader reader = new(new StringReader(data)) { DateParseHandling = _serializer.DateParseHandling };

            return new Reader(JObject.Load(reader), _serializer);
        }

        /// <summary>
        ///     Reads the values of a parsed JSON object, converting each on request.
        /// </summary>
        private sealed class Reader : ISaveMemberReader
        {
            /// <summary>
            ///     The parsed object.
            /// </summary>
            private readonly JObject _json;

            /// <summary>
            ///     Serializer converting the values.
            /// </summary>
            private readonly JsonSerializer _serializer;

            /// <summary>
            ///     Creates the reader.
            /// </summary>
            /// <param name="json">The parsed object.</param>
            /// <param name="serializer">Serializer converting the values.</param>
            public Reader(JObject json, JsonSerializer serializer)
            {
                _json = json;
                _serializer = serializer;
            }

            /// <inheritdoc />
            public bool TryRead(string name, Type type, out object? value)
            {
                if (!_json.TryGetValue(name, out JToken? token))
                {
                    value = null;
                    return false;
                }

                value = token.Type == JTokenType.Null ? null : token.ToObject(type, _serializer);
                return true;
            }
        }
    }
}
