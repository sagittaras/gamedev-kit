#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Sagittaras.Persistence.Storage;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Sagittaras.Persistence.Unity.Editor.Inspector
{
    /// <summary>
    ///     The selected slot - what its record says about it, its actions and a card per section.
    /// </summary>
    /// <remarks>
    ///     Cards are kept across refreshes of the same slot, so the edits, the mode and the collapsed parts of each
    ///     section survive the auto refresh; only the data on disk is handed to them.
    /// </remarks>
    internal sealed class SlotPanel : VisualElement
    {
        private readonly Dictionary<string, SectionCard> _cards = new();
        private readonly Label _title;
        private readonly Label _details;
        private readonly Button _saveAll;
        private readonly Button _revertAll;
        private readonly HelpBox _playModeNote;
        private readonly ScrollView _sections;
        private readonly Label _empty;
        private readonly Label _noSections;
        private readonly VisualElement _slotView;

        private ISaveStorage? _storage;
        private SlotSnapshot? _slot;
        private List<string> _order = new();

        public SlotPanel()
        {
            style.flexGrow = 1f;

            _empty = InspectorStyle.MutedLabel("Select a slot to see its sections.");
            _empty.style.unityTextAlign = TextAnchor.MiddleCenter;
            _empty.style.flexGrow = 1f;
            Add(_empty);

            _slotView = new VisualElement();
            _slotView.style.flexGrow = 1f;
            Add(_slotView);

            VisualElement header = new();
            header.style.flexDirection = FlexDirection.Row;
            header.style.alignItems = Align.Center;
            header.style.borderBottomWidth = 1f;
            header.style.borderBottomColor = InspectorStyle.Border;
            InspectorStyle.Padding(header, 8f, 10f);
            _slotView.Add(header);

            VisualElement titles = new();
            titles.style.flexGrow = 1f;
            titles.style.flexShrink = 1f;
            header.Add(titles);

            _title = new Label();
            _title.style.fontSize = 16;
            _title.style.unityFontStyleAndWeight = FontStyle.Bold;
            titles.Add(_title);

            _details = InspectorStyle.MutedLabel();
            _details.style.whiteSpace = WhiteSpace.Normal;
            titles.Add(_details);

            _saveAll = new Button(SaveAll) { text = "Save All", tooltip = "Writes the edits of every section." };
            _revertAll = new Button(RevertAll) { text = "Revert All", tooltip = "Drops the edits of every section." };
            Button duplicate = new(() => DuplicateRequested?.Invoke(_slot!.Name)) { text = "Duplicate", tooltip = "Copies the slot with all its sections under a new name." };
            Button delete = new(() => DeleteRequested?.Invoke(_slot!.Name)) { text = "Delete Slot", tooltip = "Deletes the slot with all its sections." };
            header.Add(_saveAll);
            header.Add(_revertAll);
            header.Add(duplicate);
            header.Add(delete);

            _playModeNote = new HelpBox("Play mode - the game reads an edit on its next load, and its next save overwrites it.", HelpBoxMessageType.Info);
            _playModeNote.style.marginLeft = _playModeNote.style.marginRight = 10f;
            _playModeNote.style.marginTop = 6f;
            _slotView.Add(_playModeNote);

            _noSections = InspectorStyle.MutedLabel("The slot holds no sections of the game.");
            InspectorStyle.Padding(_noSections, 8f, 10f);
            _slotView.Add(_noSections);

            _sections = new ScrollView(ScrollViewMode.Vertical);
            _sections.style.flexGrow = 1f;
            InspectorStyle.Padding(_sections.contentContainer, 8f, 10f);
            _slotView.Add(_sections);

            SetPlayMode(EditorApplication.isPlaying);
            Show(null, null);
        }

        /// <summary>
        ///     Raised after the panel wrote to the storage, so the slot list can catch up.
        /// </summary>
        public event Action? Written;

        /// <summary>
        ///     Raised when the edits of the panel changed.
        /// </summary>
        public event Action? EditsChanged;

        public event Action<string>? DuplicateRequested;

        public event Action<string>? DeleteRequested;

        /// <summary>
        ///     Whether any section holds edits that were not written.
        /// </summary>
        public bool HasEdits => _cards.Values.Any(card => card.IsEdited);

        /// <summary>
        ///     Shows a slot, or nothing.
        /// </summary>
        /// <remarks>
        ///     Showing the slot already shown keeps its cards and only hands them the data on disk. A card whose
        ///     section disappeared from disk is dropped, unless it holds edits - saving them writes the section back.
        /// </remarks>
        public void Show(ISaveStorage? storage, SlotSnapshot? slot)
        {
            bool sameSlot = slot != null && _slot?.Name == slot.Name;
            _storage = storage;
            _slot = slot;

            _empty.style.display = slot == null ? DisplayStyle.Flex : DisplayStyle.None;
            _slotView.style.display = slot == null ? DisplayStyle.None : DisplayStyle.Flex;

            if (!sameSlot)
            {
                _cards.Clear();
                _order.Clear();
                _sections.Clear();
            }

            if (slot == null)
            {
                OnEditsChanged();
                return;
            }

            foreach (SectionSnapshot section in slot.Sections)
            {
                if (_cards.TryGetValue(section.Key, out SectionCard? card))
                {
                    card.UpdateFromDisk(section.Data);
                }
                else
                {
                    _cards[section.Key] = new SectionCard(section.Key, section.Data, Write, Delete, OnEditsChanged);
                }
            }

            foreach (string key in _cards.Keys.Where(key => slot.Find(key) == null && !_cards[key].IsEdited).ToList())
            {
                _cards.Remove(key);
            }

            List<string> order = slot.Sections.Select(section => section.Key).Concat(_cards.Keys.Where(key => slot.Find(key) == null)).ToList();
            if (!order.SequenceEqual(_order))
            {
                _order = order;
                _sections.Clear();
                foreach (string key in order)
                {
                    _sections.Add(_cards[key]);
                }
            }

            _noSections.style.display = order.Count == 0 ? DisplayStyle.Flex : DisplayStyle.None;

            UpdateHeader();
            OnEditsChanged();
        }

        /// <summary>
        ///     Shows or hides the note about editing while the game runs.
        /// </summary>
        public void SetPlayMode(bool playing)
        {
            _playModeNote.style.display = playing ? DisplayStyle.Flex : DisplayStyle.None;
        }

        /// <summary>
        ///     Writes the edits of every section.
        /// </summary>
        public void SaveAll()
        {
            foreach (SectionCard card in _cards.Values.Where(card => card.IsEdited).ToList())
            {
                card.Save();
            }
        }

        /// <summary>
        ///     Drops the edits of every section.
        /// </summary>
        public void RevertAll()
        {
            foreach (SectionCard card in _cards.Values.Where(card => card.IsEdited).ToList())
            {
                card.Revert();
            }
        }

        private void UpdateHeader()
        {
            SlotSnapshot slot = _slot!;
            _title.text = slot.Name;

            List<string> details = new();
            details.Add(slot.SavedAt is { } savedAt
                ? $"Saved {savedAt.ToLocalTime().ToString("g", CultureInfo.CurrentCulture)} ({InspectorStyle.Age(savedAt)})"
                : slot.Record == null ? "No slot record - not saved by Sagittaras Persistence" : "Slot record without a time");
            if (slot.Format is { } format)
            {
                details.Add($"format {format}");
            }

            details.Add(slot.Sections.Count == 1 ? "1 section" : $"{slot.Sections.Count} sections");
            details.Add(InspectorStyle.Size(slot.Size));
            _details.text = string.Join("  ·  ", details);
        }

        private bool Write(string key, string data)
        {
            try
            {
                _storage!.Write(_slot!.Name, key, data);
                Written?.Invoke();
                return true;
            }
            catch (Exception exception)
            {
                EditorUtility.DisplayDialog("Save Inspector", $"Section '{key}' could not be written:\n\n{exception.Message}", "OK");
                return false;
            }
        }

        private void Delete(SectionCard card)
        {
            if (!EditorUtility.DisplayDialog("Save Inspector", $"Delete section '{card.Key}' of slot '{_slot!.Name}'? This cannot be undone.", "Delete", "Cancel"))
            {
                return;
            }

            try
            {
                _storage!.Delete(_slot.Name, card.Key);
                _cards.Remove(card.Key);
                _order.Remove(card.Key);
                card.RemoveFromHierarchy();
                Written?.Invoke();
            }
            catch (Exception exception)
            {
                EditorUtility.DisplayDialog("Save Inspector", $"Section '{card.Key}' could not be deleted:\n\n{exception.Message}", "OK");
            }
        }

        /// <summary>
        ///     Enables the buttons acting on all edits and lets the window know the edits changed.
        /// </summary>
        private void OnEditsChanged()
        {
            bool edits = HasEdits;
            _saveAll.SetEnabled(edits);
            _revertAll.SetEnabled(edits);
            EditsChanged?.Invoke();
        }
    }
}
