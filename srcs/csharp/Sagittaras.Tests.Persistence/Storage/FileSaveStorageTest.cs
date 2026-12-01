using AwesomeAssertions;
using Sagittaras.Persistence.Storage;

namespace Sagittaras.Tests.Persistence.Storage;

public class FileSaveStorageTest : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "sagittaras-persistence-tests", Guid.NewGuid().ToString("N"));

    private readonly FileSaveStorage _storage;

    public FileSaveStorageTest()
    {
        _storage = new FileSaveStorage(_root, ".json");
    }

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, true);
        }
    }

    private string SectionFile(string slot, string key)
    {
        return Path.Combine(_root, slot, key + ".json");
    }

    /// <summary>
    ///     Verify that a written section is read back, from a file of the documented layout.
    /// </summary>
    [Fact]
    public void Write_KeepsTheSectionInAFileOfTheSlotDirectory()
    {
        _storage.Write("main", "profile", "{ \"Level\": 3 }");

        File.Exists(SectionFile("main", "profile")).Should().BeTrue();
        _storage.TryRead("main", "profile", out string? data).Should().BeTrue();
        data.Should().Be("{ \"Level\": 3 }");
    }

    /// <summary>
    ///     Verify that reading a section that was never written reports there is none.
    /// </summary>
    [Fact]
    public void TryRead_OfMissingSection_ReportsNone()
    {
        _storage.TryRead("main", "profile", out string? data).Should().BeFalse();
        data.Should().BeNull();
    }

    /// <summary>
    ///     Verify that a write leaves no temporary file behind.
    /// </summary>
    [Fact]
    public void Write_LeavesNoTemporaryFile()
    {
        _storage.Write("main", "profile", "first");
        _storage.Write("main", "profile", "second");

        Directory.GetFiles(Path.Combine(_root, "main"), "*.tmp").Should().BeEmpty();
    }

    /// <summary>
    ///     Verify that rewriting a section keeps its previous version as the backup.
    /// </summary>
    [Fact]
    public void Write_KeepsThePreviousVersionAsBackup()
    {
        _storage.Write("main", "profile", "first");
        _storage.Write("main", "profile", "second");

        File.ReadAllText(SectionFile("main", "profile") + ".bak").Should().Be("first");
        _storage.TryRead("main", "profile", out string? data).Should().BeTrue();
        data.Should().Be("second");
    }

    /// <summary>
    ///     Verify that the backup is read when the section itself went missing - what a crash between the two
    ///     steps of a swap leaves.
    /// </summary>
    [Fact]
    public void TryRead_FallsBackToTheBackupWhenTheSectionIsMissing()
    {
        _storage.Write("main", "profile", "first");
        _storage.Write("main", "profile", "second");
        File.Delete(SectionFile("main", "profile"));

        _storage.TryRead("main", "profile", out string? data).Should().BeTrue();
        data.Should().Be("first");
        _storage.GetKeys("main").Should().Equal("profile");
    }

    /// <summary>
    ///     Verify that a deleted section does not come back from its backup, and the emptied slot disappears.
    /// </summary>
    [Fact]
    public void Delete_RemovesTheBackupAndTheEmptiedSlot()
    {
        _storage.Write("main", "profile", "first");
        _storage.Write("main", "profile", "second");

        _storage.Delete("main", "profile");

        _storage.TryRead("main", "profile", out _).Should().BeFalse();
        Directory.Exists(Path.Combine(_root, "main")).Should().BeFalse();
    }

    /// <summary>
    ///     Verify that only the slots holding a section are listed, and only the files of sections are keys.
    /// </summary>
    [Fact]
    public void GetSlotsAndKeys_ListOnlyWhatTheStorageWrote()
    {
        _storage.Write("main", "profile", "{}");
        _storage.Write("main", "inventory", "{}");
        Directory.CreateDirectory(Path.Combine(_root, "empty"));
        File.WriteAllText(Path.Combine(_root, "main", "notes.txt"), "not a section");

        _storage.GetSlots().Should().Equal("main");
        _storage.GetKeys("main").Should().Equal("inventory", "profile");
        _storage.GetKeys("missing").Should().BeEmpty();
    }

    /// <summary>
    ///     Verify that a deleted slot is gone with all its files.
    /// </summary>
    [Fact]
    public void DeleteSlot_RemovesTheSlotDirectory()
    {
        _storage.Write("main", "profile", "{}");

        _storage.DeleteSlot("main");

        Directory.Exists(Path.Combine(_root, "main")).Should().BeFalse();
        _storage.GetSlots().Should().BeEmpty();
    }

    /// <summary>
    ///     Verify that names reaching out of the slot directory, or unsafe as file names, are refused.
    /// </summary>
    [Theory]
    [InlineData("..", "profile")]
    [InlineData("main", "../profile")]
    [InlineData("main", "a\\b")]
    [InlineData("main", ".hidden")]
    [InlineData("main", "")]
    public void Write_RefusesUnsafeNames(string slot, string key)
    {
        Action writing = () => _storage.Write(slot, key, "{}");

        writing.Should().Throw<ArgumentException>();
    }

    /// <summary>
    ///     Verify that an extension without the dot, or with a path in it, is refused.
    /// </summary>
    [Theory]
    [InlineData("json")]
    [InlineData(".")]
    [InlineData("./json")]
    public void Constructor_RefusesInvalidExtension(string extension)
    {
        Action creating = () => _ = new FileSaveStorage(_root, extension);

        creating.Should().Throw<ArgumentException>();
    }
}
