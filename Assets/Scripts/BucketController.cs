using UnityEngine;

public class BucketController : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [Header("Handle References")]
    public Transform bucketHandle; // اسحبي يد الدلو (Arch) إلى هنا
    
    [Header("Rope Attachment Point")]
    [Tooltip("نقطة ربط الحبل في أعلى منتصف اليد")]
    public Vector3 ropeAttachmentLocalPos;

    public Vector3 GetRopeAttachmentWorldPoint()
    {
        if (bucketHandle != null)
        {
            // إذا كانت اليد child، نحسب أعلى نقطة فيها وتحويلها لإحداثيات العالم
            // يمكنك تعديل الارتفاع (Y) ليناسب قمة القوس تماماً
            Vector3 localTop = new Vector3(0f, 1f, 0f); 
            return bucketHandle.TransformPoint(localTop);
        }
        
        // كخيار احتياطي إذا لم توجد يد، يربط في مركز الدلو العلوي
        return transform.position + Vector3.up * 1f; 
    }
    
    void OnDrawGizmos()
    {
        // رسم نقطة تلميح صغيرة في الـ Editor لرؤية مكان ربط الحبل بصرياً
        Gizmos.color = Color.cyan;
        Gizmos.DrawSphere(GetRopeAttachmentWorldPoint(), 0.05f);
    }
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
