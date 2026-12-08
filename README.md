# 🧩 Majinfwork - Unity Editor Extension

<p align="center">
  <img src="https://img.shields.io/badge/Unity-6.6%2B-black?style=flat-square&logo=unity" alt="Unity 6.6+"/>
  <img src="https://img.shields.io/badge/License-MIT-green?style=flat-square" alt="MIT License"/>
  <img src="https://img.shields.io/badge/Version-0.6.0-blue?style=flat-square" alt="Version"/>
</p>

Editor tools for Unity projects: inspector extensions, custom drawers and editor helpers.

## 🚀 Installation

Package Manager > **Add package from git URL**:

```
https://github.com/GePrasetyo/UMajinfwork-Extension.git
```

## 📂 Inline ScriptableObjects

Every ScriptableObject field gets a foldout arrow. Open it to edit the asset's fields in place, without selecting the asset or opening another window.

- Works in the Inspector, in lists and arrays, on State Graph nodes and in any UI Toolkit editor.
- Edits go straight to the referenced asset; the field itself still holds only the reference.
- An asset that is already open above the field (A references B and B references A, or an asset references itself) shows no arrow, so nothing opens forever. Hover the field to see why.
- No arrow either for an empty field, an asset with no fields to show, several selected objects with different values, or a skipped type.
- Imported assets (such as the states baked into a State Graph) and assets in read-only packages open read-only.
- IMGUI custom inspectors show the plain object field.

### Skip list

**Project Settings > Majinfwork Extension** lists the types that never open inline: fields of these types, or of types deriving from them, show only the object field. Add a type with **Add Type...**. The list is saved in `ProjectSettings/MajinfworkExtension.asset`; commit it with the project.

A new project starts with `TMP_FontAsset`, `VisualTreeAsset` and `StyleSheet`, whose fields are generated data.

## 📐 Side Scale

A tool in the Scene view's Tools overlay, after the Transform tool. Its gizmo is the Scale gizmo with a line out of both sides of each axis: drag a side and the object grows or shrinks on that side only, while the opposite face stays where it is.

- The centre cube scales evenly, like Scale.
- Each selected object scales on its own, whatever the Pivot/Center toggle says: a side keeps each object's own opposite face, and the centre cube scales each object around its pivot. Global/Local turns the gizmo for a multi-selection, as it does for Scale.
- An object's faces come from its own mesh, sprite or rect, as in the Rect tool; children don't count. An object without one scales from its pivot.
- Increment snapping (Ctrl) uses the Scale snap value. Dragging a side past the opposite face mirrors the object.

## 🧹 Project Cleaner

**Window > Asset Management > Project Cleaner** lists assets that look unused and references that are broken.

- **Find Possibly Unused Assets** lists assets in `Assets` that nothing else in the project references, by object field or by GUID in a text asset (Addressables entries, `AssetReference` fields and build scene lists count). An asset that code loads only by path or name shows up too, so check before deleting.
- Tick assets and press **Delete** to move them to the system trash. Unity's Undo can't bring them back; the trash can.
- **Find Missing References** lists missing scripts, missing prefabs and fields that point at deleted assets, in scenes, prefabs and Unity's own asset files. Scenes are read without changing what's open.
- Click a result to select it in the Project window. Double-click opens it; for a scene or prefab it also selects the object with the problem.
- **Excluded Folders** in the toolbar, or **Project Settings > Majinfwork Extension > Project Cleaner**, sets the folders and file types both searches skip. A folder name skips every folder with that name; a path from `Assets` skips that one folder. The lists are saved in `ProjectSettings/MajinfworkProjectCleaner.asset`.

## 🏷️ Attributes

Runtime types live in the `M_Extension` assembly: an assembly definition that uses them references it.

- **`[MinMaxRange(min, max)]`** on a `RangedFloat` or `RangedInt` field draws a min-max slider with both values editable (`Majinfwork.Toolkit`).
- **`[ReadOnly]`** shows a field greyed out (`Majinfwork.Toolkit`).
- **`[StringReference(typeof(Source), "field")]`** on a string field picks its value from the `string[]` in the static field `Source.field`.
- **`[ConditionalField(nameof(other))]`** shows a field only while `other` is set: a true bool, an assigned object, a number or enum that isn't 0, a string that isn't empty (`Majinfwork.Toolkit`).
  - Extra values show it only while `other` equals one of them; `inverse: true` flips the test.
  - `other` is a field next to this one, so it works inside nested classes and list elements. Several on one field must all hold, and a list or array hides as a whole.
  - It works together with the field's other attributes and with inline ScriptableObjects.
- **`[ButtonMethod]`** on a method of a MonoBehaviour adds a button to the component's Inspector (`Majinfwork.Toolkit`).
  - A click calls the method on every selected object, with Undo; a returned value is logged.
  - `ButtonMethodDrawOrder.BeforeInspector` puts the button above the fields. `PlayModeVisibility.PlayMode` or `EditMode` shows it only then.
  - Parameters get fields: numbers, strings, bools, vectors, colours, bounds, curves, gradients, enums and objects.
  - Components with a custom editor of their own get no buttons.

```csharp
using Majinfwork.Toolkit;

[MinMaxRange(0f, 10f)] public RangedFloat spawnDelay = new RangedFloat(2f, 6f);
[ReadOnly] public int spawnedCount;
[StringReference(typeof(Rooms), nameof(Rooms.names))] public string room;

public bool useDamage;
[ConditionalField(nameof(useDamage))] public float damage;
[ConditionalField(nameof(mode), false, Mode.Fire)] public float burn;

[ButtonMethod] private void Spawn() { }
[ButtonMethod(PlayModeVisibility.PlayMode)] private void SpawnAt(Vector3 position) { }
```

## 🔗 Cross-Scene References

Unity can't save a reference from one scene, or from an asset, to an object in another scene. Mark the field and pick the object anyway:

```csharp
using Majinfwork.CrossRef;

[CrossSceneReference] public Light lamp;
```

- Works on MonoBehaviours, ScriptableObjects and State Graph states (picked on their nodes).
- Pick an object in an open scene: it gets a `CrossSceneAnchor`, so save its scene. Only objects in a scene can be picked; a prefab or another asset from the Project window is refused.
- At runtime `CrossSceneManager` fills the field whenever a scene loads, and the field is used as a normal reference (`lamp.transform.position`).
- While the target's scene is closed, the field shows the object's name and scene, read from the scene file, and flags a link whose anchor isn't saved there.
- A clone of a MonoBehaviour or asset with linked fields: call `clone.ResolveCrossSceneReferences(original)`. A State Graph state keeps its links itself, so its clones need nothing.
