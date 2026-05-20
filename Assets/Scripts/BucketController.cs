using UnityEngine;

public class BucketController : MonoBehaviour
{
    [Header("Connected Systems")]
    [Tooltip("اسحبي كائن الحبل المطور (ProceduralRope) إلى هنا")]
    public ProceduralRope connectedRope;
    [Tooltip("اسحبي كائن السائل الذري (CustomFluidParticles) إلى هنا")]
    public CustomFluidParticles fluidSystem;
    [Tooltip("اسحبي كائن اليد (Arch) إلى هنا")]
    public Transform bucketHandle; 

    [Header("Bucket Physical Properties (Inertia & Wobble)")]
    public float bucketMass = 1.5f;       
    public float angularDamping = 0.05f;  // لتخميد اهتزاز الدلو تدريجياً

    // متغيرات عامة تقرأها جزيئات السائل فوراً للحركة كمقذوف
    [HideInInspector] public Vector3 holeWorldPos;
    [HideInInspector] public Vector3 holeWorldVelocity;

    private Vector3 lastPosition;
    private Vector3 angularVelocity;
    private Vector3 currentRotation;

    void Start()
    {
        lastPosition = transform.position;
        currentRotation = transform.localEulerAngles;

        if (fluidSystem == null) fluidSystem = GetComponent<CustomFluidParticles>();
    }

    void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        if (dt <= 0f) return;

        // 1. التبعية للحبل: الدلو يلحق العقدة الأخيرة للحبل الحر تماماً
        if (connectedRope != null)
        {
            // لجعل الدلو ثابتاً، نجعله يتبع موقع الحبل مباشرة مع إزاحة طفيفة لأسفل
            Vector3 ropeEndPos = connectedRope.targetBucket != null ? connectedRope.GetLastSegmentDirection() : Vector3.down;
            
            // حساب السرعة الخطية اللحظية للدلو الناتجة عن سحب الحبل له
            holeWorldVelocity = (transform.position - lastPosition) / dt;
            lastPosition = transform.position;
        }

        // 2. محاكاة الاهتزاز والترنح يدوياً (Wobbling) بفعل القصور الذاتي
        Vector3 gravity = new Vector3(0f, -9.81f, 0f);
        Vector3 effectiveAcceleration = (holeWorldVelocity / dt) - gravity;
        Vector3 localAcceleration = transform.InverseTransformDirection(effectiveAcceleration);

        // حساب قوى العزم الجانبية المسببة لاهتزاز قاعدة الدلو
        float torqueX = -localAcceleration.z * bucketMass;
        float torqueZ = localAcceleration.x * bucketMass;

        angularVelocity.x += torqueX * dt;
        angularVelocity.z += torqueZ * dt;
        angularVelocity *= (1f - angularDamping); // تخميد الاهتزاز

        // ---- قفل زوايا الدوران (Clamp) لمنع التشقلب النهائي ----
        // نجبر زوايا الاهتزاز الجانبي على ألا تتجاوز 35 درجة يميناً أو يساراً مهما كانت الحركة عنيفة
        currentRotation.x = Mathf.Clamp(currentRotation.x + angularVelocity.x * dt, -35f, 35f);
        currentRotation.z = Mathf.Clamp(currentRotation.z + angularVelocity.z * dt, -35f, 35f);
        currentRotation.y = 0f; // تثبيت الدلو تماماً ومنعه من الدوران المغزلي حول نفسه

        // تطبيق الدوران المقيد بأمان
        transform.localRotation = Quaternion.Euler(currentRotation);
        
        // 3. تحديث موقع الفتحة العالمي ليعرفه كود السائل
        if (fluidSystem != null)
        {
            holeWorldPos = transform.TransformPoint(fluidSystem.holeLocalPos);
        }
    }

    public Vector3 GetRopeAttachmentWorldPoint()
    {
        if (bucketHandle != null)
        {
            return bucketHandle.TransformPoint(new Vector3(0f, 1f, 0f));
        }
        return transform.position + Vector3.up * 0.5f; 
    }
}