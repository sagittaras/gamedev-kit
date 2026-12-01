using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Sagittaras.GuardClauses;
using Sagittaras.GuardClauses.Extensions;

namespace Sagittaras.Persistence.Storage
{
    /// <summary>
    ///     Keeps the save slots as files - a directory per slot, a file per section.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         A section is written into a temporary file first and swapped for the previous one afterwards, so a
    ///         crash or a power loss in the middle of a save leaves either the old section or the new one, never a
    ///         half-written file. The previous version stays next to it as a backup, and is read instead when the
    ///         section itself went missing between the two steps of the swap.
    ///     </para>
    ///     <para>
    ///         The layout is <c>&lt;root&gt;/&lt;slot&gt;/&lt;key&gt;&lt;extension&gt;</c>, readable and editable by
    ///         hand when the serializer writes text that is.
    ///     </para>
    /// </remarks>
    public class FileSaveStorage : ISaveStorage
    {
        /// <summary>
        ///     Extension of the files when none is given.
        /// </summary>
        public const string DefaultExtension = ".sav";

        /// <summary>
        ///     Suffix of the file a section is written into before it replaces the previous one.
        /// </summary>
        private const string TemporarySuffix = ".tmp";

        /// <summary>
        ///     Suffix of the previous version of a section.
        /// </summary>
        private const string BackupSuffix = ".bak";

        /// <summary>
        ///     Pattern of a valid file extension.
        /// </summary>
        private static readonly Regex ExtensionPattern = new("^\\.[A-Za-z0-9]+$", RegexOptions.CultureInvariant);

        /// <summary>
        ///     Encoding of the files - UTF-8 without the byte order mark, which some readers choke on.
        /// </summary>
        private static readonly Encoding FileEncoding = new UTF8Encoding(false);

        /// <summary>
        ///     Creates the storage in the given directory, writing files with <see cref="DefaultExtension"/>.
        /// </summary>
        /// <param name="rootDirectory">Directory holding the slots; created on the first write.</param>
        public FileSaveStorage(string rootDirectory) : this(rootDirectory, DefaultExtension)
        {
        }

        /// <summary>
        ///     Creates the storage in the given directory, writing files with the given extension.
        /// </summary>
        /// <param name="rootDirectory">Directory holding the slots; created on the first write.</param>
        /// <param name="extension">Extension of the section files, including the dot - e.g. <c>.json</c>.</param>
        /// <exception cref="ArgumentException">Thrown when the directory is empty or the extension is not valid.</exception>
        public FileSaveStorage(string rootDirectory, string extension)
        {
            Guard.Against.NullOrWhiteSpace(rootDirectory, "The directory of the save slots must be given.");
            if (extension == null || !ExtensionPattern.IsMatch(extension))
            {
                throw new ArgumentException($"'{extension}' is not a valid file extension - use a dot followed by letters and digits, e.g. '.json'.", nameof(extension));
            }

            RootDirectory = Path.GetFullPath(rootDirectory);
            Extension = extension;
        }

        /// <summary>
        ///     Full path of the directory holding the slots.
        /// </summary>
        public string RootDirectory { get; }

        /// <summary>
        ///     Extension of the section files, including the dot.
        /// </summary>
        public string Extension { get; }

        /// <inheritdoc />
        public IReadOnlyList<string> GetSlots()
        {
            if (!Directory.Exists(RootDirectory))
            {
                return Array.Empty<string>();
            }

            return Directory.GetDirectories(RootDirectory)
                .Select(Path.GetFileName)
                .Where(slot => SaveNames.IsSafe(slot) && GetKeys(slot).Count > 0)
                .OrderBy(slot => slot, StringComparer.Ordinal)
                .ToArray();
        }

        /// <inheritdoc />
        public IReadOnlyList<string> GetKeys(string slot)
        {
            string directory = SlotDirectory(slot);
            if (!Directory.Exists(directory))
            {
                return Array.Empty<string>();
            }

            string[] files = Directory.GetFiles(directory).Select(Path.GetFileName).ToArray();
            IEnumerable<string> sections = files
                .Where(file => file.EndsWith(Extension, StringComparison.OrdinalIgnoreCase))
                .Select(file => file.Substring(0, file.Length - Extension.Length));
            IEnumerable<string> orphanedBackups = files
                .Where(file => file.EndsWith(Extension + BackupSuffix, StringComparison.OrdinalIgnoreCase))
                .Select(file => file.Substring(0, file.Length - Extension.Length - BackupSuffix.Length))
                .Where(key => !files.Contains(key + Extension, StringComparer.OrdinalIgnoreCase));

            return sections.Concat(orphanedBackups)
                .Where(SaveNames.IsSafe)
                .Distinct(StringComparer.Ordinal)
                .OrderBy(key => key, StringComparer.Ordinal)
                .ToArray();
        }

        /// <inheritdoc />
        public bool TryRead(string slot, string key, [NotNullWhen(true)] out string? data)
        {
            string path = SectionPath(slot, key);
            string? existing = File.Exists(path) ? path : File.Exists(path + BackupSuffix) ? path + BackupSuffix : null;

            data = existing == null ? null : File.ReadAllText(existing, FileEncoding);

            return data != null;
        }

        /// <inheritdoc />
        public void Write(string slot, string key, string data)
        {
            string path = SectionPath(slot, key);
            string temporary = path + TemporarySuffix;

            Directory.CreateDirectory(SlotDirectory(slot));
            File.WriteAllText(temporary, data, FileEncoding);
            Swap(temporary, path);
        }

        /// <inheritdoc />
        public void Delete(string slot, string key)
        {
            string path = SectionPath(slot, key);
            File.Delete(path);
            File.Delete(path + BackupSuffix);
            File.Delete(path + TemporarySuffix);

            string directory = SlotDirectory(slot);
            if (Directory.Exists(directory) && !Directory.EnumerateFileSystemEntries(directory).Any())
            {
                Directory.Delete(directory);
            }
        }

        /// <inheritdoc />
        public void DeleteSlot(string slot)
        {
            string directory = SlotDirectory(slot);
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, true);
            }
        }

        /// <summary>
        ///     Replaces the section with its freshly written temporary file, keeping the previous version as the backup.
        /// </summary>
        /// <remarks>
        ///     <see cref="File.Replace(string, string, string)"/> swaps the files in one step where the platform can.
        ///     Where it cannot, the swap is done by hand - the previous version is copied aside before it is
        ///     replaced, so the backup is in place whenever the section is missing.
        /// </remarks>
        /// <param name="temporary">Path of the freshly written file.</param>
        /// <param name="path">Path of the section.</param>
        private static void Swap(string temporary, string path)
        {
            if (!File.Exists(path))
            {
                File.Move(temporary, path);
                return;
            }

            try
            {
                File.Replace(temporary, path, path + BackupSuffix);
            }
            catch (PlatformNotSupportedException)
            {
                File.Copy(path, path + BackupSuffix, true);
                File.Delete(path);
                File.Move(temporary, path);
            }
        }

        /// <summary>
        ///     Gets the directory of a slot.
        /// </summary>
        /// <param name="slot">Name of the slot.</param>
        /// <returns>Returns the full path of the directory.</returns>
        /// <exception cref="ArgumentException">Thrown when the name is not a valid slot name.</exception>
        private string SlotDirectory(string slot)
        {
            SaveNames.RequireSafe(slot, "slot");

            return Path.Combine(RootDirectory, slot);
        }

        /// <summary>
        ///     Gets the file of a section.
        /// </summary>
        /// <param name="slot">Name of the slot.</param>
        /// <param name="key">Key of the section.</param>
        /// <returns>Returns the full path of the file.</returns>
        /// <exception cref="ArgumentException">Thrown when a name is not a valid slot or section name.</exception>
        private string SectionPath(string slot, string key)
        {
            SaveNames.RequireSafe(key, "section");

            return Path.Combine(SlotDirectory(slot), key + Extension);
        }
    }
}
