using System;
using System.Text.RegularExpressions;

namespace Sagittaras.Persistence.Storage
{
    /// <summary>
    ///     Rules for the names of slots and sections.
    /// </summary>
    /// <remarks>
    ///     Names end up as file and directory names, so they are kept to characters every file system takes:
    ///     letters, digits, '_', '-' and '.', starting with a letter, a digit or '_' and not ending with '.',
    ///     which Windows silently strips. Names registered by the game additionally may not start with '_',
    ///     which keeps that prefix for the sections of the package itself.
    ///     <para>
    ///         Public for the adapters of <see cref="ISaveStorage"/>. The manager hands a storage valid names only,
    ///         but a storage refusing what another one could not keep means swapping one for the other never turns
    ///         a working save into a failing one.
    ///     </para>
    /// </remarks>
    public static class SaveNames
    {
        /// <summary>
        ///     Pattern of a name safe as a file name and a storage key.
        /// </summary>
        private static readonly Regex SafeName = new("^[A-Za-z0-9_]([A-Za-z0-9_.-]*[A-Za-z0-9_-])?$", RegexOptions.CultureInvariant);

        /// <summary>
        ///     Tells whether the name is safe as a file name and a storage key.
        /// </summary>
        /// <param name="name">Name to check.</param>
        /// <returns>Returns true when the name is safe; otherwise false.</returns>
        public static bool IsSafe(string? name)
        {
            return name != null && SafeName.IsMatch(name);
        }

        /// <summary>
        ///     Ensures the name is safe as a file name and a storage key.
        /// </summary>
        /// <param name="name">Name to check.</param>
        /// <param name="what">What the name names, for the message.</param>
        /// <exception cref="ArgumentException">Thrown when the name is not safe.</exception>
        public static void RequireSafe(string name, string what)
        {
            if (!IsSafe(name))
            {
                throw new ArgumentException($"'{name}' is not a valid {what} name - use letters, digits, '_', '-' and '.', starting with a letter, a digit or '_' and not ending with '.'.");
            }
        }

        /// <summary>
        ///     Ensures the name is safe and not reserved for the package.
        /// </summary>
        /// <param name="name">Name to check.</param>
        /// <param name="what">What the name names, for the message.</param>
        /// <exception cref="ArgumentException">Thrown when the name is not safe or starts with '_'.</exception>
        internal static void RequireGameName(string name, string what)
        {
            RequireSafe(name, what);
            if (name.StartsWith("_", StringComparison.Ordinal))
            {
                throw new ArgumentException($"'{name}' is not a valid {what} name - names starting with '_' are reserved for the package.");
            }
        }
    }
}
