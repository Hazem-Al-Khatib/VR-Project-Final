using UnityEngine;

public class PendulumController : MonoBehaviour
{
    [Header("── Pendulum Core Parameters ──")]
    public Transform pivot; 
    public float length = 15f;
    [Tooltip("الكتلة الحالية للسطل - تقل تدريجياً مع تفريغ الدهان")]
    public float mass = 1f;
    [Range(0f, 5f)] public float damping = 0.05f; // مقاومة الهواء للحركة الاهتزازية
    public float gravity = 9.81f;

    [Header("── Initial State (الزوايا البدئية) ──")]
    [Tooltip("زاوية الميل العمودي الابتدائية بالراديان (ينصح بقيم بين 0.2 و 0.6)")]
    public float theta = 0.4f; 
    [Tooltip("زاوية الدوران الجانبي الابتدائية بالراديان")]
    public float phi = 0.4f;     

    [Header("── Lissajous Adjustment ──")]
    [Tooltip("فرق التردد الطفيف بين المحورين لصنع تأثير الالتفاف والتداخل")]
    [Range(0.8f, 1.2f)] public float frequencyScaleZ = 0.96f; 

    [Header("── Rope Anchor Offset ──")]
    public float handleTopOffset = 0.4f;

    [Header("── Hole Local Position ──")]
    public Vector3 holeLocalPos = new Vector3(0f, -1f, 0f);

    [Header("── دوران السطل حول نفسه (Torsional Pendulum) ──")]
    public bool enableTorsion = true;
    [Tooltip("سرعة البرم المغزلي البدئية حول نفسه عند دالة Start - ارفعها ليدور بقوة في البداية")]
    public float initialTorsionSpin = 15f; 
    [Tooltip("صلابة الحبل ضد الالتواء - القيم الأعلى تعيد السطل لاتجاهه بسرعة أكبر")]
    public float torsionStiffness = 5f;
    [Tooltip("مخمد البرم - ارفعه ليختفي الدوران المغزلي بسرعة بمرور الوقت")]
    public float torsionDamping = 0.5f;
    [Tooltip("عزم القصور الذاتي لبرم السطل")]
    public float torsionalInertia = 0.2f;

    [Header("── Debug Options ──")]
    public bool drawDebugRays = true;

    // المتغيرات المطلوبة للأنظمة الأخرى (مثل PaintEmitter)
    public Vector3 holeWorldPos 
    {
        get { return transform.TransformPoint(holeLocalPos); }
    }
    public Vector3 holeWorldVelocity { get; private set; }

    // متغيرات الفتل الداخلية
    private float torsionAngle = 0f;           
    private float torsionAngularVelocity = 0f;  
    private Vector3 lastHolePosition;

    private float amplitudeX;
    private float amplitudeZ;

    void Start()
    {
        if (pivot == null)
        {
            Debug.LogError("[PendulumController] الرجاء تحديد الـ Pivot في المفتش!", this);
            enabled = false;
            return;
        }

        // تصفير الزاوية البدئية
        torsionAngle = 0f;
        
        // ★ حقن سرعة البرم الابتدائية مباشرة عند تشغيل اللعبة ليبرم السطل حول نفسه فوراً
        torsionAngularVelocity = initialTorsionSpin;

        // حساب السعة الفيزيائية الصحيحة r = L * sin(theta)
        float calculatedRadius = length * Mathf.Sin(theta);
        
        // توزيع السعات بناءً على زاوية phi البدئية
        amplitudeX = calculatedRadius * Mathf.Abs(Mathf.Cos(phi));
        amplitudeZ = calculatedRadius * Mathf.Abs(Mathf.Sin(phi));

        if (amplitudeX < 0.01f) amplitudeX = calculatedRadius * 0.5f;
        if (amplitudeZ < 0.01f) amplitudeZ = calculatedRadius * 0.5f;

        UpdatePendulumPosition(0f);
        lastHolePosition = holeWorldPos;
        holeWorldVelocity = Vector3.zero;
    }

    void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        if (dt <= 0f) return;

        // حساب التخميد الفعلي المتأثر بالكتلة الحالية ومقاومة الهواء
        float effectiveDamping = (mass > 0.01f) ? (damping / mass) : damping;

        // 1. تحديث موضع السطل الاهتزازي (مسار ليساجو)
        UpdatePendulumPosition(effectiveDamping);

        // 2. محاكاة حركة فتل وبرم السطل حول نفسه (Local Y-Axis)
        if (enableTorsion)
        {
            // عزم دوران خارجي بسيط ناتج عن الحركة الاهتزازية ليبقى هناك تفاعل مستمر
            float movementDelta = Mathf.Sin(Time.time * 2f); 
            float externalTorque = movementDelta * 0.1f;

            // معادلة الحركة لنواس الفتل الاهتزازي المتخامد
            float restoringTorque = -torsionStiffness * torsionAngle;
            float dampingTorque = -torsionDamping * torsionAngularVelocity;
            float totalTorque = restoringTorque + dampingTorque + externalTorque;

            float torsionalAlpha = totalTorque / torsionalInertia;

            // تكامل الحركة الفيزيائية
            torsionAngularVelocity += torsionalAlpha * dt;
            torsionAngle += torsionAngularVelocity * dt;
        }
        else
        {
            torsionAngle = 0f;
            torsionAngularVelocity = 0f;
        }

        // 3. تطبيق الدورانات مدمجة
        Vector3 ropeDirection = (transform.position - pivot.position).normalized;
        Quaternion baseRotation = Quaternion.FromToRotation(Vector3.up, -ropeDirection);
        
        // تطبيق البرم الصريح حول المحور العمودي المحلي (Local Y-Axis)
        Quaternion torsionRotation = Quaternion.AngleAxis(torsionAngle * Mathf.Rad2Deg, Vector3.up);

        transform.rotation = baseRotation * torsionRotation;

        // 4. حساب سرعة الثقب
        Vector3 currentHolePos = holeWorldPos;
        holeWorldVelocity = (currentHolePos - lastHolePosition) / dt;
        lastHolePosition = currentHolePos;
    }

    private void UpdatePendulumPosition(float effectiveDamping)
    {
        float baseOmega = Mathf.Sqrt(gravity / length);

        float omegaX = baseOmega;
        float omegaZ = baseOmega * frequencyScaleZ;

        float factor = Mathf.Exp(-effectiveDamping * Time.time);

        float x = amplitudeX * Mathf.Sin(omegaX * Time.time) * factor;
        float z = amplitudeZ * Mathf.Cos(omegaZ * Time.time) * factor;

        float horizontalSq = (x * x) + (z * z);
        float lengthSq = length * length;

        float y;
        if (horizontalSq < lengthSq)
        {
            y = -Mathf.Sqrt(lengthSq - horizontalSq);
        }
        else
        {
            float scale = Mathf.Sqrt(lengthSq / (horizontalSq + 0.001f)) * 0.95f;
            x *= scale;
            z *= scale;
            y = -Mathf.Sqrt(lengthSq - (x * x) - (z * z));
        }

        transform.position = pivot.position + new Vector3(x, y, z);
    }

    public Vector3 GetRopeAttachmentWorldPoint()
    {
        return transform.position + transform.up * handleTopOffset;
    }

    void OnDrawGizmos()
    {
        if (pivot != null && drawDebugRays)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawLine(pivot.position, transform.position);
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(GetRopeAttachmentWorldPoint(), 0.05f);
            Gizmos.color = Color.blue;
            Gizmos.DrawWireSphere(holeWorldPos, 0.05f);
        }
    }
}