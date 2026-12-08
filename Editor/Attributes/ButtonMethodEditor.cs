using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Majinfwork.Toolkit.Inspector {
    [CustomEditor(typeof(MonoBehaviour), true, isFallback = true), CanEditMultipleObjects]
    public class ButtonMethodEditor : Editor {
        private const float GroupSpacing = 6f;
        private static readonly Dictionary<Type, MethodInfo[]> MethodsByType = new();

        private readonly List<(ButtonMethodAttribute button, VisualElement element)> buttons = new();

        public override VisualElement CreateInspectorGUI() {
            var root = new VisualElement();
            buttons.Clear();
            MethodInfo[] methods = target != null ? ButtonMethods(target.GetType()) : Array.Empty<MethodInfo>();

            VisualElement before = ButtonGroup(methods, ButtonMethodDrawOrder.BeforeInspector);
            if (before != null) {
                before.style.marginBottom = GroupSpacing;
                root.Add(before);
            }
            InspectorElement.FillDefaultInspector(root, serializedObject, this);
            VisualElement after = ButtonGroup(methods, ButtonMethodDrawOrder.AfterInspector);
            if (after != null) {
                after.style.marginTop = GroupSpacing;
                root.Add(after);
            }

            if (buttons.Count > 0) {
                ShowForPlayMode();
                root.RegisterCallback<AttachToPanelEvent>(_ => EditorApplication.playModeStateChanged += OnPlayModeChanged);
                root.RegisterCallback<DetachFromPanelEvent>(_ => EditorApplication.playModeStateChanged -= OnPlayModeChanged);
            }
            return root;
        }

        private void OnPlayModeChanged(PlayModeStateChange change) {
            if (change is PlayModeStateChange.EnteredPlayMode or PlayModeStateChange.EnteredEditMode) ShowForPlayMode();
        }

        private void ShowForPlayMode() {
            foreach ((ButtonMethodAttribute button, VisualElement element) in buttons) {
                bool shown = button.Visibility switch {
                    PlayModeVisibility.EditMode => !EditorApplication.isPlaying,
                    PlayModeVisibility.PlayMode => EditorApplication.isPlaying,
                    _ => true
                };
                element.style.display = shown ? DisplayStyle.Flex : DisplayStyle.None;
            }
        }

        private VisualElement ButtonGroup(MethodInfo[] methods, ButtonMethodDrawOrder order) {
            VisualElement group = null;
            foreach (MethodInfo method in methods) {
                var button = method.GetCustomAttribute<ButtonMethodAttribute>(true);
                if (button.DrawOrder != order) continue;
                group ??= new VisualElement();
                VisualElement element = MethodElement(method);
                buttons.Add((button, element));
                group.Add(element);
            }
            return group;
        }

        private VisualElement MethodElement(MethodInfo method) {
            string label = ObjectNames.NicifyVariableName(method.Name);
            ParameterInfo[] parameters = method.GetParameters();
            object[] arguments = parameters.Select(DefaultArgument).ToArray();
            var button = new Button(() => Invoke(method, label, arguments)) { text = label };
            if (parameters.Length == 0) return button;

            var box = new Box();
            box.Add(button);
            for (int i = 0; i < parameters.Length; i++) box.Add(ParameterField(parameters[i], arguments, i));
            return box;
        }

        private void Invoke(MethodInfo method, string label, object[] arguments) {
            Object[] invokedOn = method.IsStatic ? new Object[] { null } : targets;
            if (!method.IsStatic) Undo.RecordObjects(targets, label);
            foreach (Object invoked in invokedOn) {
                try {
                    object result = method.Invoke(invoked, arguments);
                    if (result != null) Debug.Log($"{label} => {result}", invoked);
                }
                catch (TargetInvocationException exception) {
                    Debug.LogException(exception.InnerException, invoked);
                }
            }
        }

        // Base classes' methods first, each class's in declaration order; an override and the method it overrides make one button.
        private static MethodInfo[] ButtonMethods(Type type) {
            if (MethodsByType.TryGetValue(type, out MethodInfo[] methods)) return methods;
            methods = TypeCache.GetMethodsWithAttribute<ButtonMethodAttribute>()
                .Where(method => method.DeclaringType != null && method.DeclaringType.IsAssignableFrom(type) && !method.IsGenericMethodDefinition)
                .GroupBy(method => method.GetBaseDefinition())
                .Select(group => group.First())
                .OrderBy(method => InheritanceDepth(method.DeclaringType))
                .ThenBy(method => method.MetadataToken)
                .ToArray();
            MethodsByType[type] = methods;
            return methods;
        }

        private static int InheritanceDepth(Type type) {
            int depth = 0;
            for (Type parent = type.BaseType; parent != null; parent = parent.BaseType) depth++;
            return depth;
        }

        private static object DefaultArgument(ParameterInfo parameter) {
            Type type = parameter.ParameterType;
            if (parameter.HasDefaultValue && parameter.DefaultValue != null) {
                return type.IsEnum ? Enum.ToObject(type, parameter.DefaultValue) : parameter.DefaultValue;
            }
            if (type == typeof(string)) return string.Empty;
            if (type == typeof(AnimationCurve)) return new AnimationCurve();
            if (type == typeof(Gradient)) return new Gradient();
            return type.IsValueType ? Activator.CreateInstance(type) : null;
        }

        private static VisualElement ParameterField(ParameterInfo parameter, object[] arguments, int index) {
            string label = ObjectNames.NicifyVariableName(parameter.Name);
            Type type = parameter.ParameterType;
            VisualElement field = type switch {
                _ when type == typeof(string) => Bind(new TextField(label), arguments, index),
                _ when type == typeof(bool) => Bind(new Toggle(label), arguments, index),
                _ when type == typeof(int) => Bind(new IntegerField(label), arguments, index),
                _ when type == typeof(byte) => BindByte(new IntegerField(label), arguments, index),
                _ when type == typeof(long) => Bind(new LongField(label), arguments, index),
                _ when type == typeof(float) => Bind(new FloatField(label), arguments, index),
                _ when type == typeof(double) => Bind(new DoubleField(label), arguments, index),
                _ when type == typeof(Vector2) => Bind(new Vector2Field(label), arguments, index),
                _ when type == typeof(Vector3) => Bind(new Vector3Field(label), arguments, index),
                _ when type == typeof(Vector4) => Bind(new Vector4Field(label), arguments, index),
                _ when type == typeof(Bounds) => Bind(new BoundsField(label), arguments, index),
                _ when type == typeof(BoundsInt) => Bind(new BoundsIntField(label), arguments, index),
                _ when type == typeof(Color) => Bind(new ColorField(label), arguments, index),
                _ when type == typeof(AnimationCurve) => Bind(new CurveField(label), arguments, index),
                _ when type == typeof(Gradient) => Bind(new GradientField(label), arguments, index),
                _ when type.IsEnum && type.IsDefined(typeof(FlagsAttribute), false) => Bind(new EnumFlagsField(label, (Enum)arguments[index]), arguments, index),
                _ when type.IsEnum => Bind(new EnumField(label, (Enum)arguments[index]), arguments, index),
                _ when typeof(Object).IsAssignableFrom(type) => Bind(new ObjectField(label) { objectType = type, allowSceneObjects = true }, arguments, index),
                _ => Unsupported(label, type)
            };
            field.AddToClassList(BaseField<int>.alignedFieldUssClassName);
            return field;
        }

        private static VisualElement Bind<TValue>(BaseField<TValue> field, object[] arguments, int index) {
            field.SetValueWithoutNotify((TValue)arguments[index]);
            field.RegisterValueChangedCallback(changed => arguments[index] = changed.newValue);
            return field;
        }

        private static VisualElement BindByte(IntegerField field, object[] arguments, int index) {
            field.SetValueWithoutNotify((byte)arguments[index]);
            field.RegisterValueChangedCallback(changed => {
                byte clamped = (byte)Mathf.Clamp(changed.newValue, byte.MinValue, byte.MaxValue);
                field.SetValueWithoutNotify(clamped);
                arguments[index] = clamped;
            });
            return field;
        }

        private static VisualElement Unsupported(string label, Type type) {
            var field = new TextField(label) { value = $"{type.Name} can't be set here; the method gets its default" };
            field.SetEnabled(false);
            return field;
        }
    }
}
