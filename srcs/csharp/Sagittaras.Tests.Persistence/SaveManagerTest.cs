using System.Text.Json.Nodes;
using AwesomeAssertions;
using Sagittaras.Persistence;
using Sagittaras.Persistence.Building;
using Sagittaras.Persistence.Storage;
using Sagittaras.Persistence.SystemTextJson;
using Sagittaras.Tests.Persistence.Fixtures;

namespace Sagittaras.Tests.Persistence;

public class SaveManagerTest
{
    private readonly MemorySaveStorage _storage = new();

    private readonly PlayerProfile _profile = new();

    private readonly Inventory _inventory = new();

    private SaveRegistryBuilder Builder()
    {
        SaveRegistryBuilder builder = new();
        builder.WithStorage(_storage).WithSerializer(new SystemTextJsonSaveSerializer());

        return builder;
    }

    private ISaveManager Manager()
    {
        return Builder()
            .Register("profile", () => _profile)
            .Register("inventory", () => _inventory)
            .Build();
    }

    /// <summary>
    ///     Verify that persistent properties of every kind survive a save and a load - including enums, lists,
    ///     dictionaries and a private property persisted under another name.
    /// </summary>
    [Fact]
    public void SaveAndLoad_RoundTripsPersistentProperties()
    {
        _profile.Name = "Aria";
        _profile.Level = 7;
        _profile.Difficulty = Difficulty.Hard;
        _profile.Achievements.Add("first-blood");
        _profile.Counters["kills"] = 42;
        _profile.SetCoins(150);
        ISaveManager manager = Manager();

        manager.Save("main");
        PlayerProfile loaded = new();
        Builder().Register("profile", () => loaded).Build().Load("main");

        loaded.Name.Should().Be("Aria");
        loaded.Level.Should().Be(7);
        loaded.Difficulty.Should().Be(Difficulty.Hard);
        loaded.Achievements.Should().Equal("first-blood");
        loaded.Counters.Should().Contain("kills", 42);
        loaded.GetCoins().Should().Be(150);
    }

    /// <summary>
    ///     Verify that the section of persistent properties is a single object holding a value per persistent
    ///     property under its name - and nothing else.
    /// </summary>
    /// <remarks>
    ///     The shape the original Spellborn package wrote, which keeps the saves it wrote loadable.
    /// </remarks>
    [Fact]
    public void Save_WritesAValuePerPersistentPropertyUnderItsName()
    {
        _profile.SetCoins(150);
        _profile.Transient = 5;

        Manager().Save("main", "profile");

        _storage.TryRead("main", "profile", out string? data).Should().BeTrue();
        JsonObject section = JsonNode.Parse(data!)!.AsObject();
        section.Select(member => member.Key).Should().BeEquivalentTo("Name", "Level", "Difficulty", "Achievements", "Counters", "gold");
        section["gold"]!.GetValue<int>().Should().Be(150);
    }

    /// <summary>
    ///     Verify that a value the save does not hold leaves the property as it is.
    /// </summary>
    /// <remarks>
    ///     What a property added in a later version of the game meets on an older save.
    /// </remarks>
    [Fact]
    public void Load_LeavesPropertiesTheSaveDoesNotHold()
    {
        _storage.Write("main", "profile", "{ \"Level\": 3 }");
        _profile.Name = "Kept";

        Manager().Load("main");

        _profile.Level.Should().Be(3);
        _profile.Name.Should().Be("Kept");
    }

    /// <summary>
    ///     Verify that a value the type no longer declares is ignored rather than refused.
    /// </summary>
    [Fact]
    public void Load_IgnoresValuesTheTypeNoLongerDeclares()
    {
        _storage.Write("main", "profile", "{ \"Level\": 3, \"Removed\": true }");

        Action loading = () => Manager().Load("main");

        loading.Should().NotThrow();
        _profile.Level.Should().Be(3);
    }

    /// <summary>
    ///     Verify that a state object of a reference type survives a save and a load.
    /// </summary>
    [Fact]
    public void SaveAndLoad_RoundTripsStateObject()
    {
        _inventory.Items.AddRange(new[] { "sword", "shield" });
        _inventory.Capacity = 20;

        Manager().Save("main");
        Inventory loaded = new();
        Builder().Register("inventory", () => loaded).Build().Load("main");

        loaded.Items.Should().Equal("sword", "shield");
        loaded.Capacity.Should().Be(20);
    }

    /// <summary>
    ///     Verify that a state object of a value type survives a save and a load.
    /// </summary>
    /// <remarks>
    ///     The state type is only known at runtime, and a value type is what an ahead-of-time compiled build
    ///     cannot close a generic over - the section reaches the interface methods instead.
    /// </remarks>
    [Fact]
    public void SaveAndLoad_RoundTripsStateObjectOfValueType()
    {
        AudioSettings audio = new() { Volume = 0.5f, Muted = true };
        Builder().Register("audio", () => audio).Build().Save("main");

        AudioSettings loaded = new();
        Builder().Register("audio", () => loaded).Build().Load("main");

        loaded.Volume.Should().Be(0.5f);
        loaded.Muted.Should().BeTrue();
    }

    /// <summary>
    ///     Verify that a persistent property inherited with a setter private to the base type is restored.
    /// </summary>
    [Fact]
    public void Load_RestoresInheritedPropertyWithPrivateSetter()
    {
        PrivateSetterDerived saved = new();
        saved.Change(9);
        Builder().Register("derived", () => saved).Build().Save("main");

        PrivateSetterDerived loaded = new();
        Builder().Register("derived", () => loaded).Build().Load("main");

        loaded.Value.Should().Be(9);
    }

    /// <summary>
    ///     Verify that the hooks come around the restore - the first sees the values before it, the second after.
    /// </summary>
    [Fact]
    public void Load_CallsTheHooksAroundTheRestore()
    {
        _storage.Write("main", "profile", "{ \"Level\": 3 }");
        _profile.Level = 1;

        Manager().Load("main");

        _profile.Calls.Should().Equal("before:1", "after:3");
    }

    /// <summary>
    ///     Verify that the hooks come even when the slot does not exist, and the load reports nothing was found.
    /// </summary>
    /// <remarks>
    ///     The first run of a game loads a slot that does not exist yet, and that is when data kept the old way
    ///     is to be picked up in the first hook.
    /// </remarks>
    [Fact]
    public void Load_OfMissingSlot_CallsTheHooksAndReportsNothingFound()
    {
        bool found = Manager().Load("main");

        found.Should().BeFalse();
        _profile.Calls.Should().Equal("before:0", "after:0");
    }

    /// <summary>
    ///     Verify that the load reports a state was found when the slot holds one for any of the objects.
    /// </summary>
    [Fact]
    public void Load_ReportsFoundWhenTheSlotHoldsAState()
    {
        _storage.Write("main", "inventory", "{ \"Items\": [], \"Capacity\": 1 }");

        Manager().Load("main").Should().BeTrue();
    }

    /// <summary>
    ///     Verify that an object whose instance does not resolve is neither saved nor loaded, nor called back.
    /// </summary>
    [Fact]
    public void SaveAndLoad_SkipObjectsThatDoNotResolve()
    {
        PlayerProfile? current = null;
        ISaveManager manager = Builder().Register("profile", () => current).Register("inventory", () => _inventory).Build();

        manager.Save("main");
        _storage.Write("main", "profile", "{ \"Level\": 3 }");
        manager.Load("main");

        _storage.GetKeys("main").Should().BeEquivalentTo("inventory", "profile", SaveManager.SlotRecordKey);
        _profile.Calls.Should().BeEmpty();
    }

    /// <summary>
    ///     Verify that a save resolving no instance at all does not create an empty slot.
    /// </summary>
    [Fact]
    public void Save_WithNothingResolved_CreatesNoSlot()
    {
        ISaveManager manager = Builder().Register<PlayerProfile>("profile", () => null).Build();

        manager.Save("main");

        manager.Exists("main").Should().BeFalse();
    }

    /// <summary>
    ///     Verify that saving a single object writes its section only.
    /// </summary>
    [Fact]
    public void Save_WithKey_WritesOnlyThatSection()
    {
        Manager().Save("main", "inventory");

        _storage.GetKeys("main").Should().BeEquivalentTo("inventory", SaveManager.SlotRecordKey);
    }

    /// <summary>
    ///     Verify that saving under a key nobody registered is refused.
    /// </summary>
    [Fact]
    public void Save_WithUnknownKey_IsRefused()
    {
        Action saving = () => Manager().Save("main", "unknown");

        saving.Should().Throw<ArgumentException>().WithMessage("*unknown*");
    }

    /// <summary>
    ///     Verify that a save leaves the sections of objects not registered here untouched.
    /// </summary>
    [Fact]
    public void Save_LeavesSectionsOfUnregisteredObjects()
    {
        _storage.Write("main", "foreign", "{}");

        Manager().Save("main");

        _storage.TryRead("main", "foreign", out string? data).Should().BeTrue();
        data.Should().Be("{}");
    }

    /// <summary>
    ///     Verify that a save records when it happened, and that the slot is listed with it.
    /// </summary>
    [Fact]
    public void Save_RecordsTheTimeOfTheSave()
    {
        ISaveManager manager = Manager();

        manager.Save("main");

        SaveSlotInfo slot = manager.GetSlots().Should().ContainSingle().Subject;
        slot.Name.Should().Be("main");
        slot.SavedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromMinutes(1));
    }

    /// <summary>
    ///     Verify that a slot written without the record is listed without the time, and loaded as the first format.
    /// </summary>
    /// <remarks>
    ///     What an adapter over saves written before the package kept the record hands over.
    /// </remarks>
    [Fact]
    public void Slot_WithoutRecord_IsListedWithoutTimeAndLoads()
    {
        _storage.Write("legacy", "profile", "{ \"Level\": 4 }");
        ISaveManager manager = Manager();

        manager.GetSlots().Should().ContainSingle().Which.SavedAt.Should().BeNull();
        manager.Load("legacy").Should().BeTrue();
        _profile.Level.Should().Be(4);
    }

    /// <summary>
    ///     Verify that a slot written in a newer format is neither loaded nor saved into.
    /// </summary>
    [Fact]
    public void Slot_InNewerFormat_IsRefused()
    {
        _storage.Write("main", SaveManager.SlotRecordKey, $"{{ \"format\": {SaveManager.Format + 1} }}");
        ISaveManager manager = Manager();

        Action loading = () => manager.Load("main");
        Action saving = () => manager.Save("main");

        loading.Should().Throw<PersistenceException>().WithMessage("*format*");
        saving.Should().Throw<PersistenceException>().WithMessage("*format*");
    }

    /// <summary>
    ///     Verify that a section that cannot be read is reported with the key and the slot it was found in.
    /// </summary>
    [Fact]
    public void Load_ReportsSectionThatCannotBeRead()
    {
        _storage.Write("main", "profile", "{ \"Level\": \"not a number\" }");

        Action loading = () => Manager().Load("main");

        loading.Should().Throw<PersistenceException>().WithMessage("*'profile'*'main'*").WithInnerException<Exception>();
    }

    /// <summary>
    ///     Verify that a failure of the object while its state is captured is reported with the key and the slot.
    /// </summary>
    [Fact]
    public void Save_ReportsStateThatCannotBeCaptured()
    {
        ISaveManager manager = Builder().Register("failing", () => new FailingSaveable()).Build();

        Action saving = () => manager.Save("main");

        saving.Should().Throw<PersistenceException>().WithMessage("*'failing'*'main'*")
            .WithInnerException<InvalidOperationException>().WithMessage("Capture failed.");
    }

    /// <summary>
    ///     Verify that an instance not of the registered type is refused rather than read by the wrong members.
    /// </summary>
    [Fact]
    public void Save_RefusesInstanceOfAnotherType()
    {
        ISaveManager manager = Builder().Register(typeof(PlayerProfile), "profile", () => new Inventory()).Build();

        Action saving = () => manager.Save("main");

        saving.Should().Throw<PersistenceException>().WithMessage("*resolved to*Inventory*");
    }

    /// <summary>
    ///     Verify that a slot name reserved for the package or unsafe as a file name is refused.
    /// </summary>
    [Theory]
    [InlineData("_slot")]
    [InlineData("../escape")]
    [InlineData("")]
    public void Save_RefusesInvalidSlotName(string slot)
    {
        Action saving = () => Manager().Save(slot);

        saving.Should().Throw<ArgumentException>();
    }

    /// <summary>
    ///     Verify that a deleted slot no longer exists, sections of unregistered objects included.
    /// </summary>
    [Fact]
    public void Delete_RemovesTheSlot()
    {
        ISaveManager manager = Manager();
        manager.Save("main");
        _storage.Write("main", "foreign", "{}");

        manager.Delete("main");

        manager.Exists("main").Should().BeFalse();
        _storage.GetSlots().Should().BeEmpty();
    }
}
