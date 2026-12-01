#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using Sagittaras.Persistence.Attributes;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.UnityLinker;

namespace Sagittaras.Persistence.Unity.Editor
{
    /// <summary>
    ///     Keeps the persistent types from being stripped out of an IL2CPP build.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Persistent properties are written and read through reflection, and so are the state objects of
    ///         <see cref="ISaveable{TState}"/> by Newtonsoft.Json. No code of the game calls those setters and
    ///         constructors directly, so a higher managed stripping level removes them and the save silently stops
    ///         loading in the build while it works in the editor.
    ///     </para>
    ///     <para>
    ///         Every type carrying <see cref="PersistentClassAttribute"/> is preserved as a whole for the build,
    ///         together with the types of its persistent properties, its state object and the types they are made
    ///         of, down to the types of the engine and the framework. A persistent type registered without the
    ///         attribute is not known here - mark it with <c>[Preserve]</c> or list it in a <c>link.xml</c>.
    ///     </para>
    /// </remarks>
    internal sealed class PersistentTypesLinker : IUnityLinkerProcessor
    {
        /// <summary>
        ///     Members walked for the types of a state object - what Newtonsoft.Json may write.
        /// </summary>
        private const BindingFlags StateMembers = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

        /// <summary>
        ///     Assemblies whose types are never walked or preserved - the framework, the engine and the serializer,
        ///     which have their own link.xml where they need one. Matches the name itself and any name below it,
        ///     so <c>System</c> covers <c>System.Core</c> but not a game's <c>Systems.Combat</c>.
        /// </summary>
        private static readonly string[] FrameworkAssemblies =
        {
            "mscorlib", "netstandard", "System", "Microsoft", "Mono", "UnityEngine", "UnityEditor", "Unity", "Newtonsoft.Json",
        };

        /// <inheritdoc />
        public int callbackOrder => 0;

        /// <inheritdoc />
        public string GenerateAdditionalLinkXmlFile(BuildReport report, UnityLinkerBuildPipelineData data)
        {
            HashSet<Type> preserved = new();
            foreach (Type type in TypeCache.GetTypesWithAttribute<PersistentClassAttribute>())
            {
                CollectPersistentType(type, preserved);
            }

            string path = Path.GetFullPath(Path.Combine("Temp", "Sagittaras.Persistence.link.xml"));
            File.WriteAllText(path, ToLinkXml(preserved));

            return path;
        }

        /// <summary>
        ///     Collects a persistent type, the types of its persistent properties and of its state object.
        /// </summary>
        /// <remarks>
        ///     Only the persistent members are walked - a component carries references to half of the scene, none
        ///     of which is written into the save.
        /// </remarks>
        private static void CollectPersistentType(Type type, HashSet<Type> preserved)
        {
            if (!IsGameType(type) || !preserved.Add(type))
            {
                return;
            }

            IEnumerable<Type> propertyTypes = type.GetProperties(StateMembers)
                .Where(property => property.GetCustomAttribute<PersistentPropertyAttribute>(true) != null)
                .Select(property => property.PropertyType);
            IEnumerable<Type> stateTypes = type.GetInterfaces()
                .Where(candidate => candidate.IsGenericType && candidate.GetGenericTypeDefinition() == typeof(ISaveable<>))
                .Select(saveable => saveable.GetGenericArguments()[0]);

            foreach (Type member in propertyTypes.Concat(stateTypes))
            {
                CollectStateType(member, preserved);
            }
        }

        /// <summary>
        ///     Collects a type a state is made of, and the types of its members, generic arguments and elements.
        /// </summary>
        private static void CollectStateType(Type type, HashSet<Type> preserved)
        {
            if (type.IsArray)
            {
                CollectStateType(type.GetElementType()!, preserved);
                return;
            }

            if (type is { IsGenericType: true, IsGenericTypeDefinition: false })
            {
                foreach (Type argument in type.GetGenericArguments())
                {
                    CollectStateType(argument, preserved);
                }

                type = type.GetGenericTypeDefinition();
            }

            if (type.IsGenericParameter || !IsGameType(type) || !preserved.Add(type))
            {
                return;
            }

            IEnumerable<Type> memberTypes = type.GetFields(StateMembers).Select(field => field.FieldType)
                .Concat(type.GetProperties(StateMembers).Where(property => property.GetIndexParameters().Length == 0).Select(property => property.PropertyType));

            foreach (Type member in memberTypes)
            {
                CollectStateType(member, preserved);
            }
        }

        /// <summary>
        ///     Tells whether the type belongs to the game rather than to the framework or the engine.
        /// </summary>
        private static bool IsGameType(Type type)
        {
            string assembly = type.Assembly.GetName().Name ?? "";

            return !FrameworkAssemblies.Any(root => assembly == root || assembly.StartsWith(root + ".", StringComparison.Ordinal));
        }

        /// <summary>
        ///     Writes the link.xml preserving the types as a whole.
        /// </summary>
        private static string ToLinkXml(IEnumerable<Type> types)
        {
            StringBuilder xml = new();
            xml.AppendLine("<linker>");

            foreach (IGrouping<string, Type> assembly in types.GroupBy(type => type.Assembly.GetName().Name ?? "").OrderBy(group => group.Key, StringComparer.Ordinal))
            {
                xml.AppendLine($"  <assembly fullname=\"{assembly.Key}\">");
                foreach (string name in assembly.Select(type => type.FullName!.Replace('+', '/')).OrderBy(name => name, StringComparer.Ordinal))
                {
                    xml.AppendLine($"    <type fullname=\"{System.Security.SecurityElement.Escape(name)}\" preserve=\"all\" />");
                }

                xml.AppendLine("  </assembly>");
            }

            xml.AppendLine("</linker>");

            return xml.ToString();
        }
    }
}
