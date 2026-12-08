using UnityEditor;
using UnityEngine.UIElements;

namespace Majinfwork.Extension {
    internal class ProjectCleanerSettingsProvider : SettingsProvider {
        private ProjectCleanerSettingsProvider()
            : base("Project/Majinfwork Extension/Project Cleaner", SettingsScope.Project, new[] { "Majingari", "Unused", "Missing", "Cleaner", "Exclude" }) { }

        [SettingsProvider]
        private static SettingsProvider Create() => new ProjectCleanerSettingsProvider();

        public override void OnActivate(string searchContext, VisualElement rootElement) {
            ProjectCleanerSettings settings = ProjectCleanerSettings.instance;
            rootElement.styleSheets.Add(AssetDatabase.LoadAssetAtPath<StyleSheet>(ProjectCleanerWindow.StylePath));
            rootElement.AddToClassList("project-cleaner-settings");

            rootElement.Add(new Label("Project Cleaner").WithClass("project-cleaner-settings__title"));
            rootElement.Add(new SkipListView("Skipped file types", "Files with these extensions are never listed.",
                settings.SkippedFileTypes, settings.Save, false));
            rootElement.Add(new SkipListView("Excluded folders", "A folder name skips every folder with that name; a path from Assets skips that one folder.",
                settings.ExcludedFolders, settings.Save, true));
        }
    }
}
