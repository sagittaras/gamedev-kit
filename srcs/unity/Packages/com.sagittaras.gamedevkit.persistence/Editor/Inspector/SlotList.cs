#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Sagittaras.Persistence.Unity.Editor.Inspector
{
    /// <summary>
    ///     The slots of the storage, each with when it was saved and how many sections it holds.
    /// </summary>
    /// <remarks>
    ///     Slots are few, so the list is plain elements rather than a virtualized list view, whose API changed
    ///     between the Unity versions the package supports. The context menu of a slot duplicates, reveals or
    ///     deletes it.
    /// </remarks>
    internal sealed class SlotList : VisualElement
    {
        private readonly ScrollView _items;
        private readonly Label _empty;

        private IReadOnlyList<SlotSnapshot> _slots = Array.Empty<SlotSnapshot>();
        private string? _selected;
        private string _filter = "";

        public SlotList()
        {
            style.flexGrow = 1f;
            style.minWidth = 160f;

            Label heading = new("Slots");
            heading.style.unityFontStyleAndWeight = FontStyle.Bold;
            InspectorStyle.Padding(heading, 8f, 10f);
            Add(heading);

            _items = new ScrollView(ScrollViewMode.Vertical);
            _items.style.flexGrow = 1f;
            Add(_items);

            _empty = InspectorStyle.MutedLabel();
            _empty.style.whiteSpace = WhiteSpace.Normal;
            InspectorStyle.Padding(_empty, 4f, 10f);
            Add(_empty);
        }

        public event Action<string>? SlotSelected;

        public event Action<string>? DuplicateRequested;

        public event Action<string>? RevealRequested;

        public event Action<string>? DeleteRequested;

        /// <summary>
        ///     Whether the storage keeps the slots as folders that can be revealed.
        /// </summary>
        public bool CanReveal { get; set; }

        /// <summary>
        ///     Shows the slots, with one of them selected.
        /// </summary>
        public void SetSlots(IReadOnlyList<SlotSnapshot> slots, string? selected)
        {
            _slots = slots;
            _selected = selected;
            Rebuild();
        }

        /// <summary>
        ///     Shows only the slots whose name contains the text.
        /// </summary>
        public void SetFilter(string filter)
        {
            _filter = filter;
            Rebuild();
        }

        private void Rebuild()
        {
            _items.Clear();

            List<SlotSnapshot> visible = _slots.Where(slot => slot.Name.IndexOf(_filter, StringComparison.OrdinalIgnoreCase) >= 0).ToList();
            foreach (SlotSnapshot slot in visible)
            {
                _items.Add(Item(slot));
            }

            _empty.text = _slots.Count == 0 ? "No saves yet." : visible.Count == 0 ? $"No slot matches '{_filter}'." : "";
            _empty.style.display = visible.Count == 0 ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private VisualElement Item(SlotSnapshot slot)
        {
            bool selected = slot.Name == _selected;

            VisualElement item = new();
            InspectorStyle.Padding(item, 4f, 8f);
            item.style.marginLeft = item.style.marginRight = 4f;
            item.style.marginBottom = 1f;
            item.style.borderTopLeftRadius = item.style.borderTopRightRadius = item.style.borderBottomLeftRadius = item.style.borderBottomRightRadius = 3f;
            item.style.backgroundColor = selected ? InspectorStyle.Selection : Color.clear;
            item.tooltip = slot.SavedAt is { } time ? $"Saved {time.ToLocalTime().ToString("F", CultureInfo.CurrentCulture)}" : "Saved at an unknown time";

            Label name = new(slot.Name);
            name.style.unityFontStyleAndWeight = FontStyle.Bold;
            item.Add(name);

            string age = slot.SavedAt is { } savedAt ? InspectorStyle.Age(savedAt) : "unknown time";
            string sections = slot.Sections.Count == 1 ? "1 section" : $"{slot.Sections.Count} sections";
            Label details = InspectorStyle.MutedLabel($"{age}  ·  {sections}");
            details.style.fontSize = 10;
            item.Add(details);

            if (selected)
            {
                name.style.color = Color.white;
                details.style.color = new Color(1f, 1f, 1f, 0.75f);
            }
            else
            {
                item.RegisterCallback<PointerEnterEvent>(_ => item.style.backgroundColor = InspectorStyle.Hover);
                item.RegisterCallback<PointerLeaveEvent>(_ => item.style.backgroundColor = Color.clear);
            }

            item.RegisterCallback<ClickEvent>(_ => SlotSelected?.Invoke(slot.Name));
            item.AddManipulator(new ContextualMenuManipulator(menu =>
            {
                menu.menu.AppendAction("Duplicate", _ => DuplicateRequested?.Invoke(slot.Name));
                if (CanReveal)
                {
                    menu.menu.AppendAction("Reveal in File Browser", _ => RevealRequested?.Invoke(slot.Name));
                }

                menu.menu.AppendSeparator();
                menu.menu.AppendAction("Delete", _ => DeleteRequested?.Invoke(slot.Name));
            }));

            return item;
        }
    }
}
