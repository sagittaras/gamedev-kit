namespace Sagittaras.Persistence
{
    /// <summary>
    ///     An object handing its persistent state over as a single state object, and taking it back the same way.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The explicit alternative to <see cref="Attributes.PersistentPropertyAttribute"/>. The state is a plain
    ///         type of its own - a DTO the serializer writes as a whole - so the object decides what the save holds,
    ///         no member of the object is reached by reflection, and the shape of the save is a type that can be
    ///         read, tested and later migrated on its own.
    ///     </para>
    ///     <para>
    ///         A type persists either this way or through its persistent properties, never both - the registration
    ///         refuses a type that would leave the choice open.
    ///     </para>
    /// </remarks>
    /// <typeparam name="TState">Type of the state object the serializer writes.</typeparam>
    public interface ISaveable<TState>
    {
        /// <summary>
        ///     Captures the current state of the object.
        /// </summary>
        /// <remarks>
        ///     Called when the object is saved. Return a state the object does not keep referencing, as the save
        ///     may be serialized after the object moved on.
        /// </remarks>
        /// <returns>Returns the state to be written into the save.</returns>
        TState CaptureState();

        /// <summary>
        ///     Restores the object from a state read from the save.
        /// </summary>
        /// <remarks>
        ///     Called only when the save holds a state for the object. A slot written before the object was
        ///     registered leaves it untouched.
        /// </remarks>
        /// <param name="state">State read from the save.</param>
        void RestoreState(TState state);
    }
}
