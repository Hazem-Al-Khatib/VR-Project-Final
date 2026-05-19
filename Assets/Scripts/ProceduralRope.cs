using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class ProceduralRope : MonoBehaviour
{
    [Header("Rope Connections")]
    public Transform ropeAnchorPoint;       // النقطة الثابتة في الأعلى (السماء/البكرة)
    public BucketController targetBucket;   // اسحبي الدلو الذي يحتوي على السكربت الأول هنا

    [Header("Rope Visuals")]
    public float ropeWidth = 0.03f;
    
    private LineRenderer lineRenderer;

    void Start()
    {
        lineRenderer = GetComponent<LineRenderer>();
        
        // إعداد شكل الحبل برمجياً
        lineRenderer.startWidth = ropeWidth;
        lineRenderer.endWidth = ropeWidth;
        lineRenderer.positionCount = 2; // الحبل يتكون من نقطتين (بداية ونهاية)
        
        // تأكدي من إعطاء الـ Line Renderer ماتيريال بسيط (مثل لون أسود أو بني) من الـ Inspector
    }

    void LateUpdate()
    {
        if (ropeAnchorPoint == null || targetBucket == null) return;

        // النقطة 0: هي نقطة التثبيت العلوية
        lineRenderer.SetPosition(0, ropeAnchorPoint.position);

        // النقطة 1: نسأل الدلو برمجياً عن موقع يد الدلو الحالي ونربط بها
        Vector3 attachmentPoint = targetBucket.GetRopeAttachmentWorldPoint();
        lineRenderer.SetPosition(1, attachmentPoint);
    }
}