using UnityEngine;

public class LineGlowEffect : MonoBehaviour
{
    public LineRenderer lineRenderer;
    public float scrollSpeed = 1.0f;

    private Material lineMaterial;
    private Vector2 uvOffset = Vector2.zero;

    void Start()
    {
        lineMaterial = lineRenderer.material;
    }

    void Update()
    {
        uvOffset.x += Time.deltaTime * scrollSpeed;
        lineMaterial.SetVector("_TextureOffset", new Vector4(uvOffset.x, uvOffset.y, 0, 0));
    }
}