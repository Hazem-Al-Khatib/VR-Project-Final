using Unity.Mathematics;
using UnityEngine;
using System;

public class CustomFluidParticles : MonoBehaviour
{
    [Header("Fluid Configuration")]
    public int maxParticles = 800;
    public float particleRadius = 0.11f;
    public Mesh particleMesh;
    public Material paintMaterial;

    [Header("Bucket Settings")]
    public float innerRadius = 0.89f;
    public float bucketFloorY = -1.0f;
    public float bucketTopY = 1f;

    // --- تحديث وإضافة إعدادات الفتحة الديناميكية الجديدة للتحكم بها من الـ Inspector ---
    [Header("Dynamic Hole Settings")]
    [Tooltip("موقع الفتحة بالنسبة لمركز الدلو الداخلي (X, Y, Z)")]
    public Vector3 holeLocalPos =
    new Vector3(0f, -0.95f, 0f);// الافتراضي في منتصف الأرضية تماماً
    [Tooltip("نصف قطر الفتحة (التحكم بحجم القطر والدفق)")]
    public float holeRadiusSize = 0.01f;

    [Header("Physics Settings")]
    public float airDragCoefficient = 0.15f;
    [Range(0f, 10f)] public float fluidViscosity = 1.5f; // التحكم باللزوجة برمجياً لإعطاء وزن للسائل
    
    public ComputeShader fluidComputeShader;
    //[Header("Paint Surface")]
    //public PaintSurface paintSurface;
    //[Header("Canvas")]
    //public CanvasPainter canvasPainter;

    public Transform canvasTransform;

    public float canvasWidth = 5f;
    public float canvasHeight = 5f;

    [Header("Debug & Monitoring")]
    public float debugLogInterval = 2f; // كل كم ثانية تريدين تقريراً؟
    private float logTimer = 0f;
    private ComputeBuffer particlesBuffer;
    private ComputeBuffer particleIndicesBuffer;
    private ComputeBuffer cellStartIndicesBuffer;

    private int kernelCalculateHash;
    private int kernelSortGrid;
    private int kernelMain;

    private PaintParticle[] cpuParticlesArray; 
    private uint2[] cpuIndicesArray; 
    private Matrix4x4[] renderMatrices;
    
    private Vector3 lastBucketPosition;
    private Vector3 bucketVelocity;

    void Start()
    {
        // ربط الكيرنيلات الثلاثة الجديدة للـ Spatial Grid
        kernelCalculateHash = fluidComputeShader.FindKernel("CSCalculateHash");
        kernelSortGrid = fluidComputeShader.FindKernel("CSSortGrid");
        kernelMain = fluidComputeShader.FindKernel("CSMain");

        // فقط للتجربة: هل النظام يعمل؟
        if (Time.frameCount % 60 == 0) {
    particlesBuffer.GetData(cpuParticlesArray);
    Debug.Log("Particle 0 Position: " + cpuParticlesArray[0].position);
}

        renderMatrices = new Matrix4x4[Mathf.Min(maxParticles, 1023)];
        cpuParticlesArray = new PaintParticle[maxParticles];
        cpuIndicesArray = new uint2[maxParticles];

        float targetFluidHeightRange = 1.1f; 
        Unity.Mathematics.Random rng = new Unity.Mathematics.Random(54321);

        for (int i = 0; i < maxParticles; i++)
        {
            float angle = rng.NextFloat(0f, math.PI * 2f);
            float radiusFactor = math.sqrt(rng.NextFloat(0f, 1f)); 
            float currentRadius = radiusFactor * (innerRadius - particleRadius);

            float x = math.cos(angle) * currentRadius;
            float z = math.sin(angle) * currentRadius;
            float yPos = (bucketFloorY + particleRadius) + (rng.NextFloat(0f, targetFluidHeightRange));

            cpuParticlesArray[i] = new PaintParticle
            {
                position = new float3(x, yPos, z),
                velocity = float3.zero,
                isLeaked = 0
            };
        }

        particlesBuffer = new ComputeBuffer(maxParticles, sizeof(float) * 6 + sizeof(int));
        particlesBuffer.SetData(cpuParticlesArray);

        // إنشاء البافرات الخاصة بالشبكة الفراغية
        particleIndicesBuffer = new ComputeBuffer(maxParticles, sizeof(uint) * 2);
        cellStartIndicesBuffer = new ComputeBuffer(maxParticles, sizeof(uint));

        lastBucketPosition = transform.position;
    }

    void FixedUpdate()
    {
        float dt = Mathf.Min(Time.fixedDeltaTime, 0.008f); // خطوة زمنية صغيرة جداً للحفاظ على تماسك الـ SPH المتطور
        if (dt > 0f)
        {
            bucketVelocity = (transform.position - lastBucketPosition) / dt;
            lastBucketPosition = transform.position;
        }

        // تمرير المتغيرات للـ GPU
        fluidComputeShader.SetInt("maxParticles", maxParticles);
        fluidComputeShader.SetFloat("dt", dt);
        fluidComputeShader.SetFloat("particleRadius", particleRadius);
        fluidComputeShader.SetFloat("smoothingRadius", particleRadius * 2.5f);
        fluidComputeShader.SetFloat("innerRadius", innerRadius);
        fluidComputeShader.SetFloat("bucketFloorY", bucketFloorY);
        fluidComputeShader.SetFloat("bucketTopY", bucketTopY);
        fluidComputeShader.SetFloat("airDragCoefficient", airDragCoefficient);
        fluidComputeShader.SetVector("gravity", new Vector3(0f, -9.81f, 0f));
        fluidComputeShader.SetVector("bucketVelocity", bucketVelocity);
        // --- تحديث تمرير متغيرات الفتحة الديناميكية الجديدة للشيدر بنجاح ---
        fluidComputeShader.SetVector("holeLocalPos", holeLocalPos);
        fluidComputeShader.SetFloat("holeRadius", holeRadiusSize);
        Debug.DrawLine(    transform.TransformPoint(holeLocalPos),   transform.TransformPoint(holeLocalPos) + Vector3.down * 0.5f,    Color.green);
        fluidComputeShader.SetInt("gridCellCount", 65536);
        // ── تحديث مادة الدلو المرئية لجعل الفتحة حقيقية وواقعية ──
        Renderer bucketRenderer = GetComponent<Renderer>();
        if (bucketRenderer != null)
        {
            // إرسال البيانات لمادة الدلو الحية لجعل الجزء الخاص بالفتحة شفافاً (مقطوعاً)
            bucketRenderer.material.SetVector("_HoleLocalPos", holeLocalPos);
            bucketRenderer.material.SetFloat("_HoleRadius", holeRadiusSize);
        }
        fluidComputeShader.SetMatrix("bucketLocalToWorld", transform.localToWorldMatrix);

        int threadGroups = Mathf.CeilToInt(maxParticles / 256f);

        // الخطوة 1: حساب الهاش لكل جزيء في الـ GPU
        fluidComputeShader.SetBuffer(kernelCalculateHash, "particlesBuffer", particlesBuffer);
        fluidComputeShader.SetBuffer(kernelCalculateHash, "particleIndices", particleIndicesBuffer);
        fluidComputeShader.SetBuffer(kernelCalculateHash, "cellStartIndices", cellStartIndicesBuffer);
        fluidComputeShader.Dispatch(kernelCalculateHash, threadGroups, 1, 1);

        // الخطوة 2: جلب فهارس الهاش وترتيبها فورا لتنظيم الذاكرة (هنا يكمن سر السرعة والخفة)
        particleIndicesBuffer.GetData(cpuIndicesArray);
        Array.Sort(cpuIndicesArray, (a, b) => a.x.CompareTo(b.x));
        particleIndicesBuffer.SetData(cpuIndicesArray);

        // الخطوة 3: بناء مصفوفة البداية للخلايا المرتبة
        fluidComputeShader.SetBuffer(kernelSortGrid, "particleIndices", particleIndicesBuffer);
        fluidComputeShader.SetBuffer(kernelSortGrid, "cellStartIndices", cellStartIndicesBuffer);
        fluidComputeShader.Dispatch(kernelSortGrid, threadGroups, 1, 1);

        // الخطوة 4: تشغيل المحاكاة الفيزيائية المتماسكة (قصر فحص الجيران على الخلايا المحيطة فقط)
        fluidComputeShader.SetBuffer(kernelMain, "particlesBuffer", particlesBuffer);
        fluidComputeShader.SetBuffer(kernelMain, "particleIndices", particleIndicesBuffer);
        fluidComputeShader.SetBuffer(kernelMain, "cellStartIndices", cellStartIndicesBuffer);
        fluidComputeShader.Dispatch(kernelMain, threadGroups, 1, 1);

        // جلب البيانات لرسم الجسيمات
        particlesBuffer.GetData(cpuParticlesArray);
    //     foreach (var p in cpuParticlesArray)
    // {
    //     if (p.isLeaked != 1)
    //         continue;

    //     Vector3 worldPos = p.position;

    //     Vector3 localPos =  canvasTransform.InverseTransformPoint(worldPos);

    //     bool insideSurface =
    //     Mathf.Abs(localPos.x) < canvasWidth * 0.5f &&
    //     Mathf.Abs(localPos.z) < canvasHeight * 0.5f;

    //     bool reachedSurface =
    //     Mathf.Abs(localPos.y) < 0.05f;

    //     if (insideSurface && reachedSurface)
    //     {
    //         float u =            (localPos.x / canvasWidth) + 0.5f;

    //         float v =            (localPos.z / canvasHeight) + 0.5f;

    //         canvasPainter.PaintAtUV(            new Vector2(u, v),            new Color32(255,0,0,255),            4f);
    //     }
    // }

        int batchCount = 0;
        for (int i = 0; i < maxParticles; i++)
        {
            if (cpuParticlesArray[i].isLeaked == 2) continue;

            PaintParticle p = cpuParticlesArray[i];
            Vector3 finalWorldPos = p.isLeaked == 1 ? (Vector3)p.position : transform.TransformPoint(p.position);

            if (float.IsNaN(finalWorldPos.x)) continue;

            renderMatrices[batchCount] = Matrix4x4.TRS(finalWorldPos, Quaternion.identity, Vector3.one * particleRadius * 2.0f);
            batchCount++;

            if (batchCount == 1023)
            {
                RenderBatch(batchCount);
                batchCount = 0;
            }
        }
        if (batchCount > 0) RenderBatch(batchCount);
        // إضافة نظام التتبع الزمني الآمن من الكود القديم
        logTimer += Time.deltaTime;
        if (logTimer >= debugLogInterval)
        {
            int leakedCount = 0;
            // يمكننا فحص عينة سريعة لمعرفة حالة الجزيئات
            for (int i = 0; i < maxParticles; i++)
            {
                if (cpuParticlesArray[i].isLeaked == 2) leakedCount++;
            }
            Debug.Log($"[Fluid System] Active Particles: {maxParticles - leakedCount} | Splattered: {leakedCount}");
            logTimer = 0f; // تصفير العداد
        }
    }

    void RenderBatch(int count)
    {
        Graphics.DrawMeshInstanced(
            particleMesh, 0, paintMaterial, renderMatrices, count, 
            null, UnityEngine.Rendering.ShadowCastingMode.On, true, 0, null, 
            UnityEngine.Rendering.LightProbeUsage.BlendProbes, null
        );
    }

    void OnDestroy()
    {
        if (particlesBuffer != null) particlesBuffer.Release();
        if (particleIndicesBuffer != null) particleIndicesBuffer.Release();
        if (cellStartIndicesBuffer != null) cellStartIndicesBuffer.Release();
    }

    // --- إضافة ميزة رسم الفتحة هندسياً في نافذة الـ Scene للمساعدة في تحديد موقعها ---
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red; // تلوين المؤشر باللون الأحمر لتنبيهك بمكان الخروج
        // تحويل الموقع المحلي للفتحة إلى إحداثيات العالم الحقيقي بناءً على موقع الدلو
        Vector3 worldHolePos = transform.TransformPoint(holeLocalPos);
        // رسم الكرة السلكية بالحجم المحدد
        Gizmos.DrawWireSphere(worldHolePos, holeRadiusSize);
    }
}