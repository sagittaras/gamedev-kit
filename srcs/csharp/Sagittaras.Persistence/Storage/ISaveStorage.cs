using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace Sagittaras.Persistence.Storage
{
    /// <summary>
    ///     Keeps the serialized sections of the save slots.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         A slot is a named save - the one save of a game that has a single one, or one of several the player
    ///         picks from. It holds a section per persistent object, keyed by the key the object was registered
    ///         under, and a section of its own the package records the slot itself in.
    ///     </para>
    ///     <para>
    ///         Sections are written one by one, so saving a single object touches only its section, and an
    ///         adapter over key-value storage - player preferences, an anti-cheat vault, a cloud save - maps a
    ///         section onto a single entry. Slot and section names are limited to letters, digits, '_', '-' and
    ///         '.', so they are safe as file names and storage keys alike.
    ///     </para>
    /// </remarks>
    public interface ISaveStorage
    {
        /// <summary>
        ///     Lists the slots that hold at least one section.
        /// </summary>
        /// <returns>Returns the names of the slots.</returns>
        IReadOnlyList<string> GetSlots();

        /// <summary>
        ///     Lists the sections of a slot.
        /// </summary>
        /// <param name="slot">Name of the slot.</param>
        /// <returns>Returns the keys of the sections; empty when the slot does not exist.</returns>
        IReadOnlyList<string> GetKeys(string slot);

        /// <summary>
        ///     Reads a section of a slot.
        /// </summary>
        /// <param name="slot">Name of the slot.</param>
        /// <param name="key">Key of the section.</param>
        /// <param name="data">Serialized section, or null when there is none.</param>
        /// <returns>Returns true when the section exists; otherwise false.</returns>
        bool TryRead(string slot, string key, [NotNullWhen(true)] out string? data);

        /// <summary>
        ///     Writes a section of a slot, replacing the one already there.
        /// </summary>
        /// <param name="slot">Name of the slot; created when it does not exist.</param>
        /// <param name="key">Key of the section.</param>
        /// <param name="data">Serialized section.</param>
        void Write(string slot, string key, string data);

        /// <summary>
        ///     Removes a section of a slot.
        /// </summary>
        /// <param name="slot">Name of the slot.</param>
        /// <param name="key">Key of the section; nothing happens when it does not exist.</param>
        void Delete(string slot, string key);

        /// <summary>
        ///     Removes a slot with all its sections.
        /// </summary>
        /// <param name="slot">Name of the slot; nothing happens when it does not exist.</param>
        void DeleteSlot(string slot);
    }
}
