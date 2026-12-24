using HarmonyLib;
using Overlayer.Patch.Safe;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace Overlayer.Module.ADOFAI.Patch;

public sealed class SP_BlockLegacyInput() : SafeConditionalPatch(nameof(SP_BlockLegacyInput)) {
    protected override bool ShouldApply() => Core.Config.BlockInputWhenOpened;

    protected override MethodBase GetTargetMethod()
        => SafePatch.GetMethodSafe(
            InputBlockTargets.LegacyInputTarget.TypeName,
            InputBlockTargets.LegacyInputTarget.MethodName,
            allowStatic: InputBlockTargets.LegacyInputTarget.AllowStatic);

    protected override HarmonyMethod Prefix() => new(typeof(SP_BlockLegacyInput)
        .GetMethod(nameof(PrefixImpl), BindingFlags.Static | BindingFlags.NonPublic));

    private static bool PrefixImpl(ref bool __result) {
        if(!InputBlocker.IsOpen) return true;
        __result = false;
        return false;
    }
}

public sealed class SP_BlockInputMethod(string typeName, string methodName, bool allowStatic = false)
    : SafeConditionalPatch($"{nameof(SP_BlockInputMethod)}.{typeName}.{methodName}") {
    protected override bool ShouldApply() => Core.Config.BlockInputWhenOpened;
    protected override MethodBase GetTargetMethod() => SafePatch.GetMethodSafe(typeName, methodName, allowStatic: allowStatic);
    protected override HarmonyMethod Prefix() => new(typeof(SP_BlockInputMethod)
        .GetMethod(nameof(PrefixImpl), BindingFlags.Static | BindingFlags.NonPublic));
    private static bool PrefixImpl() => !InputBlocker.IsOpen;
}

public sealed class SP_BlockBoolMethod(string typeName, string methodName, bool allowStatic = false)
    : SafeConditionalPatch($"{nameof(SP_BlockBoolMethod)}.{typeName}.{methodName}") {
    protected override bool ShouldApply() => Core.Config.BlockInputWhenOpened;
    protected override MethodBase GetTargetMethod() => SafePatch.GetMethodSafe(typeName, methodName, allowStatic: allowStatic);
    protected override HarmonyMethod Prefix() => new(typeof(SP_BlockBoolMethod)
        .GetMethod(nameof(PrefixImpl), BindingFlags.Static | BindingFlags.NonPublic));
    private static bool PrefixImpl(ref bool __result) {
        if(!InputBlocker.IsOpen) return true;
        __result = false;
        return false;
    }
}

public sealed class SP_BlockIntMethod(string typeName, string methodName, bool allowStatic = false)
    : SafeConditionalPatch($"{nameof(SP_BlockIntMethod)}.{typeName}.{methodName}") {
    protected override bool ShouldApply() => Core.Config.BlockInputWhenOpened;
    protected override MethodBase GetTargetMethod() => SafePatch.GetMethodSafe(typeName, methodName, allowStatic: allowStatic);
    protected override HarmonyMethod Prefix() => new(typeof(SP_BlockIntMethod)
        .GetMethod(nameof(PrefixImpl), BindingFlags.Static | BindingFlags.NonPublic));
    private static bool PrefixImpl(ref int __result) {
        if(!InputBlocker.IsOpen) return true;
        __result = 0;
        return false;
    }
}

public sealed class SP_BlockVector2Method(string typeName, string methodName, bool allowStatic = false)
    : SafeConditionalPatch($"{nameof(SP_BlockVector2Method)}.{typeName}.{methodName}") {
    protected override bool ShouldApply() => Core.Config.BlockInputWhenOpened;
    protected override MethodBase GetTargetMethod() => SafePatch.GetMethodSafe(typeName, methodName, allowStatic: allowStatic);
    protected override HarmonyMethod Prefix() => new(typeof(SP_BlockVector2Method)
        .GetMethod(nameof(PrefixImpl), BindingFlags.Static | BindingFlags.NonPublic));
    private static bool PrefixImpl(ref Vector2 __result) {
        if(!InputBlocker.IsOpen) return true;
        __result = Vector2.zero;
        return false;
    }
}

// GetStateKeys takes a List<AnyKeyCode>; clearing it keeps stale held keys from
// the last frame before the UI opened out of ValidInputWasReleased.
public sealed class SP_BlockInputKeys() : SafeConditionalPatch(nameof(SP_BlockInputKeys)) {
    protected override bool ShouldApply() => Core.Config.BlockInputWhenOpened;
    protected override MethodBase GetTargetMethod()
        => SafePatch.GetMethodSafe(
            InputBlockTargets.InputKeysTarget.TypeName,
            InputBlockTargets.InputKeysTarget.MethodName,
            allowStatic: InputBlockTargets.InputKeysTarget.AllowStatic);
    protected override HarmonyMethod Prefix() => new(typeof(SP_BlockInputKeys)
        .GetMethod(nameof(PrefixImpl), BindingFlags.Static | BindingFlags.NonPublic));
    private static bool PrefixImpl(object keys) {
        if(!InputBlocker.IsOpen) return true;
        (keys as IList)?.Clear();
        return false;
    }
}

public sealed class SP_BlockDirectInput(string typeName, string methodName, bool allowStatic = false)
    : SafeConditionalPatch($"{nameof(SP_BlockDirectInput)}.{typeName}.{methodName}") {
    protected override bool ShouldApply() => Core.Config.BlockInputWhenOpened;
    protected override MethodBase GetTargetMethod() => SafePatch.GetMethodSafe(typeName, methodName, allowStatic: allowStatic);
    protected override HarmonyMethod Transpiler() => new(typeof(SP_BlockDirectInput)
        .GetMethod(nameof(TranspilerImpl), BindingFlags.Static | BindingFlags.NonPublic));

    private static IEnumerable<CodeInstruction> TranspilerImpl(IEnumerable<CodeInstruction> instructions) {
        foreach(CodeInstruction instruction in instructions) {
            if(instruction.operand is MethodInfo method &&
               method.DeclaringType == typeof(Input) &&
               InputBlocker.Replacements.TryGetValue(method, out MethodInfo replacement)) {
                instruction.operand = replacement;
            }
            yield return instruction;
        }
    }
}

internal static class InputBlocker {
    // Set by the blocker object under the Overlayer window. The game polls hundreds of keys per frame
    // through these patches, and SkyHook asks from its own thread, where Unity calls are not allowed.
    internal static volatile bool IsOpen;

    private static readonly object gate = new();
    private static Dictionary<MethodInfo, MethodInfo>? replacements;

    internal static Dictionary<MethodInfo, MethodInfo> Replacements {
        get {
            lock(gate) {
                if(replacements == null) {
                    replacements = new Dictionary<MethodInfo, MethodInfo>();
                    AddReplacement(nameof(Input.GetKey), nameof(GetKey), typeof(KeyCode));
                    AddReplacement(nameof(Input.GetKeyDown), nameof(GetKeyDown), typeof(KeyCode));
                    AddReplacement(nameof(Input.GetKeyUp), nameof(GetKeyUp), typeof(KeyCode));
                    AddReplacement(nameof(Input.GetMouseButton), nameof(GetMouseButton), typeof(int));
                    AddReplacement(nameof(Input.GetMouseButtonDown), nameof(GetMouseButtonDown), typeof(int));
                    AddReplacement(nameof(Input.GetMouseButtonUp), nameof(GetMouseButtonUp), typeof(int));
                    AddReplacement("get_" + nameof(Input.anyKey), nameof(GetAnyKey));
                    AddReplacement("get_" + nameof(Input.anyKeyDown), nameof(GetAnyKeyDown));
                    AddReplacement("get_" + nameof(Input.mouseScrollDelta), nameof(GetMouseScrollDelta));
                }
                return replacements;
            }
        }
    }

    private static void AddReplacement(string inputName, string replacementName, params Type[] argTypes) {
        try {
            var original = typeof(Input).GetMethod(inputName, BindingFlags.Public | BindingFlags.Static, null, argTypes, null);
            var replacement = typeof(InputBlocker).GetMethod(replacementName, BindingFlags.Static | BindingFlags.NonPublic);
            if(original == null || replacement == null) {
                Core.Logger.Wrn($"[InputBlocker] Skipping {inputName}: method not found, input blocking partially disabled.");
                return;
            }
            replacements![original] = replacement;
        } catch(Exception e) {
            Core.Logger.Wrn($"[InputBlocker] Skipping {inputName}: {e.Message}");
        }
    }

    private static bool GetKey(KeyCode key) => !IsOpen && Input.GetKey(key);
    private static bool GetKeyDown(KeyCode key) => !IsOpen && Input.GetKeyDown(key);
    private static bool GetKeyUp(KeyCode key) => !IsOpen && Input.GetKeyUp(key);
    private static bool GetMouseButton(int button) => !IsOpen && Input.GetMouseButton(button);
    private static bool GetMouseButtonDown(int button) => !IsOpen && Input.GetMouseButtonDown(button);
    private static bool GetMouseButtonUp(int button) => !IsOpen && Input.GetMouseButtonUp(button);
    private static bool GetAnyKey() => !IsOpen && Input.anyKey;
    private static bool GetAnyKeyDown() => !IsOpen && Input.anyKeyDown;
    private static Vector2 GetMouseScrollDelta() => IsOpen ? Vector2.zero : Input.mouseScrollDelta;
}
