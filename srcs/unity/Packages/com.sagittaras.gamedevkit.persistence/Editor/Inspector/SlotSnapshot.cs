#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Newtonsoft.Json.Linq;
using Sagittaras.Persistence.Storage;

namespace Sagittaras.Persistence.Unity.Editor.Inspector
{
    /// <summary>
    ///     A section of a slot as read from the storage.
    /// </summary>
    internal sealed class SectionSnapshot
    {
        public SectionSnapshot(string key, string data)
        {
            Key = key;
            Data = data;
        }

        public string Key { get; }

        public string Data { get; }
    }

    /// <summary>
    ///     A slot as read from the storage - its sections and what its record says about it.
    /// </summary>
    /// <remarks>
    ///     The record the package writes into every slot is not a section of the game, so it is kept apart and only
    ///     read for the format and the time of the save. A slot written by somebody else may have no record, or one
    ///     that is not JSON - then both stay unknown.
    /// </remarks>
    internal sealed class SlotSnapshot
    {
        private SlotSnapshot(string name, IReadOnlyList<SectionSnapshot> sections, string? record, long size, string fingerprint)
        {
            Name = name;
            Sections = sections;
            Record = record;
            Size = size;
            Fingerprint = fingerprint;

            if (record != null && InspectorStyle.TryParseJson(record, out JToken? token, out _) && token is JObject json)
            {
                Format = json.Value<int?>("format");
                string? savedAt = json.Value<string?>("savedAt");
                SavedAt = savedAt != null && DateTime.TryParse(savedAt, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTime time) ? time.ToUniversalTime() : null;
            }
        }

        public string Name { get; }

        /// <summary>
        ///     Sections of the game, without the record of the slot.
        /// </summary>
        public IReadOnlyList<SectionSnapshot> Sections { get; }

        /// <summary>
        ///     The record of the slot as written, or null when it has none.
        /// </summary>
        public string? Record { get; }

        /// <summary>
        ///     Format the slot is written in, or null when unknown.
        /// </summary>
        public int? Format { get; }

        /// <summary>
        ///     When the slot was saved, in UTC, or null when unknown.
        /// </summary>
        public DateTime? SavedAt { get; }

        /// <summary>
        ///     Size of everything the slot holds, in UTF-8 bytes.
        /// </summary>
        public long Size { get; }

        /// <summary>
        ///     Text that changes whenever anything in the slot does - what the auto refresh compares.
        /// </summary>
        public string Fingerprint { get; }

        /// <summary>
        ///     Reads a slot from the storage.
        /// </summary>
        public static SlotSnapshot Read(ISaveStorage storage, string slot)
        {
            List<SectionSnapshot> sections = new();
            StringBuilder fingerprint = new();
            string? record = null;
            long size = 0;

            foreach (string key in storage.GetKeys(slot))
            {
                if (!storage.TryRead(slot, key, out string? data))
                {
                    continue;
                }

                size += Encoding.UTF8.GetByteCount(data);
                fingerprint.Append(key).Append('\0').Append(data).Append('\0');

                if (key == SaveManager.SlotRecordKey)
                {
                    record = data;
                }
                else
                {
                    sections.Add(new SectionSnapshot(key, data));
                }
            }

            return new SlotSnapshot(slot, sections, record, size, fingerprint.ToString());
        }

        /// <summary>
        ///     Finds a section by its key.
        /// </summary>
        public SectionSnapshot? Find(string key)
        {
            return Sections.FirstOrDefault(section => section.Key == key);
        }
    }
}
