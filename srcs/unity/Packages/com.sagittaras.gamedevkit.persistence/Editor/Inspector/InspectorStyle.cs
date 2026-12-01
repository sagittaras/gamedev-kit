#nullable enable
using System;
using System.Globalization;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Sagittaras.Persistence.Unity.Editor.Inspector
{
    /// <summary>
    ///     Colors, fonts and formatting shared by the parts of the Save Inspector.
    /// </summary>
    /// <remarks>
    ///     The window is built in code rather than from UXML and USS, so the package carries no assets that have to
    ///     be found by path. Colors follow the editor skin.
    /// </remarks>
    internal static class InspectorStyle
    {
        /// <summary>
        ///     Monospace font of the editor, or null when the editor does not ship the expected one.
        /// </summary>
        private static Font? _monospace;

        private static bool _monospaceLoaded;

        public static Color Border => new(0f, 0f, 0f, EditorGUIUtility.isProSkin ? 0.45f : 0.2f);

        public static Color CardBackground => EditorGUIUtility.isProSkin ? new Color(0.2f, 0.2f, 0.2f) : new Color(0.86f, 0.86f, 0.86f);

        public static Color CardHeader => EditorGUIUtility.isProSkin ? new Color(0.24f, 0.24f, 0.24f) : new Color(0.8f, 0.8f, 0.8f);

        public static Color Selection => EditorGUIUtility.isProSkin ? new Color(0.17f, 0.36f, 0.53f) : new Color(0.23f, 0.45f, 0.69f);

        public static Color Hover => EditorGUIUtility.isProSkin ? new Color(1f, 1f, 1f, 0.06f) : new Color(0f, 0f, 0f, 0.06f);

        public static Color Muted => EditorGUIUtility.isProSkin ? new Color(0.62f, 0.62f, 0.62f) : new Color(0.38f, 0.38f, 0.38f);

        public static Color Edited => new(0.95f, 0.65f, 0.2f);

        public static Color Warning => new(0.9f, 0.35f, 0.3f);

        /// <summary>
        ///     Rounds the corners of an element and gives it a thin border.
        /// </summary>
        public static void Frame(VisualElement element, float radius = 4f)
        {
            element.style.borderTopWidth = element.style.borderBottomWidth = element.style.borderLeftWidth = element.style.borderRightWidth = 1f;
            element.style.borderTopColor = element.style.borderBottomColor = element.style.borderLeftColor = element.style.borderRightColor = Border;
            element.style.borderTopLeftRadius = element.style.borderTopRightRadius = element.style.borderBottomLeftRadius = element.style.borderBottomRightRadius = radius;
        }

        /// <summary>
        ///     Sets the same padding on every side.
        /// </summary>
        public static void Padding(VisualElement element, float vertical, float horizontal)
        {
            element.style.paddingTop = element.style.paddingBottom = vertical;
            element.style.paddingLeft = element.style.paddingRight = horizontal;
        }

        /// <summary>
        ///     Creates a small rounded label marking a state - edited, changed on disk.
        /// </summary>
        public static Label Badge(string text, Color color)
        {
            Label badge = new(text);
            badge.style.fontSize = 10;
            badge.style.color = Color.black;
            badge.style.backgroundColor = color;
            badge.style.marginLeft = 6f;
            badge.style.paddingLeft = badge.style.paddingRight = 5f;
            badge.style.paddingTop = badge.style.paddingBottom = 1f;
            badge.style.borderTopLeftRadius = badge.style.borderTopRightRadius = badge.style.borderBottomLeftRadius = badge.style.borderBottomRightRadius = 6f;

            return badge;
        }

        /// <summary>
        ///     Creates a label in the muted color of secondary information.
        /// </summary>
        public static Label MutedLabel(string text = "")
        {
            Label label = new(text);
            label.style.color = Muted;

            return label;
        }

        /// <summary>
        ///     Writes text in the monospace font of the editor, when it has one.
        /// </summary>
        public static void Monospace(VisualElement element)
        {
            if (!_monospaceLoaded)
            {
                _monospace = EditorGUIUtility.Load("Fonts/RobotoMono/RobotoMono-Regular.ttf") as Font;
                _monospaceLoaded = true;
            }

            if (_monospace != null)
            {
                element.style.unityFontDefinition = FontDefinition.FromFont(_monospace);
            }
        }

        /// <summary>
        ///     Formats a number of bytes for people.
        /// </summary>
        public static string Size(long bytes)
        {
            return bytes switch
            {
                < 1024 => $"{bytes} B",
                < 1024 * 1024 => $"{bytes / 1024d:0.#} KB",
                _ => $"{bytes / (1024d * 1024d):0.#} MB",
            };
        }

        /// <summary>
        ///     Describes how long ago a moment was, roughly.
        /// </summary>
        public static string Age(DateTime utc)
        {
            TimeSpan age = DateTime.UtcNow - utc;

            return age.TotalSeconds switch
            {
                < 0 => utc.ToLocalTime().ToString("g", CultureInfo.CurrentCulture),
                < 45 => "just now",
                < 90 => "a minute ago",
                < 3600 => $"{(int)age.TotalMinutes} minutes ago",
                < 7200 => "an hour ago",
                < 86400 => $"{(int)age.TotalHours} hours ago",
                < 172800 => "yesterday",
                < 604800 => $"{(int)age.TotalDays} days ago",
                _ => utc.ToLocalTime().ToString("d", CultureInfo.CurrentCulture),
            };
        }

        /// <summary>
        ///     Reads text as JSON the way the package's serializer writes it - strings looking like dates stay strings.
        /// </summary>
        /// <param name="text">Text to read.</param>
        /// <param name="token">The parsed JSON, or null when the text is not JSON.</param>
        /// <param name="error">Why the text is not JSON, or null when it is.</param>
        /// <returns>Returns true when the text is a single JSON value; otherwise false.</returns>
        public static bool TryParseJson(string text, out JToken? token, out string? error)
        {
            try
            {
                using JsonTextReader reader = new(new StringReader(text))
                {
                    DateParseHandling = DateParseHandling.None,
                    FloatParseHandling = FloatParseHandling.Double,
                };

                token = JToken.ReadFrom(reader);
                if (reader.Read())
                {
                    throw new JsonReaderException($"Unexpected content after the end of the value, line {reader.LineNumber}, position {reader.LinePosition}.");
                }

                error = null;
                return true;
            }
            catch (JsonReaderException exception)
            {
                token = null;
                error = exception.Message;
                return false;
            }
        }

        /// <summary>
        ///     Writes JSON indented, as the package's serializer does.
        /// </summary>
        public static string FormatJson(JToken token)
        {
            return token.ToString(Formatting.Indented);
        }
    }
}
