using UnityEditor;
using UnityEngine;
using System.IO;

public class CameraScreenshotTool : MonoBehaviour
{
    [MenuItem("Tools/Take Transparent Screenshot from Selected Camera")]
    public static void TakeTransparentScreenshot()
    {
        // Get the currently selected GameObject
        GameObject selected = Selection.activeGameObject;
        if (selected == null || selected.GetComponent<Camera>() == null)
        {
            selected = Camera.main.gameObject;
            //Debug.LogError("Please select a GameObject with a Camera component.");
            //return;
        }
        if (selected == null)
        {
            Debug.LogError("Please select a GameObject with a Camera component.");
            return;
        }
        Camera targetCamera = selected.GetComponent<Camera>();

        // Backup settings
        CameraClearFlags originalClearFlags = targetCamera.clearFlags;
        Color originalBackgroundColor = targetCamera.backgroundColor;
        RenderTexture originalTargetTexture = targetCamera.targetTexture;

        // Set transparent background
        targetCamera.clearFlags = CameraClearFlags.SolidColor;
        targetCamera.backgroundColor = new Color(0, 0, 0, 0); // Transparent

        int width = 1920;
        int height = 1080;

        // Use the camera's current FOV (no override)
        float originalFov = targetCamera.fieldOfView;

        // Create RenderTexture and assign
        RenderTexture rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
        targetCamera.targetTexture = rt;

        // Render to texture
        RenderTexture.active = rt;
        targetCamera.Render();

        // Read pixels into Texture2D
        Texture2D screenshot = new Texture2D(width, height, TextureFormat.RGBA32, false);
        screenshot.ReadPixels(new Rect(0, 0, width, height), 0, 0);
        screenshot.Apply();

        // Reset camera
        targetCamera.targetTexture = originalTargetTexture;
        RenderTexture.active = null;
        targetCamera.clearFlags = originalClearFlags;
        targetCamera.backgroundColor = originalBackgroundColor;

        // Cleanup
        DestroyImmediate(rt);

        // Save file
        string path = EditorUtility.SaveFilePanel("Save Transparent Screenshot", "", "CameraScreenshot.png", "png");
        if (!string.IsNullOrEmpty(path))
        {
            byte[] bytes = screenshot.EncodeToPNG();
            File.WriteAllBytes(path, bytes);
            Debug.Log("Screenshot saved to: " + path);

            if (path.StartsWith(Application.dataPath))
            {
                AssetDatabase.Refresh();
            }
        }
        else
        {
            Debug.Log("Screenshot canceled.");
        }
    }
}
