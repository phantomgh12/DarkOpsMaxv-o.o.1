using UnityEngine;

public sealed class GameplayCameraRig : MonoBehaviour
{
    [SerializeField] private float collisionRadius = 0.22f;
    [SerializeField] private float positionSmoothTime = 0.085f;

    private readonly RaycastHit[] hitBuffer = new RaycastHit[16];
    private Transform followTarget;
    private Camera attachedCamera;
    private Vector3 followOffset = new Vector3(0f, 2.35f, -5.5f);
    private Vector3 positionVelocity;
    private bool airborne;
    private bool sprinting;
    private bool aiming;

    public void Initialize(Transform target, Camera cameraComponent)
    {
        followTarget = target;
        attachedCamera = cameraComponent;
        if (attachedCamera != null)
        {
            attachedCamera.enabled = true;
            attachedCamera.nearClipPlane = Mathf.Min(attachedCamera.nearClipPlane, 0.12f);
        }
    }

    public void SetCrouching(bool crouching)
    {
        followOffset.y = crouching ? 1.65f : 2.35f;
    }

    public void SetMovement(bool inAir, bool isSprinting)
    {
        airborne = inAir;
        sprinting = isSprinting;
    }

    public void SetAiming(bool isAiming)
    {
        aiming = isAiming;
    }

    private void LateUpdate()
    {
        if (followTarget == null || attachedCamera == null)
        {
            return;
        }

        Vector3 pivot = followTarget.position + Vector3.up * (followOffset.y * 0.58f);
        Vector3 desiredPosition = followTarget.TransformPoint(followOffset);
        Vector3 offset = desiredPosition - pivot;
        float distance = offset.magnitude;
        if (distance > 0.01f)
        {
            int hitCount = Physics.SphereCastNonAlloc(
                pivot,
                collisionRadius,
                offset / distance,
                hitBuffer,
                distance,
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore);
            float unobstructedDistance = distance;
            for (int i = 0; i < hitCount; i++)
            {
                Transform hitTransform = hitBuffer[i].transform;
                if (hitTransform == followTarget || hitTransform.IsChildOf(followTarget))
                {
                    continue;
                }

                unobstructedDistance = Mathf.Min(unobstructedDistance, hitBuffer[i].distance - 0.12f);
            }

            desiredPosition = pivot + offset.normalized * Mathf.Max(0.35f, unobstructedDistance);
        }

        Vector3 targetLocalPosition = followTarget.InverseTransformPoint(desiredPosition);
        transform.localPosition = Vector3.SmoothDamp(
            transform.localPosition,
            targetLocalPosition,
            ref positionVelocity,
            positionSmoothTime);

        float targetFieldOfView = aiming ? 56f : airborne ? 79f : sprinting ? 75f : 68f;
        attachedCamera.fieldOfView = Mathf.Lerp(
            attachedCamera.fieldOfView,
            targetFieldOfView,
            Time.deltaTime * 3.5f);
    }
}
