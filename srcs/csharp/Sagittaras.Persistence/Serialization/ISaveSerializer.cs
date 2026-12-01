using System;
using System.Collections.Generic;

namespace Sagittaras.Persistence.Serialization
{
    /// <summary>
    ///     Turns the persistent state into the text written into a save, and back.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The package ships no serializer on purpose. A format library in the core would be forced onto every
    ///         project using it - System.Text.Json onto Unity, where it does not belong, or Newtonsoft.Json onto
    ///         .NET, where it is no longer the default. The Unity package brings an adapter over Newtonsoft.Json;
    ///         elsewhere an adapter over any library is a few lines.
    ///     </para>
    ///     <para>
    ///         The state arrives in two shapes. A <see cref="ISaveable{TState}"/> hands over a single object, written
    ///         by <see cref="Serialize"/> and read by <see cref="Deserialize"/>. Persistent properties, and the
    ///         package's own record of a slot, hand over a set of named values of different types - written by
    ///         <see cref="SerializeMembers"/> as one object holding a value per name, and read lazily through
    ///         <see cref="DeserializeMembers"/>, as only the reader knows the type each name is to be read as.
    ///     </para>
    /// </remarks>
    public interface ISaveSerializer
    {
        /// <summary>
        ///     Writes a single state object.
        /// </summary>
        /// <param name="value">State object to write; may be null.</param>
        /// <param name="type">Type the state is declared as.</param>
        /// <returns>Returns the text holding the state.</returns>
        string Serialize(object? value, Type type);

        /// <summary>
        ///     Reads a single state object.
        /// </summary>
        /// <param name="data">Text written by <see cref="Serialize"/>.</param>
        /// <param name="type">Type the state is declared as.</param>
        /// <returns>Returns the state object read from the text.</returns>
        object? Deserialize(string data, Type type);

        /// <summary>
        ///     Writes a set of named values as one object holding a value per name.
        /// </summary>
        /// <param name="members">Named values to write, each with the type it is declared as.</param>
        /// <returns>Returns the text holding the values.</returns>
        string SerializeMembers(IReadOnlyList<SaveMember> members);

        /// <summary>
        ///     Opens a text written by <see cref="SerializeMembers"/> for reading the values one by one.
        /// </summary>
        /// <param name="data">Text holding the named values.</param>
        /// <returns>Returns the reader of the values.</returns>
        ISaveMemberReader DeserializeMembers(string data);
    }
}
