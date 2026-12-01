using System.Text.Json;
using System.Text.Json.Nodes;
using AwesomeAssertions;
using Sagittaras.Persistence;
using Sagittaras.Persistence.Attributes;
using Sagittaras.Persistence.Building;
using Sagittaras.Persistence.Serialization;
using Sagittaras.Persistence.Storage;
using Sagittaras.Persistence.SystemTextJson;

namespace Sagittaras.Tests.Persistence.SystemTextJson;

public class SystemTextJsonSaveSerializerTest
{
    public enum Mood
    {
        Calm,
        Angry,
    }

    public class Stats
    {
        public int Strength { get; set; }

        public List<string> Perks { get; set; } = new();
    }

    /// <summary>
    ///     A state object made of public fields, as state objects of games often are.
    /// </summary>
    public struct Position
    {
        public float X;

        public float Y;
    }

    [PersistentClass("hero")]
    public class Hero
    {
        [PersistentProperty]
        public string Name { get; set; } = "";

        [PersistentProperty]
        public Mood Mood { get; set; }

        [PersistentProperty]
        public Stats Stats { get; set; } = new();

        [PersistentProperty]
        public Position Position { get; set; }
    }

    private readonly SystemTextJsonSaveSerializer _serializer = new();

    private static SaveMember[] Members(params (string Name, object? Value)[] values)
    {
        return values.Select(value => new SaveMember(value.Name, value.Value?.GetType() ?? typeof(object), value.Value)).ToArray();
    }

    /// <summary>
    ///     Verify that named values of every kind survive a write and a read, each read as its own type.
    /// </summary>
    [Fact]
    public void Members_RoundTripValuesOfEveryKind()
    {
        SaveMember[] members =
        {
            new("Name", typeof(string), "Aria"),
            new("Level", typeof(int), 7),
            new("Mood", typeof(Mood), Mood.Angry),
            new("Tags", typeof(List<string>), new List<string> { "brave", "loud" }),
            new("Counters", typeof(Dictionary<string, int>), new Dictionary<string, int> { ["kills"] = 42 }),
            new("Stats", typeof(Stats), new Stats { Strength = 12, Perks = { "parry" } }),
            new("Title", typeof(string), null),
        };

        ISaveMemberReader reader = _serializer.DeserializeMembers(_serializer.SerializeMembers(members));

        Read<string>(reader, "Name").Should().Be("Aria");
        Read<int>(reader, "Level").Should().Be(7);
        Read<Mood>(reader, "Mood").Should().Be(Mood.Angry);
        Read<List<string>>(reader, "Tags").Should().Equal("brave", "loud");
        Read<Dictionary<string, int>>(reader, "Counters").Should().Contain("kills", 42);
        Read<Stats>(reader, "Stats").Perks.Should().Equal("parry");
        reader.TryRead("Title", typeof(string), out object? title).Should().BeTrue();
        title.Should().BeNull();
    }

    /// <summary>
    ///     Verify that the named values are written as one indented object with a property per name.
    /// </summary>
    [Fact]
    public void SerializeMembers_WritesAnIndentedObjectWithAPropertyPerName()
    {
        string json = _serializer.SerializeMembers(Members(("Level", 7), ("Name", "Aria")));

        JsonNode.Parse(json)!.AsObject().Select(property => property.Key).Should().Equal("Level", "Name");
        json.Should().Contain("\n  \"Level\": 7");
    }

    /// <summary>
    ///     Verify that a name the text does not hold is reported as missing rather than read as a default.
    /// </summary>
    [Fact]
    public void TryRead_OfMissingName_ReportsNone()
    {
        ISaveMemberReader reader = _serializer.DeserializeMembers("{ \"Level\": 7 }");

        reader.TryRead("Name", typeof(string), out object? value).Should().BeFalse();
        value.Should().BeNull();
    }

    /// <summary>
    ///     Verify that a string looking like a date stays the very same string.
    /// </summary>
    [Fact]
    public void Members_KeepStringsLookingLikeDates()
    {
        const string savedAt = "2026-12-01T10:00:00.0000000Z";

        ISaveMemberReader reader = _serializer.DeserializeMembers(_serializer.SerializeMembers(Members(("savedAt", savedAt))));

        Read<string>(reader, "savedAt").Should().Be(savedAt);
    }

    /// <summary>
    ///     Verify that a state object made of public fields survives, which System.Text.Json skips without the
    ///     default options.
    /// </summary>
    [Fact]
    public void State_OfPublicFields_RoundTrips()
    {
        string json = _serializer.Serialize(new Position { X = 1.5f, Y = -2f }, typeof(Position));

        ((Position)_serializer.Deserialize(json, typeof(Position))!).Should().Be(new Position { X = 1.5f, Y = -2f });
    }

    /// <summary>
    ///     Verify that NaN and infinity survive instead of being refused.
    /// </summary>
    [Fact]
    public void State_WithNamedFloatingPointValues_RoundTrips()
    {
        string json = _serializer.Serialize(new[] { double.NaN, double.PositiveInfinity }, typeof(double[]));

        ((double[])_serializer.Deserialize(json, typeof(double[]))!).Should().Equal(double.NaN, double.PositiveInfinity);
    }

    /// <summary>
    ///     Verify that letters outside ASCII are written as they are, so the save stays readable.
    /// </summary>
    [Fact]
    public void Serialize_LeavesLettersOfAnyAlphabetUnescaped()
    {
        _serializer.SerializeMembers(Members(("Name", "Žluťoučký kůň"))).Should().Contain("Žluťoučký kůň");
    }

    /// <summary>
    ///     Verify that a text holding anything but an object is refused as a set of named values.
    /// </summary>
    [Theory]
    [InlineData("[1, 2]")]
    [InlineData("42")]
    public void DeserializeMembers_RefusesTextThatIsNotAnObject(string data)
    {
        Action reading = () => _serializer.DeserializeMembers(data);

        reading.Should().Throw<JsonException>();
    }

    /// <summary>
    ///     Verify that options handed in are followed - nested names by the naming policy, names read regardless of
    ///     case when asked to.
    /// </summary>
    [Fact]
    public void Options_HandedIn_AreFollowed()
    {
        JsonSerializerOptions options = SystemTextJsonSaveSerializer.CreateDefaultOptions();
        options.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        options.PropertyNameCaseInsensitive = true;
        SystemTextJsonSaveSerializer serializer = new(options);

        string json = serializer.SerializeMembers(new[] { new SaveMember("Stats", typeof(Stats), new Stats { Strength = 3 }) });
        ISaveMemberReader reader = serializer.DeserializeMembers(json);

        json.Should().Contain("\"strength\": 3");
        reader.TryRead("stats", typeof(Stats), out object? stats).Should().BeTrue();
        ((Stats)stats!).Strength.Should().Be(3);
    }

    /// <summary>
    ///     Verify the adapter in the manager it is made for - a persistent object saved and loaded back.
    /// </summary>
    [Fact]
    public void SaveManager_RoundTripsThroughTheAdapter()
    {
        MemorySaveStorage storage = new();
        Hero saved = new() { Name = "Aria", Mood = Mood.Angry, Stats = new Stats { Strength = 9 }, Position = new Position { X = 3, Y = 4 } };
        new SaveRegistryBuilder().WithStorage(storage).WithSerializer(_serializer).Register(() => saved).Build().Save("main");

        Hero loaded = new();
        bool found = new SaveRegistryBuilder().WithStorage(storage).WithSerializer(_serializer).Register(() => loaded).Build().Load("main");

        found.Should().BeTrue();
        loaded.Name.Should().Be("Aria");
        loaded.Mood.Should().Be(Mood.Angry);
        loaded.Stats.Strength.Should().Be(9);
        loaded.Position.Should().Be(new Position { X = 3, Y = 4 });
    }

    private static T Read<T>(ISaveMemberReader reader, string name)
    {
        reader.TryRead(name, typeof(T), out object? value).Should().BeTrue();

        return (T)value!;
    }
}
