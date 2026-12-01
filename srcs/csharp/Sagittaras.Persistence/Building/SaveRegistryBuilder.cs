using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Sagittaras.GuardClauses;
using Sagittaras.GuardClauses.Extensions;
using Sagittaras.Persistence.Attributes;
using Sagittaras.Persistence.Sections;
using Sagittaras.Persistence.Serialization;
using Sagittaras.Persistence.Storage;

namespace Sagittaras.Persistence.Building
{
    /// <summary>
    ///     Collects the persistent objects and hands out the manager saving them.
    /// </summary>
    public class SaveRegistryBuilder : ISaveRegistryBuilder
    {
        /// <summary>
        ///     Registered persistent objects, in the order of their registration.
        /// </summary>
        private readonly List<SaveSection> _sections = new();

        /// <summary>
        ///     Storage keeping the slots, or null while none was set.
        /// </summary>
        private ISaveStorage? _storage;

        /// <summary>
        ///     Serializer writing the sections, or null while none was set.
        /// </summary>
        private ISaveSerializer? _serializer;

        /// <inheritdoc />
        public ISaveRegistryBuilder Register<T>(string key, Func<T?> instance) where T : class
        {
            return Register(typeof(T), key, instance);
        }

        /// <inheritdoc />
        public ISaveRegistryBuilder Register<T>(Func<T?> instance) where T : class
        {
            PersistentClassAttribute attribute = typeof(T).GetCustomAttribute<PersistentClassAttribute>()
                ?? throw new InvalidOperationException($"Type '{typeof(T)}' carries no {nameof(PersistentClassAttribute)}, so it has no key to be registered under - add the attribute or pass the key.");

            return Register(typeof(T), attribute.Key, instance);
        }

        /// <inheritdoc />
        public ISaveRegistryBuilder Register(Type type, string key, Func<object?> instance)
        {
            SaveNames.RequireGameName(key, "section");

            // Keys end up as file names, which a part of the file systems tells apart regardless of the case.
            SaveSection? registered = _sections.FirstOrDefault(section => string.Equals(section.Key, key, StringComparison.OrdinalIgnoreCase));
            Guard.Against.True(registered != null, $"Key '{key}' is already registered for '{registered?.Type}', and a slot holds a single section under it.");

            _sections.Add(SaveSection.Create(key, type, instance));

            return this;
        }

        /// <inheritdoc />
        public ISaveRegistryBuilder WithStorage(ISaveStorage storage)
        {
            _storage = storage;

            return this;
        }

        /// <inheritdoc />
        public ISaveRegistryBuilder WithSerializer(ISaveSerializer serializer)
        {
            _serializer = serializer;

            return this;
        }

        /// <inheritdoc />
        public ISaveManager Build()
        {
            ISaveStorage storage = _storage ?? throw new InvalidOperationException("No storage was set - call WithStorage, e.g. with a FileSaveStorage.");
            ISaveSerializer serializer = _serializer ?? throw new InvalidOperationException("No serializer was set - call WithSerializer with an adapter over the serialization library of the project.");

            return new SaveManager(_sections.ToArray(), storage, serializer);
        }
    }
}
