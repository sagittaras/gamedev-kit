using System;
using System.Collections.Generic;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Text.Unicode;
using Sagittaras.Persistence.Serialization;

namespace Sagittaras.Persistence.SystemTextJson
{
    /// <summary>
    ///     Writes the saves as JSON through System.Text.Json - the serializer for .NET projects outside Unity.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The default options indent the JSON, so the saves stay readable; include public fields next to the
    ///         properties, as state objects of games often consist of fields; write the floating point values
    ///         <c>NaN</c> and <c>Infinity</c> as named literals rather than refusing them; and leave letters of any
    ///         alphabet unescaped, so a player named in Czech reads as such in the file. The options can be replaced as
    ///         a whole through the constructor - start from <see cref="CreateDefaultOptions"/> to keep the defaults.
    ///     </para>
    ///     <para>
    ///         A trimmed or ahead-of-time compiled application cannot rely on reflection. Hand in options with the
    ///         source generated <see cref="JsonSerializerContext"/> of the persistent types as their type info resolver
    ///         - including the types of the persistent properties, as each property is written with its own type.
    ///     </para>
    /// </remarks>
    public class SystemTextJsonSaveSerializer : ISaveSerializer
    {
        /// <summary>
        ///     Options of the serializer.
        /// </summary>
        private readonly JsonSerializerOptions _options;

        /// <summary>
        ///     Options of the JSON objects holding the persistent properties, following <see cref="_options"/>.
        /// </summary>
        private readonly JsonNodeOptions _nodeOptions;

        /// <summary>
        ///     Options of parsing those objects, following <see cref="_options"/>.
        /// </summary>
        private readonly JsonDocumentOptions _documentOptions;

        /// <summary>
        ///     Creates the serializer with <see cref="CreateDefaultOptions"/>.
        /// </summary>
        public SystemTextJsonSaveSerializer() : this(CreateDefaultOptions())
        {
        }

        /// <summary>
        ///     Creates the serializer with the given options.
        /// </summary>
        /// <param name="options">Options of System.Text.Json.</param>
        public SystemTextJsonSaveSerializer(JsonSerializerOptions options)
        {
            _options = options;
            _nodeOptions = new JsonNodeOptions { PropertyNameCaseInsensitive = options.PropertyNameCaseInsensitive };
            _documentOptions = new JsonDocumentOptions
            {
                AllowTrailingCommas = options.AllowTrailingCommas,
                CommentHandling = options.ReadCommentHandling,
                MaxDepth = options.MaxDepth,
            };
        }

        /// <summary>
        ///     Creates the options the parameterless constructor uses.
        /// </summary>
        /// <returns>Returns new options, free to be adjusted.</returns>
        public static JsonSerializerOptions CreateDefaultOptions()
        {
            return new JsonSerializerOptions
            {
                WriteIndented = true,
                IncludeFields = true,
                NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals,
                Encoder = JavaScriptEncoder.Create(UnicodeRanges.All),
            };
        }

        /// <inheritdoc />
        public string Serialize(object? value, Type type)
        {
            return JsonSerializer.Serialize(value, type, _options);
        }

        /// <inheritdoc />
        public object? Deserialize(string data, Type type)
        {
            return JsonSerializer.Deserialize(data, type, _options);
        }

        /// <inheritdoc />
        public string SerializeMembers(IReadOnlyList<SaveMember> members)
        {
            JsonObject json = new(_nodeOptions);
            foreach (SaveMember member in members)
            {
                json[member.Name] = JsonSerializer.SerializeToNode(member.Value, member.Type, _options);
            }

            return json.ToJsonString(_options);
        }

        /// <inheritdoc />
        /// <exception cref="JsonException">Thrown when the text is not JSON, or not a JSON object.</exception>
        public ISaveMemberReader DeserializeMembers(string data)
        {
            JsonNode? node = JsonNode.Parse(data, _nodeOptions, _documentOptions);

            return node is JsonObject json
                ? new Reader(json, _options)
                : throw new JsonException("The section is not a JSON object, so it holds no named values to read.");
        }

        /// <summary>
        ///     Reads the values of a parsed JSON object, converting each on request.
        /// </summary>
        private sealed class Reader : ISaveMemberReader
        {
            /// <summary>
            ///     The parsed object.
            /// </summary>
            private readonly JsonObject _json;

            /// <summary>
            ///     Options converting the values.
            /// </summary>
            private readonly JsonSerializerOptions _options;

            /// <summary>
            ///     Creates the reader.
            /// </summary>
            /// <param name="json">The parsed object.</param>
            /// <param name="options">Options converting the values.</param>
            public Reader(JsonObject json, JsonSerializerOptions options)
            {
                _json = json;
                _options = options;
            }

            /// <inheritdoc />
            public bool TryRead(string name, Type type, out object? value)
            {
                if (!_json.TryGetPropertyValue(name, out JsonNode? node))
                {
                    value = null;
                    return false;
                }

                value = node?.Deserialize(type, _options);
                return true;
            }
        }
    }
}
