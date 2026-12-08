using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Majinfwork.Extension {
    internal class ProjectCleanerWindow : EditorWindow {
        public const string StylePath = "Packages/com.majingari.extension/Editor/ProjectCleaner/ProjectCleanerWindow.uss";
        private const float RowHeight = 36f;

        [SerializeField] private List<string> unused = new();
        [SerializeField] private List<MissingReference> missing = new();
        [SerializeField] private List<string> ticked = new();
        [SerializeField] private bool unusedScanned;
        [SerializeField] private bool missingScanned;
        [SerializeField] private string filter = string.Empty;

        private readonly List<string> shownUnused = new();
        private readonly List<MissingReference> shownMissing = new();
        private TabView tabs;
        private Tab unusedTab;
        private Tab missingTab;
        private ListView unusedList;
        private ListView missingList;
        private Label unusedEmpty;
        private Label missingEmpty;
        private Toggle tickAll;
        private Button delete;

        [MenuItem("Window/Asset Management/Project Cleaner")]
        public static void Open() => GetWindow<ProjectCleanerWindow>("Project Cleaner");

        private void CreateGUI() {
            VisualElement root = rootVisualElement;
            root.styleSheets.Add(AssetDatabase.LoadAssetAtPath<StyleSheet>(StylePath));
            root.AddToClassList("project-cleaner");

            var toolbar = new Toolbar();
            toolbar.Add(new ToolbarButton(FindPossiblyUnused) { text = "Find Possibly Unused Assets" });
            toolbar.Add(new ToolbarButton(FindMissing) { text = "Find Missing References" });
            toolbar.Add(new ToolbarSpacer { flex = true });
            var foldersToggle = new ToolbarToggle { text = "Excluded Folders" };
            toolbar.Add(foldersToggle);
            var search = new ToolbarSearchField();
            search.SetValueWithoutNotify(filter);
            search.RegisterValueChangedCallback(changed => {
                filter = changed.newValue;
                Refresh();
            });
            toolbar.Add(search);
            root.Add(toolbar);

            ProjectCleanerSettings settings = ProjectCleanerSettings.instance;
            var folders = new SkipListView("Excluded folders", "Skipped by both searches. A folder name skips every folder with that name; a path from Assets skips that one folder.",
                settings.ExcludedFolders, settings.Save, true);
            folders.AddToClassList("project-cleaner__folders");
            folders.style.display = DisplayStyle.None;
            foldersToggle.RegisterValueChangedCallback(changed => folders.style.display = changed.newValue ? DisplayStyle.Flex : DisplayStyle.None);
            root.Add(folders);

            tabs = new TabView();
            tabs.AddToClassList("project-cleaner__tabs");
            unusedTab = new Tab();
            unusedTab.Add(UnusedContent());
            missingTab = new Tab();
            missingTab.Add(MissingContent());
            tabs.Add(unusedTab);
            tabs.Add(missingTab);
            root.Add(tabs);

            Refresh();
        }

        private VisualElement UnusedContent() {
            var content = new VisualElement().WithClass("project-cleaner__content");
            var header = new VisualElement().WithClass("project-cleaner__header");
            tickAll = new Toggle { text = "Select all" };
            tickAll.RegisterValueChangedCallback(changed => {
                foreach (string path in shownUnused) {
                    if (changed.newValue && !ticked.Contains(path)) ticked.Add(path);
                    else if (!changed.newValue) ticked.Remove(path);
                }
                Refresh();
            });
            header.Add(tickAll);
            header.Add(new VisualElement { style = { flexGrow = 1 } });
            delete = new Button(DeleteTicked) { text = "Delete" };
            header.Add(delete);
            content.Add(header);

            unusedList = ResultList(shownUnused, MakeUnusedRow, BindUnusedRow);
            unusedList.selectionChanged += _ => Ping(SelectedUnused());
            unusedList.itemsChosen += _ => OpenAsset(SelectedUnused());
            content.Add(unusedList);
            unusedEmpty = new Label().WithClass("project-cleaner__empty");
            content.Add(unusedEmpty);
            return content;
        }

        private VisualElement MissingContent() {
            var content = new VisualElement().WithClass("project-cleaner__content");
            missingList = ResultList(shownMissing, MakeMissingRow, BindMissingRow);
            missingList.selectionChanged += _ => Ping(SelectedMissing()?.assetPath);
            missingList.itemsChosen += _ => OpenMissing(SelectedMissing());
            content.Add(missingList);
            missingEmpty = new Label().WithClass("project-cleaner__empty");
            content.Add(missingEmpty);
            return content;
        }

        private static ListView ResultList(System.Collections.IList source, Func<VisualElement> make, Action<VisualElement, int> bind) {
            var list = new ListView(source, RowHeight, make, bind) {
                selectionType = SelectionType.Single,
                virtualizationMethod = CollectionVirtualizationMethod.FixedHeight
            };
            list.AddToClassList("project-cleaner__list");
            return list;
        }

        private VisualElement MakeUnusedRow() {
            VisualElement row = MakeRow();
            var tick = new Toggle().WithClass("project-cleaner__tick");
            tick.RegisterValueChangedCallback(changed => {
                var path = (string)tick.userData;
                if (changed.newValue && !ticked.Contains(path)) ticked.Add(path);
                else if (!changed.newValue) ticked.Remove(path);
                RefreshHeader();
            });
            row.Insert(0, tick);
            return row;
        }

        private void BindUnusedRow(VisualElement row, int index) {
            string path = shownUnused[index];
            var tick = row.Q<Toggle>(className: "project-cleaner__tick");
            tick.userData = path;
            tick.SetValueWithoutNotify(ticked.Contains(path));
            BindRow(row, path, $"{path} ({Size(path)})");
        }

        private VisualElement MakeMissingRow() => MakeRow();

        private void BindMissingRow(VisualElement row, int index) {
            MissingReference reference = shownMissing[index];
            string where = string.IsNullOrEmpty(reference.objectPath) ? reference.problem : $"{reference.objectPath} › {reference.problem}";
            BindRow(row, reference.assetPath, $"{reference.assetPath} › {where}");
        }

        private static VisualElement MakeRow() {
            var row = new VisualElement().WithClass("project-cleaner__row");
            row.Add(new Image().WithClass("project-cleaner__icon"));
            var text = new VisualElement().WithClass("project-cleaner__text");
            text.Add(new Label().WithClass("project-cleaner__name"));
            text.Add(new Label().WithClass("project-cleaner__detail"));
            row.Add(text);
            return row;
        }

        private static void BindRow(VisualElement row, string path, string detail) {
            row.Q<Image>().image = AssetDatabase.GetCachedIcon(path);
            row.Q<Label>(className: "project-cleaner__name").text = Path.GetFileName(path);
            row.Q<Label>(className: "project-cleaner__detail").text = detail;
        }

        private void FindPossiblyUnused() {
            List<string> found = ProjectScanner.FindPossiblyUnused(ProjectCleanerSettings.instance);
            if (found == null) return;

            unused = found;
            ticked.Clear();
            unusedScanned = true;
            tabs.activeTab = unusedTab;
            Refresh();
        }

        private void FindMissing() {
            List<MissingReference> found = ProjectScanner.FindMissing(ProjectCleanerSettings.instance);
            if (found == null) return;

            missing = found;
            missingScanned = true;
            tabs.activeTab = missingTab;
            Refresh();
        }

        private void DeleteTicked() {
            string[] paths = shownUnused.Where(ticked.Contains).ToArray();
            if (paths.Length == 0) return;
            string message = $"Move {paths.Length} asset{(paths.Length == 1 ? "" : "s")} to the trash?\n\nUnity's Undo can't bring them back; the system trash can.";
            if (!EditorUtility.DisplayDialog("Delete Possibly Unused Assets", message, "Move to Trash", "Cancel")) return;

            var failed = new List<string>();
            AssetDatabase.MoveAssetsToTrash(paths, failed);
            foreach (string path in paths.Except(failed)) {
                unused.Remove(path);
                ticked.Remove(path);
            }
            if (failed.Count > 0) Debug.LogWarning($"Project Cleaner couldn't move these to the trash:\n{string.Join("\n", failed)}");
            Refresh();
        }

        private void Refresh() {
            if (tabs == null) return;

            shownUnused.Clear();
            shownUnused.AddRange(unused.Where(Matches));
            shownMissing.Clear();
            shownMissing.AddRange(missing.Where(reference => Matches(reference.assetPath) || Matches(reference.objectPath) || Matches(reference.problem)));

            unusedTab.label = $"Possibly Unused  {(unusedScanned ? shownUnused.Count : 0)}";
            missingTab.label = $"Missing References  {(missingScanned ? shownMissing.Count : 0)}";
            ShowList(unusedList, unusedEmpty, shownUnused.Count, unusedScanned,
                "Find Possibly Unused Assets lists assets that nothing else in the project references.", "No possibly unused assets.");
            ShowList(missingList, missingEmpty, shownMissing.Count, missingScanned,
                "Find Missing References lists missing scripts, missing prefabs and fields that point at deleted assets.", "No missing references.");
            RefreshHeader();
        }

        private void RefreshHeader() {
            int tickedShown = shownUnused.Count(ticked.Contains);
            tickAll.SetValueWithoutNotify(shownUnused.Count > 0 && tickedShown == shownUnused.Count);
            tickAll.SetEnabled(shownUnused.Count > 0);
            delete.text = tickedShown > 0 ? $"Delete {tickedShown}" : "Delete";
            delete.SetEnabled(tickedShown > 0);
        }

        private void ShowList(ListView list, Label empty, int count, bool scanned, string before, string none) {
            list.style.display = count > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            empty.style.display = count > 0 ? DisplayStyle.None : DisplayStyle.Flex;
            empty.text = !scanned ? before : string.IsNullOrEmpty(filter) ? none : $"No results for \"{filter}\".";
            list.RefreshItems();
        }

        private bool Matches(string text) => string.IsNullOrEmpty(filter) || text?.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0;

        private string SelectedUnused() => unusedList.selectedIndex >= 0 && unusedList.selectedIndex < shownUnused.Count ? shownUnused[unusedList.selectedIndex] : null;

        private MissingReference SelectedMissing() => missingList.selectedIndex >= 0 && missingList.selectedIndex < shownMissing.Count ? shownMissing[missingList.selectedIndex] : null;

        private static string Size(string path) => File.Exists(path) ? EditorUtility.FormatBytes(new FileInfo(path).Length) : "missing";

        private static void Ping(string path) {
            if (string.IsNullOrEmpty(path)) return;
            Object asset = AssetDatabase.LoadMainAssetAtPath(path);
            if (asset == null) return;
            Selection.activeObject = asset;
            EditorGUIUtility.PingObject(asset);
        }

        private static void OpenAsset(string path) {
            if (string.IsNullOrEmpty(path)) return;
            Object asset = AssetDatabase.LoadMainAssetAtPath(path);
            if (asset != null) AssetDatabase.OpenAsset(asset);
        }

        private static void OpenMissing(MissingReference reference) {
            if (reference == null) return;
            if (reference.assetPath.EndsWith(".unity", StringComparison.OrdinalIgnoreCase)) {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                var scene = EditorSceneManager.OpenScene(reference.assetPath);
                Select(scene.GetRootGameObjects(), reference.objectPath);
                return;
            }

            OpenAsset(reference.assetPath);
            PrefabStage stage = PrefabStageUtility.GetCurrentPrefabStage();
            if (stage != null && stage.assetPath == reference.assetPath) Select(new[] { stage.prefabContentsRoot }, reference.objectPath);
        }

        private static void Select(GameObject[] roots, string objectPath) {
            if (string.IsNullOrEmpty(objectPath)) return;
            int split = objectPath.IndexOf('/');
            string rootName = split < 0 ? objectPath : objectPath.Substring(0, split);
            foreach (GameObject root in roots) {
                if (root.name != rootName) continue;
                Transform found = split < 0 ? root.transform : root.transform.Find(objectPath.Substring(split + 1));
                if (found == null) continue;
                Selection.activeGameObject = found.gameObject;
                EditorGUIUtility.PingObject(found.gameObject);
                return;
            }
        }
    }
}
