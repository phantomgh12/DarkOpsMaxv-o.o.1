using UnityEngine;

public sealed class CombatImpulseReceiver : MonoBehaviour
{
    private CharacterController characterController;
    private Vector3 impulseVelocity;
    private float stunnedUntil;

    public bool IsStunned => Time.time < stunnedUntil;

    private void Awake()
    {
        characterController = GetComponent<CharacterController>();
    }

    public void ApplyImpulse(Vector3 impulse, float stunDuration = 0.16f)
    {
        impulseVelocity += impulse;
        impulseVelocity = Vector3.ClampMagnitude(impulseVelocity, 18f);
        stunnedUntil = Mathf.Max(stunnedUntil, Time.time + Mathf.Max(0f, stunDuration));
    }

    private void LateUpdate()
    {
        if (impulseVelocity.sqrMagnitude < 0.001f)
        {
            return;
        }

        float deltaTime = Time.deltaTime;
        Vector3 displacement = impulseVelocity * deltaTime;
        if (characterController != null && characterController.enabled)
        {
            CollisionFlags flags = characterController.Move(displacement);
            if ((flags & CollisionFlags.Above) != 0 && impulseVelocity.y > 0f)
            {
                impulseVelocity.y = 0f;
            }

            if ((flags & CollisionFlags.Below) != 0 && impulseVelocity.y < 0f)
            {
                impulseVelocity.y = 0f;
            }
        }
        else
        {
            transform.position += displacement;
        }

        impulseVelocity = Vector3.MoveTowards(impulseVelocity, Vector3.zero, 18f * deltaTime);
    }
}
