#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Sagittaras.Persistence.Storage;
using Sagittaras.Persistence.Unity.Storage;
using UnityEditor;
using UnityEngine;

namespace Sagittaras.Persistence.Unity
{
    /// <summary>
    ///     Editor window listing the save slots and letting their sections be read, edited and deleted.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The window works on the storage, not on a running game: it shows the sections as they were written,
    ///         and an edit is read by the game on its next load. It needs no serializer, so it shows the sections
    ///         of objects whose types it has never heard of just as well.
    ///     </para>
    ///     <para>
    ///         By default it reads <see cref="UnityPersistence.CreateDefaultStorage"/>. A game keeping its saves
    ///         elsewhere points it at its own storage from an editor script:
    ///         <code>
    ///         [InitializeOnLoadMethod]
    ///         private static void UseGameStorage()
    ///         {
    ///             SaveInspectorWindow.StorageProvider = () => new MyVaultStorage();
    ///         }
    ///         </code>
    ///     </para>
    /// </remarks>
    public sealed class SaveInspectorWindow : EditorWindow
    {
        /// <summary>
        ///     Width of the list of slots.
        /// </summary>
        private const float SlotListWidth = 200f;

        /// <summary>
        ///     Width of the buttons of a section.
        /// </summary>
        private const float SectionButtonWidth = 56f;

        /// <summary>
        ///     Style of the text of a section, created on first use - the editor styles do not exist before the
        ///     first OnGUI.
        /// </summary>
        private static GUIStyle? _sectionTextStyle;

        /// <summary>
        ///     Sections of the selected slot.
        /// </summary>
        private readonly List<SectionEditor> _sections = new();

        /// <summary>
        ///     Storage the window reads, or null while it could not be created.
        /// </summary>
        private ISaveStorage? _storage;

        /// <summary>
        ///     Slots of the storage.
        /// </summary>
        private IReadOnlyList<string> _slots = Array.Empty<string>();

        /// <summary>
        ///     Selected slot, or null while none is.
        /// </summary>
        private string? _slot;

        /// <summary>
        ///     Error of the last operation, shown until the next one succeeds.
        /// </summary>
        private string? _error;

        /// <summary>
        ///     Action requested by a button, run once the layout of the frame is closed.
        /// </summary>
        /// <remarks>
        ///     Changing the sections or opening a dialog in the middle of the layout would leave its groups
        ///     mismatched, so buttons only request their action.
        /// </remarks>
        private Action? _pending;

        private Vector2 _slotScroll;

        private Vector2 _sectionScroll;

        /// <summary>
        ///     Creates the storage the window reads.
        /// </summary>
        /// <remarks>
        ///     Defaults to <see cref="UnityPersistence.CreateDefaultStorage"/>. Set it from an
        ///     <see cref="InitializeOnLoadMethodAttribute"/> method when the game keeps its saves elsewhere.
        /// </remarks>
        public static Func<ISaveStorage> StorageProvider { get; set; } = UnityPersistence.CreateDefaultStorage;

        /// <summary>
        ///     Style of the text of a section.
        /// </summary>
        private static GUIStyle SectionTextStyle => _sectionTextStyle ??= new GUIStyle(EditorStyles.textArea) { wordWrap = true };

        /// <summary>
        ///     Whether any section holds an edit that was not written yet.
        /// </summary>
        private bool HasEdits => _sections.Any(section => section.IsEdited);

        /// <summary>
        ///     Opens the window.
        /// </summary>
        [MenuItem("Tools/Sagittaras/Save Inspector")]
        public static void Open()
        {
            SaveInspectorWindow window = GetWindow<SaveInspectorWindow>();
            window.titleContent = new GUIContent("Save Inspector");
            window.Show();
        }

        private void OnEnable()
        {
            Reload();
        }

        private void OnGUI()
        {
            DrawToolbar();

            if (_error != null)
            {
                EditorGUILayout.HelpBox(_error, MessageType.Error);
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                DrawSlots();
                DrawSections();
            }

            if (_pending == null)
            {
                return;
            }

            Action pending = _pending;
            _pending = null;
            Run(pending);
            Repaint();
        }

        private void DrawToolbar()
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                if (GUILayout.Button("Refresh", EditorStyles.toolbarButton, GUILayout.Width(60f)))
                {
                    _pending = () =>
                    {
                        if (ConfirmDiscardingEdits())
                        {
                            Reload();
                        }
                    };
                }

                GUILayout.Label(Describe(_storage), EditorStyles.miniLabel);
                GUILayout.FlexibleSpace();

                if (_storage is FileSaveStorage files && GUILayout.Button("Open Folder", EditorStyles.toolbarButton, GUILayout.Width(80f)))
                {
                    _pending = () => OpenFolder(files);
                }
            }
        }

        private void DrawSlots()
        {
            using (new EditorGUILayout.VerticalScope(GUILayout.Width(SlotListWidth)))
            {
                GUILayout.Label("Slots", EditorStyles.boldLabel);

                _slotScroll = EditorGUILayout.BeginScrollView(_slotScroll);
                if (_slots.Count == 0)
                {
                    GUILayout.Label("No saves found.", EditorStyles.miniLabel);
                }

                foreach (string slot in _slots)
                {
                    bool selected = slot == _slot;
                    if (GUILayout.Toggle(selected, slot, EditorStyles.miniButton) && !selected)
                    {
                        _pending = () => Select(slot);
                    }
                }

                EditorGUILayout.EndScrollView();

                using (new EditorGUI.DisabledScope(_slot == null))
                {
                    if (GUILayout.Button("Delete Slot"))
                    {
                        _pending = DeleteSlot;
                    }
                }
            }
        }

        private void DrawSections()
        {
            using (new EditorGUILayout.VerticalScope())
            {
                if (_slot == null)
                {
                    GUILayout.Label("Select a slot to see its sections.", EditorStyles.centeredGreyMiniLabel);
                    return;
                }

                GUILayout.Label($"Sections of '{_slot}'", EditorStyles.boldLabel);
                if (EditorApplication.isPlaying)
                {
                    EditorGUILayout.HelpBox("The game reads an edit on its next load, and its next save overwrites it.", MessageType.Info);
                }

                _sectionScroll = EditorGUILayout.BeginScrollView(_sectionScroll);
                foreach (SectionEditor section in _sections)
                {
                    DrawSection(section);
                }

                EditorGUILayout.EndScrollView();
            }
        }

        private void DrawSection(SectionEditor section)
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    section.Expanded = EditorGUILayout.Foldout(section.Expanded, section.IsEdited ? section.Key + " *" : section.Key, true);
                    GUILayout.FlexibleSpace();

                    using (new EditorGUI.DisabledScope(!section.IsEdited))
                    {
                        if (GUILayout.Button("Revert", EditorStyles.miniButtonLeft, GUILayout.Width(SectionButtonWidth)))
                        {
                            _pending = () => Revert(section);
                        }

                        if (GUILayout.Button("Save", EditorStyles.miniButtonMid, GUILayout.Width(SectionButtonWidth)))
                        {
                            _pending = () => Write(section);
                        }
                    }

                    if (GUILayout.Button("Delete", EditorStyles.miniButtonRight, GUILayout.Width(SectionButtonWidth)))
                    {
                        _pending = () => Delete(section);
                    }
                }

                if (section.Expanded)
                {
                    section.Text = EditorGUILayout.TextArea(section.Text, SectionTextStyle, GUILayout.MinHeight(60f));
                }
            }
        }

        /// <summary>
        ///     Reads the slots and the sections of the selected slot again, dropping any edits.
        /// </summary>
        private void Reload()
        {
            _sections.Clear();

            try
            {
                _storage = StorageProvider();
                _slots = _storage.GetSlots();
                if (_slot != null && !_slots.Contains(_slot))
                {
                    _slot = null;
                }

                if (_slot != null)
                {
                    foreach (string key in _storage.GetKeys(_slot))
                    {
                        if (_storage.TryRead(_slot, key, out string? data))
                        {
                            _sections.Add(new SectionEditor(key, data));
                        }
                    }
                }

                _error = null;
            }
            catch (Exception exception)
            {
                _error = $"The saves could not be read: {exception.Message}";
            }
        }

        private void Select(string slot)
        {
            if (!ConfirmDiscardingEdits())
            {
                return;
            }

            _slot = slot;
            Reload();
        }

        private void Revert(SectionEditor section)
        {
            section.Text = section.Stored;
        }

        private void Write(SectionEditor section)
        {
            if (!IsJson(section.Text) && !EditorUtility.DisplayDialog("Save Inspector", $"Section '{section.Key}' is not valid JSON. Write it anyway?", "Write", "Cancel"))
            {
                return;
            }

            _storage!.Write(_slot!, section.Key, section.Text);
            section.Stored = section.Text;
        }

        private void Delete(SectionEditor section)
        {
            if (!EditorUtility.DisplayDialog("Save Inspector", $"Delete section '{section.Key}' of slot '{_slot}'? This cannot be undone.", "Delete", "Cancel"))
            {
                return;
            }

            _storage!.Delete(_slot!, section.Key);
            _sections.Remove(section);
            if (_sections.Count == 0)
            {
                Reload();
            }
        }

        private void DeleteSlot()
        {
            if (!EditorUtility.DisplayDialog("Save Inspector", $"Delete slot '{_slot}' with all its sections? This cannot be undone.", "Delete", "Cancel"))
            {
                return;
            }

            _storage!.DeleteSlot(_slot!);
            _slot = null;
            Reload();
        }

        private void OpenFolder(FileSaveStorage files)
        {
            string folder = _slot != null ? Path.Combine(files.RootDirectory, _slot) : files.RootDirectory;
            if (!Directory.Exists(folder))
            {
                EditorUtility.DisplayDialog("Save Inspector", $"There are no saves yet - {files.RootDirectory} does not exist.", "OK");
                return;
            }

            EditorUtility.RevealInFinder(folder);
        }

        /// <summary>
        ///     Runs an action requested by a button, showing its failure in the window.
        /// </summary>
        private void Run(Action action)
        {
            try
            {
                action();
            }
            catch (Exception exception)
            {
                _error = exception.Message;
            }
        }

        /// <summary>
        ///     Asks whether edits not written yet may be dropped; true right away when there are none.
        /// </summary>
        private bool ConfirmDiscardingEdits()
        {
            return !HasEdits || EditorUtility.DisplayDialog("Save Inspector", "Some sections hold edits that were not written. Discard them?", "Discard", "Cancel");
        }

        /// <summary>
        ///     Tells whether the text is valid JSON.
        /// </summary>
        private static bool IsJson(string text)
        {
            try
            {
                JToken.Parse(text);
                return true;
            }
            catch (JsonReaderException)
            {
                return false;
            }
        }

        /// <summary>
        ///     Describes where the storage keeps the saves.
        /// </summary>
        private static string Describe(ISaveStorage? storage)
        {
            return storage switch
            {
                FileSaveStorage files => files.RootDirectory,
                PlayerPrefsSaveStorage prefs => $"Player preferences, prefix '{prefs.Prefix}'",
                null => "No storage",
                _ => storage.GetType().Name,
            };
        }

        /// <summary>
        ///     A section of the selected slot, as written and as edited.
        /// </summary>
        private sealed class SectionEditor
        {
            public SectionEditor(string key, string stored)
            {
                Key = key;
                Stored = stored;
                Text = stored;
            }

            public string Key { get; }

            public string Stored { get; set; }

            public string Text { get; set; }

            public bool Expanded { get; set; } = true;

            public bool IsEdited => Text != Stored;
        }
    }
}
