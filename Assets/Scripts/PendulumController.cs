using UnityEngine;

public class PendulumController : MonoBehaviour
{
    [Header("Pendulum Parameters")]
    public Transform pivot;
    public float length = 2f;
    public float mass = 1f;
    public float damping = 0.1f;
    public float gravity = 9.81f;

    [Header("Initial State radians")]
    public float theta = 0.5f;
    public float phi = 0f;
    private float omegaTheta = 0f;
    private float omegaPhi = 0f;

    [Header("Hole Local Position")]
    public Vector3 holeLocalPos = new Vector3(0f, -3.5f, 0.3f);

    [Header("Debug Options")]
    public bool drawDebugRays = true;
    public bool logOnSuddenMove = true;
    public float suddenMoveThreshold = 2.0f;

    [HideInInspector] public Vector3 holeWorldPos;
    [HideInInspector] public Vector3 holeWorldVelocity;

    // داخلي
    private Vector3 prevHoleWorldPos;
    private Vector3 prevHoleWorldVelocity;
    private float velocitySmoothing = 0.5f;

    void Start()
    {
        if (pivot == null && transform.parent != null) pivot = transform.parent;
        UpdateTransformFromAngles();
        prevHoleWorldPos = GetHoleWorldPos();
        prevHoleWorldVelocity = Vector3.zero;
    }

    void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        if (dt <= 0f) return;

        float alphaTheta = -(damping / mass) * omegaTheta - (gravity / length) * Mathf.Sin(theta);
        float alphaPhi = -(damping / mass) * omegaPhi;

        omegaTheta += alphaTheta * dt;
        theta += omegaTheta * dt;

        omegaPhi += alphaPhi * dt;
        phi += omegaPhi * dt;

        UpdateTransformFromAngles();

        holeWorldPos = GetHoleWorldPos();

        Vector3 rawVel = (holeWorldPos - prevHoleWorldPos) / dt;

        holeWorldVelocity = Vector3.Lerp(rawVel, prevHoleWorldVelocity, velocitySmoothing);

        if (logOnSuddenMove)
        {
            float dv = (holeWorldVelocity - prevHoleWorldVelocity).magnitude;
            if (dv / dt > suddenMoveThreshold)
            {
                Debug.Log($"[Pendulum] Sudden accel detected dv/dt={dv/dt:F2} m/s^2 pos={holeWorldPos} vel={holeWorldVelocity}");
            }
        }

        prevHoleWorldPos = holeWorldPos;
        prevHoleWorldVelocity = holeWorldVelocity;
    }

    void UpdateTransformFromAngles()
    {
        Vector3 pivotPos = (pivot != null) ? pivot.position : Vector3.zero;
        float sinTheta = Mathf.Sin(theta);
        float cosTheta = Mathf.Cos(theta);
        float cosPhi = Mathf.Cos(phi);
        float sinPhi = Mathf.Sin(phi);

        Vector3 localPos = new Vector3(
            length * sinTheta * cosPhi,
            -length * cosTheta,
            length * sinTheta * sinPhi
        );

        transform.position = pivotPos + localPos;

        Vector3 dir = (pivotPos - transform.position);
        if (dir.sqrMagnitude > 1e-6f)
        {
            Vector3 desiredUp = -dir.normalized;
            Vector3 arbitrary = Vector3.right;
            if (Mathf.Abs(Vector3.Dot(arbitrary, desiredUp)) > 0.99f) arbitrary = Vector3.forward;
            Vector3 desiredForward = Vector3.Cross(arbitrary, desiredUp).normalized;
            transform.rotation = Quaternion.LookRotation(desiredForward, desiredUp);
        }
    }

    Vector3 GetHoleWorldPos()
    {
        return transform.TransformPoint(holeLocalPos);
    }

    void OnDrawGizmos()
    {
        if (!drawDebugRays) return;
        Gizmos.color = Color.green;
        Gizmos.DrawLine(transform.position, (pivot != null) ? pivot.position : Vector3.zero);
        Gizmos.color = Color.red;
        Gizmos.DrawRay(GetHoleWorldPos(), holeWorldVelocity);
        Gizmos.color = Color.yellow;
        Gizmos.DrawSphere(GetHoleWorldPos(), 0.1f);
    }
}
