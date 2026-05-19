using UnityEngine;

public static class DropPhysics
{
    public static bool RaycastDropToPlane(
        Vector3 pos0,
        Vector3 vel0,
        float planeY,
        out Vector3 hitPoint,
        out float hitTime)
    {
        hitPoint = Vector3.zero;
        hitTime = 0f;
        float g = 9.81f;

        float a = -0.5f * g;
        float b = vel0.y;
        float c = pos0.y - planeY;

        float discriminant = b * b - 4f * a * c;
        if (discriminant < 0f)
            return false;

        float sqrtD = Mathf.Sqrt(discriminant);

        float t1 = (-b - sqrtD) / (2f * a);
        float t2 = (-b + sqrtD) / (2f * a);

        float t = Mathf.Min(t1, t2);
        if (t < 0f)
            t = Mathf.Max(t1, t2);

        if (t < 0f)
            return false;

        hitTime = t;

        hitPoint = pos0 + vel0 * t;
        hitPoint.y = planeY;

        return true;
    }
}
