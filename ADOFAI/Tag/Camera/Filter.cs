using Overlayer.Tag.Core;
using Overlayer.Utility.Access;
using System;
using UnityEngine;

namespace Overlayer.Module.ADOFAI.Tag.Camera;

public static class Filter {
    [Tag(Desc = "TV Wide Screen Horizontal letterbox size (0-0.8, higher = more covered)")]
    public static float FilterLetterboxY => FilterSize("CameraFilterPack_TV_WideScreenHorizontal", GameAccess.WideScreenHorizontalSize);

    [Tag(Desc = "TV Wide Screen Vertical letterbox size (0-0.8, higher = more covered)")]
    public static float FilterLetterboxX => FilterSize("CameraFilterPack_TV_WideScreenVertical", GameAccess.WideScreenVerticalSize);

    private static float FilterSize(string typeName, SafeMember<float> size) {
        var cam = GameAccess.Cam.Get(null);
        var type = cam == null ? null : SafeAccess.FindType(typeName);
        if(type == null) return 0f;
        float foreground = ComponentSize(GameAccess.CamObj.Get(cam), type, size);
        return foreground > 0f ? foreground : ComponentSize(GameAccess.BgCam.Get(cam), type, size);
    }

    private static float ComponentSize(object camera, Type type, SafeMember<float> size) {
        if(camera is not Component owner || !owner) return 0f;
        if(owner.GetComponent(type) is not Behaviour filter || !filter || !filter.enabled) return 0f;
        float value = size.Get(filter);
        return float.IsNaN(value) || float.IsInfinity(value) ? 0f : Math.Max(0f, value);
    }
}
