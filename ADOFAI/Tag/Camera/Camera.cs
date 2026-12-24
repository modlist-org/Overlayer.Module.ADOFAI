using Overlayer.Tag.Core;

namespace Overlayer.Module.ADOFAI.Tag.Camera;

public static class Camera {
    [Tag(Desc = "Camera X position")] public static float CamX => Position.x;
    [Tag(Desc = "Camera Y position")] public static float CamY => Position.y;

    [Tag(Desc = "Camera rotation in degrees (0-359)")]
    public static float CamRot => NormalizedRotation;

    [Tag(Desc = "Camera rotation in radians (0-Tau)")]
    public static float CamRotRad => NormalizedRotation * UnityEngine.Mathf.PI / 180f;

    [Tag(Desc = "Camera zoom (1 = normal)")]
    public static float CamZoom {
        get {
            var cam = GameAccess.Cam.Get(null);
            if(GameAccess.CamObj.Get(cam) is not UnityEngine.Camera camera || !camera) {
                return 0f;
            }
            float size = camera.orthographicSize;
            float normal = GameAccess.CamSizeNormal.Get(cam, -1f);
            if(size <= 0f || normal <= 0f || float.IsNaN(size) || float.IsInfinity(size) ||
                float.IsNaN(normal) || float.IsInfinity(normal)) {
                return 0f;
            }
            return normal / size;
        }
    }

    private static UnityEngine.Vector3 Position
        => GameAccess.Cam.Get(null) is UnityEngine.Component cam ? cam.transform.position : default;

    private static float NormalizedRotation {
        get {
            float z = GameAccess.CamAngle.Get(GameAccess.VfxPlus.Get(null));
            if(float.IsNaN(z) || float.IsInfinity(z)) {
                return 0f;
            }
            z %= 360f;
            return z < 0f ? z + 360f : z;
        }
    }
}
