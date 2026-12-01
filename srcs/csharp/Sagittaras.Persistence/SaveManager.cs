using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Sagittaras.Persistence.Sections;
using Sagittaras.Persistence.Serialization;
using Sagittaras.Persistence.Storage;

namespace Sagittaras.Persistence
{
    /// <summary>
    ///     Saves the registered persistent objects into the slots of a storage and loads them back.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Created by <see cref="Building.SaveRegistryBuilder"/>. Next to the sections of the objects, every
    ///         save writes a section of its own, <see cref="SlotRecordKey"/>, recording the format the slot is
    ///         written in and when it was saved. The format is what lets a later version of the package change
    ///         the way slots are written and still tell an old slot apart - and what keeps this one from loading a
    ///         slot it does not understand.
    ///     </para>
    ///     <para>
    ///         A slot without the record - written before the package kept one, or by an adapter over an older
    ///         save - is read as the first format.
    ///     </para>
    /// </remarks>
    public class SaveManager : ISaveManager
    {
        /// <summary>
        ///     Key of the section recording the slot itself.
        /// </summary>
        /// <remarks>
        ///     Starts with '_', which keys of the game may not, so it never collides with a registered object.
        /// </remarks>
        public const string SlotRecordKey = "_slot";

        /// <summary>
        ///     Format the slots are written in.
        /// </summary>
        public const int Format = 1;

        /// <summary>
        ///     Name of the format value in the slot record.
        /// </summary>
        private const string FormatMember = "format";

        /// <summary>
        ///     Name of the time of the save in the slot record.
        /// </summary>
        private const string SavedAtMember = "savedAt";

        /// <summary>
        ///     Registered persistent objects, in the order they are saved and loaded.
        /// </summary>
        private readonly SaveSection[] _sections;

        /// <summary>
        ///     Storage keeping the slots.
        /// </summary>
        private readonly ISaveStorage _storage;

        /// <summary>
        ///     Serializer writing the sections.
        /// </summary>
        private readonly ISaveSerializer _serializer;

        /// <summary>
        ///     Creates the manager.
        /// </summary>
        /// <param name="sections">Registered persistent objects.</param>
        /// <param name="storage">Storage keeping the slots.</param>
        /// <param name="serializer">Serializer writing the sections.</param>
        internal SaveManager(SaveSection[] sections, ISaveStorage storage, ISaveSerializer serializer)
        {
            _sections = sections;
            _storage = storage;
            _serializer = serializer;
            Keys = sections.Select(section => section.Key).ToArray();
        }

        /// <inheritdoc />
        public IReadOnlyList<string> Keys { get; }

        /// <inheritdoc />
        public void Save(string slot)
        {
            SaveNames.RequireGameName(slot, "slot");
            RequireSupportedFormat(slot);

            bool written = _sections.Aggregate(false, (current, section) => current | Write(slot, section));

            if (written)
            {
                WriteRecord(slot);
            }
        }

        /// <inheritdoc />
        public void Save(string slot, string key)
        {
            SaveNames.RequireGameName(slot, "slot");
            SaveSection section = _sections.FirstOrDefault(candidate => candidate.Key == key)
                ?? throw new ArgumentException($"No persistent object is registered under the key '{key}'.", nameof(key));
            RequireSupportedFormat(slot);

            if (Write(slot, section))
            {
                WriteRecord(slot);
            }
        }

        /// <inheritdoc />
        public bool Load(string slot)
        {
            SaveNames.RequireGameName(slot, "slot");
            RequireSupportedFormat(slot);

            bool found = false;

            foreach (SaveSection section in _sections)
            {
                object? instance = section.Resolve();
                if (instance == null)
                {
                    continue;
                }

                (instance as IBeforePersistentLoad)?.BeforePersistentLoad();

                if (_storage.TryRead(slot, section.Key, out string? data))
                {
                    Restore(slot, section, instance, data);
                    found = true;
                }

                (instance as IAfterPersistentLoad)?.AfterPersistentLoad();
            }

            return found;
        }

        /// <inheritdoc />
        public bool Exists(string slot)
        {
            SaveNames.RequireGameName(slot, "slot");

            return _storage.GetKeys(slot).Count > 0;
        }

        /// <inheritdoc />
        public void Delete(string slot)
        {
            SaveNames.RequireGameName(slot, "slot");
            _storage.DeleteSlot(slot);
        }

        /// <inheritdoc />
        public IReadOnlyList<SaveSlotInfo> GetSlots()
        {
            return _storage.GetSlots()
                .Where(slot => !slot.StartsWith("_", StringComparison.Ordinal))
                .Select(slot => new SaveSlotInfo(slot, ReadRecord(slot).SavedAt))
                .ToArray();
        }

        /// <summary>
        ///     Captures the state of an object and writes it into its section.
        /// </summary>
        /// <param name="slot">Name of the slot.</param>
        /// <param name="section">Section of the object.</param>
        /// <returns>Returns true when the section was written; false when the instance did not resolve.</returns>
        /// <exception cref="PersistenceException">Thrown when the state cannot be captured or serialized.</exception>
        private bool Write(string slot, SaveSection section)
        {
            object? instance = section.Resolve();
            if (instance == null)
            {
                return false;
            }

            string data;
            try
            {
                data = section.Capture(instance, _serializer);
            }
            catch (Exception exception) when (exception is not PersistenceException)
            {
                throw new PersistenceException($"The state of '{section.Key}' could not be saved into slot '{slot}'.", exception);
            }

            _storage.Write(slot, section.Key, data);

            return true;
        }

        /// <summary>
        ///     Restores an object from the state read from its section.
        /// </summary>
        /// <param name="slot">Name of the slot.</param>
        /// <param name="section">Section of the object.</param>
        /// <param name="instance">Instance to restore.</param>
        /// <param name="data">Serialized state.</param>
        /// <exception cref="PersistenceException">Thrown when the state cannot be read or restored.</exception>
        private void Restore(string slot, SaveSection section, object instance, string data)
        {
            try
            {
                section.Restore(instance, data, _serializer);
            }
            catch (Exception exception) when (exception is not PersistenceException)
            {
                throw new PersistenceException($"The state of '{section.Key}' could not be loaded from slot '{slot}'.", exception);
            }
        }

        /// <summary>
        ///     Writes the record of the slot - the format and the time of this save.
        /// </summary>
        /// <remarks>
        ///     Written only behind a section that was actually written, so a save with nothing to save does not
        ///     create an empty slot.
        /// </remarks>
        /// <param name="slot">Name of the slot.</param>
        private void WriteRecord(string slot)
        {
            SaveMember[] record =
            {
                new(FormatMember, typeof(int), Format),
                new(SavedAtMember, typeof(string), DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture)),
            };

            _storage.Write(slot, SlotRecordKey, _serializer.SerializeMembers(record));
        }

        /// <summary>
        ///     Ensures the slot is not written in a format newer than this package understands.
        /// </summary>
        /// <remarks>
        ///     Checked before a save as well as before a load: saving part of the objects into a newer slot would
        ///     leave it half in one format and half in another.
        /// </remarks>
        /// <param name="slot">Name of the slot.</param>
        /// <exception cref="PersistenceException">Thrown when the slot is written in a newer format.</exception>
        private void RequireSupportedFormat(string slot)
        {
            int format = ReadRecord(slot).Format;
            if (format > Format)
            {
                throw new PersistenceException($"Slot '{slot}' is written in format {format}, but this version of the package understands format {Format} at most.");
            }
        }

        /// <summary>
        ///     Reads the record of the slot.
        /// </summary>
        /// <param name="slot">Name of the slot.</param>
        /// <returns>Returns the format of the slot and the time it was saved; the first format and no time when it has no record.</returns>
        /// <exception cref="PersistenceException">Thrown when the record cannot be read.</exception>
        private (int Format, DateTime? SavedAt) ReadRecord(string slot)
        {
            if (!_storage.TryRead(slot, SlotRecordKey, out string? data))
            {
                return (Format, null);
            }

            try
            {
                ISaveMemberReader reader = _serializer.DeserializeMembers(data);
                int format = reader.TryRead(FormatMember, typeof(int), out object? formatValue) && formatValue is int number ? number : Format;
                DateTime? savedAt = reader.TryRead(SavedAtMember, typeof(string), out object? savedAtValue) && savedAtValue is string text
                    ? DateTime.Parse(text, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind)
                    : null;

                return (format, savedAt);
            }
            catch (Exception exception)
            {
                throw new PersistenceException($"The record of slot '{slot}' could not be read.", exception);
            }
        }
    }
}
