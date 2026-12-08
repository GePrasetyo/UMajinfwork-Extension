using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Majinfwork.Extension {
    [Serializable]
    internal class MissingReference {
        public string assetPath;
        public string objectPath;
        public string problem;
    }

    internal static class ProjectScanner {
        private const string MissingScript = "Missing script";
        private const string MissingPrefab = "Missing prefab";
        private static readonly Regex Guid = new("[0-9a-f]{32}", RegexOptions.Compiled);

        // Null when cancelled.
        public static List<string> FindPossiblyUnused(ProjectCleanerSettings settings) {
            string[] paths = ScannedPaths();
            var referenced = new HashSet<string>();
            try {
                for (int i = 0; i < paths.Length; i++) {
                    string path = paths[i];
                    if (Cancelled("Finding possibly unused assets", path, i, paths.Length)) return null;

                    foreach (string dependency in AssetDatabase.GetDependencies(path, false)) {
                        if (dependency != path) referenced.Add(dependency);
                    }
                    // Addressables entries, AssetReference fields and build scene lists point at assets by GUID text, which GetDependencies doesn't see.
                    foreach (string guidReference in GuidsInText(path)) {
                        if (guidReference != path) referenced.Add(guidReference);
                    }
                }
            }
            finally {
                EditorUtility.ClearProgressBar();
            }

            return paths.Where(path => path.StartsWith("Assets/") && !settings.Skips(path) && !referenced.Contains(path))
                .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        // Null when cancelled.
        public static List<MissingReference> FindMissing(ProjectCleanerSettings settings) {
            string[] paths = ScannedPaths().Where(path => path.StartsWith("Assets/") && !settings.Skips(path) && HoldsReferences(path)).ToArray();
            var missing = new List<MissingReference>();
            try {
                for (int i = 0; i < paths.Length; i++) {
                    string path = paths[i];
                    if (Cancelled("Finding missing references", path, i, paths.Length)) return null;

                    if (path.EndsWith(".unity", StringComparison.OrdinalIgnoreCase)) ScanScene(path, missing);
                    else ScanAsset(path, missing);
                }
            }
            finally {
                EditorUtility.ClearProgressBar();
            }

            return missing;
        }

        private static string[] ScannedPaths() {
            return AssetDatabase.GetAllAssetPaths()
                .Where(path => (path.StartsWith("Assets/") || path.StartsWith("ProjectSettings/")) && !AssetDatabase.IsValidFolder(path))
                .ToArray();
        }

        private static bool Cancelled(string title, string path, int index, int count) {
            if (index % 20 != 0) return false;
            return EditorUtility.DisplayCancelableProgressBar(title, $"{index} / {count}  {path}", (float)index / count);
        }

        private static IEnumerable<string> GuidsInText(string path) {
            if (!File.Exists(path) || IsBinary(path)) yield break;

            string text = File.ReadAllText(path);
            foreach (Match match in Guid.Matches(text)) {
                string referenced = AssetDatabase.GUIDToAssetPath(match.Value);
                if (!string.IsNullOrEmpty(referenced)) yield return referenced;
            }
        }

        private static bool IsBinary(string path) {
            using FileStream stream = File.OpenRead(path);
            var buffer = new byte[8000];
            int read = stream.Read(buffer, 0, buffer.Length);
            for (int i = 0; i < read; i++) {
                if (buffer[i] == 0) return true;
            }
            return false;
        }

        // Scenes, prefabs and Unity's own asset formats (their importer is the base AssetImporter); imported files only hold what their importer made.
        private static bool HoldsReferences(string path) {
            if (path.EndsWith(".unity", StringComparison.OrdinalIgnoreCase) || path.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase)) return true;
            return AssetDatabase.GetImporterType(path) == typeof(AssetImporter);
        }

        private static void ScanScene(string path, List<MissingReference> missing) {
            Scene open = SceneManager.GetSceneByPath(path);
            if (open.isLoaded) {
                foreach (GameObject root in open.GetRootGameObjects()) ScanHierarchy(root.transform, path, missing);
                return;
            }

            Scene preview = EditorSceneManager.OpenPreviewScene(path);
            try {
                foreach (GameObject root in preview.GetRootGameObjects()) ScanHierarchy(root.transform, path, missing);
            }
            finally {
                EditorSceneManager.ClosePreviewScene(preview);
            }
        }

        private static void ScanAsset(string path, List<MissingReference> missing) {
            Object[] objects = AssetDatabase.LoadAllAssetsAtPath(path);
            if (objects.Length == 0 || AssetDatabase.LoadMainAssetAtPath(path) == null) {
                missing.Add(new MissingReference { assetPath = path, objectPath = "", problem = MissingScript });
                return;
            }

            foreach (Object asset in objects) {
                if (asset is GameObject gameObject) {
                    if (gameObject.transform.parent == null) ScanHierarchy(gameObject.transform, path, missing);
                }
                else if (asset != null && asset is not Component) {
                    ScanFields(asset, path, "", missing);
                }
            }
        }

        private static void ScanHierarchy(Transform transform, string path, List<MissingReference> missing) {
            GameObject gameObject = transform.gameObject;
            string objectPath = ObjectPath(transform);
            if (PrefabUtility.IsAnyPrefabInstanceRoot(gameObject) && PrefabUtility.IsPrefabAssetMissing(gameObject)) {
                missing.Add(new MissingReference { assetPath = path, objectPath = objectPath, problem = MissingPrefab });
            }

            int missingScripts = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(gameObject);
            for (int i = 0; i < missingScripts; i++) {
                missing.Add(new MissingReference { assetPath = path, objectPath = objectPath, problem = MissingScript });
            }

            foreach (Component component in gameObject.GetComponents<Component>()) {
                if (component != null) ScanFields(component, path, objectPath, missing);
            }
            foreach (Transform child in transform) ScanHierarchy(child, path, missing);
        }

        private static void ScanFields(Object target, string path, string objectPath, List<MissingReference> missing) {
            using var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.GetIterator();
            while (property.NextVisible(true)) {
                if (property.propertyType != SerializedPropertyType.ObjectReference) continue;
                // A reference that was assigned keeps the target's id after the target is deleted; an empty field has none.
                if (property.objectReferenceValue != null || property.objectReferenceEntityIdValue == EntityId.None) continue;

                missing.Add(new MissingReference {
                    assetPath = path,
                    objectPath = objectPath,
                    problem = $"{ObjectNames.NicifyVariableName(target.GetType().Name)} › {FieldName(property)}"
                });
            }
        }

        // A list element's own name is only "Element 3": name it after its list.
        private static string FieldName(SerializedProperty property) {
            string path = property.propertyPath;
            int element = path.LastIndexOf(".Array.data[", StringComparison.Ordinal);
            if (element < 0 || !path.EndsWith("]")) return property.displayName;

            SerializedProperty list = property.serializedObject.FindProperty(path.Substring(0, element));
            string index = path.Substring(element + ".Array.data[".Length).TrimEnd(']');
            return $"{list?.displayName ?? property.displayName} [{index}]";
        }

        private static string ObjectPath(Transform transform) {
            return transform.parent == null ? transform.name : $"{ObjectPath(transform.parent)}/{transform.name}";
        }
    }
}
