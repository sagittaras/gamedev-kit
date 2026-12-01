#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Sagittaras.Persistence.Unity.Editor.Inspector
{
    /// <summary>
    ///     Editable tree of a JSON value - a field per value, a foldout per object and array.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Fields write straight into the <see cref="JToken"/> they were built from, so the tree is the working
    ///         copy of the section. A changed value only reports itself; removing or duplicating an item of an array
    ///         changes the shape, so the owner rebuilds the tree.
    ///     </para>
    ///     <para>
    ///         Objects shaped like the Unity structs the serializer writes by their components - <c>x, y, z</c>,
    ///         <c>r, g, b, a</c> - get the vector or color field of the editor rather than a foldout of numbers.
    ///     </para>
    /// </remarks>
    internal sealed class JsonTreeView : VisualElement
    {
        /// <summary>
        ///     Most items an object or an array may hold to start expanded.
        /// </summary>
        /// <remarks>
        ///     A long list of regions or items would otherwise push every other value of the section off the screen.
        /// </remarks>
        private const int ExpandedLimit = 10;

        /// <summary>
        ///     Foldouts the user expanded or collapsed, by path - owned by the section so they survive a rebuild.
        /// </summary>
        private readonly Dictionary<string, bool> _foldouts;

        private readonly Action _valueChanged;

        private readonly Action _structureChanged;

        /// <summary>
        ///     Builds the tree of a JSON value.
        /// </summary>
        /// <param name="root">The value; edited in place.</param>
        /// <param name="foldouts">Foldouts the user expanded or collapsed, by path.</param>
        /// <param name="valueChanged">Called whenever a field changes a value.</param>
        /// <param name="structureChanged">Called whenever an item is removed or added; the tree is to be rebuilt.</param>
        public JsonTreeView(JToken root, Dictionary<string, bool> foldouts, Action valueChanged, Action structureChanged)
        {
            _foldouts = foldouts;
            _valueChanged = valueChanged;
            _structureChanged = structureChanged;

            if (root is JContainer container)
            {
                AddChildren(this, container, "");
            }
            else
            {
                Add(Node("Value", root, "", null));
            }
        }

        private VisualElement Node(string label, JToken token, string path, Action? remove)
        {
            VisualElement node = token switch
            {
                JObject json when UnityStructField(label, json) is { } field => field,
                JContainer container => Container(label, container, path),
                JValue value => ValueField(label, value),
                _ => ReadOnly(label, token.ToString()),
            };

            return remove == null ? node : WithRemoveButton(node, remove);
        }

        private void AddChildren(VisualElement parent, JContainer container, string path)
        {
            switch (container)
            {
                case JObject json:
                    foreach (JProperty property in json.Properties())
                    {
                        parent.Add(Node(property.Name, property.Value, $"{path}/{property.Name}", null));
                    }

                    break;
                case JArray array:
                    for (int i = 0; i < array.Count; i++)
                    {
                        int index = i;
                        parent.Add(Node($"[{index}]", array[index], $"{path}/{index}", () => Remove(array, index)));
                    }

                    break;
            }
        }

        private VisualElement Container(string label, JContainer container, string path)
        {
            string shape = container is JArray ? $"[{container.Count}]" : $"{{{container.Count}}}";
            bool expanded = _foldouts.TryGetValue(path, out bool chosen) ? chosen : container.Count <= ExpandedLimit;
            Foldout foldout = new() { text = $"{label}   {shape}", value = expanded };
            foldout.RegisterValueChangedCallback(change =>
            {
                // Fields inside the foldout send their own change events, which bubble up here.
                if (change.target == foldout)
                {
                    _foldouts[path] = change.newValue;
                }
            });

            AddChildren(foldout, container, path);

            if (container is JArray { Count: > 0 } array)
            {
                Button duplicate = new(() => DuplicateLast(array)) { text = "+ Duplicate last", tooltip = "Adds a copy of the last item to the end of the array." };
                duplicate.style.alignSelf = Align.FlexStart;
                duplicate.style.marginTop = 2f;
                foldout.Add(duplicate);
            }

            return foldout;
        }

        private VisualElement ValueField(string label, JValue value)
        {
            switch (value.Type)
            {
                case JTokenType.String:
                    string text = (string?)value.Value ?? "";
                    return Bind(new TextField(label) { multiline = text.Contains("\n") }, text, changed => value.Value = changed);
                case JTokenType.Integer when value.Value is long number:
                    return Bind(new LongField(label), number, changed => value.Value = changed);
                case JTokenType.Integer when value.Value is int number:
                    return Bind(new LongField(label), (long)number, changed => value.Value = changed);
                case JTokenType.Float:
                    double real = Convert.ToDouble(value.Value, CultureInfo.InvariantCulture);
                    return Bind(new DoubleField(label), real, changed => value.Value = changed);
                case JTokenType.Boolean:
                    return Bind(new Toggle(label), value.Value is true, changed => value.Value = changed);
                case JTokenType.Null:
                    return ReadOnly(label, "null");
                default:
                    return ReadOnly(label, value.ToString(CultureInfo.InvariantCulture));
            }
        }

        /// <summary>
        ///     Builds the vector or color field for an object shaped like a Unity struct, or null for any other object.
        /// </summary>
        private VisualElement? UnityStructField(string label, JObject json)
        {
            if (json.Properties().Any(property => property.Value.Type is not (JTokenType.Integer or JTokenType.Float)))
            {
                return null;
            }

            bool integers = json.Properties().All(property => property.Value.Type == JTokenType.Integer);
            string shape = string.Join(",", json.Properties().Select(property => property.Name).OrderBy(name => name, StringComparer.Ordinal));

            return shape switch
            {
                "x,y" when integers => Bind(new Vector2IntField(label), new Vector2Int(Int(json, "x"), Int(json, "y")), changed =>
                {
                    json["x"] = changed.x;
                    json["y"] = changed.y;
                }),
                "x,y" => Bind(new Vector2Field(label), new Vector2(Float(json, "x"), Float(json, "y")), changed =>
                {
                    json["x"] = changed.x;
                    json["y"] = changed.y;
                }),
                "x,y,z" when integers => Bind(new Vector3IntField(label), new Vector3Int(Int(json, "x"), Int(json, "y"), Int(json, "z")), changed =>
                {
                    json["x"] = changed.x;
                    json["y"] = changed.y;
                    json["z"] = changed.z;
                }),
                "x,y,z" => Bind(new Vector3Field(label), new Vector3(Float(json, "x"), Float(json, "y"), Float(json, "z")), changed =>
                {
                    json["x"] = changed.x;
                    json["y"] = changed.y;
                    json["z"] = changed.z;
                }),
                "w,x,y,z" => Bind(new Vector4Field(label), new Vector4(Float(json, "x"), Float(json, "y"), Float(json, "z"), Float(json, "w")), changed =>
                {
                    json["x"] = changed.x;
                    json["y"] = changed.y;
                    json["z"] = changed.z;
                    json["w"] = changed.w;
                }),
                "a,b,g,r" when integers => Bind(new ColorField(label), (Color)new Color32(Byte(json, "r"), Byte(json, "g"), Byte(json, "b"), Byte(json, "a")), changed =>
                {
                    Color32 color = changed;
                    json["r"] = color.r;
                    json["g"] = color.g;
                    json["b"] = color.b;
                    json["a"] = color.a;
                }),
                "a,b,g,r" => Bind(new ColorField(label), new Color(Float(json, "r"), Float(json, "g"), Float(json, "b"), Float(json, "a")), changed =>
                {
                    json["r"] = changed.r;
                    json["g"] = changed.g;
                    json["b"] = changed.b;
                    json["a"] = changed.a;
                }),
                _ => null,
            };
        }

        /// <summary>
        ///     Shows the current value in a field and writes every change back into the JSON.
        /// </summary>
        private TField Bind<TField, TValue>(TField field, TValue value, Action<TValue> write) where TField : BaseField<TValue>
        {
            field.SetValueWithoutNotify(value);
            field.RegisterValueChangedCallback(change =>
            {
                if (change.target != field)
                {
                    return;
                }

                write(change.newValue);
                _valueChanged();
            });

            return field;
        }

        private void Remove(JArray array, int index)
        {
            array.RemoveAt(index);
            _structureChanged();
        }

        private void DuplicateLast(JArray array)
        {
            array.Add(array.Last!.DeepClone());
            _structureChanged();
        }

        private static VisualElement ReadOnly(string label, string text)
        {
            TextField field = new(label) { value = text, isReadOnly = true };
            field.SetEnabled(false);

            return field;
        }

        private static VisualElement WithRemoveButton(VisualElement node, Action remove)
        {
            VisualElement row = new();
            row.style.flexDirection = FlexDirection.Row;
            row.style.alignItems = Align.FlexStart;

            node.style.flexGrow = 1f;
            node.style.flexShrink = 1f;

            Button button = new(remove) { text = "×", tooltip = "Removes this item from the array." };
            button.style.width = 20f;
            button.style.marginTop = 1f;

            row.Add(node);
            row.Add(button);

            return row;
        }

        private static float Float(JObject json, string name)
        {
            return json.Value<float>(name);
        }

        private static int Int(JObject json, string name)
        {
            return json.Value<int>(name);
        }

        private static byte Byte(JObject json, string name)
        {
            return (byte)Mathf.Clamp(json.Value<int>(name), 0, 255);
        }
    }
}
