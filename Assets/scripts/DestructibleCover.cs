using UnityEngine;

public sealed class DestructibleCover : MonoBehaviour
{
    [SerializeField] private float durability = 120f;
    [SerializeField] private int debrisPieces = 7;

    private bool destroyed;

    public void ApplyDamage(float amount, Vector3 hitPoint, Vector3 hitDirection)
    {
        if (destroyed || amount <= 0f)
        {
            return;
        }

        durability -= amount;
        ArenaVisualEffects.SpawnBurst(hitPoint, new Color(0.9f, 0.68f, 0.3f), 0.7f, 10);
        if (durability <= 0f)
        {
            BreakApart(hitPoint, hitDirection);
        }
    }

    private void BreakApart(Vector3 impactPoint, Vector3 impactDirection)
    {
        destroyed = true;
        Collider sourceCollider = GetComponent<Collider>();
        Renderer sourceRenderer = GetComponent<Renderer>();
        Bounds bounds = sourceCollider != null
            ? sourceCollider.bounds
            : sourceRenderer != null ? sourceRenderer.bounds : new Bounds(transform.position, Vector3.one);
        Material debrisMaterial = sourceRenderer != null ? sourceRenderer.sharedMaterial : null;

        for (int i = 0; i < debrisPieces; i++)
        {
            GameObject debris = GameObject.CreatePrimitive(PrimitiveType.Cube);
            debris.name = "Cover Debris";
            debris.transform.position = bounds.center + Random.insideUnitSphere * 0.55f;
            debris.transform.localScale = new Vector3(
                Random.Range(0.25f, 0.65f),
                Random.Range(0.2f, 0.55f),
                Random.Range(0.25f, 0.65f));
            if (debrisMaterial != null)
            {
                debris.GetComponent<Renderer>().sharedMaterial = debrisMaterial;
            }

            Rigidbody body = debris.AddComponent<Rigidbody>();
            body.mass = Random.Range(0.25f, 0.8f);
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            Vector3 outward = (debris.transform.position - impactPoint).normalized;
            body.AddForce(
                outward * 2f + impactDirection.normalized * 1.5f + Vector3.up * Random.Range(1.5f, 4f),
                ForceMode.Impulse);
            body.AddTorque(Random.insideUnitSphere * 3f, ForceMode.Impulse);
            Destroy(debris, 4f);
        }

        ArenaVisualEffects.SpawnBurst(bounds.center, new Color(1f, 0.62f, 0.23f), 1.1f, 26);
        Destroy(gameObject);
    }
}
