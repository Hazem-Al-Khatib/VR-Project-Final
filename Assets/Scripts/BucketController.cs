using UnityEngine;

public class BucketController : MonoBehaviour
{
    [Header("Connected Systems")]
    public ProceduralRope    connectedRope;
    public CustomFluidParticles fluidSystem;
    public Transform         bucketHandle; // Child Transform لمسكة الدلو

    [Header("Custom Physics — Inertia & Wobble")]
    public float bucketMass    = 1.5f;
    public float angularDamping = 0.05f;

    [Header("Wobble Limits (degrees)")]
    public float maxTiltX = 35f;
    public float maxTiltZ = 35f;

    [Header("Rope Connection Offset")]
    [Tooltip("المسافة العمودية من مركز الدلو إلى نقطة ربط الحبل")]
    public float handleTopOffset = 0.4f;

    // ── Public للـ Rope وأنظمة أخرى ──
    [HideInInspector] public Vector3 holeWorldPos;
    [HideInInspector] public Vector3 holeWorldVelocity;

    // ── Private state ──
    private Vector3 lastPosition;
    private Vector3 angularVelocity;
    private Vector3 currentEuler;
    private bool    isInitialized = false;

    private PendulumController pendulum; // مرجع للبندول لمنع التضارب

    // ───────────────────────────────────────────
    void Start()
    {
        // محاولة جلب سكربت البندول إذا كان على نفس الكائن
        pendulum = GetComponent<PendulumController>();

        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            Debug.Log("[BucketController] حذف Rigidbody - سيعمل الفيزياء يدوياً.");
            Destroy(rb);
        }

        lastPosition  = transform.position;
        // نأخذ الزوايا المحلية الابتدائية
        currentEuler  = transform.localEulerAngles;
        angularVelocity = Vector3.zero;

        currentEuler.x = NormalizeAngle(currentEuler.x);
        currentEuler.z = NormalizeAngle(currentEuler.z);
        currentEuler.y = 0f;

        if (fluidSystem == null)
            fluidSystem = GetComponent<CustomFluidParticles>();

        if (connectedRope == null)
            Debug.LogWarning("[BucketController] connectedRope غير مربوط - الحبل لن يتحكم بالدلو.", this);

        isInitialized = true;
    }

    // ───────────────────────────────────────────
    void FixedUpdate()
    {
        if (!isInitialized) return;

        float dt = Time.fixedDeltaTime;
        if (dt <= 0f) return;

        // ── 1. حساب السرعة الخطية ──
        holeWorldVelocity = (transform.position - lastPosition) / dt;
        lastPosition      = transform.position;

        // ── 2. حساب قوى القصور الذاتي (Inertia) ──
        Vector3 gravity              = new Vector3(0f, -9.81f, 0f);
        Vector3 effectiveAcceleration = (holeWorldVelocity / dt) - gravity;

        if (!IsVectorValid(effectiveAcceleration))
            effectiveAcceleration = -gravity;

        Vector3 localAccel = transform.InverseTransformDirection(effectiveAcceleration);

        float torqueX = -localAccel.z * bucketMass;
        float torqueZ =  localAccel.x * bucketMass;

        torqueX = Mathf.Clamp(torqueX, -50f, 50f);
        torqueZ = Mathf.Clamp(torqueZ, -50f, 50f);

        angularVelocity.x += torqueX * dt;
        angularVelocity.z += torqueZ * dt;
        angularVelocity   *= (1f - angularDamping);

        // ── 3. تطبيق الدوران الذاتي مع حدود ──
        currentEuler.x = Mathf.Clamp(currentEuler.x + angularVelocity.x * dt, -maxTiltX, maxTiltX);
        currentEuler.z = Mathf.Clamp(currentEuler.z + angularVelocity.z * dt, -maxTiltZ, maxTiltZ);
        currentEuler.y = 0f;

        // ★ تصحيح التضارب: إذا كان هناك بندول، نضرب دوران البندول بدوران الاهتزاز ليعملان معاً ولا يلغيا بعضهما
        if (pendulum != null)
        {
            // الحفاظ على دوران البندول الأساسي وإضافة تأثير الـ Wobble فوقه بسلاسة
            transform.localRotation = transform.localRotation * Quaternion.Euler(angularVelocity * dt);
        }
        else
        {
            transform.localRotation = Quaternion.Euler(currentEuler);
        }

       // ── 4. تحديث موضع الثقب لنظام السوائل ──
        if (fluidSystem != null)
            holeWorldPos = transform.TransformPoint(fluidSystem.holeLocalPosition);
    }

    // ───────────────────────────────────────────
    /// <summary>
    /// ★ تُعيد نقطة ربط الحبل في الفضاء العالمي متزامنة تماماً مع حسابات البندول المعدلة.
    /// </summary>
    public Vector3 GetRopeAttachmentWorldPoint()
    {
        // استخدام الـ World position مباشرة مضافاً إليه الإزاحة لأعلى الفضاء العالمي لضمان التطابق التام مع الخط الأخضر
        return transform.position + Vector3.up * handleTopOffset;
    }

    // ───────────────────────────────────────────
    private float NormalizeAngle(float angle)
    {
        while (angle >  180f) angle -= 360f;
        while (angle < -180f) angle += 360f;
        return angle;
    }

    private bool IsVectorValid(Vector3 v)
    {
        return !float.IsNaN(v.x)      && !float.IsNaN(v.y)      && !float.IsNaN(v.z)
            && !float.IsInfinity(v.x) && !float.IsInfinity(v.y) && !float.IsInfinity(v.z);
    }

    void OnDrawGizmosSelected()
    {
        Vector3 attachPoint = GetRopeAttachmentWorldPoint();
        Gizmos.color = Color.cyan;
        Gizmos.DrawSphere(attachPoint, 0.04f);
        Gizmos.DrawLine(transform.position, attachPoint);

        Gizmos.color = Color.green;
        Gizmos.DrawRay(transform.position, transform.up * 0.3f);
    }
}