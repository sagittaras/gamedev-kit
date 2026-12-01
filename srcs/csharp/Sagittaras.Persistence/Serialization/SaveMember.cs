using System;

namespace Sagittaras.Persistence.Serialization
{
    /// <summary>
    ///     A named value handed to <see cref="ISaveSerializer.SerializeMembers"/>.
    /// </summary>
    public readonly struct SaveMember
    {
        /// <summary>
        ///     Creates the named value.
        /// </summary>
        /// <param name="name">Name the value is written under.</param>
        /// <param name="type">Type the value is declared as.</param>
        /// <param name="value">The value itself; may be null.</param>
        public SaveMember(string name, Type type, object? value)
        {
            Name = name;
            Type = type;
            Value = value;
        }

        /// <summary>
        ///     Name the value is written under.
        /// </summary>
        public string Name { get; }

        /// <summary>
        ///     Type the value is declared as.
        /// </summary>
        /// <remarks>
        ///     The declared type, not the runtime type of <see cref="Value"/> - the one the value is read back as.
        /// </remarks>
        public Type Type { get; }

        /// <summary>
        ///     The value itself.
        /// </summary>
        public object? Value { get; }
    }
}
