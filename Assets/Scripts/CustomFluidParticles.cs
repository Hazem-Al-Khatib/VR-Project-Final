using UnityEngine;
using System.Collections.Generic;

public class CustomFluidParticles : MonoBehaviour
{
    [Header("Fluid Configuration")]
    public int maxParticles = 800;
    public float particleRadius = 0.11f;
    public Mesh particleMesh;
    public Material paintMaterial;
    
    [Header("Bucket Geometry Constraints")]
    public float innerRadius = 0.89f;
    public float bucketFloorY = -1.0f;
    public float bucketTopY = 1f;
    public Vector3 holeLocalPos = new Vector3(0f, -0.45f, 0f);

    [Header("Aerodynamics (Projectile Settings)")]
    [Tooltip("معامل سحب ومقاومة الهواء - زيادة القيمة تزيد من تشتت الرذاذ أفقياً")]
    public float airDragCoefficient = 0.15f;

    private float logTimer = 0f;
    private struct PaintParticle
    {
        public Vector3 position;
        public Vector3 velocity;
        public bool isLeaked;
    }

    private List<PaintParticle> particles = new List<PaintParticle>();
    private Matrix4x4[] renderMatrices;

    // متغيرات لحساب سرعة الدلو اللحظية ديناميكياً في الفراغ
    private Vector3 lastBucketPosition;
    private Vector3 bucketVelocity;

    void Start()
    {
        bucketFloorY += particleRadius; // Ensure particles start above the floor
        renderMatrices = new Matrix4x4[maxParticles];

        // تهيئة الموقع الابتدائي للدلو لحساب السرعة في أول إطار
        lastBucketPosition = transform.position;

        // Calculate maximum fluid height range based on your configuration parameters
        float targetFluidHeightRange = 0.6f; // The vertical thickness of the initial fluid column

        for (int i = 0; i < maxParticles; i++)
        {
            PaintParticle p = new PaintParticle();
            
            // 1. Distribute across circular area radius smoothly
            Vector2 randomCircle = Random.insideUnitCircle * (innerRadius - particleRadius);
            
            // 2. Fixed Float Division: Linearly stack particle positions evenly from 0.0 to 1.0
            float heightFactor = (float)i / (maxParticles - 1); 
            float yPos = bucketFloorY + (heightFactor * targetFluidHeightRange); 

            p.position = new Vector3(randomCircle.x, yPos, randomCircle.y);
            p.velocity = Vector3.zero;
            p.isLeaked = false;
            particles.Add(p);
        }
    }

    void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        Vector3 gravity = new Vector3(0f, -9.81f, 0f);
        float smoothingRadius = particleRadius * 1.5f;
        float staticDensity = 4.0f;
        float viscosity = 12.0f; 

        // 1. حساب سرعة الدلو الحالية في الفراغ ثلاثي الأبعاد بناءً على الإطار السابق
        if (dt > 0f)
        {
            bucketVelocity = (transform.position - lastBucketPosition) / dt;
            lastBucketPosition = transform.position;
        }

        // 2. تحديث جسيمات السائل بالكامل
        for (int i = 0; i < particles.Count; i++)
        {
            PaintParticle p = particles[i];

            if (!p.isLeaked)
            {
                p.velocity += transform.InverseTransformDirection(gravity) * dt;

                Vector3 pressureForce = Vector3.zero;
                float currentDensity = 0;
                int step = (particles.Count > 1000) ? 4 : 1;

                for (int j = 0; j < particles.Count; j += step)
                {
                    float dist = Vector3.Distance(p.position, particles[j].position);
                    if (dist < smoothingRadius)
                        currentDensity += 1.0f - (dist / smoothingRadius);
                }

                float pressure = (currentDensity - staticDensity) * 15f;

                for (int j = 0; j < particles.Count; j += step)
                {
                    if (i == j) continue;
                    Vector3 dir = p.position - particles[j].position;
                    float dist = dir.magnitude;

                    if (dist < smoothingRadius && dist > 0.001f)
                    {
                        float weight = 1.0f - (dist / smoothingRadius);
                        pressureForce += dir.normalized * pressure * weight;
                        pressureForce -= (p.velocity - particles[j].velocity) * viscosity * weight;
                    }
                }

                p.velocity += pressureForce * dt;
                p.position += p.velocity * dt;

                float distFromCenter = new Vector2(p.position.x, p.position.z).magnitude;
                if (distFromCenter > (innerRadius - particleRadius))
                {
                    float angle = Mathf.Atan2(p.position.z, p.position.x);
                    p.position.x = Mathf.Cos(angle) * (innerRadius - particleRadius);
                    p.position.z = Mathf.Sin(angle) * (innerRadius - particleRadius);
                    p.velocity.x *= -0.1f;
                    p.velocity.z *= -0.1f;
                }

                if (p.position.y < bucketFloorY + particleRadius)
                {
                    p.position.y = bucketFloorY + particleRadius;
                    p.velocity.y *= -0.05f;
                    p.velocity *= 0.95f; 
                }

                // لحظة خروج الجسيم من فتحة الدلو وتحوله إلى مقذوف حقيقي
                if (Vector3.Distance(p.position, holeLocalPos) < 0.4f)
                {
                    // أ: تحويل موقع الجسيم من الإحداثيات المحلية للدلو إلى إحداثيات العالم الحقيقي (3D World Space)
                    p.position = transform.TransformPoint(p.position);

                    // ب: تطبيق القصور الذاتي (Inertia) -> الجسيم يرث سرعة الدلو اللحظية الكاملة 
                    // مع إضافة سرعة تدفق عمودية خفيفة لأسفل منبعثة من ضغط الفتحة
                    p.velocity = bucketVelocity + transform.TransformDirection(Vector3.down * 2f);
                    
                    p.isLeaked = true;
                }
            }
            else
            {
                // ---- قسم المقذوف الديناميكي الهوائي (في الهواء الحر) ----
                
                // حساب قوة السحب ومقاومة الهواء (Air Drag Force = -v * c)
                // هذه القوة تعمل دائماً عكس اتجاه حركة الجسيم لتبطئ حركته الأفقية وتشتت الرذاذ
                Vector3 airDragForce = -p.velocity * airDragCoefficient;

                // تحديث سرعة المقذوف بناءً على مركبتي الجاذبية لأسفل ومقاومة الهواء
                p.velocity += (gravity + airDragForce) * dt;
                p.position += p.velocity * dt;

                // شرط الارتطام باللوحة عند المستوى الصفر
                if (p.position.y < 0f)
                {
                    // هنا مستقبلاً يتم إرسال إحداثيات الاصطدام (p.position) إلى كود التلوين والبكسلات
                    particles.RemoveAt(i);
                    i--;
                    continue;
                }
            }
            particles[i] = p;
        }
        Debug.Log($"[Fluid Simulation] Active Particle Count: {particles.Count}");
    }

    void LateUpdate()
    {
        for (int i = 0; i < particles.Count; i++)
        {
            PaintParticle p = particles[i];
            Vector3 worldPos = p.isLeaked ? p.position : transform.TransformPoint(p.position);
            renderMatrices[i] = Matrix4x4.TRS(worldPos, Quaternion.identity, Vector3.one * particleRadius);
        }

        // تم تنظيف الاستدعاء المكرر لـ Graphics.DrawMeshInstanced للحفاظ على الأداء (FPS)
        if (particles.Count > 0)
        {
            Graphics.DrawMeshInstanced(particleMesh, 0, paintMaterial, renderMatrices, particles.Count);
        }
    }
}