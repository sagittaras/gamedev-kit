using System;
using System.Linq;
using System.Reflection;
using System.Runtime.ExceptionServices;
using Sagittaras.Persistence.Attributes;
using Sagittaras.Persistence.Serialization;

namespace Sagittaras.Persistence.Sections
{
    /// <summary>
    ///     A registered persistent object - the section of a slot it is written into, and how its state is captured
    ///     and restored.
    /// </summary>
    /// <remarks>
    ///     Which of the two ways a type persists is decided once, when it is registered, by <see cref="Create"/>.
    ///     Everything a save or a load needs from reflection is found there, so neither does any lookup.
    /// </remarks>
    internal abstract class SaveSection
    {
        /// <summary>
        ///     Resolves the instance whose state is saved.
        /// </summary>
        private readonly Func<object?> _resolve;

        /// <summary>
        ///     Creates the section.
        /// </summary>
        /// <param name="key">Key of the section.</param>
        /// <param name="type">Type the object was registered as.</param>
        /// <param name="resolve">Resolves the instance whose state is saved.</param>
        protected SaveSection(string key, Type type, Func<object?> resolve)
        {
            Key = key;
            Type = type;
            _resolve = resolve;
        }

        /// <summary>
        ///     Key of the section.
        /// </summary>
        public string Key { get; }

        /// <summary>
        ///     Type the object was registered as.
        /// </summary>
        public Type Type { get; }

        /// <summary>
        ///     Creates the section of a type, deciding which way it persists.
        /// </summary>
        /// <param name="key">Key of the section.</param>
        /// <param name="type">Type the object is registered as.</param>
        /// <param name="resolve">Resolves the instance whose state is saved.</param>
        /// <returns>Returns the section persisting the type.</returns>
        /// <exception cref="InvalidOperationException">
        ///     Thrown when the type has nothing to persist, persists both ways at once, implements
        ///     <see cref="ISaveable{TState}"/> for more than one state, or declares a persistent property that
        ///     cannot be both read and written.
        /// </exception>
        public static SaveSection Create(string key, Type type, Func<object?> resolve)
        {
            Type[] saveables = type.GetInterfaces()
                .Prepend(type)
                .Where(candidate => candidate.IsGenericType && candidate.GetGenericTypeDefinition() == typeof(ISaveable<>))
                .Distinct()
                .ToArray();
            bool hasProperties = PropertySection.HasPersistentProperties(type);

            if (saveables.Length > 1)
            {
                throw new InvalidOperationException($"Type '{type}' implements ISaveable for several states, so it is not clear which one its section holds.");
            }

            if (saveables.Length == 1 && hasProperties)
            {
                throw new InvalidOperationException($"Type '{type}' implements ISaveable and declares persistent properties as well - a type persists one way only, so pick either.");
            }

            if (saveables.Length == 1)
            {
                return new SaveableSection(key, type, resolve, saveables[0]);
            }

            return hasProperties
                ? new PropertySection(key, type, resolve)
                : throw new InvalidOperationException($"Type '{type}' has nothing to persist - mark its properties with {nameof(PersistentPropertyAttribute)} or implement ISaveable.");
        }

        /// <summary>
        ///     Resolves the instance whose state is saved.
        /// </summary>
        /// <returns>Returns the instance, or null when there is none to save or load right now.</returns>
        /// <exception cref="PersistenceException">Thrown when the resolved instance is not of the registered type.</exception>
        public object? Resolve()
        {
            object? instance = _resolve();

            return instance == null || Type.IsInstanceOfType(instance)
                ? instance
                : throw new PersistenceException($"Section '{Key}' is registered for '{Type}', but its instance resolved to '{instance.GetType()}'.");
        }

        /// <summary>
        ///     Captures the state of the instance.
        /// </summary>
        /// <param name="instance">Instance whose state is captured.</param>
        /// <param name="serializer">Serializer writing the state.</param>
        /// <returns>Returns the serialized state.</returns>
        public abstract string Capture(object instance, ISaveSerializer serializer);

        /// <summary>
        ///     Restores the instance from a serialized state.
        /// </summary>
        /// <param name="instance">Instance to restore.</param>
        /// <param name="data">Serialized state.</param>
        /// <param name="serializer">Serializer reading the state.</param>
        public abstract void Restore(object instance, string data, ISaveSerializer serializer);

        /// <summary>
        ///     Invokes a method found through reflection, letting an exception it threw through as it was thrown.
        /// </summary>
        /// <param name="method">Method to invoke.</param>
        /// <param name="instance">Instance to invoke it on.</param>
        /// <param name="arguments">Arguments of the method.</param>
        /// <returns>Returns what the method returned.</returns>
        protected static object? Invoke(MethodInfo method, object instance, params object?[] arguments)
        {
            try
            {
                return method.Invoke(instance, arguments);
            }
            catch (TargetInvocationException exception) when (exception.InnerException is not null)
            {
                ExceptionDispatchInfo.Capture(exception.InnerException).Throw();
                throw;
            }
        }
    }
}
