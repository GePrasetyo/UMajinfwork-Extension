# Changelog

## [0.2.0] - 2026-12-08

### Added
- `[MinMaxRange]` with `RangedFloat` / `RangedInt`, `[ReadOnly]` and `[StringReference]`, moved from Majingari Framework 1.15.0 with their namespaces unchanged. Their runtime types are in the new `M_Extension` assembly.

## [0.1.0] - 2026-12-08

### Added
- Inline ScriptableObjects: every ScriptableObject field opens in place, in the Inspector, on State Graph nodes and in any UI Toolkit editor. An asset already open above a field doesn't open again, so references that loop (A to B to A, or an asset to itself) stay finite.
- Project Settings > Majinfwork Extension: the types that never open inline.
