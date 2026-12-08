using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace Majinfwork.Extension {
    internal sealed class InlineFieldsEditor : Editor {
        private const string ScriptField = "m_Script";

        public override VisualElement CreateInspectorGUI() {
            var root = new VisualElement();
            foreach (SerializedProperty field in Fields(serializedObject)) root.Add(new PropertyField(field));
            return root;
        }

        public static bool HasFields(SerializedObject asset) => Fields(asset).Any();

        private static IEnumerable<SerializedProperty> Fields(SerializedObject asset) {
            SerializedProperty property = asset.GetIterator();
            for (bool more = property.NextVisible(true); more; more = property.NextVisible(false)) {
                if (property.propertyPath != ScriptField) yield return property.Copy();
            }
        }
    }
}
