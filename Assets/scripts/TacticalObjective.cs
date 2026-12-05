using UnityEngine;

public sealed class TacticalObjective : MonoBehaviour
{
    private GameplayManager manager;
    private SphereCollider captureTrigger;
    private float captureProgress;
    private bool captured;

    public void Initialize(GameplayManager gameplayManager)
    {
        manager = gameplayManager;
        captureTrigger = gameObject.AddComponent<SphereCollider>();
        captureTrigger.isTrigger = true;
        captureTrigger.radius = 7f;
        Rigidbody body = gameObject.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;
    }

    private void Update()
    {
        if (!captured)
        {
            transform.Rotate(Vector3.up, 28f * Time.deltaTime, Space.World);
        }
    }

    private void OnTriggerStay(Collider other)
    {
        if (captured || manager == null || !manager.IsMatchActive)
        {
            return;
        }

        Player player = other.GetComponentInParent<Player>();
        if (player == null || !player.IsAlive)
        {
            return;
        }

        if (manager.IsEnemyInsideObjective(transform.position, captureTrigger.radius))
        {
            captureProgress = 0f;
            manager.SetObjectiveProgress(0f, false);
            return;
        }

        captureProgress += Time.deltaTime;
        float progress = Mathf.Clamp01(captureProgress / 6f);
        manager.SetObjectiveProgress(progress, true);
        if (progress >= 1f)
        {
            captured = true;
            manager.OnObjectiveCaptured(player);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.GetComponentInParent<Player>() != null && !captured)
        {
            captureProgress = 0f;
            manager?.SetObjectiveProgress(0f, false);
        }
    }
}
