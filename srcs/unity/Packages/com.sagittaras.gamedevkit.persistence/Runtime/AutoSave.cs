#nullable enable
using System;
using UnityEngine;

namespace Sagittaras.Persistence.Unity
{
    /// <summary>
    ///     Saves a slot whenever the application may be about to go away - paused, out of focus, quitting.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Attached by <see cref="Attach"/>, onto a game object of its own that survives scene loads. The slot
    ///         is the game's current one and may change at any time - after the player picks a save, or to null
    ///         while there is none yet, which keeps the auto save idle.
    ///     </para>
    ///     <para>
    ///         The auto save writes whatever state the game holds at that moment. Set <see cref="Slot"/> to null
    ///         before deleting the slot it points at - otherwise the next trigger writes the state straight back and
    ///         the deleted save reappears. The same goes for an empty slot the player only looked at: point the
    ///         auto save at it once the player saved it, unless an untouched new game is meant to be saved too.
    ///     </para>
    ///     <para>
    ///         A failed save is logged rather than thrown, as there is nobody to catch an exception thrown from a
    ///         message of the application's life.
    ///     </para>
    /// </remarks>
    [DisallowMultipleComponent]
    [AddComponentMenu("")]
    public sealed class AutoSave : MonoBehaviour
    {
        /// <summary>
        ///     Manager saving the slot, or null while not attached.
        /// </summary>
        private ISaveManager? _manager;

        /// <summary>
        ///     Slot to save into, or null while there is none.
        /// </summary>
        public string? Slot { get; set; }

        /// <summary>
        ///     Moments to save at.
        /// </summary>
        public AutoSaveTriggers Triggers { get; set; }

        /// <summary>
        ///     Attaches an auto save to a new game object surviving scene loads.
        /// </summary>
        /// <param name="manager">Manager saving the slot.</param>
        /// <param name="slot">Slot to save into, or null while there is none yet.</param>
        /// <param name="triggers">Moments to save at.</param>
        /// <returns>Returns the attached auto save.</returns>
        public static AutoSave Attach(ISaveManager manager, string? slot, AutoSaveTriggers triggers = AutoSaveTriggers.All)
        {
            GameObject host = new("[Sagittaras Persistence] Auto Save");
            DontDestroyOnLoad(host);

            AutoSave autoSave = host.AddComponent<AutoSave>();
            autoSave._manager = manager;
            autoSave.Slot = slot;
            autoSave.Triggers = triggers;

            return autoSave;
        }

        /// <summary>
        ///     Stops the auto save and destroys its game object.
        /// </summary>
        public void Detach()
        {
            Destroy(gameObject);
        }

        /// <summary>
        ///     Saves when the application is paused.
        /// </summary>
        private void OnApplicationPause(bool paused)
        {
            if (paused)
            {
                SaveOn(AutoSaveTriggers.Pause);
            }
        }

        /// <summary>
        ///     Saves when the application loses the focus.
        /// </summary>
        private void OnApplicationFocus(bool focused)
        {
            if (!focused)
            {
                SaveOn(AutoSaveTriggers.FocusLost);
            }
        }

        /// <summary>
        ///     Saves when the application quits.
        /// </summary>
        private void OnApplicationQuit()
        {
            SaveOn(AutoSaveTriggers.Quit);
        }

        /// <summary>
        ///     Saves the slot, when the moment is one of the triggers and there is a slot to save into.
        /// </summary>
        /// <param name="trigger">The moment that came.</param>
        private void SaveOn(AutoSaveTriggers trigger)
        {
            if (_manager == null || (Triggers & trigger) == 0 || string.IsNullOrEmpty(Slot))
            {
                return;
            }

            try
            {
                _manager.Save(Slot!);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
            }
        }
    }
}
