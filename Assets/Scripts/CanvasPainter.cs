using UnityEngine;
using UnityEngine.InputSystem;

public class CanvasPainter : MonoBehaviour
{
    [Header("تخصيص اللوحة")]
    public int texWidth = 1024;
    public int texHeight = 1024;
    public Texture2D tex;
    public Renderer rend;

    public enum SurfaceType { Canvas, Wood, Metal, Paper }

    [Header("خصائص اللوحة")]
    public SurfaceType surfaceType = SurfaceType.Canvas;

    public Vector2 canvasSize = new Vector2(10, 6);
    public bool isVertical = false;
    public bool canPaint = true; // إذا كانت true يرسم، وإذا كانت false يتوقف

    [Range(0f, 1f)]
    public float textureRoughness = 0.5f;

    [Header("التحكم بالميلان")]
    [Range(0f, 90f)]
    public float slopeAngle = 0f; // 0 تعني أفقية تماماً، و 90 تعني عمودية تماماً

    [Header("الألوان والرسم")]
    public Color32 brushColor = new Color32(0, 0, 0, 255);
    public float brushSize = 10f;

    [Header("الـ Textures لكل نوع سطح")]
    public Texture2D canvasTexture;
    public Texture2D woodTexture;
    public Texture2D metalTexture;
    public Texture2D paperTexture;

    // متغيرات خاصة
    private float paintAbsorption = 0.5f;
    private float paintSpread = 0.3f;
    private float paintDensity = 1.0f;
    private Texture2D currentSurfaceTexture;

    void Start()
    {
        rend = GetComponent<Renderer>();

        tex = new Texture2D(texWidth, texHeight, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;

        ApplySurfaceProperties();
        CreateCanvasWithTexture();

        rend.material.mainTexture = tex;
    }

    void ApplySurfaceProperties()
    {
        switch (surfaceType)
        {
            case SurfaceType.Canvas:
                paintAbsorption = 0.85f;
                paintSpread = 0.2f;
                paintDensity = 0.9f;
                currentSurfaceTexture = canvasTexture;
                rend.material.name = "CanvasMaterial";
                break;

            case SurfaceType.Wood:
                paintAbsorption = 0.6f;
                paintSpread = 0.45f;
                paintDensity = 0.7f;
                currentSurfaceTexture = woodTexture;
                rend.material.name = "WoodMaterial";
                break;

            case SurfaceType.Metal:
                paintAbsorption = 1.0f;
                paintSpread = 0.7f;
                paintDensity = 1.0f;
                currentSurfaceTexture = metalTexture;
                rend.material.name = "MetalMaterial";
                break;

            case SurfaceType.Paper:
                paintAbsorption = 0.4f;
                paintSpread = 0.15f;
                paintDensity = 0.6f;
                currentSurfaceTexture = paperTexture;
                rend.material.name = "PaperMaterial";
                break;
        }
    }

    void CreateCanvasWithTexture()
    {
        // إنشاء لوحة بيضاء أساسية
        for (int y = 0; y < texHeight; y++)
        {
            for (int x = 0; x < texWidth; x++)
            {
                Color pixelColor = Color.white;

                // إذا في texture، استخدمها
                if (currentSurfaceTexture != null)
                {
                    float u = (float)x / texWidth;
                    float v = (float)y / texHeight;
                    Color textureColor = currentSurfaceTexture.GetPixelBilinear(u, v);
                    pixelColor = Color.Lerp(Color.white, textureColor, textureRoughness);
                }

                tex.SetPixel(x, y, pixelColor);
            }
        }

        tex.Apply();
    }

   

    public void PaintAtUV(Vector2 uv, Color32 color, float size)
    {
        int px = (int)(uv.x * texWidth);
        int py = (int)(uv.y * texHeight);
        int radius = Mathf.RoundToInt(size);

        // حساب قوة الجاذبية بناءً على زاوية الميلان (تحويل من درجات إلى راديان)
        // كلما زادت الزاوية، اقترب عامل الجاذبية من 1
        float gravityFactor = Mathf.Sin(slopeAngle * Mathf.Deg2Rad);

        for (int y = -radius; y <= radius; y++)
        {
            for (int x = -radius; x <= radius; x++)
            {
                int tx = px + x;
                int ty = py + y;

                if (tx < 0 || tx >= texWidth || ty < 0 || ty >= texHeight)
                    continue;

                float distanceX = x;
                float distanceY = y;

                // إذا كانت اللوحة مائلة وهناك تأثير للجاذبية
                if (gravityFactor > 0f && y < 0)
                {
                    // نمط الطلاء لأسفل بناءً على زاوية الميلان + لزوجة وانتشار المادة نفسها
                    // ضربنا بـ gravityFactor ليتدرج السيلان بتدرج الزاوية
                    distanceY /= (1f + (paintSpread * 2.0f * gravityFactor));
                }

                float distance = Mathf.Sqrt(distanceX * distanceX + distanceY * distanceY);

                if (distance <= radius)
                {
                    float falloff = 1f - (distance / radius);
                    float absorption = paintAbsorption * falloff;

                    Color32 currentColor = tex.GetPixel(tx, ty);
                    Color32 newColor = BlendColors(currentColor, color, absorption, paintSpread, paintDensity);

                    tex.SetPixel(tx, ty, newColor);
                }
            }
        }

        tex.Apply();
    
         Debug.Log($"السطح الحالي: {surfaceType} | الامتصاص: {paintAbsorption} | الانتشار: {paintSpread}");
    }

    Color32 BlendColors(Color32 baseColor, Color32 paintColor, float absorption, float spread, float density)
    {
        float alpha = absorption * density * paintColor.a / 255f;

        byte r = (byte)Mathf.Lerp(baseColor.r, paintColor.r, alpha);
        byte g = (byte)Mathf.Lerp(baseColor.g, paintColor.g, alpha);
        byte b = (byte)Mathf.Lerp(baseColor.b, paintColor.b, alpha);
        byte a = 255;

        return new Color32(r, g, b, a);
    }


     void Update()
     {
      //  slopeAngle = Vector3.Angle(transform.up, Vector3.up);

        if (!canPaint) return;

        // الفحص إذا كان زر الماوس الأيسر مضغوطاً في النظام الجديد
        if (Mouse.current != null && Mouse.current.leftButton.isPressed)
        {
            Debug.Log("تم رصد ضغطة الماوس والتحريك بنجاح!");
            // الحصول على موقع الماوس الحالي
            Vector2 mousePosition = Mouse.current.position.ReadValue();

        // إطلاق الشعاع
                Ray ray = Camera.main.ScreenPointToRay(mousePosition);
                RaycastHit hit;

            if (Physics.Raycast(ray, out hit))
            {
                if (hit.collider.gameObject == gameObject)
            {
                Vector2 uv = hit.textureCoord;
                PaintAtUV(uv, brushColor, brushSize);
            }
           }
        }
      }
    


    public void ResetCanvas()
    {
        CreateCanvasWithTexture();
    }
}