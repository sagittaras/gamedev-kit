using System;

namespace Sagittaras.Persistence
{
    /// <summary>
    ///     What is known about a save slot without loading it.
    /// </summary>
    public sealed class SaveSlotInfo
    {
        /// <summary>
        ///     Creates the description of a slot.
        /// </summary>
        /// <param name="name">Name of the slot.</param>
        /// <param name="savedAt">When the slot was last saved, in UTC; null when unknown.</param>
        public SaveSlotInfo(string name, DateTime? savedAt)
        {
            Name = name;
            SavedAt = savedAt;
        }

        /// <summary>
        ///     Name of the slot.
        /// </summary>
        public string Name { get; }

        /// <summary>
        ///     When the slot was last saved, in UTC.
        /// </summary>
        /// <remarks>
        ///     Null for a slot written without the package's record of it - by an older tool, or by hand.
        /// </remarks>
        public DateTime? SavedAt { get; }
    }
}
