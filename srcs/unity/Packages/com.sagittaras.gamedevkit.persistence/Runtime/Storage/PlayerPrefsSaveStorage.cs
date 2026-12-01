#nullable enable
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Sagittaras.Persistence.Storage;
using UnityEngine;

namespace Sagittaras.Persistence.Unity.Storage
{
    /// <summary>
    ///     Keeps the save slots in Unity's <see cref="PlayerPrefs"/>.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The storage of choice where files are not - on WebGL, where <see cref="UnityPersistence"/> picks it
    ///         by default. Mind the limits of the platform: the player preferences of a WebGL build are capped at
    ///         about 1 MB, and on Windows they live in the registry.
    ///     </para>
    ///     <para>
    ///         A section is the entry <c>&lt;prefix&gt;/&lt;slot&gt;/&lt;key&gt;</c>. Player preferences cannot be
    ///         listed, so the storage keeps its own index of the slots and of the sections of each slot in two
    ///         more entries, named with '#', which no slot or section name contains. Every change is saved to disk
    ///         right away, as a WebGL build has no reliable moment to do it later.
    ///     </para>
    /// </remarks>
    public class PlayerPrefsSaveStorage : ISaveStorage
    {
        /// <summary>
        ///     Prefix of the entries when none is given.
        /// </summary>
        public const string DefaultPrefix = "Sagittaras.Persistence";

        /// <summary>
        ///     Separator of the names in an index entry.
        /// </summary>
        private const char Separator = '\n';

        /// <summary>
        ///     Creates the storage with <see cref="DefaultPrefix"/>.
        /// </summary>
        public PlayerPrefsSaveStorage() : this(DefaultPrefix)
        {
        }

        /// <summary>
        ///     Creates the storage with the given prefix of its entries.
        /// </summary>
        /// <param name="prefix">Prefix of the entries, keeping them apart from the other player preferences.</param>
        public PlayerPrefsSaveStorage(string prefix)
        {
            Prefix = prefix;
        }

        /// <summary>
        ///     Prefix of the entries.
        /// </summary>
        public string Prefix { get; }

        /// <summary>
        ///     Entry indexing the slots.
        /// </summary>
        private string SlotsEntry => Prefix + "#slots";

        /// <inheritdoc />
        public IReadOnlyList<string> GetSlots()
        {
            return ReadIndex(SlotsEntry);
        }

        /// <inheritdoc />
        public IReadOnlyList<string> GetKeys(string slot)
        {
            return ReadIndex(KeysEntry(slot));
        }

        /// <inheritdoc />
        public bool TryRead(string slot, string key, [NotNullWhen(true)] out string? data)
        {
            string entry = SectionEntry(slot, key);
            data = PlayerPrefs.HasKey(entry) ? PlayerPrefs.GetString(entry) : null;

            return data != null;
        }

        /// <inheritdoc />
        public void Write(string slot, string key, string data)
        {
            SaveNames.RequireSafe(slot, "slot");
            SaveNames.RequireSafe(key, "section");

            PlayerPrefs.SetString(SectionEntry(slot, key), data);
            WriteIndex(KeysEntry(slot), ReadIndex(KeysEntry(slot)).Append(key));
            WriteIndex(SlotsEntry, ReadIndex(SlotsEntry).Append(slot));
            PlayerPrefs.Save();
        }

        /// <inheritdoc />
        public void Delete(string slot, string key)
        {
            PlayerPrefs.DeleteKey(SectionEntry(slot, key));
            string[] keys = ReadIndex(KeysEntry(slot)).Where(known => known != key).ToArray();
            WriteIndex(KeysEntry(slot), keys);
            if (keys.Length == 0)
            {
                WriteIndex(SlotsEntry, ReadIndex(SlotsEntry).Where(known => known != slot));
            }

            PlayerPrefs.Save();
        }

        /// <inheritdoc />
        public void DeleteSlot(string slot)
        {
            foreach (string key in ReadIndex(KeysEntry(slot)))
            {
                PlayerPrefs.DeleteKey(SectionEntry(slot, key));
            }

            WriteIndex(KeysEntry(slot), Array.Empty<string>());
            WriteIndex(SlotsEntry, ReadIndex(SlotsEntry).Where(known => known != slot));
            PlayerPrefs.Save();
        }

        /// <summary>
        ///     Entry indexing the sections of a slot.
        /// </summary>
        private string KeysEntry(string slot)
        {
            return $"{Prefix}/{slot}#keys";
        }

        /// <summary>
        ///     Entry holding a section.
        /// </summary>
        private string SectionEntry(string slot, string key)
        {
            return $"{Prefix}/{slot}/{key}";
        }

        /// <summary>
        ///     Reads the names of an index entry.
        /// </summary>
        private static string[] ReadIndex(string entry)
        {
            return PlayerPrefs.GetString(entry, "").Split(new[] { Separator }, StringSplitOptions.RemoveEmptyEntries);
        }

        /// <summary>
        ///     Writes the names of an index entry, removing the entry when there are none.
        /// </summary>
        private static void WriteIndex(string entry, IEnumerable<string> names)
        {
            string[] distinct = names.Distinct(StringComparer.Ordinal).OrderBy(name => name, StringComparer.Ordinal).ToArray();
            if (distinct.Length == 0)
            {
                PlayerPrefs.DeleteKey(entry);
                return;
            }

            PlayerPrefs.SetString(entry, string.Join(Separator.ToString(), distinct));
        }
    }
}
