using UnityEngine;

public sealed class ArenaHazard : MonoBehaviour
{
    [SerializeField] private float damagePerSecond = 12f;
    [SerializeField] private float radius = 4.5f;

    private GameplayManager manager;
    private float nextDamageAt;
    private Transform visual;

    public void Initialize(GameplayManager gameplayManager, float hazardRadius)
    {
        manager = gameplayManager;
        radius = hazardRadius;
        SphereCollider trigger = gameObject.AddComponent<SphereCollider>();
        trigger.isTrigger = true;
        trigger.radius = radius;
        Rigidbody body = gameObject.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;
    }

    private void Update()
    {
        if (visual == null)
        {
            return;
        }

        visual.Rotate(Vector3.up, 16f * Time.deltaTime, Space.World);
        float pulse = 0.92f + Mathf.PingPong(Time.time * 0.8f, 0.08f);
        visual.localScale = new Vector3(radius * 2f * pulse, 0.04f, radius * 2f * pulse);
    }

    public void SetVisual(Transform hazardVisual)
    {
        visual = hazardVisual;
        if (visual != null)
        {
            visual.localScale = new Vector3(radius * 2f, 0.04f, radius * 2f);
        }
    }

    private void OnTriggerStay(Collider other)
    {
        if (manager == null || !manager.IsMatchActive || Time.time < nextDamageAt)
        {
            return;
        }

        Player player = other.GetComponentInParent<Player>();
        Enemies enemy = other.GetComponentInParent<Enemies>();
        if ((player == null || !player.IsAlive) && (enemy == null || !enemy.IsAlive))
        {
            return;
        }

        nextDamageAt = Time.time + 0.5f;
        if (player != null && player.IsAlive)
        {
            player.ReceiveDamage(damagePerSecond * 0.5f, false, transform.position, null);
        }
        else if (enemy != null && enemy.IsAlive)
        {
            enemy.ReceiveDamage(damagePerSecond * 0.5f, false, null);
        }

        ArenaVisualEffects.SpawnBurst(other.ClosestPoint(transform.position), new Color(1f, 0.35f, 0.12f), 0.35f, 5);
    }
}
