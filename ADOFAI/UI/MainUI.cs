using Overlayer.Localization;
using Overlayer.Compat;
using Overlayer.Module.ADOFAI.IO;
using Overlayer.Module.ADOFAI.Patch;
using Overlayer.Patch.Safe;
using Overlayer.Core;
using Overlayer.UI.Factory;
using Overlayer.Utility.Access;
using O5Kit.Behaviour;
using O5Kit.Control;
using O5Kit.Core;
using O5Kit.Factory;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Overlayer.Module.ADOFAI.UI;

public static class MainUI {
    private static GameObject? _inputBlockerObject;

    public static void CreateInputBlocker(Transform parent) {
        GameObject blocker = new("ADOFAI Input Blocker");
        blocker.transform.SetParent(parent, false);
        blocker.transform.SetAsFirstSibling();

        RectTransform rect = blocker.AddComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        blocker.AddComponent<EmptyGraphic>().raycastTarget = true;

        _inputBlockerObject = blocker;
        UpdateInputBlockerState(Core.Config.BlockInputWhenOpened);
    }

    public static void CreateMenu(RectTransform parent)
        => MenuFactory.CreateItem(parent, "ADOFAI", Core.Spr.Get("Image.Adofai128.png"), 100)
        .label.gameObject.AddComponent<TextLocalization>().Init("ADOFAI", "ADOFAI", Core.Tr);

    private static readonly Dictionary<string, O5Object> objects = [];

    public static void CreatePage(RectTransform parent) {
        GameObject pad = new("Pad");
        pad.transform.SetParent(parent, false);

        RectTransform padRect = pad.AddComponent<RectTransform>();
        padRect.anchorMin = Vector2.zero;
        padRect.anchorMax = Vector2.one;
        padRect.pivot = new Vector2(0.5f, 0.5f);
        padRect.offsetMin = new Vector2(18f, 18f);
        padRect.offsetMax = new Vector2(-18f, -18f);

        GameObject viewport = new("Viewport");
        viewport.transform.SetParent(pad.transform, false);

        RectTransform viewportRect = viewport.AddComponent<RectTransform>();
        viewportRect.anchorMin = Vector2.zero;
        viewportRect.anchorMax = Vector2.one;
        viewportRect.offsetMin = Vector2.zero;
        viewportRect.offsetMax = Vector2.zero;
        viewportRect.pivot = new Vector2(0.5f, 0.5f);

        viewport.AddComponent<EmptyGraphic>().raycastTarget = true;
        viewport.AddComponent<RectMask2D>();

        GameObject content = new("Content");
        content.transform.SetParent(viewport.transform, false);

        RectTransform contentRect = content.AddComponent<RectTransform>();
        contentRect.anchorMin = new Vector2(0f, 1f);
        contentRect.anchorMax = new Vector2(1f, 1f);
        contentRect.pivot = new Vector2(0.5f, 1f);
        contentRect.offsetMin = Vector2.zero;
        contentRect.offsetMax = Vector2.zero;

        VerticalLayoutGroup layout = content.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 12f;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        ContentSizeFitter fitter = content.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        pad.AddComponent<UIScrollController>().SetContent(contentRect, viewportRect);

        ADOFAISettings defSet = new();

        _ = O5Factory.ControlTextH1(O5KitAdapters.Ctx, O5Factory.Row(O5KitAdapters.Ctx, content.transform))
           .gameObject.AddComponent<TextLocalization>()
           .Init("ADOFAI", "ADOFAI", Core.Tr);

        if (Application.platform == RuntimePlatform.LinuxPlayer) {
            O5Toggle linuxTextInputToggle = O5Factory.Toggle(O5KitAdapters.Ctx, O5Factory.Row(O5KitAdapters.Ctx, content.transform), "linux_text_input_fix", new O5ToggleOptions { DefaultValue = defSet.LinuxTextInputFix, Value = Core.Config.LinuxTextInputFix, Text = "Linux Text Input Fix", OnChanged = toggle => {
                    Core.Config.LinuxTextInputFix = toggle;
                    Core.ConfigFile.RequestSave();

                    ApplyState(SafePatchController.Get<SP_LinuxTMPKeyInput>(), toggle);
                    ApplyState(SafePatchController.Get<SP_LinuxLegacyKeyInput>(), toggle);
                } });
            linuxTextInputToggle.EnabledWhen = () => MainCore.IsModEnabled;
            linuxTextInputToggle.Label.gameObject.AddComponent<TextLocalization>().Init("LINUX_TEXT_INPUT_FIX", "Linux Text Input Fix", Core.Tr);
            objects[linuxTextInputToggle.Id] = linuxTextInputToggle;
            linuxTextInputToggle.Rect.AddToolTip(O5KitAdapters.Ctx, () => TooltipText("DESC_LINUX_TEXT_INPUT_FIX", "Fixes duplicate characters and Shift-modified text input on Linux", "ADV_DESC_LINUX_TEXT_INPUT_FIX", "Prevents Linux Unity builds from double-processing input caused\nby OS text events and physical key events firing simultaneously.\n\nThe Process method tracks frame counts and pending states to\npass only the first arriving event of a pair while dropping duplicates.\n\nIt also resolves corrupted Shift and CapsLock inputs\nby analyzing key codes and modifier states via bitwise operations to recalculate the exact ASCII characters."));
        }

        O5Toggle blockInputToggle = O5Factory.Toggle(O5KitAdapters.Ctx, O5Factory.Row(O5KitAdapters.Ctx, content.transform), "block_input_when_opened", new O5ToggleOptions { DefaultValue = defSet.BlockInputWhenOpened, Value = Core.Config.BlockInputWhenOpened, Text = "Block Input When Opened", OnChanged = toggle => {
                Core.Config.BlockInputWhenOpened = toggle;
                Core.ConfigFile.RequestSave();
                UpdateInputBlockerState(toggle);
                ApplyState(SafePatchController.Get<SP_BlockAsyncInput>(), toggle);
                ApplyState(SafePatchController.Get<SP_BlockLegacyInput>(), toggle);
                ApplyState(SafePatchController.Get<SP_BlockInputMethod>(), toggle);
                ApplyState(SafePatchController.Get<SP_BlockBoolMethod>(), toggle);
                ApplyState(SafePatchController.Get<SP_BlockIntMethod>(), toggle);
                ApplyState(SafePatchController.Get<SP_BlockVector2Method>(), toggle);
                ApplyState(SafePatchController.Get<SP_BlockInputKeys>(), toggle);
                ApplyState(SafePatchController.Get<SP_BlockDirectInput>(), toggle);
            } });
        blockInputToggle.EnabledWhen = () => MainCore.IsModEnabled;
        blockInputToggle.Label.gameObject.AddComponent<TextLocalization>().Init("BLOCK_INPUT_WHEN_OPENED", "Block Input When Opened", Core.Tr);
        objects[blockInputToggle.Id] = blockInputToggle;
        blockInputToggle.Rect.AddToolTip(O5KitAdapters.Ctx, () => TooltipText("DESC_BLOCK_INPUT_WHEN_OPENED", "Blocks game inputs while the Overlayer UI is opened", "ADV_DESC_BLOCK_INPUT_WHEN_OPENED", "Hooks into ADOFAI's input architecture across 5 distinct layers:\n\n1. RDInput gate: Blocks GetState / GetMain / GetStateKeys / GetPosition and the modifier getters, covering keyboard, mouse, gamepad and async input in menus, pause and gameplay.\n2. Async Input: Patches RDInputType_AsyncKeyboard and scrPlayer.ValidInputWasTriggered, and clears key masks in AsyncInputManager.\n3. Legacy Input: Patches RDInputType_Keyboard.CheckKeyState.\n4. Input Method: Intercepts OptionsPanelsCLS.CheckInputs and game editor key combos.\n5. Direct Input: Uses Transpiler on scene and controller Update methods to redirect UnityEngine.Input calls to custom wrappers.\n\nAlso creates a full-screen Raycast target (EmptyGraphic) behind the UI to block UI-level interactions"));

        O5Toggle showAutoJudgmentToggle =O5Factory.Toggle(O5KitAdapters.Ctx, O5Factory.Row(O5KitAdapters.Ctx, content.transform), "show_autoplay_judgment", new O5ToggleOptions { DefaultValue = defSet.ShowAutoplayJudgment, Value = Core.Config.ShowAutoplayJudgment, Text = "Show Autoplay Judgment", OnChanged = toggle => {
                Core.Config.ShowAutoplayJudgment = toggle;
                Core.ConfigFile.RequestSave();

                ApplyState(SafePatchController.Get<SP_ShowAutoJudgment>(), toggle);
            } });
        showAutoJudgmentToggle.EnabledWhen = () => MainCore.IsModEnabled;
        showAutoJudgmentToggle.Label.gameObject.AddComponent<TextLocalization>().Init("SHOW_AUTOPLAY_JUDGMENT", "Show Autoplay Judgment", Core.Tr);
        objects[showAutoJudgmentToggle.Id] = showAutoJudgmentToggle;
        showAutoJudgmentToggle.Rect.AddToolTip(O5KitAdapters.Ctx, () => TooltipText("DESC_SHOW_AUTOPLAY_JUDGMENT", "Applies a patch to show the true judgment in AutoPlay on the Hit Error Meter", "ADV_DESC_SHOW_AUTOPLAY_JUDGMENT", "Patches scrController.UpdateHitErrorMeter method using Transpiler.\n\nOriginal UpdateHitErrorMeter checks 'RDC.auto'\nto force hit error meter values to 0.0f (Perfect)\nduring AutoPlay.\nThe Transpiler scans IL instructions for Call 'RDC.get_auto',\nand replaces it with Ldc_I4_0.\n\nThis forces the auto check to evaluate as false,\nallowing the Error Meter to process actual angle diffs\nand margin scales"));

        var (_, allowKeysCard) = O5Factory.Card(O5KitAdapters.Ctx, content.transform,
            Core.Tr.Get("ALLOWED_SPECIAL_KEYS", "Allowed Hit Keys"), true, null, null,
            showDeleteButton: false, showActiveToggle: false);

        foreach(var option in SpecialKeys.Options) {
            string key = "ALLOW_KEY_" + option.Id.ToUpperInvariant();
            O5Toggle keyToggle = O5Factory.Toggle(O5KitAdapters.Ctx,
                O5Factory.Row(O5KitAdapters.Ctx, allowKeysCard),
                "allow_key_" + option.Id.ToLowerInvariant(),
                new O5ToggleOptions {
                    DefaultValue = defSet.AllowedSpecialKeys.Contains(option.Id),
                    Value = Core.Config.AllowedSpecialKeys.Contains(option.Id),
                    Text = option.Name,
                    OnChanged = toggle => {
                        if(toggle) Core.Config.AllowedSpecialKeys.Add(option.Id);
                        else Core.Config.AllowedSpecialKeys.Remove(option.Id);
                        Core.ConfigFile.RequestSave();

                        SpecialKeys.Refresh();
                        ApplyState(SafePatchController.Get<SP_AllowSpecialKeys>(), SpecialKeys.Any);
                        ApplyState(SafePatchController.Get<SP_AllowSpecialKeysAsync>(), SpecialKeys.Async.Count > 0);
                    },
                }
            );
            keyToggle.EnabledWhen = () => MainCore.IsModEnabled;
            keyToggle.Label.gameObject.AddComponent<TextLocalization>().Init(key, option.Name, Core.Tr);
            objects[keyToggle.Id] = keyToggle;
            keyToggle.Rect.AddToolTip(O5KitAdapters.Ctx, () => Core.Tr.Get("DESC_ALLOW_SPECIAL_KEY", "Lets this key count as a hit key (the game ignores it by default)"));
        }

        var (_, uiOptions) = O5Factory.Card(O5KitAdapters.Ctx, content.transform,
            Core.Tr.Get("UI_OPTIONS", "UI"), true, null, null,
            showDeleteButton: false, showActiveToggle: false);

        AddUiHideToggle(uiOptions, defSet.HideAll, Core.Config.HideAll,
            value => Core.Config.HideAll = value, "HIDE_ALL", "Hide All", "hide_all",
            "Hides the entire game HUD and editor UI. Overlayer UI remains visible.");

        O5Toggle hideTitleToggle = O5Factory.Toggle(O5KitAdapters.Ctx, O5Factory.Row(O5KitAdapters.Ctx, uiOptions), "hide_title", new O5ToggleOptions { DefaultValue = defSet.HideTitle, Value = Core.Config.HideTitle, Text = "Hide Title", OnChanged = toggle => {
                Core.Config.HideTitle = toggle;
                Core.ConfigFile.RequestSave();
                GameAccess.DontShowTitles.TrySet(null, toggle);
            } });
        hideTitleToggle.EnabledWhen = () => MainCore.IsModEnabled;
        hideTitleToggle.Label.gameObject.AddComponent<TextLocalization>().Init("HIDE_TITLE", "Hide Title", Core.Tr);
        objects[hideTitleToggle.Id] = hideTitleToggle;
        hideTitleToggle.Rect.AddToolTip(O5KitAdapters.Ctx, () => TooltipText("DESC_HIDE_TITLE", "Hides in-game level titles using GCS setting", "ADV_DESC_HIDE_TITLE", "Controls the unused static flag 'GCS.d_dontShowTitles' in game memory.\n\nADOFAI's codebase contains logic that reads 'd_dontShowTitles' to hide level titles during gameplay,\nbut the game never assigns a value to this field anywhere.\n\nThis option exposes control over that field directly,\nenabling native title hiding without needing additional patches"));

        AddUiHideToggle(uiOptions, defSet.HideAutoplay, Core.Config.HideAutoplay,
            value => Core.Config.HideAutoplay = value, "HIDE_AUTOPLAY_STATUS", "Hide Autoplay Status", "hide_autoplay_status",
            "Hides only ADOFAI's small Autoplay status text. Other HUD and editor UI remain visible.");
        AddUiHideToggle(uiOptions, defSet.HideBuildText, Core.Config.HideBuildText,
            value => Core.Config.HideBuildText = value, "HIDE_BUILD_TEXT", "Hide Build Text", "hide_build_text",
            "Hides the beta/build label.");
        AddUiHideToggle(uiOptions, defSet.HidePause, Core.Config.HidePause,
            value => Core.Config.HidePause = value, "HIDE_PAUSE", "Hide Pause", "hide_pause",
            "Hides the pause button and the Space: Pause hint.");
        AddUiHideToggle(uiOptions, defSet.HideEditorIcons, Core.Config.HideEditorIcons,
            value => Core.Config.HideEditorIcons = value, "HIDE_EDITOR_ICONS", "Hide Editor Icons", "hide_editor_icons",
            "Hides the editor difficulty, autoplay, no-fail, and key-limiter icons.");

        O5Toggle fileAttemptToggle = O5Factory.Toggle(O5KitAdapters.Ctx, O5Factory.Row(O5KitAdapters.Ctx, content.transform), "file_feature", new O5ToggleOptions { DefaultValue = defSet.FileFeature, Value = Core.Config.FileFeature, Text = "File Feature", OnChanged = toggle => {
                Core.Config.FileFeature = toggle;
                Core.ConfigFile.RequestSave();

                ApplyState(SafePatchController.Get<SP_FileAttemptLoad>(), toggle);
                ApplyState(SafePatchController.Get<SP_FileAttemptPlay>(), toggle);
            } });
        fileAttemptToggle.EnabledWhen = () => MainCore.IsModEnabled;
        fileAttemptToggle.Label.gameObject.AddComponent<TextLocalization>().Init("FILE_FEATURE", "File Feature", Core.Tr);
        objects[fileAttemptToggle.Id] = fileAttemptToggle;
        fileAttemptToggle.Rect.AddToolTip(O5KitAdapters.Ctx, () => TooltipText("DESC_FILE_FEATURE", "Stores anything per map into Overlayer_Attempts.json next to it", "ADV_DESC_FILE_FEATURE", "Loads the file when a level loads and saves on every play.\n\nPowers the FileAttempts and FileTileAttempts tags."));

        O5Toggle lazyPatchesToggle = O5Factory.Toggle(O5KitAdapters.Ctx, O5Factory.Row(O5KitAdapters.Ctx, content.transform), "lazy_patches", new O5ToggleOptions { DefaultValue = defSet.LazyPatches, Value = Core.Config.LazyPatches, Text = "Lazy Patches", OnChanged = toggle => {
                Core.Config.LazyPatches = toggle;
                Core.ConfigFile.RequestSave();

                if(!toggle) {
                    SafePatchController.ApplyAll();
                }
            } });
        lazyPatchesToggle.EnabledWhen = () => MainCore.IsModEnabled;
        lazyPatchesToggle.Label.gameObject.AddComponent<TextLocalization>().Init("LAZY_PATCHES", "Lazy Patches", Core.Tr);
        objects[lazyPatchesToggle.Id] = lazyPatchesToggle;
        lazyPatchesToggle.Rect.AddToolTip(O5KitAdapters.Ctx, () => TooltipText("DESC_LAZY_PATCHES", "Apply game patches only when their tags are used (recommended)", "ADV_DESC_LAZY_PATCHES", "Lazy keeps startup fast and leaves game code alone until a tag needs its patch, releasing it once unused.\n\nIf you're making overlays with lots of tags, turning this off to apply everything at game start may be better."));

        O5Toggle lazyAccessToggle = O5Factory.Toggle(O5KitAdapters.Ctx, O5Factory.Row(O5KitAdapters.Ctx, content.transform), "lazy_access", new O5ToggleOptions { DefaultValue = defSet.LazyAccess, Value = Core.Config.LazyAccess, Text = "Lazy Access", OnChanged = toggle => {
                Core.Config.LazyAccess = toggle;
                Core.ConfigFile.RequestSave();
                SafeAccess.ModeOverride = toggle ? SafeResolveMode.Lazy : null;
            } });
        lazyAccessToggle.EnabledWhen = () => MainCore.IsModEnabled;
        lazyAccessToggle.Label.gameObject.AddComponent<TextLocalization>().Init("LAZY_ACCESS", "Lazy Access", Core.Tr);
        objects[lazyAccessToggle.Id] = lazyAccessToggle;
        lazyAccessToggle.Rect.AddToolTip(O5KitAdapters.Ctx, () => TooltipText("DESC_LAZY_ACCESS", "Resolve game members on first use instead of at startup", "ADV_DESC_LAZY_ACCESS", "Lazy access skips the startup scan and finds each game member the first time a tag reads it.\n\nTurn it off to resolve everything up front: slower start, but failures show up immediately instead of mid-game."));
        return;

        static void ApplyState<T>(T[] patches, bool enable) where T : SafeConditionalPatch {
            foreach (var patch in patches) {
                if (enable) patch.Apply();
                else patch.Remove();
            }
        }
    }

    private static string TooltipText(string key, string def, string advKey, string advDef)
        => MainCore.Conf.AdvancedTooltip
            ? $"{Core.Tr.Get(key, def)}\n--\n{Core.Tr.Get(advKey, advDef)}"
            : Core.Tr.Get(key, def);

    private static void AddUiHideToggle(Transform parent, bool defaultValue, bool value, Action<bool> set,
        string localizationKey, string fallback, string id, string tooltip) {
        var toggle = O5Factory.Toggle(O5KitAdapters.Ctx, O5Factory.Row(O5KitAdapters.Ctx, parent), id, new O5ToggleOptions { DefaultValue = defaultValue, Value = value, Text = fallback, OnChanged = enabled => {
                set(enabled);
                Core.ConfigFile.RequestSave();
                Core.ApplyUiVisibility();
            } });
        toggle.EnabledWhen = () => MainCore.IsModEnabled;
        toggle.Label.gameObject.AddComponent<TextLocalization>().Init(localizationKey, fallback, Core.Tr);
        toggle.Rect.AddToolTip(O5KitAdapters.Ctx, () => tooltip);
        objects[toggle.Id] = toggle;
    }

    private static void UpdateInputBlockerState(bool enable) {
        if (_inputBlockerObject != null) {
            _inputBlockerObject.SetActive(enable);
        }
    }
}
