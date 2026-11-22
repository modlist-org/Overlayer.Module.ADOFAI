using HarmonyLib;
using Overlayer.Patch.Safe;
using System.Reflection;

namespace Overlayer.Module.ADOFAI.Patch;

public class SP_BlockAsyncInput() : SafeConditionalPatch(nameof(SP_BlockAsyncInput)) {
    protected override bool ShouldApply() => Core.Config.BlockInputWhenOpened;

    protected override MethodBase GetTargetMethod()
        => SafePatch.GetMethodSafe("scrPlayer", "ValidInputWasTriggered");

    protected override HarmonyMethod Prefix() => new HarmonyMethod(typeof(SP_BlockAsyncInput)
        .GetMethod(nameof(PrefixImpl), BindingFlags.Static | BindingFlags.NonPublic));

    private static bool PrefixImpl(ref bool __result) {
        if(!InputBlocker.IsOpen) {
            return true;
        }

        __result = false;
        ClearAsyncBuffers();
        return false;
    }

    internal static void ClearAsyncBuffers() {
        GameAccess.ClearKeysFn.TryInvoke(null, out _);
        ClearMask(GameAccess.FrameKeyMask.Get(null));
        ClearMask(GameAccess.FrameKeyDownMask.Get(null));
        ClearMask(GameAccess.FrameKeyUpMask.Get(null));
    }

    private static void ClearMask(object mask) {
        if(mask == null) return;
        Overlayer.Utility.Access.SafeAccess.TryCall(mask, "Clear", out _);
    }
}

public sealed class SP_BlockAsyncUpdateInput() : SafeConditionalPatch(nameof(SP_BlockAsyncUpdateInput)) {
    protected override bool ShouldApply() => Core.Config.BlockInputWhenOpened;

    protected override MethodBase GetTargetMethod()
        => SafePatch.GetMethodSafe("scrController", "UpdateInput");

    protected override HarmonyMethod Prefix() => new(typeof(SP_BlockAsyncUpdateInput)
        .GetMethod(nameof(PrefixImpl), BindingFlags.Static | BindingFlags.NonPublic));

    private static bool PrefixImpl() {
        if(InputBlocker.IsOpen) {
            SP_BlockAsyncInput.ClearAsyncBuffers();
        }
        // Keep UpdateInput running so AutoPlay/simulation can still step ProcessKeyInputs(0).
        return true;
    }
}
