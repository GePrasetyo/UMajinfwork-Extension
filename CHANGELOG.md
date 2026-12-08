# Changelog

## [0.1.0] - 2026-12-08

### Added
- Inline ScriptableObjects: every ScriptableObject field opens in place, in the Inspector, on State Graph nodes and in any UI Toolkit editor. An asset already open above a field doesn't open again, so references that loop (A to B to A, or an asset to itself) stay finite.
- Project Settings > Majinfwork Extension: the types that never open inline.
