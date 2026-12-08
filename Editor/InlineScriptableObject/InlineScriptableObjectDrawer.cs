using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Majinfwork.Extension {
    [CustomPropertyDrawer(typeof(ScriptableObject), true)]
    internal sealed class InlineScriptableObjectDrawer : PropertyDrawer {
        public override VisualElement CreatePropertyGUI(SerializedProperty property) {
            Type type = AssetType;
            return InlineScriptableObjectSettings.instance.Skips(type)
                ? InlineScriptableObjectField.PlainField(property, type, preferredLabel)
                : new InlineScriptableObjectField(property, type, preferredLabel);
        }

        // IMGUI inspectors get the plain field.
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label) =>
            EditorGUI.ObjectField(position, property, AssetType, label);

        // An array or list element's drawer is given the collection's field.
        private Type AssetType {
            get {
                Type type = fieldInfo.FieldType;
                if (type.IsArray) return type.GetElementType();
                return type.IsGenericType && type.GetGenericTypeDefinition() == typeof(List<>) ? type.GetGenericArguments()[0] : type;
            }
        }
    }
}
