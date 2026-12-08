using UnityEngine.UIElements;

namespace Majinfwork.Extension {
    internal static class UiExtensions {
        public static T WithClass<T>(this T element, string className) where T : VisualElement {
            element.AddToClassList(className);
            return element;
        }
    }
}
