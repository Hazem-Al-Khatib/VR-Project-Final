using UnityEngine;
using System.Collections.Generic;

[RequireComponent(typeof(LineRenderer))]
public class ProceduralRope : MonoBehaviour
{
    [Header("Rope Connections")]
    public Transform ropeAnchorPoint;       // النقطة الثابتة في الأعلى (السماء/البكرة)
    public BucketController targetBucket;   // الدلو الذي يحتوي على السكربت الخاص به

    [Header("Rope Visuals")]
    public float ropeWidth = 0.03f;

    [Header("Mass-Spring Physics Parameters")]
    [Tooltip("عدد العقد المكونة للحبل - زيادة العدد تزيد من مرونة وانحناء الحبل")]
    public int segmentsCount = 10;
    [Tooltip("الطول الإجمالي المستهدف للحبل")]
    public float totalRopeLength = 3.0f;
    [Tooltip("معامل التخميد لمنع الحبل من الاهتزاز اللانهائي المزعج")]
    public float damping = 0.05f;
    [Tooltip("معامل مقاومة الهواء للحبل أثناء حركته السريعة")]
    public float airResistance = 0.1f;

    // بنية تمثل كل عقدة (جزيء) في الحبل
    private struct RopeNode
    {
        public Vector3 position;
        public Vector3 previousPosition;
        public Vector3 velocity;
    }

    private List<RopeNode> ropeNodes = new List<RopeNode>();
    private LineRenderer lineRenderer;
    private float targetSegmentLength;

    void Start()
    {
        lineRenderer = GetComponent<LineRenderer>();
        lineRenderer.startWidth = ropeWidth;
        lineRenderer.endWidth = ropeWidth;
        
        // حساب الطول المسموح به بين كل عقدة وعقدة متتالية
        targetSegmentLength = totalRopeLength / (segmentsCount - 1);

        // تهيئة مواقع العقد الابتدائية بشكل عمودي ممتد لأسفل السقف
        Vector3 anchorPos = ropeAnchorPoint != null ? ropeAnchorPoint.position : transform.position;
        for (int i = 0; i < segmentsCount; i++)
        {
            RopeNode node = new RopeNode();
            node.position = anchorPos + Vector3.down * (i * targetSegmentLength);
            node.previousPosition = node.position;
            node.velocity = Vector3.zero;
            ropeNodes.Add(node);
        }

        // تحديث عدد نقاط الرسم في الـ Line Renderer
        lineRenderer.positionCount = segmentsCount;
    }

    void FixedUpdate()
    {
        if (ropeAnchorPoint == null || targetBucket == null) return;

        float dt = Time.fixedDeltaTime;
        Vector3 gravityForce = new Vector3(0f, -9.81f, 0f);

        // ---- الخطوة 1: تطبيق القوى الفيزيائية المستقلة على العقد (Integration) ----
        // نترك العقدة الأولى (الثابتة بالسقف) والعقدة الأخيرة (المرتبطة بالدلو) لنعالجهما بشكل خاص
        for (int i = 1; i < segmentsCount - 1; i++)
        {
            RopeNode node = ropeNodes[i];

            // حساب قوة سحب الهواء (عكس اتجاه السرعة الحالي للعقدة)
            Vector3 dragForce = -node.velocity * airResistance;
            Vector3 totalAcceleration = gravityForce + dragForce;

            // تحديث السرعة والموقع بطريقة خطوة بخطوة (Euler Integration)
            node.velocity += totalAcceleration * dt;
            node.velocity *= (1f - damping); // تطبيق التخميد لضمان الاستقرار الحركي
            node.position += node.velocity * dt;

            ropeNodes[i] = node;
        }

        // ---- الخطوة 2: تطبيق قيود المسافة (Distance Constraints) لضمان عدم تمدد الحبل ----
        // نقوم بعمل حلقة تصحيحية (Relaxation Loops) لضمان استقرار المسافات برمجياً يدوياً بدون استخدام RigidBody
        int constraintIterations = 5; 
        for (int iteration = 0; iteration < constraintIterations; iteration++)
        {
            // أ: تثبيت العقدة الصفرية بموقع السقف تماماً
            RopeNode rootNode = ropeNodes[0];
            rootNode.position = ropeAnchorPoint.position;
            ropeNodes[0] = rootNode;

            // ب: تثبيت العقدة الأخيرة بموقع نقطة تعليق يد الدلو الحالية
            RopeNode leafNode = ropeNodes[segmentsCount - 1];
            leafNode.position = targetBucket.GetRopeAttachmentWorldPoint();
            ropeNodes[segmentsCount - 1] = leafNode;

            // ج: تصحيح المسافات بين العقد المتتالية يدوياً (Distance Enforcement)
            for (int i = 0; i < segmentsCount - 1; i++)
            {
                RopeNode nodeA = ropeNodes[i];
                RopeNode nodeB = ropeNodes[i + 1];

                Vector3 delta = nodeB.position - nodeA.position;
                float currentDist = delta.magnitude;
                
                if (currentDist > 0.001f)
                {
                    float difference = targetSegmentLength - currentDist;
                    // نسبة التصحيح التي يجب أن تتحركها كل عقدة لتقترب من الطول المثالي
                    float percent = (difference / currentDist) * 0.5f;
                    Vector3 offset = delta * percent;

                    // إذا كانت العقدة هي الأولى بالسقف، فلا تتحرك، وتتحرك العقدة التالية بكامل المسافة
                    if (i == 0)
                    {
                        nodeB.position += offset * 2f;
                    }
                    // إذا كانت العقدة الأخيرة بالدلو، فلا تتحرك هنا (لأن موقعها يحدده الدلو حالياً)، وتتحرك السابقة لها
                    else if (i + 1 == segmentsCount - 1)
                    {
                        nodeA.position -= offset * 2f;
                    }
                    // العقد المتوسطة في الهواء تتقاسم حركة التصحيح بالتساوي لتعطي انحناءً انسيابياً
                    else
                    {
                        nodeA.position -= offset;
                        nodeB.position += offset;
                    }
                }

                ropeNodes[i] = nodeA;
                ropeNodes[i + 1] = nodeB;
            }
        }

        // ---- الخطوة 3: إعادة حساب السرعات اللحظية للعقد لتستخدم في الإطار القادم ----
        for (int i = 0; i < segmentsCount; i++)
        {
            RopeNode node = ropeNodes[i];
            node.velocity = (node.position - node.previousPosition) / dt;
            node.previousPosition = node.position;
            ropeNodes[i] = node;
        }
    }

    void LateUpdate()
    {
        // تحديث الـ Line Renderer بمواقع العقد الفيزيائية الجديدة لرسم الحبل المنحني بشكل فوري
        for (int i = 0; i < segmentsCount; i++)
        {
            lineRenderer.SetPosition(i, ropeNodes[i].position);
        }
    }

    /// <summary>
    /// ميزة عامة لتمكين كود الدلو من معرفة اتجاه سحب الحبل اللحظي عند العقدة الأخيرة
    /// </summary>
    public Vector3 GetLastSegmentDirection()
    {
        if (ropeNodes.Count < 2) return Vector3.down;
        return (ropeNodes[segmentsCount - 1].position - ropeNodes[segmentsCount - 2].position).normalized;
    }
}