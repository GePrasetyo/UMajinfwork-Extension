using System.Collections.Generic;
using UnityEditor;
using UnityEditor.EditorTools;
using UnityEngine;

namespace Majinfwork.Extension {
    [EditorTool("Side Scale")]
    internal class SideScaleTool : EditorTool {
        private struct ScaledObject {
            public Transform transform;
            public Vector3 localPosition;
            public Vector3 scale;
            public Vector3 direction;
            public int localAxis;
            public Vector3 keptCorner;
            public float keptFace;
        }

        private readonly SideScaleHandle handle = new();
        private readonly List<ScaledObject> scaling = new();
        private Transform[] undoTargets;
        private Vector3 dragPosition;
        private Quaternion dragRotation;

        public override void OnToolGUI(EditorWindow window) {
            if (window is not SceneView || Selection.activeTransform == null || Tools.hidden) return;

            bool wasDragging = handle.HotPart >= 0;
            // Every object scales on its own, so the gizmo sits on the active object's pivot whatever the Pivot/Center toggle says.
            // Like Unity's Scale tool, it turns with a single object and follows Global/Local only for a multi-selection.
            Vector3 position = wasDragging ? dragPosition : Selection.activeTransform.position;
            Quaternion rotation = wasDragging ? dragRotation : Selection.transforms.Length > 1 ? Tools.handleRotation : Selection.activeTransform.rotation;
            bool changed = handle.Do(position, rotation, HandleUtility.GetHandleSize(position));

            int part = handle.HotPart;
            if (part < 0) return;
            if (!wasDragging) Begin(part, position, rotation);
            if (changed) Apply(handle.Factor);
        }

        private void Begin(int part, Vector3 position, Quaternion rotation) {
            dragPosition = position;
            dragRotation = rotation;
            undoTargets = Selection.transforms;
            scaling.Clear();

            bool ownAxes = Tools.pivotRotation == PivotRotation.Local;
            Vector3 localDirection = part == SideScaleHandle.CentreCube ? Vector3.zero : SideScaleHandle.LocalDirection(part);
            foreach (Transform transform in undoTargets) {
                Vector3 direction = (ownAxes ? transform.rotation : rotation) * localDirection;
                Vector3 corner = OppositeCorner(transform, direction);
                scaling.Add(new ScaledObject {
                    transform = transform,
                    localPosition = transform.localPosition,
                    scale = transform.localScale,
                    direction = direction,
                    localAxis = ClosestLocalAxis(transform.rotation, direction),
                    keptCorner = corner,
                    keptFace = Vector3.Dot(transform.TransformPoint(corner), direction)
                });
            }
        }

        private void Apply(float factor) {
            Undo.RecordObjects(undoTargets, "Side Scale");
            foreach (ScaledObject scaled in scaling) {
                Transform transform = scaled.transform;
                if (scaled.direction == Vector3.zero) {
                    transform.localScale = scaled.scale * factor;
                    continue;
                }

                Vector3 scale = scaled.scale;
                scale[scaled.localAxis] *= factor;
                transform.localScale = scale;
                // Measured after scaling, so the face stays exactly even when the object's axes don't line up with the drag.
                transform.localPosition = scaled.localPosition;
                float face = Vector3.Dot(transform.TransformPoint(scaled.keptCorner), scaled.direction);
                Vector3 offset = scaled.direction * (scaled.keptFace - face);
                Transform parent = transform.parent;
                transform.localPosition = scaled.localPosition + (parent != null ? parent.InverseTransformVector(offset) : offset);
            }
        }

        // The corner of the object's own bounds that lies furthest back along the drag.
        private static Vector3 OppositeCorner(Transform transform, Vector3 direction) {
            Bounds bounds = OwnBounds(transform);
            Vector3 min = bounds.min;
            Vector3 max = bounds.max;
            Vector3 opposite = bounds.center;
            float face = float.MaxValue;
            for (int i = 0; i < 8; i++) {
                Vector3 corner = new((i & 1) == 0 ? min.x : max.x, (i & 2) == 0 ? min.y : max.y, (i & 4) == 0 ? min.z : max.z);
                float distance = Vector3.Dot(transform.TransformPoint(corner), direction);
                if (distance >= face) continue;
                face = distance;
                opposite = corner;
            }
            return opposite;
        }

        // Measured like the Rect tool: the object's own rect, mesh or sprite, never its children; anything else has no size.
        private static Bounds OwnBounds(Transform transform) {
            if (transform is RectTransform rectTransform) return new Bounds(rectTransform.rect.center, rectTransform.rect.size);
            if (transform.TryGetComponent(out MeshFilter filter) && filter.sharedMesh != null) return filter.sharedMesh.bounds;
            if (transform.TryGetComponent(out SpriteRenderer sprite)) return sprite.localBounds;
            if (transform.TryGetComponent(out SpriteMask mask)) return mask.localBounds;
            return default;
        }

        private static int ClosestLocalAxis(Quaternion rotation, Vector3 direction) {
            float x = Mathf.Abs(Vector3.Dot(rotation * Vector3.right, direction));
            float y = Mathf.Abs(Vector3.Dot(rotation * Vector3.up, direction));
            float z = Mathf.Abs(Vector3.Dot(rotation * Vector3.forward, direction));
            return x >= y && x >= z ? 0 : y >= z ? 1 : 2;
        }
    }
}
