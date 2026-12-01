using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;

namespace Sagittaras.Persistence.Storage
{
    /// <summary>
    ///     Keeps the save slots in memory only.
    /// </summary>
    /// <remarks>
    ///     Nothing survives the process. Meant for tests, for a session that must not touch the player's saves,
    ///     and as the inner storage of an adapter that writes elsewhere in bulk.
    /// </remarks>
    public class MemorySaveStorage : ISaveStorage
    {
        /// <summary>
        ///     Sections of the slots, by slot and key.
        /// </summary>
        private readonly Dictionary<string, Dictionary<string, string>> _slots = new(StringComparer.Ordinal);

        /// <inheritdoc />
        public IReadOnlyList<string> GetSlots()
        {
            return _slots.Keys.OrderBy(slot => slot, StringComparer.Ordinal).ToArray();
        }

        /// <inheritdoc />
        public IReadOnlyList<string> GetKeys(string slot)
        {
            return _slots.TryGetValue(slot, out Dictionary<string, string>? sections)
                ? sections.Keys.OrderBy(key => key, StringComparer.Ordinal).ToArray()
                : Array.Empty<string>();
        }

        /// <inheritdoc />
        public bool TryRead(string slot, string key, [NotNullWhen(true)] out string? data)
        {
            data = null;

            return _slots.TryGetValue(slot, out Dictionary<string, string>? sections) && sections.TryGetValue(key, out data);
        }

        /// <inheritdoc />
        public void Write(string slot, string key, string data)
        {
            SaveNames.RequireSafe(slot, "slot");
            SaveNames.RequireSafe(key, "section");

            if (!_slots.TryGetValue(slot, out Dictionary<string, string>? sections))
            {
                sections = new Dictionary<string, string>(StringComparer.Ordinal);
                _slots.Add(slot, sections);
            }

            sections[key] = data;
        }

        /// <inheritdoc />
        public void Delete(string slot, string key)
        {
            if (!_slots.TryGetValue(slot, out Dictionary<string, string>? sections))
            {
                return;
            }

            sections.Remove(key);
            if (sections.Count == 0)
            {
                _slots.Remove(slot);
            }
        }

        /// <inheritdoc />
        public void DeleteSlot(string slot)
        {
            _slots.Remove(slot);
        }
    }
}
