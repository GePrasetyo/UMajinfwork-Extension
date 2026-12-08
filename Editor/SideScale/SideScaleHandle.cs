using UnityEditor;
using UnityEngine;

namespace Majinfwork.Extension {
    internal class SideScaleHandle {
        public const int CentreCube = 6;

        private static readonly int ControlHash = nameof(SideScaleHandle).GetHashCode();
        // Unity's own handles fade a line out between 25 and 15 degrees from pointing away from the camera,
        // between 170 and 175 degrees when pointing at it, and hide it once it is 60% faded.
        private static readonly float AwayFadeStart = Mathf.Cos(25f * Mathf.Deg2Rad);
        private static readonly float AwayFadeEnd = Mathf.Cos(15f * Mathf.Deg2Rad);
        private static readonly float TowardFadeStart = Mathf.Cos(170f * Mathf.Deg2Rad);
        private static readonly float TowardFadeEnd = Mathf.Cos(175f * Mathf.Deg2Rad);
        private const float HiddenFade = 0.6f;
        private static readonly Color InactiveColor = new(0.5f, 0.5f, 0.5f, 0.5f);

        private readonly int[] ids = new int[CentreCube + 1];
        private float factor = 1f;

        public float Factor => factor;

        public int HotPart => GUIUtility.hotControl == 0 ? -1 : System.Array.IndexOf(ids, GUIUtility.hotControl);

        // Parts 0-5 are the lines +X, -X, +Y, -Y, +Z, -Z.
        public static Vector3 LocalDirection(int part) {
            Vector3 axis = (part / 2) switch {
                0 => Vector3.right,
                1 => Vector3.up,
                _ => Vector3.forward
            };
            return part % 2 == 0 ? axis : -axis;
        }

        public bool Do(Vector3 position, Quaternion rotation, float size) {
            for (int i = 0; i < ids.Length; i++) ids[i] = GUIUtility.GetControlID(ControlHash, FocusType.Passive);

            int hot = HotPart;
            if (hot < 0) factor = 1f;
            Vector3 view = ViewVector(position);
            Color previous = Handles.color;
            EditorGUI.BeginChangeCheck();

            for (int part = 0; part < CentreCube; part++) {
                Vector3 direction = rotation * LocalDirection(part);
                Color color = AxisColor(part / 2);
                if (hot == CentreCube) {
                    color = Handles.selectedColor;
                }
                else if (hot >= 0) {
                    if (hot != part) color = InactiveColor;
                }
                else {
                    float fade = Fade(view, direction);
                    if (fade > HiddenFade) continue;
                    if (ids[part] != HandleUtility.nearestControl) color = Color.Lerp(color, Color.clear, fade);
                }

                Handles.color = ToActiveColorSpace(color);
                float value = Handles.ScaleSlider(ids[part], hot == part ? factor : 1f, position, direction, rotation, size, EditorSnapSettings.scale);
                if (hot == part) factor = value;
            }

            if (hot < 0 || hot == CentreCube) {
                Handles.color = ToActiveColorSpace(Handles.centerColor);
                float value = Handles.ScaleValueHandle(ids[CentreCube], hot == CentreCube ? factor : 1f, position, rotation, size, Handles.CubeHandleCap, EditorSnapSettings.scale);
                if (hot == CentreCube) factor = value;
            }

            Handles.color = previous;
            return EditorGUI.EndChangeCheck();
        }

        private static Vector3 ViewVector(Vector3 position) {
            Camera camera = Camera.current;
            return camera.orthographic ? camera.transform.forward : (position - camera.transform.position).normalized;
        }

        private static float Fade(Vector3 view, Vector3 direction) {
            float dot = Vector3.Dot(view, direction);
            return Mathf.Max(Mathf.InverseLerp(AwayFadeStart, AwayFadeEnd, dot), Mathf.InverseLerp(TowardFadeStart, TowardFadeEnd, dot));
        }

        private static Color AxisColor(int axis) => axis switch {
            0 => Handles.xAxisColor,
            1 => Handles.yAxisColor,
            _ => Handles.zAxisColor
        };

        private static Color ToActiveColorSpace(Color color) => QualitySettings.activeColorSpace == ColorSpace.Linear ? color.linear : color;
    }
}
