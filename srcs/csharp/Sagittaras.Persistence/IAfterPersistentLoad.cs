namespace Sagittaras.Persistence
{
    /// <summary>
    ///     Marks an object that is to be notified right after its state was loaded from a save.
    /// </summary>
    /// <remarks>
    ///     The callback comes whether or not the slot held a state for the object, so it is the place to rebuild
    ///     whatever is derived from the persistent values - an identity recreated from its stored type name, a
    ///     cache filled from a loaded list.
    /// </remarks>
    public interface IAfterPersistentLoad
    {
        /// <summary>
        ///     Called after the state of the object was loaded from a save.
        /// </summary>
        void AfterPersistentLoad();
    }
}
