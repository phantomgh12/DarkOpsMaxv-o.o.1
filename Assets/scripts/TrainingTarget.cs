using System;
using UnityEngine;

public sealed class TrainingTarget : MonoBehaviour
{
    [SerializeField] private float durability = 45f;

    private Action hitCallback;
    private Renderer targetRenderer;
    private Material targetMaterial;
    private Vector3 baseLocalPosition;
    private float health;
    private float resetAt;
    private float idlePhase;
    private bool down;

    public void Initialize(Action onHit, int index)
    {
        hitCallback = onHit;
        health = durability;
        idlePhase = index * 0.9f;
        baseLocalPosition = transform.localPosition;
        targetRenderer = GetComponent<Renderer>();
        if (targetRenderer != null)
        {
            targetMaterial = new Material(targetRenderer.sharedMaterial);
            targetRenderer.sharedMaterial = targetMaterial;
        }
    }

    public void ApplyHit(float damage, Vector3 hitPoint)
    {
        if (down || damage <= 0f)
        {
            return;
        }

        health -= damage;
        hitCallback?.Invoke();
        ArenaVisualEffects.SpawnBurst(hitPoint, new Color(1f, 0.68f, 0.18f), 0.55f, 10);
        if (targetMaterial != null)
        {
            targetMaterial.color = health <= 0f
                ? new Color(0.25f, 0.72f, 0.34f)
                : new Color(1f, 0.26f, 0.18f);
        }

        if (health <= 0f)
        {
            down = true;
            resetAt = Time.time + 1.1f;
        }
    }

    private void Update()
    {
        if (down && Time.time >= resetAt)
        {
            down = false;
            health = durability;
            if (targetMaterial != null)
            {
                targetMaterial.color = Color.white;
            }
        }

        if (!down)
        {
            Vector3 position = baseLocalPosition;
            position.y += Mathf.Sin(Time.time * 1.7f + idlePhase) * 0.015f;
            transform.localPosition = position;
        }
    }

    private void OnDestroy()
    {
        if (targetMaterial != null)
        {
            Destroy(targetMaterial);
        }
    }
}
