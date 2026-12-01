using AwesomeAssertions;
using Sagittaras.Persistence;
using Sagittaras.Persistence.Building;
using Sagittaras.Persistence.Storage;
using Sagittaras.Persistence.SystemTextJson;
using Sagittaras.Tests.Persistence.Fixtures;

namespace Sagittaras.Tests.Persistence.Building;

public class SaveRegistryBuilderTest
{
    private readonly SaveRegistryBuilder _builder = new();

    public SaveRegistryBuilderTest()
    {
        _builder.WithStorage(new MemorySaveStorage()).WithSerializer(new SystemTextJsonSaveSerializer());
    }

    /// <summary>
    ///     Verify that the manager cannot be built without a storage - there would be nowhere to save to.
    /// </summary>
    [Fact]
    public void Build_RequiresStorage()
    {
        Action building = () => new SaveRegistryBuilder().WithSerializer(new SystemTextJsonSaveSerializer()).Build();

        building.Should().Throw<InvalidOperationException>().WithMessage("*storage*");
    }

    /// <summary>
    ///     Verify that the manager cannot be built without a serializer, as the package ships none.
    /// </summary>
    [Fact]
    public void Build_RequiresSerializer()
    {
        Action building = () => new SaveRegistryBuilder().WithStorage(new MemorySaveStorage()).Build();

        building.Should().Throw<InvalidOperationException>().WithMessage("*serializer*");
    }

    /// <summary>
    ///     Verify that the built manager holds the keys in the order of registration.
    /// </summary>
    [Fact]
    public void Build_HandsTheRegistrationsToTheManager()
    {
        ISaveManager manager = _builder
            .Register("profile", () => new PlayerProfile())
            .Register("audio", () => new AudioSettings())
            .Build();

        manager.Keys.Should().Equal("profile", "audio");
    }

    /// <summary>
    ///     Verify that the registrations are copied, so a later one does not reach a manager already built.
    /// </summary>
    [Fact]
    public void Build_CopiesTheRegistrations()
    {
        ISaveManager manager = _builder.Register("profile", () => new PlayerProfile()).Build();

        _builder.Register("audio", () => new AudioSettings());

        manager.Keys.Should().Equal("profile");
    }

    /// <summary>
    ///     Verify that a key is refused a second time, case or no case.
    /// </summary>
    /// <remarks>
    ///     Keys end up as file names, and a part of the file systems would put both sections into the same file.
    /// </remarks>
    [Fact]
    public void Register_RefusesKeyRegisteredTwice()
    {
        _builder.Register("profile", () => new PlayerProfile());

        Action registering = () => _builder.Register("PROFILE", () => new AudioSettings());

        registering.Should().Throw<InvalidOperationException>().WithMessage("*already registered*");
    }

    /// <summary>
    ///     Verify that a key unsafe as a file name, or reserved for the package, is refused.
    /// </summary>
    [Theory]
    [InlineData("")]
    [InlineData("a/b")]
    [InlineData("..")]
    [InlineData(".hidden")]
    [InlineData("trailing.")]
    [InlineData("with space")]
    [InlineData("_slot")]
    public void Register_RefusesInvalidKey(string key)
    {
        Action registering = () => _builder.Register(key, () => new PlayerProfile());

        registering.Should().Throw<ArgumentException>();
    }

    /// <summary>
    ///     Verify that a type registered without a key is registered under the key of its attribute.
    /// </summary>
    [Fact]
    public void Register_WithoutKey_UsesTheKeyOfTheAttribute()
    {
        ISaveManager manager = _builder.Register(() => new PlayerProfile()).Build();

        manager.Keys.Should().Equal("profile");
    }

    /// <summary>
    ///     Verify that a type without the attribute cannot be registered without a key.
    /// </summary>
    [Fact]
    public void Register_WithoutKey_RefusesTypeWithoutTheAttribute()
    {
        Action registering = () => _builder.Register(() => new AudioSettings());

        registering.Should().Throw<InvalidOperationException>().WithMessage("*PersistentClassAttribute*");
    }

    /// <summary>
    ///     Verify that a type with nothing to persist is refused when registered rather than saved empty.
    /// </summary>
    [Fact]
    public void Register_RefusesTypeWithNothingToPersist()
    {
        Action registering = () => _builder.Register("nothing", () => new NothingToPersist());

        registering.Should().Throw<InvalidOperationException>().WithMessage("*nothing to persist*");
    }

    /// <summary>
    ///     Verify that a type persisting through its properties and as a state object at once is refused.
    /// </summary>
    [Fact]
    public void Register_RefusesTypePersistingBothWays()
    {
        Action registering = () => _builder.Register("both", () => new PersistsBothWays());

        registering.Should().Throw<InvalidOperationException>().WithMessage("*one way only*");
    }

    /// <summary>
    ///     Verify that a type implementing ISaveable for two states is refused - its section could hold only one.
    /// </summary>
    [Fact]
    public void Register_RefusesTypeWithSeveralStates()
    {
        Action registering = () => _builder.Register("several", () => new SeveralStates());

        registering.Should().Throw<InvalidOperationException>().WithMessage("*several states*");
    }

    /// <summary>
    ///     Verify that a persistent property without a setter is refused - a loaded value could not be put back.
    /// </summary>
    [Fact]
    public void Register_RefusesPropertyWithoutSetter()
    {
        Action registering = () => _builder.Register("read-only", () => new ReadOnlyProperty());

        registering.Should().Throw<InvalidOperationException>().WithMessage("*no setter*");
    }

    /// <summary>
    ///     Verify that a persistent property without a getter is refused - there would be nothing to save.
    /// </summary>
    [Fact]
    public void Register_RefusesPropertyWithoutGetter()
    {
        Action registering = () => _builder.Register("write-only", () => new WriteOnlyProperty());

        registering.Should().Throw<InvalidOperationException>().WithMessage("*no getter*");
    }

    /// <summary>
    ///     Verify that two properties written under the same name are refused - only one could be read back.
    /// </summary>
    [Fact]
    public void Register_RefusesTwoPropertiesUnderOneName()
    {
        Action registering = () => _builder.Register("shared", () => new SharedName());

        registering.Should().Throw<InvalidOperationException>().WithMessage("*two properties under the name 'value'*");
    }

    /// <summary>
    ///     Verify that the discovery registers the attributed types of the assembly, abstract ones included, and
    ///     skips open generic types.
    /// </summary>
    [Fact]
    public void Discover_RegistersTheAttributedTypes()
    {
        ISaveManager manager = _builder.Discover(typeof(PlayerProfile).Assembly, _ => null).Build();

        manager.Keys.Should().BeEquivalentTo("profile", "inventory", "progress");
    }

    /// <summary>
    ///     Verify that the discovered types are resolved through the resolver, here to an implementation of an
    ///     abstract persistent type.
    /// </summary>
    [Fact]
    public void Discover_ResolvesTheInstancesThroughTheResolver()
    {
        MemorySaveStorage storage = new();
        StoryProgress progress = new() { Chapter = 3 };
        ISaveManager manager = new SaveRegistryBuilder()
            .WithStorage(storage)
            .WithSerializer(new SystemTextJsonSaveSerializer())
            .Discover(typeof(PlayerProfile).Assembly, type => type == typeof(Progress) ? progress : null)
            .Build();

        manager.Save("main");

        storage.GetKeys("main").Should().BeEquivalentTo("progress", SaveManager.SlotRecordKey);
    }
}
