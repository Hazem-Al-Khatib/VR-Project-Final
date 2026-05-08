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

        public Drop(Vector3 p, Vector3 v, float time, Color32 col, float size)
        {
            pos0 = p;
            vel0 = v;
            t = time;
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

    for (int i = 0; i < drops.Count; i++)
    {
        var drop = drops[i];

        if (DropPhysics.RaycastDropToPlane(
            drop.pos0,
            drop.vel0,
            canvas.position.y,
            out Vector3 hit,
            out float tHit))
        {
            Vector3 local = canvas.InverseTransformPoint(hit);

            Vector2 uv = new Vector2(
                local.x + 0.5f,
                local.z + 0.5f
            );

            if (uv.x >= 0f && uv.x <= 1f && uv.y >= 0f && uv.y <= 1f)
            {
                canvasPainter.PaintAtUV(uv, drop.c, drop.s);
            }


        }
    }
}

    void SpawnDrop()
    {
        Vector3 p = pendulum.holeWorldPos;
        Vector3 v = pendulum.holeWorldVelocity;

        drops.Add(new Drop(p, v, Time.time, dropColor, dropSize));
    }
}
