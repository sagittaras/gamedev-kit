#nullable enable
using System;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Sagittaras.Persistence.Unity.Serialization
{
    /// <summary>
    ///     Writes the common Unity structs by their components - vectors, quaternions and colors.
    /// </summary>
    /// <remarks>
    ///     Newtonsoft.Json writes a struct by its public fields and properties, and the Unity structs expose
    ///     derived values next to their components - <c>Vector3.normalized</c> is a <c>Vector3</c> again, which
    ///     Newtonsoft.Json refuses as a self-referencing loop. This converter writes a <c>Vector3</c> as
    ///     <c>{ "x": 1, "y": 2, "z": 3 }</c> and reads it back, and a component missing from the save reads as zero.
    /// </remarks>
    public sealed class UnityValueConverter : JsonConverter
    {
        /// <inheritdoc />
        public override bool CanConvert(Type objectType)
        {
            Type type = Nullable.GetUnderlyingType(objectType) ?? objectType;

            return type == typeof(Vector2) || type == typeof(Vector3) || type == typeof(Vector4)
                || type == typeof(Vector2Int) || type == typeof(Vector3Int)
                || type == typeof(Quaternion) || type == typeof(Color) || type == typeof(Color32);
        }

        /// <inheritdoc />
        public override void WriteJson(JsonWriter writer, object? value, JsonSerializer serializer)
        {
            JObject json = value switch
            {
                Vector2 v => new JObject { ["x"] = v.x, ["y"] = v.y },
                Vector3 v => new JObject { ["x"] = v.x, ["y"] = v.y, ["z"] = v.z },
                Vector4 v => new JObject { ["x"] = v.x, ["y"] = v.y, ["z"] = v.z, ["w"] = v.w },
                Vector2Int v => new JObject { ["x"] = v.x, ["y"] = v.y },
                Vector3Int v => new JObject { ["x"] = v.x, ["y"] = v.y, ["z"] = v.z },
                Quaternion q => new JObject { ["x"] = q.x, ["y"] = q.y, ["z"] = q.z, ["w"] = q.w },
                Color c => new JObject { ["r"] = c.r, ["g"] = c.g, ["b"] = c.b, ["a"] = c.a },
                Color32 c => new JObject { ["r"] = c.r, ["g"] = c.g, ["b"] = c.b, ["a"] = c.a },
                _ => throw new JsonSerializationException($"{nameof(UnityValueConverter)} cannot write '{value?.GetType()}'."),
            };

            json.WriteTo(writer);
        }

        /// <inheritdoc />
        public override object? ReadJson(JsonReader reader, Type objectType, object? existingValue, JsonSerializer serializer)
        {
            Type? underlying = Nullable.GetUnderlyingType(objectType);
            if (reader.TokenType == JsonToken.Null)
            {
                return underlying != null ? null : Activator.CreateInstance(objectType);
            }

            JObject json = JObject.Load(reader);
            Type type = underlying ?? objectType;

            return type switch
            {
                _ when type == typeof(Vector2) => new Vector2(Float(json, "x"), Float(json, "y")),
                _ when type == typeof(Vector3) => new Vector3(Float(json, "x"), Float(json, "y"), Float(json, "z")),
                _ when type == typeof(Vector4) => new Vector4(Float(json, "x"), Float(json, "y"), Float(json, "z"), Float(json, "w")),
                _ when type == typeof(Vector2Int) => new Vector2Int(Int(json, "x"), Int(json, "y")),
                _ when type == typeof(Vector3Int) => new Vector3Int(Int(json, "x"), Int(json, "y"), Int(json, "z")),
                _ when type == typeof(Quaternion) => new Quaternion(Float(json, "x"), Float(json, "y"), Float(json, "z"), Float(json, "w")),
                _ when type == typeof(Color) => new Color(Float(json, "r"), Float(json, "g"), Float(json, "b"), Float(json, "a")),
                _ when type == typeof(Color32) => new Color32(Byte(json, "r"), Byte(json, "g"), Byte(json, "b"), Byte(json, "a")),
                _ => throw new JsonSerializationException($"{nameof(UnityValueConverter)} cannot read '{objectType}'."),
            };
        }

        /// <summary>
        ///     Reads a floating point component, zero when missing.
        /// </summary>
        private static float Float(JObject json, string name)
        {
            return json.Value<float?>(name) ?? 0f;
        }

        /// <summary>
        ///     Reads an integer component, zero when missing.
        /// </summary>
        private static int Int(JObject json, string name)
        {
            return json.Value<int?>(name) ?? 0;
        }

        /// <summary>
        ///     Reads a byte component, zero when missing.
        /// </summary>
        private static byte Byte(JObject json, string name)
        {
            return json.Value<byte?>(name) ?? 0;
        }
    }
}
