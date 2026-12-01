using System;

namespace Sagittaras.Persistence.Attributes
{
    /// <summary>
    ///     Marks a property whose value is kept in the saves.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The property needs both a getter and a setter, of any visibility, and no index parameters. Its
    ///         value is handed to the serializer with the declared type of the property, so anything the serializer
    ///         can write - numbers, strings, enums, lists, dictionaries, nested objects - can be persisted.
    ///     </para>
    ///     <para>
    ///         A value the save does not hold is left as it is, so a property added in a later version of the game
    ///         keeps its default on an older save.
    ///     </para>
    /// </remarks>
    [AttributeUsage(AttributeTargets.Property)]
    public sealed class PersistentPropertyAttribute : Attribute
    {
        /// <summary>
        ///     Marks the property as persistent under its own name.
        /// </summary>
        public PersistentPropertyAttribute()
        {
        }

        /// <summary>
        ///     Marks the property as persistent under the given name.
        /// </summary>
        /// <remarks>
        ///     The name the value is written under is what ties it to the saves, so naming it explicitly lets the
        ///     property be renamed without losing the values already saved.
        /// </remarks>
        /// <param name="name">Name the value is written under.</param>
        public PersistentPropertyAttribute(string name)
        {
            Name = name;
        }

        /// <summary>
        ///     Name the value is written under, or null when the name of the property is used.
        /// </summary>
        public string? Name { get; }
    }
}
