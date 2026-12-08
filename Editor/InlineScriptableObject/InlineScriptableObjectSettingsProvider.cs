using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.IMGUI.Controls;
using UnityEngine;

namespace Majinfwork.Extension {
    internal sealed class InlineScriptableObjectSettingsProvider : SettingsProvider {
        private static readonly GUIContent Heading = new("Inline ScriptableObjects");
        private static readonly GUIContent SkipNote = new("Every ScriptableObject field opens inline. Fields of these types, or of types deriving from them, show only the object field.");
        private static readonly GUIContent AddLabel = new("Add Type...");
        private static readonly GUIContent RemoveLabel = new("Remove");

        private InlineScriptableObjectSettingsProvider()
            : base("Project/Majinfwork Extension", SettingsScope.Project, new[] { "Majingari", "ScriptableObject", "Inline", "Skip" }) { }

        [SettingsProvider]
        private static SettingsProvider Create() => new InlineScriptableObjectSettingsProvider();

        public override void OnGUI(string searchContext) {
            InlineScriptableObjectSettings settings = InlineScriptableObjectSettings.instance;
            EditorGUILayout.LabelField(Heading, EditorStyles.boldLabel);
            EditorGUILayout.LabelField(SkipNote, EditorStyles.wordWrappedMiniLabel);
            EditorGUILayout.Space();

            for (int i = 0; i < settings.SkippedTypes.Count; i++) {
                Type type = settings.SkippedTypeAt(i);
                using (new EditorGUILayout.HorizontalScope()) {
                    EditorGUILayout.LabelField(type != null ? $"{type.Name} ({type.Namespace})" : $"{settings.SkippedTypes[i]}: not in this project");
                    if (GUILayout.Button(RemoveLabel, GUILayout.Width(70))) {
                        settings.RemoveAt(i);
                        GUIUtility.ExitGUI();
                    }
                }
            }

            Rect add = GUILayoutUtility.GetRect(AddLabel, GUI.skin.button, GUILayout.Width(120));
            if (GUI.Button(add, AddLabel)) new TypeDropdown(Repaint).Show(add);
        }

        private sealed class TypeDropdown : AdvancedDropdown {
            private readonly Action picked;

            public TypeDropdown(Action picked) : base(new AdvancedDropdownState()) {
                this.picked = picked;
                minimumSize = new Vector2(320, 400);
            }

            protected override AdvancedDropdownItem BuildRoot() {
                var root = new AdvancedDropdownItem("ScriptableObject Types");
                var namespaces = new Dictionary<string, AdvancedDropdownItem>();
                IEnumerable<Type> types = TypeCache.GetTypesDerivedFrom<ScriptableObject>()
                    .Where(type => type.IsVisible && !type.IsGenericTypeDefinition)
                    .OrderBy(type => type.Namespace)
                    .ThenBy(type => type.Name);

                foreach (Type type in types) {
                    string name = type.Namespace ?? "Global";
                    if (!namespaces.TryGetValue(name, out AdvancedDropdownItem group)) {
                        group = new AdvancedDropdownItem(name);
                        namespaces.Add(name, group);
                        root.AddChild(group);
                    }

                    group.AddChild(new TypeItem(type));
                }

                return root;
            }

            protected override void ItemSelected(AdvancedDropdownItem item) {
                if (item is not TypeItem typeItem) return;

                InlineScriptableObjectSettings.instance.Add(typeItem.Type);
                picked();
            }
        }

        private sealed class TypeItem : AdvancedDropdownItem {
            public readonly Type Type;

            public TypeItem(Type type) : base(type.Name) {
                Type = type;
            }
        }
    }
}
