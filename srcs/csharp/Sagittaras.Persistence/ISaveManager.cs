using System;
using System.Collections.Generic;

namespace Sagittaras.Persistence
{
    /// <summary>
    ///     Saves the registered persistent objects into named slots and loads them back.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The manager holds no state of its own beyond the registrations - which slot is the player's current
    ///         one is a matter of the game, so every call names it. Registrations are fixed when the manager is
    ///         built, so it is created once while the game boots and shared for the rest of its run.
    ///     </para>
    ///     <para>
    ///         Instances are resolved on every call rather than held, so an object that comes and goes - a
    ///         component of a scene, a service of a session - is saved while it exists and skipped while its
    ///         resolver returns null. Sections the slot holds for objects that are not registered are left untouched
    ///         by a save, so two managers, or two versions of the game, can share a slot.
    ///     </para>
    ///     <para>
    ///         Calls are synchronous and not thread-safe; restoring touches the objects of the game, which in an
    ///         engine usually belong to its main thread.
    ///     </para>
    /// </remarks>
    public interface ISaveManager
    {
        /// <summary>
        ///     Keys of the registered persistent objects, in the order they are saved and loaded.
        /// </summary>
        IReadOnlyList<string> Keys { get; }

        /// <summary>
        ///     Saves every registered object whose instance currently resolves.
        /// </summary>
        /// <param name="slot">Name of the slot to save into; created when it does not exist.</param>
        /// <exception cref="ArgumentException">Thrown when the slot name is not valid.</exception>
        /// <exception cref="PersistenceException">
        ///     Thrown when the state of an object cannot be captured or serialized, or when the slot was written
        ///     by a newer version of the package.
        /// </exception>
        void Save(string slot);

        /// <summary>
        ///     Saves a single registered object, leaving the other sections of the slot as they are.
        /// </summary>
        /// <param name="slot">Name of the slot to save into; created when it does not exist.</param>
        /// <param name="key">Key the object is registered under.</param>
        /// <exception cref="ArgumentException">Thrown when the slot name is not valid or no object is registered under the key.</exception>
        /// <exception cref="PersistenceException">
        ///     Thrown when the state of the object cannot be captured or serialized, or when the slot was written
        ///     by a newer version of the package.
        /// </exception>
        void Save(string slot, string key);

        /// <summary>
        ///     Loads every registered object whose instance currently resolves.
        /// </summary>
        /// <remarks>
        ///     Every resolved object goes through <see cref="IBeforePersistentLoad"/> and
        ///     <see cref="IAfterPersistentLoad"/>, even when the slot holds nothing for it - including a slot that
        ///     does not exist at all, which is what the first run of a game loads.
        /// </remarks>
        /// <param name="slot">Name of the slot to load from.</param>
        /// <returns>Returns true when the slot held a state for at least one of the objects; otherwise false.</returns>
        /// <exception cref="ArgumentException">Thrown when the slot name is not valid.</exception>
        /// <exception cref="PersistenceException">
        ///     Thrown when a state cannot be read or restored, or when the slot was written by a newer version of
        ///     the package.
        /// </exception>
        bool Load(string slot);

        /// <summary>
        ///     Tells whether the slot holds anything.
        /// </summary>
        /// <param name="slot">Name of the slot.</param>
        /// <returns>Returns true when the slot exists; otherwise false.</returns>
        /// <exception cref="ArgumentException">Thrown when the slot name is not valid.</exception>
        bool Exists(string slot);

        /// <summary>
        ///     Removes the slot with everything it holds, including sections of objects not registered here.
        /// </summary>
        /// <param name="slot">Name of the slot; nothing happens when it does not exist.</param>
        /// <exception cref="ArgumentException">Thrown when the slot name is not valid.</exception>
        void Delete(string slot);

        /// <summary>
        ///     Lists the slots of the storage with what is known about them.
        /// </summary>
        /// <returns>Returns the slots, ordered by name.</returns>
        /// <exception cref="PersistenceException">Thrown when the record of a slot cannot be read.</exception>
        IReadOnlyList<SaveSlotInfo> GetSlots();
    }
}
