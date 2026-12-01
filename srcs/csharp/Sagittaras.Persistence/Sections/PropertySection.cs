using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Sagittaras.GuardClauses;
using Sagittaras.GuardClauses.Extensions;
using Sagittaras.Persistence.Attributes;
using Sagittaras.Persistence.Serialization;

namespace Sagittaras.Persistence.Sections
{
    /// <summary>
    ///     Section of an object persisting through its <see cref="PersistentPropertyAttribute"/> properties, holding a
    ///     value per property.
    /// </summary>
    /// <remarks>
    ///     The section is one object with a value per property name, so a property the save does not hold - added
    ///     in a later version of the game - keeps the value it had, and a value the type no longer declares is
    ///     ignored. Nothing is spread into the section beside the properties: a dictionary is a value like any
    ///     other, so its keys never collide with the names of the properties.
    /// </remarks>
    internal sealed class PropertySection : SaveSection
    {
        /// <summary>
        ///     Properties considered for persisting - instance ones of any visibility.
        /// </summary>
        private const BindingFlags Properties = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

        /// <summary>
        ///     Persistent properties of the type, in the order they are written.
        /// </summary>
        private readonly PersistentProperty[] _properties;

        /// <summary>
        ///     Creates the section.
        /// </summary>
        /// <param name="key">Key of the section.</param>
        /// <param name="type">Type the object was registered as.</param>
        /// <param name="resolve">Resolves the instance whose state is saved.</param>
        /// <exception cref="InvalidOperationException">
        ///     Thrown when a persistent property cannot be both read and written, takes index parameters, or is
        ///     written under the same name as another one.
        /// </exception>
        public PropertySection(string key, Type type, Func<object?> resolve) : base(key, type, resolve)
        {
            _properties = FindProperties(type);
        }

        /// <summary>
        ///     Tells whether the type declares any persistent property.
        /// </summary>
        /// <param name="type">Type to look into.</param>
        /// <returns>Returns true when the type has a property marked as persistent; otherwise false.</returns>
        public static bool HasPersistentProperties(Type type)
        {
            return PersistentProperties(type).Any();
        }

        /// <inheritdoc />
        public override string Capture(object instance, ISaveSerializer serializer)
        {
            SaveMember[] members = _properties
                .Select(property => new SaveMember(property.Name, property.Type, Invoke(property.Getter, instance)))
                .ToArray();

            return serializer.SerializeMembers(members);
        }

        /// <inheritdoc />
        public override void Restore(object instance, string data, ISaveSerializer serializer)
        {
            ISaveMemberReader reader = serializer.DeserializeMembers(data);

            foreach (PersistentProperty property in _properties)
            {
                if (reader.TryRead(property.Name, property.Type, out object? value))
                {
                    Invoke(property.Setter, instance, value);
                }
            }
        }

        /// <summary>
        ///     Gets the properties of the type marked as persistent, including those marked on an overridden base.
        /// </summary>
        /// <param name="type">Type to look into.</param>
        /// <returns>Returns the marked properties.</returns>
        private static IEnumerable<PropertyInfo> PersistentProperties(Type type)
        {
            return type.GetProperties(Properties).Where(property => property.GetCustomAttribute<PersistentPropertyAttribute>(true) != null);
        }

        /// <summary>
        ///     Finds the persistent properties of the type and the accessors to reach them by.
        /// </summary>
        /// <param name="type">Type to look into.</param>
        /// <returns>Returns the persistent properties.</returns>
        /// <exception cref="InvalidOperationException">
        ///     Thrown when a persistent property cannot be both read and written, takes index parameters, or is
        ///     written under the same name as another one.
        /// </exception>
        private static PersistentProperty[] FindProperties(Type type)
        {
            List<PersistentProperty> properties = new();

            foreach (PropertyInfo property in PersistentProperties(type))
            {
                string name = property.GetCustomAttribute<PersistentPropertyAttribute>(true)!.Name ?? property.Name;
                Guard.Against.True(property.GetIndexParameters().Length > 0, $"Property '{type}.{property.Name}' takes index parameters, so there is no single value of it to persist.");
                Guard.Against.True(properties.Any(known => known.Name == name), $"Type '{type}' persists two properties under the name '{name}', and only one of them could ever be read back.");

                // An accessor private to the base type is not reachable through the property as seen from the
                // derived one, only through the property as declared.
                PropertyInfo declared = property.DeclaringType!.GetProperty(property.Name, Properties | BindingFlags.DeclaredOnly) ?? property;
                MethodInfo? getter = property.GetGetMethod(true) ?? declared.GetGetMethod(true);
                MethodInfo? setter = property.GetSetMethod(true) ?? declared.GetSetMethod(true);

                properties.Add(new PersistentProperty(
                    name,
                    property.PropertyType,
                    getter ?? throw new InvalidOperationException($"Property '{type}.{property.Name}' has no getter, so there is nothing to save from it."),
                    setter ?? throw new InvalidOperationException($"Property '{type}.{property.Name}' has no setter, so a loaded value could never be put back.")));
            }

            return properties.ToArray();
        }

        /// <summary>
        ///     A persistent property with the accessors reaching it.
        /// </summary>
        private sealed class PersistentProperty
        {
            /// <summary>
            ///     Creates the persistent property.
            /// </summary>
            /// <param name="name">Name the value is written under.</param>
            /// <param name="type">Declared type of the property.</param>
            /// <param name="getter">Getter of the property.</param>
            /// <param name="setter">Setter of the property.</param>
            public PersistentProperty(string name, Type type, MethodInfo getter, MethodInfo setter)
            {
                Name = name;
                Type = type;
                Getter = getter;
                Setter = setter;
            }

            /// <summary>
            ///     Name the value is written under.
            /// </summary>
            public string Name { get; }

            /// <summary>
            ///     Declared type of the property.
            /// </summary>
            public Type Type { get; }

            /// <summary>
            ///     Getter of the property.
            /// </summary>
            public MethodInfo Getter { get; }

            /// <summary>
            ///     Setter of the property.
            /// </summary>
            public MethodInfo Setter { get; }
        }
    }
}
