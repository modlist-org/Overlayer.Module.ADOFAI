namespace Overlayer.Module.ADOFAI.Patch;

internal static class InputBlockTargets {
    internal readonly struct MethodTarget {
        public string TypeName { get; }
        public string MethodName { get; }
        public bool AllowStatic { get; }

        public MethodTarget(string typeName, string methodName, bool allowStatic = false) {
            TypeName = typeName;
            MethodName = methodName;
            AllowStatic = allowStatic;
        }
    }

    internal static readonly MethodTarget[] AsyncInputTargets = [
        new("scrPlayer", "ValidInputWasTriggered"),
        new("scrController", "UpdateInput"),
    ];

    internal static readonly MethodTarget LegacyInputTarget = new("RDInputType_Keyboard", "CheckKeyState", allowStatic: true);

    internal static readonly MethodTarget InputKeysTarget = new("RDInput", "GetStateKeys", allowStatic: true);

    internal static readonly MethodTarget[] BoolBlockMethods = [
        new("RDInput", "GetState", allowStatic: true),
        new("RDInput", "get_holdingControl", allowStatic: true),
        new("RDInput", "get_holdingShift", allowStatic: true),
        new("RDInput", "get_holdingAlt", allowStatic: true),
        new("RDInput", "WentDown", allowStatic: true),
        new("RDInput", "WentUp", allowStatic: true),
        new("RDInput", "IsDown", allowStatic: true),
        new("RDInputType_AsyncKeyboard", "CheckKeyState", allowStatic: true),
        new("RDInputType_Joystick", "GetActionState"),
        new("RDEditorUtils", "CheckForKeyCombo", allowStatic: true),
        new("scrPlayer", "ValidInputWasReleased"),
        new("RDCheatCode", "CheckCheatCode"),
        new("OptionsPanelsCLS", "CheckInputs"),
    ];

    internal static readonly MethodTarget[] IntBlockMethods = [
        new("RDInput", "GetMain", allowStatic: true),
        new("RDInputType_AsyncKeyboard", "Main"),
    ];

    internal static readonly MethodTarget[] Vector2BlockMethods = [
        new("RDInput", "GetPosition", allowStatic: true),
        new("RDInput", "get_mouseScrollDelta", allowStatic: true),
    ];

    internal static readonly MethodTarget[] BlockMethods = [
        new("scnEditor", "HandleKeyboardActions"),
        new("scnEditor", "HandleMouseActions"),
        new("ButtonKeybind", "Update"),
        new("ADOFAI.PropertiesPanel", "Update"),
        new("scrTempEscToQuit", "LateUpdate"),
    ];

    internal static readonly MethodTarget[] DirectInputs = [
        new("scnEditor", "Update"),
        new("ADOFAI.LevelEditor.Controls.PropertyControl_List", "Update"),
        new("TweakableDropdown", "Update"),
        new("ADOFAI.Editor.Components.Gradients.GradientEditor", "Update"),
        new("scrController", "Update"),
        new("PauseMenu", "Update"),
        new("scnCLS", "Update"),
        new("ImportLevelsCLS", "Update"),
        new("PracticeTimeline", "Update"),
        new("scnCalibration", "GetInputTypeForDown"),
        new("scnLevelSelect", "Update"),
        new("scnLevelSelectTaro", "Update"),
        new("scnTaroMenu2", "Update"),
        new("scnTaroMenu3", "Update"),
    ];
}
