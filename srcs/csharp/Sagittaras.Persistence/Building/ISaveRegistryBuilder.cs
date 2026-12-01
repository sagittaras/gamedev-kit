using System;
using Sagittaras.Persistence.Attributes;
using Sagittaras.Persistence.Serialization;
using Sagittaras.Persistence.Storage;

namespace Sagittaras.Persistence.Building
{
    /// <summary>
    ///     Collects the persistent objects of a game and builds the <see cref="ISaveManager"/> saving them.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Registration is deliberately the expensive half. Whatever can be said about a persistent type before
    ///         anything is saved - which way it persists, that its persistent properties can be read and written,
    ///         that no two objects share a key - is decided here, once while the game boots, so a save only ever
    ///         reads values and a load only ever writes them.
    ///     </para>
    ///     <para>
    ///         An object is registered with a resolver rather than an instance. The resolver is asked on every
    ///         save and load, so it can hand out whatever instance is current - a component of the loaded scene, a
    ///         service of a dependency injection container - or null while there is none.
    ///     </para>
    /// </remarks>
    public interface ISaveRegistryBuilder
    {
        /// <summary>
        ///     Registers a persistent object under the given key.
        /// </summary>
        /// <remarks>
        ///     The type persists through its <see cref="PersistentPropertyAttribute"/> properties or by implementing
        ///     <see cref="ISaveable{TState}"/>, whichever it does; the registered type decides, not the type of the
        ///     instance the resolver hands out.
        /// </remarks>
        /// <param name="key">Key of the section the state is written into.</param>
        /// <param name="instance">Resolves the instance whose state is saved, or null while there is none.</param>
        /// <typeparam name="T">Type the object is registered as.</typeparam>
        /// <returns>Returns the builder for chaining.</returns>
        /// <exception cref="ArgumentException">Thrown when the key is not a valid section name.</exception>
        /// <exception cref="InvalidOperationException">
        ///     Thrown when the key is already registered, or the type has nothing to persist, persists both ways at
        ///     once, or declares a persistent property that cannot be both read and written.
        /// </exception>
        ISaveRegistryBuilder Register<T>(string key, Func<T?> instance) where T : class;

        /// <summary>
        ///     Registers a persistent object under the key of its <see cref="PersistentClassAttribute"/>.
        /// </summary>
        /// <param name="instance">Resolves the instance whose state is saved, or null while there is none.</param>
        /// <typeparam name="T">Type the object is registered as; must carry <see cref="PersistentClassAttribute"/>.</typeparam>
        /// <returns>Returns the builder for chaining.</returns>
        /// <exception cref="ArgumentException">Thrown when the key is not a valid section name.</exception>
        /// <exception cref="InvalidOperationException">
        ///     Thrown when the type carries no <see cref="PersistentClassAttribute"/>, the key is already registered,
        ///     or the type has nothing to persist, persists both ways at once, or declares a persistent property
        ///     that cannot be both read and written.
        /// </exception>
        ISaveRegistryBuilder Register<T>(Func<T?> instance) where T : class;

        /// <summary>
        ///     Registers a persistent object of a type known only at runtime.
        /// </summary>
        /// <remarks>
        ///     What <see cref="SaveDiscoveryExtensions.Discover"/> registers the discovered types with, and the way
        ///     to register types listed by something else - a container of services, a configuration.
        /// </remarks>
        /// <param name="type">Type the object is registered as.</param>
        /// <param name="key">Key of the section the state is written into.</param>
        /// <param name="instance">Resolves the instance whose state is saved, or null while there is none.</param>
        /// <returns>Returns the builder for chaining.</returns>
        /// <exception cref="ArgumentException">Thrown when the key is not a valid section name.</exception>
        /// <exception cref="InvalidOperationException">
        ///     Thrown when the key is already registered, or the type has nothing to persist, persists both ways at
        ///     once, or declares a persistent property that cannot be both read and written.
        /// </exception>
        ISaveRegistryBuilder Register(Type type, string key, Func<object?> instance);

        /// <summary>
        ///     Sets the storage keeping the slots.
        /// </summary>
        /// <param name="storage">Storage keeping the slots.</param>
        /// <returns>Returns the builder for chaining.</returns>
        ISaveRegistryBuilder WithStorage(ISaveStorage storage);

        /// <summary>
        ///     Sets the serializer writing the sections.
        /// </summary>
        /// <remarks>
        ///     The package ships none - the Unity package brings one over Newtonsoft.Json, elsewhere an adapter over
        ///     the library of the project's choice implements <see cref="ISaveSerializer"/>.
        /// </remarks>
        /// <param name="serializer">Serializer writing the sections.</param>
        /// <returns>Returns the builder for chaining.</returns>
        ISaveRegistryBuilder WithSerializer(ISaveSerializer serializer);

        /// <summary>
        ///     Creates the manager from the current registrations.
        /// </summary>
        /// <remarks>
        ///     Registrations are copied, so further changes of the builder do not affect already created managers.
        /// </remarks>
        /// <returns>Returns the manager saving the registered objects.</returns>
        /// <exception cref="InvalidOperationException">Thrown when no storage or no serializer was set.</exception>
        ISaveManager Build();
    }
}
