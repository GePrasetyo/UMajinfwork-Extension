using System;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Majinfwork.Extension {
    internal sealed class InlineScriptableObjectField : VisualElement {
        private const string OpenAboveTooltip = "Already open above, so it doesn't open again here.";

        private readonly SerializedProperty property;
        private readonly Object[] hosts;
        private readonly ObjectField field;
        private readonly Foldout arrow;
        private readonly Box content;
        private bool canOpen;
        private Editor editor;

        public InlineScriptableObjectField(SerializedProperty property, Type type, string label) {
            this.property = property;
            hosts = property.serializedObject.targetObjects;

            field = PlainField(property, type, label);
            field.labelElement.RegisterCallback<ClickEvent>(_ => {
                if (canOpen) arrow.value = !arrow.value;
            });

            content = new Box();
            content.style.display = DisplayStyle.None;

            // Beside the ObjectField (a foldout inside it isn't drawn), 15px left of its label like the Inspector's own arrows.
            arrow = new Foldout { value = false };
            arrow.style.position = Position.Absolute;
            arrow.style.left = -12;
            arrow.style.top = 1;
            // Inside an InspectorElement Unity also shifts foldout toggles left; this arrow is placed the same in every panel.
            arrow.Q<Toggle>().style.marginLeft = 0;
            arrow.RegisterValueChangedCallback(change => {
                property.isExpanded = change.newValue;
                Show(change.newValue);
            });

            Add(field);
            Add(content);
            Add(arrow);

            this.TrackPropertyValue(property, _ => Refresh());
            RegisterCallback<AttachToPanelEvent>(_ => Refresh());
            RegisterCallback<DetachFromPanelEvent>(_ => Close());
        }

        public static ObjectField PlainField(SerializedProperty property, Type type, string label) {
            var field = new ObjectField(label) { objectType = type, allowSceneObjects = false };
            field.AddToClassList(ObjectField.alignedFieldUssClassName);
            field.BindProperty(property);
            return field;
        }

        private void Refresh() {
            var target = property.objectReferenceValue as ScriptableObject;
            bool openAbove = target != null && OpenAbove(target);
            canOpen = target != null && !property.hasMultipleDifferentValues && !openAbove && HasInlineFields(target);
            arrow.style.visibility = canOpen ? Visibility.Visible : Visibility.Hidden;
            // On this element: binding resets the bound field's own tooltip.
            tooltip = openAbove ? OpenAboveTooltip : null;

            if (editor != null && editor.target != target) Close();

            bool open = canOpen && property.isExpanded;
            arrow.SetValueWithoutNotify(open);
            Show(open);
        }

        // The asset is the owner of this field or of a field it sits in: opening it would repeat forever.
        private bool OpenAbove(ScriptableObject target) {
            if (Array.IndexOf(hosts, target) >= 0) return true;
            for (VisualElement above = parent; above != null; above = above.parent) {
                if (above is InlineScriptableObjectField view && Array.IndexOf(view.hosts, target) >= 0) return true;
            }

            return false;
        }

        private static bool HasInlineFields(ScriptableObject target) {
            if (InlineScriptableObjectSettings.instance.Skips(target.GetType())) return false;

            using var serialized = new SerializedObject(target);
            return InlineFieldsEditor.HasFields(serialized);
        }

        private void Show(bool open) {
            if (open && editor == null) {
                Object target = property.objectReferenceValue;
                editor = Editor.CreateEditor(target, typeof(InlineFieldsEditor));
                var inspector = new InspectorElement(editor);
                // Imported assets and those in read-only packages: an edit wouldn't last.
                inspector.SetEnabled((target.hideFlags & HideFlags.NotEditable) == 0 && AssetDatabase.IsOpenForEdit(target));
                content.Add(inspector);
            }

            content.style.display = open ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private void Close() {
            content.Clear();
            if (editor != null) Object.DestroyImmediate(editor);
            editor = null;
        }
    }
}
