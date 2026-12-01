#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Sagittaras.Persistence.Storage;
using Sagittaras.Persistence.Unity.Editor.Inspector;
using Sagittaras.Persistence.Unity.Storage;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Sagittaras.Persistence.Unity.Editor
{
    /// <summary>
    ///     Editor window listing the save slots and letting their sections be read, edited and deleted.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The window works on the storage, not on a running game: it shows the sections as they were written,
    ///         and an edit is read by the game on its next load. It needs no serializer - a JSON section is edited
    ///         value by value or as text, any other section as text - so it shows the sections of objects whose types
    ///         it has never heard of just as well.
    ///     </para>
    ///     <para>
    ///         The auto refresh watches the storage while the window is open, so the saves of a game running in play
    ///         mode appear as they are written. Edits are never overwritten by it - a section changed on disk while
    ///         edited is only marked.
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
        ///     Seconds between two looks of the auto refresh into the storage.
        /// </summary>
        private const double AutoRefreshInterval = 1d;

        [SerializeField]
        private string _selectedSlot = "";

        [SerializeField]
        private bool _autoRefresh = true;

        [SerializeField]
        private string _filter = "";

        private ISaveStorage? _storage;
        private List<SlotSnapshot> _slots = new();
        private string _fingerprint = "";
        private double _nextRefresh;

        private SlotList? _slotList;
        private SlotPanel? _slotPanel;
        private Label? _storageLabel;
        private HelpBox? _error;
        private ToolbarButton? _openFolder;

        /// <summary>
        ///     Creates the storage the window reads.
        /// </summary>
        /// <remarks>
        ///     Defaults to <see cref="UnityPersistence.CreateDefaultStorage"/>. Set it from an
        ///     <see cref="InitializeOnLoadMethodAttribute"/> method when the game keeps its saves elsewhere.
        /// </remarks>
        public static Func<ISaveStorage> StorageProvider { get; set; } = UnityPersistence.CreateDefaultStorage;

        /// <summary>
        ///     Opens the window.
        /// </summary>
        [MenuItem("Tools/Sagittaras/Save Inspector")]
        public static void Open()
        {
            SaveInspectorWindow window = GetWindow<SaveInspectorWindow>();
            window.titleContent = new GUIContent("Save Inspector");
            window.minSize = new Vector2(640f, 320f);
            window.Show();
        }

        /// <inheritdoc />
        public override void SaveChanges()
        {
            _slotPanel?.SaveAll();
            base.SaveChanges();
        }

        private void OnEnable()
        {
            saveChangesMessage = "Some sections of the save hold edits that were not written. Write them now?";
            EditorApplication.update += AutoRefresh;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        private void OnDisable()
        {
            EditorApplication.update -= AutoRefresh;
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
        }

        private void CreateGUI()
        {
            VisualElement root = rootVisualElement;
            root.Add(CreateToolbar());

            _error = new HelpBox("", HelpBoxMessageType.Error);
            _error.style.display = DisplayStyle.None;
            root.Add(_error);

            TwoPaneSplitView split = new(0, 220f, TwoPaneSplitViewOrientation.Horizontal) { viewDataKey = "sagittaras-persistence-save-inspector-split" };
            split.style.flexGrow = 1f;
            root.Add(split);

            _slotList = new SlotList();
            _slotList.style.borderRightWidth = 1f;
            _slotList.style.borderRightColor = InspectorStyle.Border;
            _slotList.SlotSelected += SelectSlot;
            _slotList.DuplicateRequested += DuplicateSlot;
            _slotList.RevealRequested += RevealSlot;
            _slotList.DeleteRequested += DeleteSlot;
            _slotList.SetFilter(_filter);
            split.Add(_slotList);

            _slotPanel = new SlotPanel();
            _slotPanel.Written += () => Reload(false, true);
            _slotPanel.EditsChanged += () => hasUnsavedChanges = _slotPanel.HasEdits;
            _slotPanel.DuplicateRequested += DuplicateSlot;
            _slotPanel.DeleteRequested += DeleteSlot;
            split.Add(_slotPanel);

            Reload(true, true);
        }

        private VisualElement CreateToolbar()
        {
            Toolbar toolbar = new();

            toolbar.Add(new ToolbarButton(() => Reload(true, true)) { text = "Refresh", tooltip = "Reads the storage again." });

            ToolbarToggle autoRefresh = new() { text = "Auto Refresh", value = _autoRefresh, tooltip = "Watches the storage while the window is open - saves of a game in play mode appear as they are written." };
            autoRefresh.RegisterValueChangedCallback(change => _autoRefresh = change.newValue);
            toolbar.Add(autoRefresh);

            ToolbarSearchField search = new() { value = _filter, tooltip = "Shows only the slots whose name contains the text." };
            search.style.width = 180f;
            search.RegisterValueChangedCallback(change =>
            {
                _filter = change.newValue ?? "";
                _slotList?.SetFilter(_filter);
            });
            toolbar.Add(search);

            VisualElement spacer = new();
            spacer.style.flexGrow = 1f;
            toolbar.Add(spacer);

            _storageLabel = InspectorStyle.MutedLabel();
            _storageLabel.style.unityTextAlign = TextAnchor.MiddleRight;
            _storageLabel.style.marginRight = 6f;
            _storageLabel.style.overflow = Overflow.Hidden;
            _storageLabel.style.flexShrink = 1f;
            toolbar.Add(_storageLabel);

            _openFolder = new ToolbarButton(OpenFolder) { text = "Open Folder", tooltip = "Opens the folder of the saves - of the selected slot when there is one." };
            toolbar.Add(_openFolder);

            return toolbar;
        }

        /// <summary>
        ///     Reads the storage and shows what changed.
        /// </summary>
        /// <param name="recreateStorage">Whether to ask <see cref="StorageProvider"/> for a new storage.</param>
        /// <param name="force">Whether to update the view even when nothing changed on disk.</param>
        private void Reload(bool recreateStorage, bool force)
        {
            if (_slotList == null || _slotPanel == null)
            {
                return;
            }

            try
            {
                if (recreateStorage || _storage == null)
                {
                    _storage = StorageProvider();
                }

                ISaveStorage storage = _storage;
                List<SlotSnapshot> slots = storage.GetSlots().Select(slot => SlotSnapshot.Read(storage, slot)).ToList();
                string fingerprint = string.Join("\u0001", slots.Select(slot => slot.Name + "\u0002" + slot.Fingerprint));
                _error!.style.display = DisplayStyle.None;

                if (!force && fingerprint == _fingerprint)
                {
                    return;
                }

                _fingerprint = fingerprint;
                _slots = slots;
                if (_slots.All(slot => slot.Name != _selectedSlot))
                {
                    _selectedSlot = _slots.FirstOrDefault()?.Name ?? "";
                }

                _storageLabel!.text = Describe(storage);
                _openFolder!.style.display = storage is FileSaveStorage ? DisplayStyle.Flex : DisplayStyle.None;
                _slotList.CanReveal = storage is FileSaveStorage;
                _slotList.SetSlots(_slots, _selectedSlot);
                _slotPanel.Show(storage, _slots.FirstOrDefault(slot => slot.Name == _selectedSlot));
            }
            catch (Exception exception)
            {
                _error!.text = $"The saves could not be read: {exception.Message}";
                _error.style.display = DisplayStyle.Flex;
            }
        }

        private void AutoRefresh()
        {
            if (!_autoRefresh || EditorApplication.timeSinceStartup < _nextRefresh)
            {
                return;
            }

            _nextRefresh = EditorApplication.timeSinceStartup + AutoRefreshInterval;
            Reload(false, false);
        }

        private void OnPlayModeChanged(PlayModeStateChange change)
        {
            _slotPanel?.SetPlayMode(change == PlayModeStateChange.EnteredPlayMode);
            if (change is PlayModeStateChange.EnteredEditMode or PlayModeStateChange.EnteredPlayMode)
            {
                Reload(false, false);
            }
        }

        private void SelectSlot(string slot)
        {
            if (slot == _selectedSlot || !ConfirmDiscardingEdits())
            {
                return;
            }

            _selectedSlot = slot;
            Reload(false, true);
        }

        private void DuplicateSlot(string slot)
        {
            ISaveStorage storage = _storage!;
            string copy = UniqueName($"{slot}-copy");

            try
            {
                foreach (string key in storage.GetKeys(slot))
                {
                    if (storage.TryRead(slot, key, out string? data))
                    {
                        storage.Write(copy, key, data);
                    }
                }
            }
            catch (Exception exception)
            {
                EditorUtility.DisplayDialog("Save Inspector", $"Slot '{slot}' could not be duplicated:\n\n{exception.Message}", "OK");
            }

            if (ConfirmDiscardingEdits())
            {
                _selectedSlot = copy;
            }

            Reload(false, true);
        }

        private void DeleteSlot(string slot)
        {
            if (!EditorUtility.DisplayDialog("Save Inspector", $"Delete slot '{slot}' with all its sections? This cannot be undone.", "Delete", "Cancel"))
            {
                return;
            }

            try
            {
                _storage!.DeleteSlot(slot);
            }
            catch (Exception exception)
            {
                EditorUtility.DisplayDialog("Save Inspector", $"Slot '{slot}' could not be deleted:\n\n{exception.Message}", "OK");
            }

            Reload(false, true);
        }

        private void RevealSlot(string slot)
        {
            if (_storage is FileSaveStorage files)
            {
                Reveal(Path.Combine(files.RootDirectory, slot), files.RootDirectory);
            }
        }

        private void OpenFolder()
        {
            if (_storage is FileSaveStorage files)
            {
                Reveal(_selectedSlot.Length > 0 ? Path.Combine(files.RootDirectory, _selectedSlot) : files.RootDirectory, files.RootDirectory);
            }
        }

        private static void Reveal(string folder, string root)
        {
            if (Directory.Exists(folder))
            {
                EditorUtility.RevealInFinder(folder);
            }
            else
            {
                EditorUtility.DisplayDialog("Save Inspector", $"There are no saves yet - {root} does not exist.", "OK");
            }
        }

        /// <summary>
        ///     Asks whether edits not written yet may be dropped; true right away when there are none.
        /// </summary>
        private bool ConfirmDiscardingEdits()
        {
            return _slotPanel is not { HasEdits: true }
                || EditorUtility.DisplayDialog("Save Inspector", "Some sections hold edits that were not written. Discard them?", "Discard", "Cancel");
        }

        private string UniqueName(string name)
        {
            string candidate = name;
            for (int index = 2; _slots.Any(slot => slot.Name == candidate); index++)
            {
                candidate = $"{name}-{index}";
            }

            return candidate;
        }

        private static string Describe(ISaveStorage storage)
        {
            return storage switch
            {
                FileSaveStorage files => files.RootDirectory,
                PlayerPrefsSaveStorage prefs => $"Player preferences, prefix '{prefs.Prefix}'",
                _ => storage.GetType().Name,
            };
        }
    }
}
