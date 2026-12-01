#nullable enable
using Sagittaras.Persistence.Attributes;

namespace Sagittaras.Persistence.Samples.SaveSlots
{
    /// <summary>
    ///     Difficulty of the demo, persisted as an enum.
    /// </summary>
    public enum DemoDifficulty
    {
        /// <summary>
        ///     Easy.
        /// </summary>
        Easy,

        /// <summary>
        ///     Normal.
        /// </summary>
        Normal,

        /// <summary>
        ///     Hard.
        /// </summary>
        Hard,
    }

    /// <summary>
    ///     Settings shared by every save slot - kept by a manager of their own, in a slot of their own.
    /// </summary>
    /// <remarks>
    ///     Settings are not a part of a playthrough: switching between save slots must not change them. Registering
    ///     them with a second manager keeps them out of the loads of the game slots, while both managers share the
    ///     same storage.
    /// </remarks>
    [PersistentClass("settings")]
    public sealed class DemoSettings
    {
        /// <summary>
        ///     Name of the player.
        /// </summary>
        [PersistentProperty]
        public string PlayerName { get; set; } = "Player";

        /// <summary>
        ///     Volume of the music, from 0 to 1.
        /// </summary>
        [PersistentProperty]
        public float MusicVolume { get; set; } = 0.8f;

        /// <summary>
        ///     Difficulty of the game.
        /// </summary>
        [PersistentProperty]
        public DemoDifficulty Difficulty { get; set; } = DemoDifficulty.Normal;
    }
}
