#nullable enable
using System.Collections.Generic;
using Sagittaras.Persistence.Attributes;

namespace Sagittaras.Persistence.Samples.SaveSlots
{
    /// <summary>
    ///     A plain C# object persisting through its marked properties - a value per property, numbers and lists
    ///     alike.
    /// </summary>
    /// <remarks>
    ///     Like the player, it starts over before every load, so a slot that holds nothing begins a new game.
    /// </remarks>
    [PersistentClass("progress")]
    public sealed class DemoProgress : IBeforePersistentLoad
    {
        /// <summary>
        ///     Coins the player has collected.
        /// </summary>
        [PersistentProperty]
        public int Coins { get; set; }

        /// <summary>
        ///     Seconds played in the slot.
        /// </summary>
        [PersistentProperty]
        public float PlayTime { get; set; }

        /// <summary>
        ///     Achievements unlocked in the slot.
        /// </summary>
        [PersistentProperty]
        public List<string> Achievements { get; set; } = new();

        /// <summary>
        ///     Collects a coin, unlocking an achievement now and then.
        /// </summary>
        public void AddCoin()
        {
            Coins++;

            string? achievement = Coins switch
            {
                1 => "First coin",
                10 => "Ten coins",
                25 => "Coin hoarder",
                _ => null,
            };

            if (achievement != null && !Achievements.Contains(achievement))
            {
                Achievements.Add(achievement);
            }
        }

        /// <inheritdoc />
        public void BeforePersistentLoad()
        {
            Coins = 0;
            PlayTime = 0f;
            Achievements = new List<string>();
        }
    }
}
