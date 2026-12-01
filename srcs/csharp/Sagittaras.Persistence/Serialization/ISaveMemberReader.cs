using System;

namespace Sagittaras.Persistence.Serialization
{
    /// <summary>
    ///     Reads the named values of a text written by <see cref="ISaveSerializer.SerializeMembers"/>.
    /// </summary>
    /// <remarks>
    ///     A value is read only once the caller says which type it is to be read as, so an adapter keeps the
    ///     parsed text in whatever intermediate form its library offers - a JSON object, a map of nodes - and
    ///     converts a single value on request.
    /// </remarks>
    public interface ISaveMemberReader
    {
        /// <summary>
        ///     Reads the value written under the given name.
        /// </summary>
        /// <param name="name">Name the value was written under.</param>
        /// <param name="type">Type to read the value as.</param>
        /// <param name="value">Value read, or null when there is none under the name.</param>
        /// <returns>Returns true when a value was written under the name; otherwise false.</returns>
        bool TryRead(string name, Type type, out object? value);
    }
}
