using UnityEngine;

public class CanvasPainter : MonoBehaviour
{
    public int texWidth = 1024;
    public int texHeight = 1024;
    public Texture2D tex;
    public Renderer rend;

    void Start()
    {
        rend = GetComponent<Renderer>();

        tex = new Texture2D(texWidth, texHeight, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point; 

        ClearTexture();

        rend.material.mainTexture = tex;
    }

    void ClearTexture()
    {
        Color32 clear = new Color32(255, 255, 255, 255);
        for (int y = 0; y < texHeight; y++)
        {
            for (int x = 0; x < texWidth; x++)
            {
                tex.SetPixel(x, y, clear);
            }
        }
        tex.Apply();
    }

    public void PaintAtUV(Vector2 uv, Color32 color, float size)
    {
        int px = (int)(uv.x * texWidth);
        int py = (int)(uv.y * texHeight);

        int radius = Mathf.RoundToInt(size);

        for (int y = -radius; y <= radius; y++)
        {
            for (int x = -radius; x <= radius; x++)
            {
                int tx = px + x;
                int ty = py + y;

                if (tx < 0 || tx >= texWidth || ty < 0 || ty >= texHeight)
                    continue;

                if (x * x + y * y <= radius * radius)
                {
                    tex.SetPixel(tx, ty, color);
                }
            }
        }

        tex.Apply();
    }
}
