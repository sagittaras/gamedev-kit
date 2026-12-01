using System;

namespace Sagittaras.Persistence.Unity
{
    /// <summary>
    ///     Moments of the application's life <see cref="AutoSave"/> saves at.
    /// </summary>
    [Flags]
    public enum AutoSaveTriggers
    {
        /// <summary>
        ///     Saves at no moment - the auto save stays attached but idle.
        /// </summary>
        None = 0,

        /// <summary>
        ///     Saves when the application is paused - sent to the background on a mobile device, the moment it may
        ///     be killed without any further notice.
        /// </summary>
        Pause = 1,

        /// <summary>
        ///     Saves when the application loses the focus - including, in the editor, every switch to another
        ///     window during play mode.
        /// </summary>
        FocusLost = 2,

        /// <summary>
        ///     Saves when the application quits.
        /// </summary>
        Quit = 4,

        /// <summary>
        ///     Saves at every moment above.
        /// </summary>
        All = Pause | FocusLost | Quit,
    }
}
