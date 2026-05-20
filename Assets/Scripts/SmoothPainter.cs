using UnityEngine;

public class SmoothPainter : MonoBehaviour
{
    public RenderTexture paintTexture;
    public Material paintMaterial;
    public float brushSize = 0.02f;
    public Transform canvasTransform;

    private RenderTexture tempRT;
    private Vector2 lastUV;
    private bool hasLastUV = false;

    void Start()
    {
        RenderTexture.active = paintTexture;
        GL.Clear(true, true, Color.white);
        RenderTexture.active = null;
    }

    void Update()
    {
        Vector2 uv;
        if (WorldToUV(transform.position, out uv))
        {
            if (hasLastUV)
            {
                PaintLine(lastUV, uv);
            }

            lastUV = uv;
            hasLastUV = true;
        }
    }

    bool WorldToUV(Vector3 worldPos, out Vector2 uv)
    {
        Ray ray = new Ray(worldPos + Vector3.up * 0.1f, Vector3.down);
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit))
        {
            if (hit.transform == canvasTransform)
            {
                uv = hit.textureCoord;
                return true;
            }
        }

        uv = Vector2.zero;
        return false;
    }

    void PaintLine(Vector2 from, Vector2 to)
    {
        if (tempRT == null)
        {
            tempRT = new RenderTexture(paintTexture.width, paintTexture.height, 0);
        }

        Graphics.Blit(paintTexture, tempRT);

        paintMaterial.SetVector("_From", new Vector4(from.x, from.y, 0, 0));
        paintMaterial.SetVector("_To", new Vector4(to.x, to.y, 0, 0));
        paintMaterial.SetFloat("_BrushSize", brushSize);

        Graphics.Blit(tempRT, paintTexture, paintMaterial);
    }
}
