using UnityEngine;

public sealed class TacticalPingSystem : MonoBehaviour
{
    private float expiresAt;
    private Transform beacon;
    private Renderer beaconRenderer;

    public static TacticalPingSystem Place(Vector3 position)
    {
        GameObject root = new GameObject("Tactical Ping");
        root.transform.position = position;
        TacticalPingSystem ping = root.AddComponent<TacticalPingSystem>();
        GameObject beaconObject = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        beaconObject.name = "Ping Beacon";
        beaconObject.transform.SetParent(root.transform, false);
        beaconObject.transform.localPosition = Vector3.up * 0.8f;
        beaconObject.transform.localScale = new Vector3(0.12f, 0.8f, 0.12f);
        Collider collider = beaconObject.GetComponent<Collider>();
        if (collider != null)
        {
            Object.Destroy(collider);
        }

        ping.beacon = beaconObject.transform;
        ping.beaconRenderer = beaconObject.GetComponent<Renderer>();
        ping.beaconRenderer.material.color = new Color(1f, 0.77f, 0.16f);
        ping.expiresAt = Time.time + 10f;
        ArenaVisualEffects.SpawnBurst(position + Vector3.up * 0.12f, new Color(1f, 0.77f, 0.16f), 0.5f, 8);
        return ping;
    }

    private void Update()
    {
        if (Time.time >= expiresAt)
        {
            Destroy(gameObject);
            return;
        }

        float pulse = 0.7f + Mathf.PingPong(Time.time * 1.8f, 0.5f);
        if (beacon != null)
        {
            beacon.localScale = new Vector3(0.12f, pulse, 0.12f);
        }
    }
}
