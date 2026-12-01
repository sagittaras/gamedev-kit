using System.Text.Json;
using System.Text.Json.Nodes;
using Sagittaras.Persistence.Serialization;

namespace Sagittaras.Tests.Persistence.Fixtures;

/// <summary>
///     Adapter of the serializer contract over System.Text.Json.
/// </summary>
/// <remarks>
///     The package ships no serializer, so the tests bring one - and it doubles as the proof that the contract is
///     implementable over a library other than the Newtonsoft.Json of the Unity adapter. It is the adapter the
///     documentation shows for .NET projects.
/// </remarks>
public class JsonSaveSerializer : ISaveSerializer
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    public string Serialize(object? value, Type type)
    {
        return JsonSerializer.Serialize(value, type, Options);
    }

    public object? Deserialize(string data, Type type)
    {
        return JsonSerializer.Deserialize(data, type, Options);
    }

    public string SerializeMembers(IReadOnlyList<SaveMember> members)
    {
        JsonObject json = new();
        foreach (SaveMember member in members)
        {
            json[member.Name] = JsonSerializer.SerializeToNode(member.Value, member.Type, Options);
        }

        return json.ToJsonString(Options);
    }

    public ISaveMemberReader DeserializeMembers(string data)
    {
        return new Reader(JsonNode.Parse(data)!.AsObject());
    }

    private sealed class Reader : ISaveMemberReader
    {
        private readonly JsonObject _json;

        public Reader(JsonObject json)
        {
            _json = json;
        }

        public bool TryRead(string name, Type type, out object? value)
        {
            if (!_json.TryGetPropertyValue(name, out JsonNode? node))
            {
                value = null;
                return false;
            }

            value = node?.Deserialize(type, Options);
            return true;
        }
    }
}
