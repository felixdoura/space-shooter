using UnityEngine;

// World-space size of the visible play area, read from the main orthographic camera.
public static class ScreenBounds
{
    static Camera cam;
    static float halfWidth = 8f;
    static float halfHeight = 5f;
    static int lastFrame = -1;

    static void Refresh()
    {
        if (lastFrame == Time.frameCount) return;
        lastFrame = Time.frameCount;
        if (cam == null) cam = Camera.main;
        if (cam == null) return;
        halfHeight = cam.orthographicSize;
        halfWidth = halfHeight * cam.aspect;
    }

    public static float HalfWidth { get { Refresh(); return halfWidth; } }
    public static float HalfHeight { get { Refresh(); return halfHeight; } }
}
