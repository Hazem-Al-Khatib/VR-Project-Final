using UnityEngine;
using System.Collections.Generic;
using UnityEngine.Rendering;

[ExecuteAlways]
[RequireComponent(typeof(LineRenderer))]
public class ProceduralRope : MonoBehaviour
{
    public enum RopeMaterialType { Custom, CottonRope, SteelCable, RubberBand }

    [Header("── الربط والمكونات ──")]
    [Tooltip("اسحب مجسم الدلو الذي يحتوي على سكربت PendulumController هنا")]
    public PendulumController pendulumBucket;
    public Transform bucketAttachmentPoint;

    [Header("── نقطة التعليق ──")]
    public float anchorHeightAboveBucket = 2.5f;

    [Header("── إعدادات المادة المسبقة (Presets) ──")]
    [Tooltip("تغيير هذا الخيار سيقوم بتحديث الإعدادات الفيزيائية والمظهر تلقائياً ليناسب المادة المحددة")]
    public RopeMaterialType materialPreset = RopeMaterialType.Custom;

    [Header("── صور المواد الجاهزة (Textures) ──")]
    public Texture2D cottonTexture;
    public Texture2D steelTexture;
    public Texture2D rubberTexture;

    [Header("── Texture الحالي ──")]
    public Texture2D ropeTexture;
    [Range(1f, 20f)] public float textureTiling = 5f;

    [Header("── مظهر الحبل ──")]
    public float ropeWidth = 0.12f;
    [Range(2, 12)] public int visualResolutionFactor = 10;
    public Color ropeTint = new Color(0.75f, 0.65f, 0.45f);

    [Header("── فيزياء ──")]
    public bool enablePhysics = false;
    [Range(4, 32)]     public int    segmentsCount         = 20;
    [Range(0.5f, 25f)] public float totalRopeLength      = 15f;
    [Range(0f, 0.2f)]  public float airResistance        = 0.03f;
    [Range(5, 40)]     public int    constraintIterations  = 24;
    [Range(0f, 1f)]    public float bucketAttachStiffness = 0.95f;

    private class RopeNode { public Vector3 position, previousPosition; }
    private List<RopeNode> ropeNodes = new List<RopeNode>();
    private LineRenderer   lr;
    private float          segLen;
    private Vector3        anchorPos;
    private float          lastCheckedLength = -1f;

    void OnValidate()
    {
        ApplyMaterialPreset();
    }

    void Start()
    {
        lr = GetComponent<LineRenderer>();

        if (pendulumBucket == null && bucketAttachmentPoint != null)
        {
            pendulumBucket = bucketAttachmentPoint.GetComponentInParent<PendulumController>();
        }

        if (bucketAttachmentPoint == null)
        {
            Debug.LogError("[ProceduralRope] bucketAttachmentPoint فاضي!", this);
            enabled = false; return;
        }

        ApplyMaterialPreset();
        SyncLengthWithPendulum(true);
        ApplyRopeMaterial();
        ConfigureLineRenderer();
        RebuildRope();
    }

    void ApplyMaterialPreset()
    {
        switch (materialPreset)
        {
            case RopeMaterialType.CottonRope: 
                constraintIterations = 20;
                bucketAttachStiffness = 0.9f;
                airResistance = 0.05f;
                ropeWidth = 0.12f;
                ropeTexture = cottonTexture;
                ropeTint = new Color(0.75f, 0.65f, 0.45f); 
                textureTiling = 8f;
                break;

            case RopeMaterialType.SteelCable: 
                constraintIterations = 38; 
                bucketAttachStiffness = 1.0f; // صلب جداً وبدون اهتزاز زائد عند نقطة الالتقاء
                airResistance = 0.01f; 
                ropeWidth = 0.06f; 
                ropeTexture = steelTexture;
                ropeTint = new Color(0.55f, 0.55f, 0.58f); 
                textureTiling = 15f; 
                break;

            case RopeMaterialType.RubberBand:
                constraintIterations = 5; // تكرار قليل يعطي مرونة وارتخاء شبيه بالمطاط
                bucketAttachStiffness = 0.4f; 
                airResistance = 0.02f;
                ropeWidth = 0.08f;
                ropeTexture = rubberTexture;
                ropeTint = new Color(0.85f, 0.3f, 0.3f); 
                textureTiling = 2f;
                break;
                
            case RopeMaterialType.Custom:
                // يترك الخصائص للمستخدم ليعدلها بحرية في الـ Inspector
                break;
        }

        if (lr != null) 
        {
            ApplyRopeMaterial();
            ConfigureLineRenderer();
        }
    }

    public Vector3 GetRopeAttachmentWorldPoint()
    {
    return transform.position; // تُعيد موضع الحبل نفسه وليس الدلو!
    }


    void SyncLengthWithPendulum(bool forceRefresh = false)
    {
        if (pendulumBucket == null) return;

        float currentPendulumLength = pendulumBucket.length;

        if (Mathf.Abs(totalRopeLength - currentPendulumLength) > 0.001f || forceRefresh || lastCheckedLength != currentPendulumLength)
        {
            totalRopeLength = currentPendulumLength;
            anchorHeightAboveBucket = currentPendulumLength;
            segLen = totalRopeLength / (segmentsCount - 1);
            lastCheckedLength = currentPendulumLength;

            if (Application.isPlaying && ropeNodes.Count == segmentsCount)
            {
                UpdateAnchorAndBottomPoints(out Vector3 top, out Vector3 bottom);
                for (int i = 0; i < segmentsCount; i++)
                {
                    float t = i / (float)(segmentsCount - 1);
                    Vector3 straightPos = Vector3.Lerp(top, bottom, t);
                    ropeNodes[i].position = straightPos;
                    ropeNodes[i].previousPosition = straightPos; 
                }
            }
        }
    }

    void UpdateAnchorAndBottomPoints(out Vector3 topAnchor, out Vector3 bottomAttachment)
    {
        if (pendulumBucket != null)
        {
            bottomAttachment = pendulumBucket.GetRopeAttachmentWorldPoint();
            if (pendulumBucket.pivot != null)
            {
                topAnchor = pendulumBucket.pivot.position;
            }
            else
            {
                topAnchor = bottomAttachment + Vector3.up * anchorHeightAboveBucket;
            }
        }
        else
        {
            bottomAttachment = bucketAttachmentPoint.position;
            topAnchor = bottomAttachment + Vector3.up * anchorHeightAboveBucket;
        }
        anchorPos = topAnchor;
    }

    void RebuildRope()
    {
        SyncLengthWithPendulum(true);
        UpdateAnchorAndBottomPoints(out Vector3 top, out Vector3 bottom);

        ropeNodes.Clear();
        for (int i = 0; i < segmentsCount; i++)
        {
            float t = i / (float)(segmentsCount - 1);
            Vector3 pos = Vector3.Lerp(top, bottom, t); 
            ropeNodes.Add(new RopeNode { position = pos, previousPosition = pos });
        }

        lr.positionCount = (segmentsCount - 1) * visualResolutionFactor + 1;
        RenderRope(); 
    }

    void FixedUpdate()
    {
        SyncLengthWithPendulum();
        UpdateAnchorAndBottomPoints(out Vector3 top, out Vector3 bottom);

        if (ropeNodes.Count == 0) return;

        if (enablePhysics)
        {
            float dt = Time.fixedDeltaTime;
            Vector3 gdt = Physics.gravity * dt * dt;

            // تطبيق المحاكاة الفيزيائية للعقد الحرة (Verlet Integration)
            for (int i = 1; i < segmentsCount; i++)
            {
                var n = ropeNodes[i];
                var vel = (n.position - n.previousPosition) * (1f - airResistance);
                n.previousPosition = n.position;
                n.position += vel + gdt;
            }

            // حلقة القيود وحل تصحيح المسافات
            for (int iter = 0; iter < constraintIterations; iter++)
            {
                ropeNodes[0].position = anchorPos;

                for (int i = 0; i < segmentsCount - 1; i++)
                {
                    var a = ropeNodes[i]; 
                    var b = ropeNodes[i+1];
                    var d = b.position - a.position;
                    float dist = d.magnitude;
                    if (dist < 0.0001f) continue;
                    
                    var off = d * ((segLen - dist) / dist * 0.5f);
                    if (i == 0) 
                    {
                        b.position += off * 2f;
                    }
                    else 
                    { 
                        a.position -= off; 
                        b.position += off; 
                    }
                }
                
                // التحكم بمدى التصاق الحبل بالدلو (حسب نوع المادة المحددة والـ Stiffness)
                ropeNodes[segmentsCount - 1].position = Vector3.Lerp(ropeNodes[segmentsCount - 1].position, bottom, bucketAttachStiffness);
            }

            // منع الارتخاء غير المنطقي وضمان الملاحقة الفورية في المواد الصلبة كالحديد
            if (bucketAttachStiffness > 0.9f)
            {
                ropeNodes[segmentsCount - 1].position = bottom;
                ropeNodes[segmentsCount - 1].previousPosition = bottom;
            }
        }
        else
        {
            // إذا كانت الفيزياء معطلة، فرد مثالي ومطابق للبندول النظري (المحاكاة الأكاديمية الصرفة)
            for (int i = 0; i < segmentsCount; i++)
            {
                float t = i / (float)(segmentsCount - 1);
                ropeNodes[i].position = Vector3.Lerp(top, bottom, t);
            }
        }
    }

    void LateUpdate()
    {
        if (ropeNodes.Count == 0) return;
        
        if (!Application.isPlaying)
        {
            SyncLengthWithPendulum(true);
            UpdateAnchorAndBottomPoints(out Vector3 top, out Vector3 bottom);
            if(ropeNodes.Count != segmentsCount) RebuildRope();
            
            ropeNodes[0].position = top;
            ropeNodes[segmentsCount-1].position = bottom;
        }
        
        // جلب الموضع الفعلي في نفس لحظة الرندرة لمنع الـ Lag البصري نهائياً
        UpdateAnchorAndBottomPoints(out Vector3 actualTop, out Vector3 actualBottom);
        ropeNodes[0].position = actualTop;
        
        if (bucketAttachStiffness > 0.9f || !enablePhysics)
        {
            ropeNodes[segmentsCount - 1].position = actualBottom;
        }

        RenderRope();
    }

    void RenderRope()
    {
        int idx = 0;
        for (int i = 0; i < segmentsCount - 1; i++)
        {
            var p0 = ropeNodes[Mathf.Max(0, i-1)].position;
            var p1 = ropeNodes[i].position;
            var p2 = ropeNodes[i+1].position;
            var p3 = ropeNodes[Mathf.Min(segmentsCount-1, i+2)].position;
            for (int j = 0; j < visualResolutionFactor; j++)
                lr.SetPosition(idx++, CR(p0,p1,p2,p3, j/(float)visualResolutionFactor));
        }
        lr.SetPosition(idx, ropeNodes[segmentsCount-1].position);
    }

    static Vector3 CR(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t) =>
        0.5f*(2f*p1+(-p0+p2)*t+(2f*p0-5f*p1+4f*p2-p3)*t*t+(-p0+3f*p1-3f*p2+p3)*t*t*t);

    void OnDrawGizmosSelected()
    {
        UpdateAnchorAndBottomPoints(out Vector3 top, out Vector3 bottom);
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(top, 0.08f);
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(bottom, 0.06f);
    }

    void ApplyRopeMaterial()
    {
        Texture2D tex = ropeTexture;
        if (tex == null)
            foreach (var t in Resources.FindObjectsOfTypeAll<Texture2D>())
                if (t.name.ToLower().Contains("rope")) { tex = t; break; }

        Material mat = null;
        foreach (var m in Resources.FindObjectsOfTypeAll<Material>())
            if (m.name.ToLower().Contains("rope")) { mat = m; break; }

        if (mat == null)
        {
            string[] shaders = {
                "Universal Render Pipeline/Lit",
                "Universal Render Pipeline/Simple Lit",
                "Universal Render Pipeline/Unlit",
                "Unlit/Texture", "Standard"
            };
            Shader sh = null;
            foreach (var s in shaders) { sh = Shader.Find(s); if (sh != null) break; }
            if (sh == null) { Debug.LogError("[ProceduralRope] لا يوجد Shader!"); return; }
            mat = new Material(sh) { name = "RopeMat_Runtime" };
        }

        if (tex != null)
        {
            mat.mainTexture = tex;
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            var tl = new Vector2(textureTiling, 1f);
            mat.mainTextureScale = tl;
            if (mat.HasProperty("_BaseMap")) mat.SetTextureScale("_BaseMap", tl);
        }
        else
        {
            var fb = new Texture2D(64, 1, TextureFormat.RGBA32, false)
                { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
            for (int x = 0; x < 64; x++)
            {
                float w = Mathf.Abs(Mathf.Sin(x / 64f * Mathf.PI * 4f));
                fb.SetPixel(x, 0, Color.Lerp(
                    new Color(0.28f, 0.20f, 0.09f),
                    new Color(0.62f, 0.48f, 0.22f), w));
            }
            fb.Apply();
            mat.mainTexture = fb;
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", fb);
        }

        if (mat.HasProperty("_BaseColor"))  mat.SetColor("_BaseColor", ropeTint);
        if (mat.HasProperty("_Color"))      mat.SetColor("_Color",     ropeTint);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.0f);
        if (mat.HasProperty("_Metallic"))   mat.SetFloat("_Metallic",   0.0f);
        if (mat.HasProperty("_EmissionColor"))
        {
            mat.SetColor("_EmissionColor", new Color(0.06f, 0.05f, 0.02f));
            mat.EnableKeyword("_EMISSION");
        }

        lr.material = mat;
    }

    void ConfigureLineRenderer()
    {
        lr.startColor           = ropeTint;
        lr.endColor             = ropeTint * 0.85f;
        lr.startWidth           = ropeWidth;
        lr.endWidth             = ropeWidth * 0.9f;
        lr.useWorldSpace        = true;
        lr.numCornerVertices    = 10;
        lr.numCapVertices       = 8;
        lr.shadowCastingMode    = ShadowCastingMode.On;
        lr.receiveShadows       = true;
        lr.generateLightingData = true;
        lr.textureMode          = LineTextureMode.Tile;
        lr.alignment            = LineAlignment.View;
    }

    
}