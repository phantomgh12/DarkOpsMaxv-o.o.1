using UnityEngine;

public enum ArenaPickupType
{
    Medkit,
    Armor
}

[RequireComponent(typeof(Collider))]
public sealed class ArenaPickup : MonoBehaviour
{
    private ArenaPickupType pickupType;
    private GameplayManager gameplayManager;
    private float baseHeight;
    private float phase;
    private bool collected;

    public void Initialize(ArenaPickupType type, GameplayManager manager)
    {
        pickupType = type;
        gameplayManager = manager;
        baseHeight = transform.position.y;
        phase = Random.Range(0f, Mathf.PI * 2f);
    }

    private void Update()
    {
        Vector3 position = transform.position;
        position.y = baseHeight + Mathf.Sin(Time.time * 2.2f + phase) * 0.18f;
        transform.position = position;
        transform.Rotate(Vector3.up, 55f * Time.deltaTime, Space.World);
    }

    private void OnTriggerStay(Collider other)
    {
        if (collected)
        {
            return;
        }

        Player player = other.GetComponentInParent<Player>();
        if (player == null || !player.TryCollectPickup(pickupType))
        {
            return;
        }

        collected = true;
        if (gameplayManager != null)
        {
            gameplayManager.OnPickupCollected(pickupType);
        }

        Destroy(gameObject);
    }
}
