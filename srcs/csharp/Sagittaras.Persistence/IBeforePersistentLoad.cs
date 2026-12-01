namespace Sagittaras.Persistence
{
    /// <summary>
    ///     Marks an object that is to be notified right before its state is loaded from a save.
    /// </summary>
    /// <remarks>
    ///     The callback comes whether or not the slot holds a state for the object, which makes it the place to
    ///     read data kept the old way - in player preferences, in a file of the previous version - before the save
    ///     is applied over it. Whatever the save holds then wins; whatever it does not hold stays as the callback
    ///     left it.
    /// </remarks>
    public interface IBeforePersistentLoad
    {
        /// <summary>
        ///     Called before the state of the object is loaded from a save.
        /// </summary>
        void BeforePersistentLoad();
    }
}
