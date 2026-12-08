# Changelog

## [0.6.0] - 2026-12-08

### Added
- Project Cleaner window (Window > Asset Management): lists possibly unused assets, with delete to the system trash, and missing scripts, missing prefabs and broken references. Skipped folders and file types are set per project.

## [0.5.0] - 2026-12-08

### Added
- `[ConditionalField]`: shows a field only while another field is set, or equals given values. Works with the field's other attributes and drawers.
- `[ButtonMethod]`: a button in a MonoBehaviour's Inspector that calls the method on every selected object, with Undo, draw order, play-mode visibility and parameter fields.

## [0.4.0] - 2026-12-08

### Added
- Side Scale tool in the Tools overlay: the Scale gizmo with a line out of both sides of each axis; dragging a side scales the object from the opposite face.

## [0.3.0] - 2026-12-08

### Added
- Cross-scene references, moved from Majingari Framework 1.16.0 with their namespace (`Majinfwork.CrossRef`) and script GUIDs unchanged: `[CrossSceneReference]`, `CrossSceneAnchor`, `CrossSceneManager`, `CrossSceneDB`, `CrossSceneCloneExtension`.
- `[CrossSceneReference]` on a State Graph state: the state keeps the link, so its node, the baked graph and runtime clones carry it.
- The field names its object and scene while the scene is closed; a link records its target's scene.

### Changed
- Only an object in a scene can be picked; prefabs and other project assets are refused.

## [0.2.0] - 2026-12-08

### Added
- `[MinMaxRange]` with `RangedFloat` / `RangedInt`, `[ReadOnly]` and `[StringReference]`, moved from Majingari Framework 1.15.0 with their namespaces unchanged. Their runtime types are in the new `M_Extension` assembly.

## [0.1.0] - 2026-12-08

### Added
- Inline ScriptableObjects: every ScriptableObject field opens in place, in the Inspector, on State Graph nodes and in any UI Toolkit editor. An asset already open above a field doesn't open again, so references that loop (A to B to A, or an asset to itself) stay finite.
- Project Settings > Majinfwork Extension: the types that never open inline.
