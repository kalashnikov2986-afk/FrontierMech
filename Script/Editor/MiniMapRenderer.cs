using UnityEngine;
using UnityEditor;
using System.IO;

public class MiniMapRenderer : MonoBehaviour
{
    [MenuItem("Tools/Render Top-Down Map")]
    public static void RenderTopDownMap()
    {
        // Create a new GameObject with a Camera
        GameObject cameraObj = new GameObject("TopDownCamera");
        Camera topDownCamera = cameraObj.AddComponent<Camera>();

        // Set the camera properties (adjust these based on your scene)
        topDownCamera.orthographic = true;
        topDownCamera.orthographicSize = 256f; // Adjust the size to capture the full map
        topDownCamera.clearFlags = CameraClearFlags.SolidColor;
        topDownCamera.backgroundColor = Color.black;

        // Position the camera above the scene and looking down
        topDownCamera.transform.position = new Vector3(0, 75, 0); // Adjust for your map
        topDownCamera.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

        // Create a RenderTexture
        RenderTexture renderTexture = new RenderTexture(4096, 4096, 16);
        topDownCamera.targetTexture = renderTexture;

        float highLODBias = 10f;
        float originalLODBias = QualitySettings.lodBias;
        // Set a high LOD bias to render the highest LOD level in the minimap
        QualitySettings.lodBias = highLODBias;

        // Render the camera's view
        topDownCamera.Render();

        QualitySettings.lodBias = originalLODBias;
        // Create a new Texture2D to hold the RenderTexture data
        RenderTexture.active = renderTexture;
        Texture2D texture = new Texture2D(renderTexture.width, renderTexture.height, TextureFormat.RGB24, false);
        texture.ReadPixels(new Rect(0, 0, renderTexture.width, renderTexture.height), 0, 0);
        texture.Apply();

        // Save the Texture2D to a PNG file
        byte[] bytes = texture.EncodeToPNG();
        string path = EditorUtility.SaveFilePanel("Save Map Image", "", "MiniMap.png", "png");

        if (!string.IsNullOrEmpty(path))
        {
            File.WriteAllBytes(path, bytes);
            Debug.Log("Mini-map image saved to: " + path);
        }

        // Clean up
        RenderTexture.active = null;
        topDownCamera.targetTexture = null;
        DestroyImmediate(cameraObj);
        DestroyImmediate(renderTexture);
    }
}
