using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Sagittaras.Persistence.Attributes;

namespace Sagittaras.Persistence.Building
{
    /// <summary>
    ///     Registers the persistent types of an assembly.
    /// </summary>
    public static class SaveDiscoveryExtensions
    {
        /// <summary>
        ///     Registers every type of the assembly carrying <see cref="PersistentClassAttribute"/>.
        /// </summary>
        /// <remarks>
        ///     <para>
        ///         The assembly is named explicitly rather than every loaded one being scanned - a game knows which
        ///         of its modules hold persistent types, and scanning the rest only costs boot time and drags in
        ///         types of somebody else's making.
        ///     </para>
        ///     <para>
        ///         Discovery finds the types, not their instances. The resolver is asked for the instance of a type
        ///         on every save and load - <c>type =&gt; serviceProvider.GetService(type)</c> hands the persistent
        ///         objects over to a dependency injection container. Abstract types are registered as well, so a
        ///         base type resolved to whatever implements it is persisted by the members it declares.
        ///     </para>
        ///     <para>
        ///         Types that failed to load are skipped, as a single missing optional dependency would otherwise
        ///         stop the whole assembly from being scanned.
        ///     </para>
        /// </remarks>
        /// <param name="builder">Builder to register the types into.</param>
        /// <param name="assembly">Assembly holding the persistent types.</param>
        /// <param name="resolver">Resolves the instance of a type, or null while there is none.</param>
        /// <returns>Returns the builder for chaining.</returns>
        /// <exception cref="ArgumentException">Thrown when the key of a type is not a valid section name.</exception>
        /// <exception cref="InvalidOperationException">
        ///     Thrown when the key of a type is already registered, or a type has nothing to persist, persists both
        ///     ways at once, or declares a persistent property that cannot be both read and written.
        /// </exception>
        public static ISaveRegistryBuilder Discover(this ISaveRegistryBuilder builder, Assembly assembly, Func<Type, object?> resolver)
        {
            foreach (Type type in GetLoadableTypes(assembly).Where(type => !type.ContainsGenericParameters))
            {
                PersistentClassAttribute? attribute = type.GetCustomAttribute<PersistentClassAttribute>();
                if (attribute != null)
                {
                    builder.Register(type, attribute.Key, () => resolver(type));
                }
            }

            return builder;
        }

        /// <summary>
        ///     Gets the types of the assembly, leaving out those that failed to load.
        /// </summary>
        /// <param name="assembly">Assembly holding the persistent types.</param>
        /// <returns>Returns the types that could be loaded.</returns>
        private static IEnumerable<Type> GetLoadableTypes(Assembly assembly)
        {
            try
            {
                return assembly.GetTypes();
            }
            catch (ReflectionTypeLoadException exception)
            {
                return exception.Types.Where(type => type is not null)!;
            }
        }
    }
}
