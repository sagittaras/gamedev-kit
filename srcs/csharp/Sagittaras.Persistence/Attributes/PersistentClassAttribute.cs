using System;

namespace Sagittaras.Persistence.Attributes
{
    /// <summary>
    ///     Marks a type whose state is kept in the saves, under the given key.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The key names the section of a slot the state is written into. It is what ties the data on the
    ///         player's disk to the type, so it outlives renaming the type or moving it to another namespace - and
    ///         changing it orphans every save already written.
    ///     </para>
    ///     <para>
    ///         The state itself is described either by <see cref="PersistentPropertyAttribute"/> on the members of
    ///         the type, or by the type implementing <see cref="ISaveable{TState}"/>. The attribute is what
    ///         <see cref="Building.SaveDiscoveryExtensions.Discover"/> looks for; a type registered by hand may
    ///         carry it to name its key, or leave it out and hand the key to the registration.
    ///     </para>
    /// </remarks>
    [AttributeUsage(AttributeTargets.Class, Inherited = false)]
    public sealed class PersistentClassAttribute : Attribute
    {
        /// <summary>
        ///     Marks the type as persistent under the given key.
        /// </summary>
        /// <param name="key">
        ///     Key of the section the state is written into - letters, digits, '_', '-' and '.', starting with a
        ///     letter or a digit.
        /// </param>
        public PersistentClassAttribute(string key)
        {
            Key = key;
        }

        /// <summary>
        ///     Key of the section the state of the type is written into.
        /// </summary>
        public string Key { get; }
    }
}
