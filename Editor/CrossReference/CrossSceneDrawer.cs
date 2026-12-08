using Majinfwork.CrossRef;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
#if HAS_STATEGRAPH
using Majinfwork.StateGraph;
#endif

[CustomPropertyDrawer(typeof(CrossSceneReferenceAttribute))]
public class CrossSceneDrawer : PropertyDrawer {
    private const string DB_PATH = "Assets/Resources/CrossSceneData";

    // Unity's style class for the text inside an ObjectField; there is no API to set that text.
    private const string ObjectFieldDisplayLabel = "unity-object-field-display__label";

    private static readonly Color LinkedTint = new Color(0.7f, 1f, 0.7f);
    private static readonly Color NoteColor = new Color(0.2f, 0.6f, 0.2f);
    private const float NoteHeight = 12f;

    private struct SavedLink {
        public string targetGuid;
        public string sceneGuid;
    }

    public override VisualElement CreatePropertyGUI(SerializedProperty property) {
        Object host = property.serializedObject.targetObject;
        string fieldName = property.name;

        var root = new VisualElement();
        var field = new ObjectField(preferredLabel) { objectType = fieldInfo.FieldType, allowSceneObjects = true };
        field.AddToClassList(ObjectField.alignedFieldUssClassName);
        VisualElement input = field.Q(className: ObjectField.inputUssClassName);
        Label display = field.Q<Label>(className: ObjectFieldDisplayLabel);
        // Out of the layout, over a strip reserved under the field: an auto-sized parent such as a graph node never grows
        // to fit the note, so placing it under the input can't move the input again.
        var note = new Label {
            style = {
                fontSize = 9, color = NoteColor, position = Position.Absolute, bottom = 0, right = 0,
                overflow = Overflow.Hidden, whiteSpace = WhiteSpace.NoWrap, textOverflow = TextOverflow.Ellipsis,
            },
        };
        var broken = new HelpBox(string.Empty, HelpBoxMessageType.Error);
        root.Add(field);
        root.Add(note);
        root.Add(broken);

        Color inputColor = default;
        bool inputColorKnown = false;

        void ShowNote(bool show) {
            note.style.display = show ? DisplayStyle.Flex : DisplayStyle.None;
            root.style.paddingBottom = show ? NoteHeight : 0;
        }

        void Refresh() {
            SavedLink? link = GetSavedLink(GetDatabaseFor(host), host, fieldName);
            bool linked = link.HasValue && property.objectReferenceValue == null;
            ShowNote(linked);
            broken.style.display = DisplayStyle.None;
            if (!linked) {
                field.SetValueWithoutNotify(property.objectReferenceValue);
                input.style.backgroundColor = StyleKeyword.Null;
                return;
            }

            if (inputColorKnown) input.style.backgroundColor = inputColor * LinkedTint;

            string scenePath = AssetDatabase.GUIDToAssetPath(link.Value.sceneGuid);
            if (!string.IsNullOrEmpty(scenePath) && !scenePath.EndsWith(".unity")) {
                field.SetValueWithoutNotify(null);
                ShowNote(false);
                broken.text = $"Link broken: it points inside {Path.GetFileName(scenePath)}, not a scene. Pick the target again.";
                broken.style.display = DisplayStyle.Flex;
                return;
            }

            Object target = FindTarget(link.Value.targetGuid);
            field.SetValueWithoutNotify(target);
            string sceneName = target is Component component ? component.gameObject.scene.name
                : target is GameObject gameObject ? gameObject.scene.name
                : Path.GetFileNameWithoutExtension(scenePath);

            if (target != null) {
                note.text = $"In {sceneName}";
                return;
            }

            if (string.IsNullOrEmpty(scenePath)) {
                note.text = $"Cross Linked via GUID: {link.Value.targetGuid.Substring(0, 8)}...";
                return;
            }

            // The field can't hold an object from a closed scene: name it in the field's text, read from the scene file.
            if (ClosedSceneObjects.FindAnchored(scenePath, link.Value.targetGuid, out string objectName) == ClosedSceneObjects.Anchor.NotSaved) {
                ShowNote(false);
                broken.text = $"Link broken: its anchor isn't saved in {sceneName}. Pick the target again.";
                broken.style.display = DisplayStyle.Flex;
                return;
            }

            if (display != null) display.text = objectName != null ? $"{objectName} ({sceneName})" : $"In {sceneName}";
            note.text = $"In {sceneName}, which isn't open";
        }

        // The note sits under the input, and the linked tint is the input's own colour, read once it is styled.
        input.RegisterCallback<GeometryChangedEvent>(_ => {
            // Local coordinates: a graph view's zoom scales world bounds.
            note.style.left = input.ChangeCoordinatesTo(root, Vector2.zero).x;
            if (inputColorKnown) return;

            inputColor = input.resolvedStyle.backgroundColor;
            inputColorKnown = true;
            Refresh();
        });

        field.RegisterValueChangedCallback(change => {
            bool linked = Link(property, change.newValue, GetDatabaseFor(host), host);
            property.serializedObject.ApplyModifiedProperties();
            Refresh();
            if (linked) return;

            broken.text = SceneObjectsOnly;
            broken.style.display = DisplayStyle.Flex;
        });

        // The target comes and goes with its scene; undo can change the link.
        void OnSceneOpened(Scene scene, OpenSceneMode mode) => Refresh();
        void OnSceneChanged(Scene scene) => Refresh();
        root.RegisterCallback<AttachToPanelEvent>(_ => {
            EditorSceneManager.sceneOpened += OnSceneOpened;
            EditorSceneManager.sceneClosed += OnSceneChanged;
            EditorSceneManager.sceneSaved += OnSceneChanged;
        });
        root.RegisterCallback<DetachFromPanelEvent>(_ => {
            EditorSceneManager.sceneOpened -= OnSceneOpened;
            EditorSceneManager.sceneClosed -= OnSceneChanged;
            EditorSceneManager.sceneSaved -= OnSceneChanged;
        });
        root.TrackSerializedObjectValue(property.serializedObject, _ => Refresh());

        Refresh();
        return root;
    }

    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label) {
        Object host = property.serializedObject.targetObject;
        CrossSceneDB db = GetDatabaseFor(host);

        // 1. Check if we have a saved link in the DB
        string savedGuid = GetSavedLink(db, host, property.name)?.targetGuid;
        bool hasLink = !string.IsNullOrEmpty(savedGuid);

        // 2. Visual Style Setup
        Rect fieldRect = new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight);

        // If linked, we change the background color slightly to indicate success
        if (hasLink && property.objectReferenceValue == null) {
            Color originalColor = GUI.backgroundColor;
            GUI.backgroundColor = LinkedTint;

            // Show the linked object while its scene is open; "None" otherwise, the green tells it's handled.
            DrawObjectField(fieldRect, property, label, db, host, FindTarget(savedGuid));

            GUI.backgroundColor = originalColor;

            // 3. Draw a secondary label showing the "Virtual" link status
            Rect infoRect = new Rect(position.x + EditorGUIUtility.labelWidth, position.y + EditorGUIUtility.singleLineHeight, position.width - EditorGUIUtility.labelWidth, EditorGUIUtility.singleLineHeight);
            GUIStyle miniLabel = new GUIStyle(EditorStyles.miniLabel) { normal = { textColor = NoteColor } };
            EditorGUI.LabelField(infoRect, $"Cross Linked via GUID: {savedGuid.Substring(0, 8)}...", miniLabel);
        }
        else {
            DrawObjectField(fieldRect, property, label, db, host, property.objectReferenceValue);
        }
    }

    private void DrawObjectField(Rect rect, SerializedProperty property, GUIContent label, CrossSceneDB db, Object host, Object shown) {
        EditorGUI.BeginChangeCheck();
        Object current = EditorGUI.ObjectField(rect, label, shown, fieldInfo.FieldType, true);

        if (EditorGUI.EndChangeCheck()) Link(property, current, db, host);
    }

    public const string SceneObjectsOnly = "Only an object in a scene can be linked, not an asset from the Project window.";

    // False when the pick isn't an object in a saved scene: nothing is linked.
    public static bool Link(SerializedProperty property, Object current, CrossSceneDB db, Object host) {
        if (current != null && !InSavedScene(current)) {
            Debug.LogWarning(SceneObjectsOnly);
            return false;
        }

        property.objectReferenceValue = current;
#if HAS_STATEGRAPH
        if (host is StateNodeAsset) {
            LinkInState(property, current as Component);
            return true;
        }
#endif

        if (current is Component target) {
            bool isCrossScene = IsCrossSceneReference(host, target);

            if (isCrossScene) {
                var anchor = target.GetComponent<CrossSceneAnchor>() ?? Undo.AddComponent<CrossSceneAnchor>(target.gameObject);
                db.Register(host, property.name, anchor.Guid, SceneGuidOf(target));
            } else {
                // Same scene - clear any existing DB entry, keep direct reference
                db.Register(host, property.name, null);
            }
            EditorUtility.SetDirty(db);
            AssetDatabase.SaveAssets();
        }
        else {
            db.Register(host, property.name, null);
            EditorUtility.SetDirty(db);
        }

        return true;
    }

    private static bool InSavedScene(Object picked) {
        GameObject go = picked as GameObject ?? (picked as Component)?.gameObject;
        if (go == null) return false;

        Scene scene = go.scene;
        return scene.IsValid() && !EditorSceneManager.IsPreviewScene(scene) && !string.IsNullOrEmpty(scene.path);
    }

#if HAS_STATEGRAPH
    // A state's node draws a throwaway copy whose values are saved as JSON: the link goes into the state's own list,
    // which node values, bakes and clones carry; the scene object stays out of the field.
    private static void LinkInState(SerializedProperty property, Component target) {
        property.objectReferenceValue = null;
        SerializedProperty links = property.serializedObject.FindProperty("crossSceneLinks");
        for (int i = links.arraySize - 1; i >= 0; i--) {
            if (links.GetArrayElementAtIndex(i).FindPropertyRelative(nameof(CrossSceneLink.fieldName)).stringValue == property.name) {
                links.DeleteArrayElementAtIndex(i);
            }
        }

        if (target == null) return;

        var anchor = target.GetComponent<CrossSceneAnchor>() ?? Undo.AddComponent<CrossSceneAnchor>(target.gameObject);
        links.InsertArrayElementAtIndex(links.arraySize);
        SerializedProperty link = links.GetArrayElementAtIndex(links.arraySize - 1);
        link.FindPropertyRelative(nameof(CrossSceneLink.fieldName)).stringValue = property.name;
        link.FindPropertyRelative(nameof(CrossSceneLink.targetGuid)).stringValue = anchor.Guid;
        link.FindPropertyRelative(nameof(CrossSceneLink.sceneGuid)).stringValue = SceneGuidOf(target);
    }
#endif

    private static string SceneGuidOf(Component target) => AssetDatabase.AssetPathToGUID(target.gameObject.scene.path);

    // Anchors register themselves only at runtime: in the editor, search the open scenes.
    private Object FindTarget(string guid) {
        foreach (CrossSceneAnchor anchor in Object.FindObjectsByType<CrossSceneAnchor>(FindObjectsInactive.Include)) {
            if (anchor.Guid != guid) continue;
            return fieldInfo.FieldType == typeof(GameObject) ? anchor.gameObject : anchor.GetComponent(fieldInfo.FieldType);
        }

        return null;
    }

    private static bool IsCrossSceneReference(Object host, Component target) {
        // ScriptableObjects/Prefabs always need cross-scene system (they can't serialize scene refs)
        if (!(host is MonoBehaviour hostMb))
            return true;

        // Same scene check for MonoBehaviours
        return hostMb.gameObject.scene != target.gameObject.scene;
    }

    public override float GetPropertyHeight(SerializedProperty property, GUIContent label) {
        // Add extra height if we need to show the "Linked" text
        Object host = property.serializedObject.targetObject;
        CrossSceneDB db = GetDatabaseFor(host);
        return (GetSavedLink(db, host, property.name).HasValue && property.objectReferenceValue == null)
            ? EditorGUIUtility.singleLineHeight * 2
            : EditorGUIUtility.singleLineHeight;
    }

    private static SavedLink? GetSavedLink(CrossSceneDB db, Object host, string fieldName) {
#if HAS_STATEGRAPH
        if (host is StateNodeAsset state) {
            foreach (CrossSceneLink stateLink in state.CrossSceneLinks) {
                if (stateLink.fieldName == fieldName && !string.IsNullOrEmpty(stateLink.targetGuid)) {
                    return new SavedLink { targetGuid = stateLink.targetGuid, sceneGuid = stateLink.sceneGuid };
                }
            }

            return null;
        }
#endif
        if (db == null) return null;
        var link = db.links.Find(l => l.host == host && l.fieldName == fieldName);
        if (link == null || string.IsNullOrEmpty(link.targetGuid)) return null;
        return new SavedLink { targetGuid = link.targetGuid, sceneGuid = link.sceneGuid };
    }

    private static CrossSceneDB GetDatabaseFor(Object host) {
#if HAS_STATEGRAPH
        if (host is StateNodeAsset) return null;
#endif
        if (!Directory.Exists(DB_PATH)) Directory.CreateDirectory(DB_PATH);
        string dbName = (host is MonoBehaviour mb) ? $"{mb.gameObject.scene.name}_Refs" : "Global_Asset_Refs";
        string assetPath = $"{DB_PATH}/{dbName}.asset";

        var db = AssetDatabase.LoadAssetAtPath<CrossSceneDB>(assetPath);
        if (db == null) {
            db = ScriptableObject.CreateInstance<CrossSceneDB>();
            AssetDatabase.CreateAsset(db, assetPath);
        }
        return db;
    }
}
