using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Chụp Game view (thế giới + mọi Canvas Screen Space Overlay) ra PNG bằng cách render vào RenderTexture.
/// Dùng khi Unity chạy nền và ScreenCapture trả ảnh trắng (vd. chụp qua MCP). Chỉ dùng trong Play mode.
/// </summary>
public static class UICaptureTool
{
    [MenuItem("Tools/LordSimulation/UI Skin/Capture Game View (Play mode)")]
    private static void CaptureMenu()
    {
        string path = System.IO.Path.Combine(System.IO.Directory.GetCurrentDirectory(), "Captures", "ui_capture.png");
        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path));
        Debug.Log("[UICapture] " + Capture(path));
    }

    public static string Capture(string path, int width = 1920, int height = 1080)
    {
        var rt = new RenderTexture(width, height, 24);
        Camera main = Camera.main;
        if (main != null)
        {
            RenderTexture old = main.targetTexture;
            main.targetTexture = rt;
            main.Render();
            main.targetTexture = old;
        }

        var go = new GameObject("UICaptureCamera") { hideFlags = HideFlags.HideAndDontSave };
        Camera cam = go.AddComponent<Camera>();
        cam.clearFlags = main != null ? CameraClearFlags.Depth : CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        cam.orthographic = true;
        cam.cullingMask = ~0;   // canvas có thể nằm ở layer khác UI (vd. Cổng); camera đặt xa nên không thấy thế giới
        cam.transform.position = new Vector3(100000f, 100000f, -100f);
        cam.targetTexture = rt;

        var roots = new List<Canvas>();
        foreach (Canvas c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            if (c.isRootCanvas && c.isActiveAndEnabled && c.renderMode == RenderMode.ScreenSpaceOverlay)
                roots.Add(c);
        foreach (Canvas c in roots)
        {
            c.renderMode = RenderMode.ScreenSpaceCamera;
            c.worldCamera = cam;
            c.planeDistance = 10f;
        }

        Canvas.ForceUpdateCanvases();
        foreach (TMPro.TMP_Text t in Object.FindObjectsByType<TMPro.TMP_Text>(FindObjectsSortMode.None))
            t.ForceMeshUpdate();
        cam.Render();

        RenderTexture.active = rt;
        var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());

        foreach (Canvas c in roots)
            c.renderMode = RenderMode.ScreenSpaceOverlay;
        cam.targetTexture = null;
        Object.DestroyImmediate(go);
        Object.DestroyImmediate(tex);
        rt.Release();
        Object.DestroyImmediate(rt);
        return path;
    }
}
