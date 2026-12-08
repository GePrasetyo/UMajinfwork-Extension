using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Majinfwork.Extension {
    internal class SkipListView : VisualElement {
        private readonly List<string> entries;
        private readonly Action save;
        private readonly ListView list;
        private readonly TextField input;

        public SkipListView(string title, string note, List<string> entries, Action save, bool pickFolders) {
            this.entries = entries;
            this.save = save;
            AddToClassList("skip-list");

            Add(new Label(title).WithClass("skip-list__title"));
            if (!string.IsNullOrEmpty(note)) Add(new Label(note).WithClass("skip-list__note"));

            list = new ListView(entries, 20f, MakeRow, BindRow) {
                selectionType = SelectionType.None,
                showBorder = true,
                virtualizationMethod = CollectionVirtualizationMethod.FixedHeight
            };
            list.AddToClassList("skip-list__entries");
            Add(list);

            var adding = new VisualElement().WithClass("skip-list__adding");
            input = new TextField().WithClass("skip-list__input");
            input.RegisterCallback<KeyDownEvent>(key => {
                if (key.keyCode is KeyCode.Return or KeyCode.KeypadEnter) AddEntry(input.value);
            });
            adding.Add(input);
            adding.Add(new Button(() => AddEntry(input.value)) { text = "Add" });
            if (pickFolders) adding.Add(new Button(PickFolder) { text = "Pick Folder…" });
            Add(adding);
        }

        private VisualElement MakeRow() {
            var row = new VisualElement().WithClass("skip-list__row");
            row.Add(new Label().WithClass("skip-list__entry"));
            var remove = new Button { text = "×", tooltip = "Remove" }.WithClass("skip-list__remove");
            remove.clicked += () => Remove((int)remove.userData);
            row.Add(remove);
            return row;
        }

        private void BindRow(VisualElement row, int index) {
            row.Q<Label>().text = entries[index];
            row.Q<Button>().userData = index;
        }

        private void AddEntry(string value) {
            value = value.Trim().TrimEnd('/');
            if (value.Length == 0 || entries.Contains(value)) return;

            entries.Add(value);
            input.SetValueWithoutNotify(string.Empty);
            Changed();
        }

        private void Remove(int index) {
            entries.RemoveAt(index);
            Changed();
        }

        private void PickFolder() {
            string picked = EditorUtility.OpenFolderPanel("Exclude Folder", Application.dataPath, string.Empty);
            if (string.IsNullOrEmpty(picked)) return;

            string project = Path.GetFullPath(Path.Combine(Application.dataPath, "..")).Replace('\\', '/');
            picked = Path.GetFullPath(picked).Replace('\\', '/');
            if (!picked.StartsWith(project + "/Assets", StringComparison.OrdinalIgnoreCase)) {
                EditorUtility.DisplayDialog("Exclude Folder", "Pick a folder inside this project's Assets folder.", "OK");
                return;
            }
            AddEntry(picked.Substring(project.Length + 1));
        }

        private void Changed() {
            save();
            list.RefreshItems();
        }
    }
}
