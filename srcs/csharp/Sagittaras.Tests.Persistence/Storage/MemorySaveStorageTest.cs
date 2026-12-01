using AwesomeAssertions;
using Sagittaras.Persistence.Storage;

namespace Sagittaras.Tests.Persistence.Storage;

public class MemorySaveStorageTest
{
    private readonly MemorySaveStorage _storage = new();

    /// <summary>
    ///     Verify that a written section is read back and listed under its slot.
    /// </summary>
    [Fact]
    public void Write_KeepsTheSection()
    {
        _storage.Write("main", "profile", "{}");

        _storage.TryRead("main", "profile", out string? data).Should().BeTrue();
        data.Should().Be("{}");
        _storage.GetSlots().Should().Equal("main");
        _storage.GetKeys("main").Should().Equal("profile");
    }

    /// <summary>
    ///     Verify that deleting the last section of a slot removes the slot as well.
    /// </summary>
    [Fact]
    public void Delete_OfLastSection_RemovesTheSlot()
    {
        _storage.Write("main", "profile", "{}");

        _storage.Delete("main", "profile");

        _storage.GetSlots().Should().BeEmpty();
        _storage.GetKeys("main").Should().BeEmpty();
    }

    /// <summary>
    ///     Verify that the storage refuses names a file storage could not keep, so swapping one for the other
    ///     never turns a working save into a failing one.
    /// </summary>
    [Fact]
    public void Write_RefusesUnsafeNames()
    {
        Action writing = () => _storage.Write("main", "../profile", "{}");

        writing.Should().Throw<ArgumentException>();
    }
}
