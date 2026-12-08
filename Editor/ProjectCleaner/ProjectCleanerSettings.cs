using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Majinfwork.Extension {
    [FilePath("ProjectSettings/MajinfworkProjectCleaner.asset", FilePathAttribute.Location.ProjectFolder)]
    internal class ProjectCleanerSettings : ScriptableSingleton<ProjectCleanerSettings> {
        [SerializeField] private List<string> skippedFileTypes = new() { "cs", "meta", "txt", "xml" };

        // A name skips every folder with that name; a path from Assets skips that one folder.
        [SerializeField] private List<string> excludedFolders = new() {
            "Editor", "Plugins", "Resources", "StreamingAssets", "Editor Default Resources", "Oculus", "Samples", "TextMesh Pro", "XR", "SteamVR"
        };

        public List<string> SkippedFileTypes => skippedFileTypes;
        public List<string> ExcludedFolders => excludedFolders;

        public bool Skips(string assetPath) {
            string extension = System.IO.Path.GetExtension(assetPath).TrimStart('.');
            foreach (string type in skippedFileTypes) {
                if (string.Equals(type.TrimStart('.'), extension, StringComparison.OrdinalIgnoreCase)) return true;
            }

            string[] folders = assetPath.Split('/');
            foreach (string excluded in excludedFolders) {
                string folder = excluded.Trim().TrimEnd('/');
                if (folder.Length == 0) continue;
                if (folder.Contains('/')) {
                    if (assetPath.StartsWith(folder + "/", StringComparison.OrdinalIgnoreCase)) return true;
                    continue;
                }

                for (int i = 0; i < folders.Length - 1; i++) {
                    if (string.Equals(folders[i], folder, StringComparison.OrdinalIgnoreCase)) return true;
                }
            }

            return false;
        }

        public void Save() => Save(true);
    }
}
