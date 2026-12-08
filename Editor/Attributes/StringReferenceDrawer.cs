using UnityEngine;
using UnityEditor;
using System;

[CustomPropertyDrawer(typeof(StringReferenceAttribute), true)]
public class StringReferenceDrawer : PropertyDrawer {
    public string[] options;

    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label) {
        var stringReferenceAttribute = attribute as StringReferenceAttribute;

        if (options == null) {
            options = stringReferenceAttribute.GetOptions();
        }

        if (options.Length == 0) {
            return;
        }

        EditorGUI.BeginProperty(position, label, property);

        int selectedIndex = 0;
        if (!String.IsNullOrEmpty(property.stringValue)) {
            selectedIndex = Array.IndexOf(options, property.stringValue);
        }
        else {
            selectedIndex = 0;
        }

        EditorGUI.BeginChangeCheck();
        selectedIndex = EditorGUI.Popup(position, label.text, selectedIndex, options);

        if (EditorGUI.EndChangeCheck()) {
            if (selectedIndex >= 0) {
                property.stringValue = options[selectedIndex];
                property.serializedObject.ApplyModifiedProperties();
            }
        }

        EditorGUI.EndProperty();
    }

    public override float GetPropertyHeight(SerializedProperty property, GUIContent label) {
        return EditorGUI.GetPropertyHeight(property);
    }
}
