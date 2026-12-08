using System;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Majinfwork.Toolkit.Inspector {
    [CustomPropertyDrawer(typeof(ConditionalFieldAttribute))]
    public class ConditionalFieldDrawer : PropertyDrawer {
        private ConditionalFieldAttribute Condition => (ConditionalFieldAttribute)attribute;

        public override VisualElement CreatePropertyGUI(SerializedProperty property) {
            var root = new VisualElement();
            // A PropertyField of the same property inside a drawer is drawn by the field's next drawer (another attribute's, its type's or Unity's own).
            root.Add(new PropertyField(property, preferredLabel));

            SerializedProperty checkedProperty = CheckedProperty(property);
            if (checkedProperty == null) return root;
            Show(root, checkedProperty);
            root.TrackPropertyValue(checkedProperty, changed => Show(root, changed));
            return root;
        }

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label) {
            return IsShown(CheckedProperty(property)) ? EditorGUI.GetPropertyHeight(property, label, true) : 0f;
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label) {
            if (IsShown(CheckedProperty(property))) EditorGUI.PropertyField(position, property, label, true);
        }

        private void Show(VisualElement root, SerializedProperty checkedProperty) {
            root.style.display = IsShown(checkedProperty) ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private SerializedProperty CheckedProperty(SerializedProperty property) {
            string path = property.propertyPath;
            int parentEnd = path.LastIndexOf('.');
            return property.serializedObject.FindProperty(parentEnd < 0 ? Condition.FieldToCheck : path.Substring(0, parentEnd + 1) + Condition.FieldToCheck);
        }

        private bool IsShown(SerializedProperty checkedProperty) {
            if (checkedProperty == null) return true;
            bool matches = Condition.CompareValues is { Length: > 0 } ? MatchesAny(checkedProperty) : IsSet(checkedProperty);
            return matches != Condition.Inverse;
        }

        private static bool IsSet(SerializedProperty property) {
            return property.propertyType switch {
                SerializedPropertyType.Boolean => property.boolValue,
                SerializedPropertyType.Integer => property.longValue != 0,
                SerializedPropertyType.Float => property.doubleValue != 0,
                SerializedPropertyType.Enum => property.enumValueFlag != 0,
                SerializedPropertyType.String => !string.IsNullOrEmpty(property.stringValue),
                SerializedPropertyType.ObjectReference => property.objectReferenceValue != null,
                SerializedPropertyType.ExposedReference => property.exposedReferenceValue != null,
                SerializedPropertyType.ManagedReference => property.managedReferenceValue != null,
                _ => true
            };
        }

        private bool MatchesAny(SerializedProperty property) {
            foreach (object value in Condition.CompareValues) {
                if (Matches(property, value)) return true;
            }
            return false;
        }

        private static bool Matches(SerializedProperty property, object value) {
            switch (property.propertyType) {
                case SerializedPropertyType.Enum when value is Enum enumValue:
                    long current = property.enumValueFlag;
                    long compared = Convert.ToInt64(enumValue);
                    if (!enumValue.GetType().IsDefined(typeof(FlagsAttribute), false) || compared == 0) return current == compared;
                    return (current & compared) == compared;
                case SerializedPropertyType.Enum when value is string name:
                    int index = property.enumValueIndex;
                    return index >= 0 && string.Equals(property.enumNames[index], name, StringComparison.OrdinalIgnoreCase);
                case SerializedPropertyType.Boolean when value is bool boolValue:
                    return property.boolValue == boolValue;
                case SerializedPropertyType.Integer when IsNumber(value):
                    return property.longValue == Convert.ToDouble(value);
                case SerializedPropertyType.Float when IsNumber(value):
                    return property.doubleValue == Convert.ToDouble(value);
                case SerializedPropertyType.String when value is string text:
                    return string.Equals(property.stringValue, text, StringComparison.OrdinalIgnoreCase);
                default:
                    return false;
            }
        }

        private static bool IsNumber(object value) => value is sbyte or byte or short or ushort or int or uint or long or ulong or float or double or decimal;
    }
}
