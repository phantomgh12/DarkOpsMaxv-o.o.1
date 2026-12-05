using UnityEngine;

public static class ArenaVisualEffects
{
    public static void SpawnBurst(Vector3 position, Color color, float size = 1f, int particleCount = 18)
    {
        GameObject effect = new GameObject("Tactical Impact FX");
        effect.transform.position = position;
        ParticleSystem particles = effect.AddComponent<ParticleSystem>();
        particles.enabled = false;
        ParticleSystem.MainModule main = particles.main;
        main.playOnAwake = false;
        main.duration = 0.12f;
        main.loop = false;
        main.startLifetime = 0.42f;
        main.startSpeed = 4.5f * size;
        main.startSize = 0.11f * size;
        main.startColor = color;
        main.gravityModifier = 0.35f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = Mathf.Max(1, particleCount);
        main.stopAction = ParticleSystemStopAction.Destroy;

        ParticleSystem.EmissionModule emission = particles.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[]
        {
            new ParticleSystem.Burst(0f, (short)Mathf.Clamp(particleCount, 1, 120))
        });

        ParticleSystem.ShapeModule shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.12f * size;
        particles.enabled = true;
        particles.Play();
    }

    public static void SpawnFlash(Vector3 position, Color color, float size = 1f, float lifetime = 0.18f)
    {
        GameObject flash = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        flash.name = "Tactical Flash FX";
        flash.transform.position = position;
        flash.transform.localScale = Vector3.one * Mathf.Max(0.1f, size);
        Collider flashCollider = flash.GetComponent<Collider>();
        if (flashCollider != null)
        {
            Object.Destroy(flashCollider);
        }

        Renderer renderer = flash.GetComponent<Renderer>();
        Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null)
        {
            shader = Shader.Find("Unlit/Color");
        }

        if (shader != null)
        {
            Material material = new Material(shader);
            material.color = color;
            renderer.sharedMaterial = material;
            Object.Destroy(material, lifetime);
        }

        Object.Destroy(flash, lifetime);
    }
}
