using System.Collections.Generic;
using UnityEngine;

public sealed class TacticalProjectile : MonoBehaviour
{
    private const float FuseSeconds = 2.4f;
    private const float BlastRadius = 7f;
    private const float MaximumDamage = 68f;

    private readonly HashSet<Enemies> damagedEnemies = new HashSet<Enemies>();
    private readonly HashSet<Player> damagedPlayers = new HashSet<Player>();
    private Rigidbody body;
    private Player owner;
    private GameplayManager manager;
    private float detonateAt;
    private bool detonated;

    public static TacticalProjectile Launch(
        GameplayManager gameplayManager,
        Player thrower,
        Vector3 position,
        Vector3 direction)
    {
        GameObject projectile = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        projectile.name = "Shock Grenade";
        projectile.transform.position = position;
        projectile.transform.localScale = Vector3.one * 0.28f;
        projectile.GetComponent<Renderer>().material.color = new Color(0.13f, 0.78f, 1f);

        Rigidbody rigidbody = projectile.AddComponent<Rigidbody>();
        rigidbody.mass = 0.7f;
        rigidbody.linearDamping = 0.04f;
        rigidbody.angularDamping = 0.1f;
        rigidbody.interpolation = RigidbodyInterpolation.Interpolate;
        rigidbody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        rigidbody.AddForce(direction.normalized * 14f + Vector3.up * 3f, ForceMode.VelocityChange);
        rigidbody.AddTorque(Random.insideUnitSphere * 7f, ForceMode.VelocityChange);

        TacticalProjectile controller = projectile.AddComponent<TacticalProjectile>();
        controller.body = rigidbody;
        controller.owner = thrower;
        controller.manager = gameplayManager;
        controller.detonateAt = Time.time + FuseSeconds;
        return controller;
    }

    private void Update()
    {
        if (detonated)
        {
            return;
        }

        float remaining = detonateAt - Time.time;
        float pulse = 0.13f + Mathf.PingPong(Time.time * 2.6f, 0.08f);
        transform.localScale = Vector3.one * pulse;
        if (remaining <= 0f)
        {
            Detonate();
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (detonated || collision.contactCount == 0)
        {
            return;
        }

        ContactPoint contact = collision.GetContact(0);
        ArenaVisualEffects.SpawnBurst(contact.point, new Color(0.18f, 0.72f, 1f), 0.35f, 5);
    }

    private void Detonate()
    {
        detonated = true;
        Vector3 explosionPoint = transform.position;
        ArenaVisualEffects.SpawnFlash(explosionPoint, new Color(0.15f, 0.72f, 1f, 0.82f), BlastRadius * 0.55f);
        ArenaVisualEffects.SpawnBurst(explosionPoint, new Color(0.2f, 0.8f, 1f), 1.4f, 36);

        Collider[] affected = Physics.OverlapSphere(
            explosionPoint,
            BlastRadius,
            Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore);
        for (int i = 0; i < affected.Length; i++)
        {
            Collider hit = affected[i];
            float distance = Vector3.Distance(explosionPoint, hit.ClosestPoint(explosionPoint));
            float falloff = 1f - Mathf.Clamp01(distance / BlastRadius);
            Vector3 impulseDirection = (hit.transform.position - explosionPoint).normalized;
            Vector3 impulse = impulseDirection * (4f + falloff * 8f) + Vector3.up * (2f + falloff * 3f);

            Enemies enemy = hit.GetComponentInParent<Enemies>();
            if (enemy != null && enemy.IsAlive && damagedEnemies.Add(enemy))
            {
                enemy.ReceiveDamage(MaximumDamage * falloff, false, owner);
                enemy.GetComponent<CombatImpulseReceiver>()?.ApplyImpulse(impulse, 0.32f);
                continue;
            }

            Player player = hit.GetComponentInParent<Player>();
            if (player != null)
            {
                if (player.IsAlive && damagedPlayers.Add(player))
                {
                    float selfDamageScale = player == owner ? 0.22f : 0.8f;
                    player.ReceiveDamage(MaximumDamage * falloff * selfDamageScale, false, explosionPoint, null);
                    player.GetComponent<CombatImpulseReceiver>()?.ApplyImpulse(impulse, 0.28f);
                }

                continue;
            }

            DestructibleCover cover = hit.GetComponentInParent<DestructibleCover>();
            if (cover != null)
            {
                cover.ApplyDamage(MaximumDamage * falloff, hit.ClosestPoint(explosionPoint), impulseDirection);
            }
        }

        manager?.PlayCombatAudio(GameplayAudioCue.HeavyHit);
        Destroy(gameObject);
    }
}
