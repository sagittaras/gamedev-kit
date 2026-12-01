using System;
using System.Reflection;
using Sagittaras.Persistence.Serialization;

namespace Sagittaras.Persistence.Sections
{
    /// <summary>
    ///     Section of an object implementing <see cref="ISaveable{TState}"/>, holding its state object as a whole.
    /// </summary>
    /// <remarks>
    ///     The state type is only known at runtime, so the two methods of the interface are reached through
    ///     reflection rather than by closing a generic section over the state. A generic type closed over a value
    ///     type at runtime is exactly what an ahead-of-time compiled build cannot provide, while the methods of the
    ///     interface exist there - the persistent type implements them.
    /// </remarks>
    internal sealed class SaveableSection : SaveSection
    {
        /// <summary>
        ///     <see cref="ISaveable{TState}.CaptureState"/> of the implemented interface.
        /// </summary>
        private readonly MethodInfo _capture;

        /// <summary>
        ///     <see cref="ISaveable{TState}.RestoreState"/> of the implemented interface.
        /// </summary>
        private readonly MethodInfo _restore;

        /// <summary>
        ///     Type of the state object.
        /// </summary>
        private readonly Type _stateType;

        /// <summary>
        ///     Creates the section.
        /// </summary>
        /// <param name="key">Key of the section.</param>
        /// <param name="type">Type the object was registered as.</param>
        /// <param name="resolve">Resolves the instance whose state is saved.</param>
        /// <param name="saveable">The closed <see cref="ISaveable{TState}"/> the type implements.</param>
        public SaveableSection(string key, Type type, Func<object?> resolve, Type saveable) : base(key, type, resolve)
        {
            _stateType = saveable.GetGenericArguments()[0];
            _capture = saveable.GetMethod(nameof(ISaveable<object>.CaptureState))!;
            _restore = saveable.GetMethod(nameof(ISaveable<object>.RestoreState))!;
        }

        /// <inheritdoc />
        public override string Capture(object instance, ISaveSerializer serializer)
        {
            return serializer.Serialize(Invoke(_capture, instance), _stateType);
        }

        /// <inheritdoc />
        public override void Restore(object instance, string data, ISaveSerializer serializer)
        {
            Invoke(_restore, instance, serializer.Deserialize(data, _stateType));
        }
    }
}
