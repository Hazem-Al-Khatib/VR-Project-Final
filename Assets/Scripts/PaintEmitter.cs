using System.Collections.Generic;
using UnityEngine;

public class PaintEmitter : MonoBehaviour
{
    public PendulumController pendulum;
    public float flowRate = 10f; 
    public Color32 dropColor = new Color32(200, 30, 30, 255);
    public float dropSize = 4f;
    public Transform canvas;
    public CanvasPainter canvasPainter;

    public struct Drop
    {
        public Vector3 pos0;
        public Vector3 vel0;
        public float t;
        public Color32 c;
        public float s;

        public Drop(Vector3 p, Vector3 v, Color32 col, float size)
        {
            pos0 = p;
            vel0 = v;
            t = 0f;
            c = col;
            s = size;
        }
    }

    private List<Drop> drops = new List<Drop>();
    private float acc = 0f;

   void Update()
{
    if (pendulum == null)
        pendulum = GetComponent<PendulumController>();

    acc += flowRate * Time.deltaTime;

    while (acc >= 1f)
    {
        SpawnDrop();
        acc -= 1f;
    }

    // الحصول على حجم اللوحة من الـ Transform
    Vector3 canvasScale = canvas.localScale;

    for (int i = drops.Count - 1; i >= 0; i--)
    {
        var drop = drops[i];
        drop.t += Time.deltaTime; 

        Vector3 currentPos = drop.pos0 + drop.vel0 * drop.t;
        currentPos.y += 0.5f * -9.81f * Mathf.Pow(drop.t, 2);

        if (currentPos.y <= canvas.position.y)
        {
            Vector3 local = canvas.InverseTransformPoint(currentPos);

            // تعديل المعادلة هنا لتأخذ الـ Scale بعين الاعتبار
            // نقسم على 10 لأن الـ Plane الافتراضي طول ضلعه 10 وحدات
            float uvX = (local.x / (10f * canvasScale.x)) + 0.5f;
            float uvZ = (local.z / (10f * canvasScale.z)) + 0.5f;
            
            Vector2 uv = new Vector2(uvX, uvZ);

            if (uv.x >= 0f && uv.x <= 1f && uv.y >= 0f && uv.y <= 1f)
            {
                canvasPainter.PaintAtUV(uv, drop.c, drop.s);
            }

            drops.RemoveAt(i); 
        }
        else
        {
            drops[i] = drop;
            if (pendulum.drawDebugRays)
                Debug.DrawRay(currentPos, Vector3.down * 0.1f, Color.red); 
        }
    }
}
    void SpawnDrop()
    {
        // استخدام القيم المستخرجة من نظام المحاكاة (البندول)
        drops.Add(new Drop(pendulum.holeWorldPos, pendulum.holeWorldVelocity, dropColor, dropSize));
    }

   void OnDrawGizmos()
{
    if (drops == null) return;
    Gizmos.color = dropColor;
    
    foreach (var drop in drops)
    {
        // 1. حساب الموقع الحالي للذرة في الهواء
        Vector3 currentPos = drop.pos0 + drop.vel0 * drop.t;
        currentPos.y += 0.5f * -9.81f * Mathf.Pow(drop.t, 2);
        
        Gizmos.DrawSphere(currentPos, 0.05f);

        // 2. حساب الزمن المقدر للارتطام باللوحة (عندما y = ارتفاع اللوحة)
        // y_final = y0 + vy*t + 0.5*g*t^2
        // لنفترض أن ارتفاع اللوحة هو canvas.position.y
        float h = drop.pos0.y - canvas.position.y;
        float vy = drop.vel0.y;
        float g = 9.81f;
        
        // حل المعادلة التربيعية لجلب زمن السقوط t_fall
        float discriminant = (vy * vy) + (2 * g * h);
        if (discriminant > 0)
        {
            float t_fall = (vy + Mathf.Sqrt(discriminant)) / g;
            
            // حساب الموقع المتوقع للارتطام
            float impactX = drop.pos0.x + drop.vel0.x * t_fall;
            float impactZ = drop.pos0.z + drop.vel0.z * t_fall;
            Vector3 impactPos = new Vector3(impactX, canvas.position.y, impactZ);

            // رسم خط يوضح أين ستسقط هذه الذرة (يظهر في Scene فقط)
            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(currentPos, impactPos);
        }
    }
}
}// using System.Collections.Generic;
// using UnityEngine;

// public class PaintEmitter : MonoBehaviour
// {
//     public PendulumController pendulum;
//     public float flowRate = 10f; 
//     public Color32 dropColor = new Color32(200, 30, 30, 255);
//     public float dropSize = 4f;
//     public Transform canvas;
//     public CanvasPainter canvasPainter;


//     public struct Drop
//     {
//         public Vector3 pos0;
//         public Vector3 vel0;
//         public float t;
//         public Color32 c;
//         public float s;

//         public Drop(Vector3 p, Vector3 v, float time, Color32 col, float size)
//         {
//             pos0 = p;
//             vel0 = v;
//             t = time;
//             c = col;
//             s = size;
//         }
//     }

//     private List<Drop> drops = new List<Drop>();
//     private float acc = 0f;

//     void Update()
// {
//     if (pendulum == null)
//         pendulum = GetComponent<PendulumController>();

//     acc += flowRate * Time.deltaTime;

//     while (acc >= 1f)
//     {
//         SpawnDrop();
//         acc -= 1f;
//     }

//     for (int i = 0; i < drops.Count; i++)
//     {
//         var drop = drops[i];

//         if (DropPhysics.RaycastDropToPlane(
//             drop.pos0,
//             drop.vel0,
//             canvas.position.y,
//             out Vector3 hit,
//             out float tHit))
//         {
//             Vector3 local = canvas.InverseTransformPoint(hit);

//             Vector2 uv = new Vector2(
//                 local.x + 0.5f,
//                 local.z + 0.5f
//             );

//             if (uv.x >= 0f && uv.x <= 1f && uv.y >= 0f && uv.y <= 1f)
//             {
//                 canvasPainter.PaintAtUV(uv, drop.c, drop.s);
//             }


//         }
//     }
// }

//     void SpawnDrop()
//     {
//         Vector3 p = pendulum.holeWorldPos;
//         Vector3 v = pendulum.holeWorldVelocity;

//         drops.Add(new Drop(p, v, Time.time, dropColor, dropSize));
//     }
// }
