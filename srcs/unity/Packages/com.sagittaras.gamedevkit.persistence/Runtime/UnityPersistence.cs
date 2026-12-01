#nullable enable
using System.IO;
using Sagittaras.Persistence.Building;
using Sagittaras.Persistence.Serialization;
using Sagittaras.Persistence.Storage;
using Sagittaras.Persistence.Unity.Serialization;
using Sagittaras.Persistence.Unity.Storage;
using UnityEngine;

namespace Sagittaras.Persistence.Unity
{
    /// <summary>
    ///     The defaults of the Unity package - where the saves are kept and how they are written.
    /// </summary>
    /// <remarks>
    ///     <c>UnityPersistence.CreateBuilder()</c> is the whole setup most games need: the saves go to JSON files in
    ///     <see cref="SavesDirectory"/>, or to the player preferences on WebGL, where files do not reliably outlive
    ///     the page. The Save Inspector reads the same storage, so it shows the saves of a game using these defaults
    ///     without any further setup.
    /// </remarks>
    public static class UnityPersistence
    {
        /// <summary>
        ///     Name of the directory of the saves within <see cref="Application.persistentDataPath"/>.
        /// </summary>
        public const string SavesFolder = "Saves";

        /// <summary>
        ///     Extension of the save files.
        /// </summary>
        public const string FileExtension = ".json";

        /// <summary>
        ///     Directory the default storage keeps the save files in.
        /// </summary>
        public static string SavesDirectory => Path.Combine(Application.persistentDataPath, SavesFolder);

        /// <summary>
        ///     Creates the storage the saves are kept in by default.
        /// </summary>
        /// <returns>
        ///     Returns a <see cref="PlayerPrefsSaveStorage"/> in a WebGL build, otherwise a
        ///     <see cref="FileSaveStorage"/> writing JSON files into <see cref="SavesDirectory"/>.
        /// </returns>
        public static ISaveStorage CreateDefaultStorage()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return new PlayerPrefsSaveStorage();
#else
            return new FileSaveStorage(SavesDirectory, FileExtension);
#endif
        }

        /// <summary>
        ///     Creates the serializer the saves are written with by default.
        /// </summary>
        /// <returns>Returns a <see cref="NewtonsoftSaveSerializer"/> with its default settings.</returns>
        public static ISaveSerializer CreateDefaultSerializer()
        {
            return new NewtonsoftSaveSerializer();
        }

        /// <summary>
        ///     Creates a builder set up with the default storage and serializer.
        /// </summary>
        /// <remarks>
        ///     Both can still be replaced on the returned builder - an adapter over an anti-cheat vault as the
        ///     storage, a serializer with settings of the game's own.
        /// </remarks>
        /// <returns>Returns the builder, ready for the registrations.</returns>
        public static ISaveRegistryBuilder CreateBuilder()
        {
            return new SaveRegistryBuilder()
                .WithStorage(CreateDefaultStorage())
                .WithSerializer(CreateDefaultSerializer());
        }
    }
}
