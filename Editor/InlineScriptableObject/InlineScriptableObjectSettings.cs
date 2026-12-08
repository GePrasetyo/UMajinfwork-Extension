using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Majinfwork.Extension {
    [FilePath("ProjectSettings/MajinfworkExtension.asset", FilePathAttribute.Location.ProjectFolder)]
    internal sealed class InlineScriptableObjectSettings : ScriptableSingleton<InlineScriptableObjectSettings> {
        // Kept by type name: Unity's own asset types live in DLLs, with no script asset to point at.
        [SerializeField] private List<string> skippedTypes = new() {
            "TMPro.TMP_FontAsset, Unity.TextMeshPro",
            "UnityEngine.UIElements.VisualTreeAsset, UnityEngine.UIElementsModule",
            "UnityEngine.UIElements.StyleSheet, UnityEngine.UIElementsModule",
        };

        [NonSerialized] private Type[] skipped;

        public IReadOnlyList<string> SkippedTypes => skippedTypes;

        public bool Skips(Type type) {
            foreach (Type skip in Skipped) {
                if (skip != null && skip.IsAssignableFrom(type)) return true;
            }

            return false;
        }

        // Null when no loaded type has that name.
        public Type SkippedTypeAt(int index) => Skipped[index];

        public void Add(Type type) {
            string name = NameOf(type);
            if (skippedTypes.Contains(name)) return;

            skippedTypes.Add(name);
            Changed();
        }

        public void RemoveAt(int index) {
            skippedTypes.RemoveAt(index);
            Changed();
        }

        private Type[] Skipped {
            get {
                if (skipped != null) return skipped;

                skipped = new Type[skippedTypes.Count];
                foreach (Type type in TypeCache.GetTypesDerivedFrom<ScriptableObject>()) {
                    int index = skippedTypes.IndexOf(NameOf(type));
                    if (index >= 0) skipped[index] = type;
                }

                return skipped;
            }
        }

        private static string NameOf(Type type) => $"{type.FullName}, {type.Assembly.GetName().Name}";

        private void Changed() {
            skipped = null;
            Save(true);
        }
    }
}
