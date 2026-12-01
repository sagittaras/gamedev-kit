using System;

namespace Sagittaras.Persistence
{
    /// <summary>
    ///     Thrown when a save cannot be written or read.
    /// </summary>
    /// <remarks>
    ///     Wraps whatever the serializer or the persistent object threw, and names the slot and the section it
    ///     happened in - an exception from deep inside a serializer rarely says which of the saved objects it
    ///     choked on.
    /// </remarks>
    public class PersistenceException : Exception
    {
        /// <summary>
        ///     Creates the exception.
        /// </summary>
        /// <param name="message">Message describing what could not be done.</param>
        public PersistenceException(string message) : base(message)
        {
        }

        /// <summary>
        ///     Creates the exception wrapping its cause.
        /// </summary>
        /// <param name="message">Message describing what could not be done.</param>
        /// <param name="innerException">Exception that caused it.</param>
        public PersistenceException(string message, Exception innerException) : base(message, innerException)
        {
        }
    }
}
