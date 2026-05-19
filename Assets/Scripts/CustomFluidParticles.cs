using UnityEngine;
using System.Collections.Generic;

public class CustomFluidParticles : MonoBehaviour
{
    [Header("Fluid Configuration")]
    public int maxParticles = 800;
    public float particleRadius = 0.11f;
    public Mesh particleMesh;
    public Material paintMaterial;
    
    [Header("Bucket Geometry Constraints")]
    public float innerRadius = 0.89f;
    public float bucketFloorY = -1.0f;
    public float bucketTopY = 1f;
    public Vector3 holeLocalPos = new Vector3(0f, -0.45f, 0f);

    private float logTimer = 0f;
    private struct PaintParticle
    {
        public Vector3 position;
        public Vector3 velocity;
        public bool isLeaked;
    }

    private List<PaintParticle> particles = new List<PaintParticle>();
    private Matrix4x4[] renderMatrices;

    void Start()
    {
    bucketFloorY += particleRadius; // Ensure particles start above the floor
    renderMatrices = new Matrix4x4[maxParticles];

    // Calculate maximum fluid height range based on your configuration parameters
    float targetFluidHeightRange = 0.6f; // The vertical thickness of the initial fluid column

    for (int i = 0; i < maxParticles; i++)
    {
        PaintParticle p = new PaintParticle();
        
        // 1. Distribute across circular area radius smoothly
        Vector2 randomCircle = Random.insideUnitCircle * (innerRadius - particleRadius);
        
        // 2. Fixed Float Division: Linearly stack particle positions evenly from 0.0 to 1.0
        float heightFactor = (float)i / (maxParticles - 1); 
        float yPos = bucketFloorY + (heightFactor * targetFluidHeightRange); 

        p.position = new Vector3(randomCircle.x, yPos, randomCircle.y);
        p.velocity = Vector3.zero;
        p.isLeaked = false;
        particles.Add(p);
    }
}


    void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        Vector3 gravity = new Vector3(0f, -9.81f, 0f);
        float smoothingRadius = particleRadius * 1.5f;
        float staticDensity = 4.0f;
        float viscosity = 12.0f; 

        for (int i = 0; i < particles.Count; i++)
        {
            PaintParticle p = particles[i];

            if (!p.isLeaked)
            {
                p.velocity += transform.InverseTransformDirection(gravity) * dt;

                Vector3 pressureForce = Vector3.zero;
                float currentDensity = 0;
                int step = (particles.Count > 1000) ? 4 : 1;

                for (int j = 0; j < particles.Count; j += step)
                {
                    float dist = Vector3.Distance(p.position, particles[j].position);
                    if (dist < smoothingRadius)
                        currentDensity += 1.0f - (dist / smoothingRadius);
                }

                float pressure = (currentDensity - staticDensity) * 15f;

                for (int j = 0; j < particles.Count; j += step)
                {
                    if (i == j) continue;
                    Vector3 dir = p.position - particles[j].position;
                    float dist = dir.magnitude;

                    if (dist < smoothingRadius && dist > 0.001f)
                    {
                        float weight = 1.0f - (dist / smoothingRadius);
                        pressureForce += dir.normalized * pressure * weight;
                        pressureForce -= (p.velocity - particles[j].velocity) * viscosity * weight;
                    }
                }

                p.velocity += pressureForce * dt;
                p.position += p.velocity * dt;

                float distFromCenter = new Vector2(p.position.x, p.position.z).magnitude;
                if (distFromCenter > (innerRadius - particleRadius))
                {
                    float angle = Mathf.Atan2(p.position.z, p.position.x);
                    p.position.x = Mathf.Cos(angle) * (innerRadius - particleRadius);
                    p.position.z = Mathf.Sin(angle) * (innerRadius - particleRadius);
                    p.velocity.x *= -0.1f;
                    p.velocity.z *= -0.1f;
                }

                if (p.position.y < bucketFloorY + particleRadius)
                {
                    p.position.y = bucketFloorY + particleRadius;
                    p.velocity.y *= -0.05f;
                    p.velocity *= 0.95f; 
                }

                if (Vector3.Distance(p.position, holeLocalPos) < 0.4f)
                {
                    p.position = transform.TransformPoint(p.position);
                    p.velocity = transform.TransformDirection(Vector3.down * 2f);
                    p.isLeaked = true;
                }
            }
            else
            {
                p.velocity += gravity * dt;
                p.position += p.velocity * dt;

                if (p.position.y < 0f)
                {
                    particles.RemoveAt(i);
                    i--;
                    continue;
                }
            }
            particles[i] = p;
        }
        Debug.Log($"[Fluid Simulation] Active Particle Count: {particles.Count}");
    }

    void LateUpdate()
    {
        for (int i = 0; i < particles.Count; i++)
        {
            PaintParticle p = particles[i];
            Vector3 worldPos = p.isLeaked ? p.position : transform.TransformPoint(p.position);
            renderMatrices[i] = Matrix4x4.TRS(worldPos, Quaternion.identity, Vector3.one * particleRadius);
        }

        if (particles.Count > 0)
        {
            Graphics.DrawMeshInstanced(particleMesh, 0, paintMaterial, renderMatrices, particles.Count);
        }

        if (renderMatrices.Length > 0)
        {
            Graphics.DrawMeshInstanced(particleMesh, 0, paintMaterial, renderMatrices, particles.Count);
        }
    }
}