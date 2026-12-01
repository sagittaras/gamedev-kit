#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Sagittaras.Persistence.Unity.Editor.Inspector
{
    /// <summary>
    ///     A section of a slot - its header with the actions, and its content as fields or as raw text.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The card keeps the section as written and a working copy. <b>Fields</b> edit the working copy as a tree
    ///         of JSON values; <b>Raw</b> edits it as text, validated while typing. Whether the section is edited is
    ///         decided on the JSON, not on the text, so a section another serializer wrote with other indentation is
    ///         not reported as edited just for being shown.
    ///     </para>
    ///     <para>
    ///         A section that is not JSON - written by a serializer of another format - is only shown as text.
    ///     </para>
    /// </remarks>
    internal sealed class SectionCard : VisualElement
    {
        /// <summary>
        ///     Most JSON tokens a section may have to be shown as fields; a bigger one opens as raw text.
        /// </summary>
        private const int FieldsLimit = 2000;

        private readonly Func<string, string, bool> _write;
        private readonly Action<SectionCard> _delete;
        private readonly Action _stateChanged;

        /// <summary>
        ///     Foldouts of the fields the user expanded or collapsed, by path, kept across rebuilds of the tree.
        /// </summary>
        private readonly Dictionary<string, bool> _foldouts = new();

        private readonly Foldout _expander;
        private readonly Label _editedBadge;
        private readonly Label _diskBadge;
        private readonly Label _textBadge;
        private readonly Label _size;
        private readonly Button _fieldsButton;
        private readonly Button _rawButton;
        private readonly Button _formatButton;
        private readonly Button _revertButton;
        private readonly Button _saveButton;
        private readonly VisualElement _body;
        private readonly HelpBox _problem;
        private readonly HelpBox _diskNotice;
        private readonly VisualElement _content;

        private string _stored = "";
        private JToken? _storedJson;
        private JToken? _working;
        private string _raw = "";
        private JToken? _rawJson;
        private string? _rawError;
        private bool _fields;
        private string? _changedOnDisk;

        public SectionCard(string key, string data, Func<string, string, bool> write, Action<SectionCard> delete, Action stateChanged)
        {
            Key = key;
            _write = write;
            _delete = delete;
            _stateChanged = stateChanged;

            style.marginBottom = 6f;
            style.backgroundColor = InspectorStyle.CardBackground;
            InspectorStyle.Frame(this);

            VisualElement header = new();
            header.style.flexDirection = FlexDirection.Row;
            header.style.alignItems = Align.Center;
            header.style.backgroundColor = InspectorStyle.CardHeader;
            header.style.borderTopLeftRadius = header.style.borderTopRightRadius = 4f;
            InspectorStyle.Padding(header, 3f, 4f);
            Add(header);

            _expander = new Foldout { value = true };
            _expander.contentContainer.style.display = DisplayStyle.None;
            _expander.RegisterValueChangedCallback(change =>
            {
                if (change.target == _expander)
                {
                    _body!.style.display = change.newValue ? DisplayStyle.Flex : DisplayStyle.None;
                }
            });
            header.Add(_expander);

            Label title = new(key);
            title.style.unityFontStyleAndWeight = FontStyle.Bold;
            title.RegisterCallback<ClickEvent>(_ => _expander.value = !_expander.value);
            header.Add(title);

            _editedBadge = InspectorStyle.Badge("edited", InspectorStyle.Edited);
            _diskBadge = InspectorStyle.Badge("changed on disk", InspectorStyle.Warning);
            _textBadge = InspectorStyle.Badge("not JSON", InspectorStyle.Muted);
            header.Add(_editedBadge);
            header.Add(_diskBadge);
            header.Add(_textBadge);

            VisualElement spacer = new();
            spacer.style.flexGrow = 1f;
            header.Add(spacer);

            _size = InspectorStyle.MutedLabel();
            _size.style.fontSize = 10;
            _size.style.marginRight = 6f;
            header.Add(_size);

            _fieldsButton = HeaderButton("Fields", ShowFields, "Edits the section value by value.");
            _rawButton = HeaderButton("Raw", ShowRaw, "Edits the section as JSON text.");
            _formatButton = HeaderButton("Format", FormatRaw, "Indents the JSON text.");
            _revertButton = HeaderButton("Revert", Revert, "Drops the edits of this section.");
            _saveButton = HeaderButton("Save", Save, "Writes the edits of this section to the storage.");
            Button deleteButton = HeaderButton("Delete", () => _delete(this), "Deletes this section from the slot.");
            _fieldsButton.style.marginLeft = 0f;
            _formatButton.style.marginRight = 8f;
            _rawButton.style.marginRight = 2f;

            header.Add(_fieldsButton);
            header.Add(_rawButton);
            header.Add(_formatButton);
            header.Add(_revertButton);
            header.Add(_saveButton);
            header.Add(deleteButton);

            _body = new VisualElement();
            InspectorStyle.Padding(_body, 6f, 8f);
            Add(_body);

            _diskNotice = new HelpBox("The section changed on disk while you were editing it. Saving overwrites that change.", HelpBoxMessageType.Warning);
            Button reload = new(LoadFromDisk) { text = "Load from disk" };
            reload.style.alignSelf = Align.Center;
            _diskNotice.Add(reload);
            _body.Add(_diskNotice);

            _problem = new HelpBox("", HelpBoxMessageType.Error);
            _body.Add(_problem);

            _content = new VisualElement();
            _body.Add(_content);

            Load(data, null);
        }

        /// <summary>
        ///     Key of the section.
        /// </summary>
        public string Key { get; }

        /// <summary>
        ///     Whether the section holds edits that were not written.
        /// </summary>
        public bool IsEdited
        {
            get
            {
                if (_fields)
                {
                    return !JToken.DeepEquals(_working, _storedJson);
                }

                return _rawJson != null && _storedJson != null ? !JToken.DeepEquals(_rawJson, _storedJson) : _raw != _stored;
            }
        }

        /// <summary>
        ///     Takes in the section as it is on disk now.
        /// </summary>
        /// <remarks>
        ///     An unedited section simply shows the new data. An edited one keeps the edits and only warns that the
        ///     section changed underneath them - typically saved by the game running in play mode.
        /// </remarks>
        public void UpdateFromDisk(string data)
        {
            if (data == _stored)
            {
                _changedOnDisk = null;
            }
            else if (IsEdited)
            {
                _changedOnDisk = data;
            }
            else
            {
                Load(data, _fields);
                return;
            }

            UpdateState();
        }

        /// <summary>
        ///     Writes the edits to the storage.
        /// </summary>
        public void Save()
        {
            if (!IsEdited)
            {
                return;
            }

            string text = _fields ? InspectorStyle.FormatJson(_working!) : _raw;
            if (!_fields && _rawError != null && _storedJson != null
                && !EditorUtility.DisplayDialog("Save Inspector", $"Section '{Key}' is not valid JSON any more:\n\n{_rawError}\n\nWrite it anyway?", "Write", "Cancel"))
            {
                return;
            }

            if (_write(Key, text))
            {
                Load(text, _fields);
            }
        }

        /// <summary>
        ///     Drops the edits.
        /// </summary>
        public void Revert()
        {
            Load(_changedOnDisk ?? _stored, _fields);
        }

        private void LoadFromDisk()
        {
            Load(_changedOnDisk ?? _stored, _fields);
        }

        /// <summary>
        ///     Shows the section as written, dropping any edits.
        /// </summary>
        /// <param name="data">The section as written.</param>
        /// <param name="fields">Whether to show it as fields, or null to pick by what the section is.</param>
        private void Load(string data, bool? fields)
        {
            _stored = data;
            _changedOnDisk = null;
            _storedJson = InspectorStyle.TryParseJson(data, out JToken? json, out _) ? json : null;
            _size.text = InspectorStyle.Size(Encoding.UTF8.GetByteCount(data));

            bool canShowFields = _storedJson is JContainer container && container.DescendantsAndSelf().Count() <= FieldsLimit;
            _fields = canShowFields && (fields ?? true);
            _working = _fields ? _storedJson!.DeepClone() : null;
            SetRaw(data);

            BuildContent();
        }

        private void ShowFields()
        {
            if (_fields || _rawJson is not JContainer)
            {
                return;
            }

            _working = _rawJson.DeepClone();
            _fields = true;
            BuildContent();
        }

        private void ShowRaw()
        {
            if (!_fields)
            {
                return;
            }

            SetRaw(InspectorStyle.FormatJson(_working!));
            _fields = false;
            BuildContent();
        }

        private void FormatRaw()
        {
            if (_fields || _rawJson == null)
            {
                return;
            }

            SetRaw(InspectorStyle.FormatJson(_rawJson));
            BuildContent();
        }

        private void SetRaw(string text)
        {
            _raw = text;
            _rawJson = InspectorStyle.TryParseJson(text, out JToken? json, out string? error) ? json : null;
            _rawError = _storedJson == null && _rawJson == null ? null : error;
        }

        private void BuildContent()
        {
            _content.Clear();

            if (_fields)
            {
                _content.Add(new JsonTreeView(_working!, _foldouts, UpdateState, BuildContent));
            }
            else
            {
                TextField raw = new() { multiline = true };
                raw.SetValueWithoutNotify(_raw);
                raw.style.whiteSpace = WhiteSpace.Normal;
                raw.style.minHeight = 60f;
                InspectorStyle.Monospace(raw);
                raw.RegisterValueChangedCallback(change =>
                {
                    SetRaw(change.newValue);
                    UpdateState();
                });
                _content.Add(raw);
            }

            UpdateState();
        }

        private void UpdateState()
        {
            bool edited = IsEdited;
            bool isJson = _storedJson != null || _rawJson != null;

            _editedBadge.style.display = edited ? DisplayStyle.Flex : DisplayStyle.None;
            _diskBadge.style.display = _changedOnDisk != null ? DisplayStyle.Flex : DisplayStyle.None;
            _diskNotice.style.display = _changedOnDisk != null ? DisplayStyle.Flex : DisplayStyle.None;
            _textBadge.style.display = isJson ? DisplayStyle.None : DisplayStyle.Flex;

            _problem.text = _rawError ?? "";
            _problem.style.display = !_fields && _rawError != null ? DisplayStyle.Flex : DisplayStyle.None;

            Highlight(_fieldsButton, _fields);
            Highlight(_rawButton, !_fields);
            _fieldsButton.SetEnabled(_fields || _rawJson is JContainer);
            _rawButton.style.display = isJson ? DisplayStyle.Flex : DisplayStyle.None;
            _fieldsButton.style.display = isJson ? DisplayStyle.Flex : DisplayStyle.None;
            _formatButton.style.display = !_fields && isJson ? DisplayStyle.Flex : DisplayStyle.None;
            _formatButton.SetEnabled(_rawJson != null);
            _revertButton.SetEnabled(edited || _changedOnDisk != null);
            _saveButton.SetEnabled(edited);

            _stateChanged();
        }

        private static Button HeaderButton(string text, Action action, string tooltip)
        {
            Button button = new(action) { text = text, tooltip = tooltip };
            button.style.height = 18f;
            button.style.fontSize = 11;
            button.style.marginLeft = 2f;
            button.style.marginRight = 0f;
            button.style.paddingLeft = button.style.paddingRight = 6f;

            return button;
        }

        private static void Highlight(Button button, bool selected)
        {
            button.style.backgroundColor = selected ? InspectorStyle.Selection : StyleKeyword.Null;
            button.style.color = selected ? Color.white : StyleKeyword.Null;
        }
    }
}
