using System;

namespace Majinfwork.Toolkit {
    public enum ButtonMethodDrawOrder {
        BeforeInspector,
        AfterInspector
    }

    public enum PlayModeVisibility {
        Always,
        EditMode,
        PlayMode
    }

    [AttributeUsage(AttributeTargets.Method)]
    public class ButtonMethodAttribute : Attribute {
        public readonly ButtonMethodDrawOrder DrawOrder;
        public readonly PlayModeVisibility Visibility;

        public ButtonMethodAttribute(PlayModeVisibility visibility, ButtonMethodDrawOrder drawOrder = ButtonMethodDrawOrder.AfterInspector) {
            Visibility = visibility;
            DrawOrder = drawOrder;
        }

        public ButtonMethodAttribute(ButtonMethodDrawOrder drawOrder = ButtonMethodDrawOrder.AfterInspector) {
            DrawOrder = drawOrder;
            Visibility = PlayModeVisibility.Always;
        }
    }
}
