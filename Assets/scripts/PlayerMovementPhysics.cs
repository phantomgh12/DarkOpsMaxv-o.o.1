using System;
using UnityEngine;

public sealed class PlayerMovementPhysics : MonoBehaviour
{
    private const float JumpBufferSeconds = 0.16f;
    private const float CoyoteSeconds = 0.12f;
    private const float SlideDuration = 0.72f;
    private const float DashDuration = 0.2f;

    [SerializeField] private float groundAcceleration = 26f;
    [SerializeField] private float groundBraking = 34f;
    [SerializeField] private float airAcceleration = 8f;
    [SerializeField] private float jumpHeight = 1.75f;
    [SerializeField] private float gravity = -22f;
    [SerializeField] private float terminalVelocity = -38f;

    private CharacterController controller;
    private Vector3 horizontalVelocity;
    private Vector3 dashVelocity;
    private Vector3 slideDirection;
    private float verticalVelocity;
    private float lastGroundedTime = -10f;
    private float jumpBufferedUntil = -10f;
    private float slideUntil;
    private float nextSlideAt;
    private float dashUntil;
    private float nextDashAt;
    private bool previousGrounded;
    private bool parachuteDeployed;
    private CollisionFlags lastCollisionFlags;

    public event Action<float> Landed;

    public bool IsGrounded { get; private set; }
    public bool IsSliding => Time.time < slideUntil;
    public bool IsDashing => Time.time < dashUntil;
    public bool IsParachuteDeployed => parachuteDeployed;
    public float HorizontalSpeed => horizontalVelocity.magnitude;
    public Vector3 Velocity => horizontalVelocity + Vector3.up * verticalVelocity;

    public void Initialize(CharacterController characterController)
    {
        controller = characterController;
        if (controller == null)
        {
            return;
        }

        controller.slopeLimit = 50f;
        controller.stepOffset = Mathf.Min(0.35f, controller.height * 0.25f);
        controller.skinWidth = Mathf.Max(0.06f, controller.radius * 0.2f);
        controller.minMoveDistance = 0f;
        IsGrounded = controller.isGrounded;
        previousGrounded = IsGrounded;
    }

    public void ResetVelocity()
    {
        horizontalVelocity = Vector3.zero;
        dashVelocity = Vector3.zero;
        verticalVelocity = 0f;
        slideUntil = 0f;
        dashUntil = 0f;
        jumpBufferedUntil = -10f;
        parachuteDeployed = false;
        lastPlatformVelocity = Vector3.zero;
        previousGrounded = false;
        IsGrounded = false;
    }

    public void BeginFall(Vector3 initialVelocity)
    {
        ResetVelocity();
        horizontalVelocity = Vector3.ProjectOnPlane(initialVelocity, Vector3.up);
        verticalVelocity = Mathf.Min(-1.5f, initialVelocity.y);
    }

    public void SetParachuteDeployed(bool deployed)
    {
        parachuteDeployed = deployed;
        if (deployed && verticalVelocity < -5.5f)
        {
            verticalVelocity = -5.5f;
        }
    }

    public bool TryStartDash(Vector3 direction)
    {
        if (controller == null || !controller.enabled || Time.time < nextDashAt)
        {
            return false;
        }

        direction.y = 0f;
        if (direction.sqrMagnitude < 0.01f)
        {
            direction = transform.forward;
        }

        dashVelocity = direction.normalized * 14f;
        dashUntil = Time.time + DashDuration;
        nextDashAt = Time.time + 2.2f;
        slideUntil = 0f;
        return true;
    }

    public bool HasStandingHeadroom(float standingHeight)
    {
        if (controller == null)
        {
            return true;
        }

        float radius = Mathf.Max(0.05f, controller.radius - controller.skinWidth);
        Vector3 bottom = transform.position + Vector3.up * radius;
        Vector3 top = transform.position + Vector3.up * Mathf.Max(radius, standingHeight - radius);
        return !Physics.CheckCapsule(bottom, top, radius, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
    }

    public void Move(
        Vector3 desiredDirection,
        float targetSpeed,
        bool sprinting,
        bool crouching,
        bool jumpPressed,
        bool jumpHeld)
    {
        if (controller == null || !controller.enabled)
        {
            return;
        }

        float deltaTime = Time.deltaTime;
        if (jumpPressed)
        {
            jumpBufferedUntil = Time.time + JumpBufferSeconds;
        }

        IsGrounded = controller.isGrounded;
        if (IsGrounded)
        {
            lastGroundedTime = Time.time;
        }

        Vector3 groundNormal = GetGroundNormal();
        if (IsGrounded)
        {
            desiredDirection = Vector3.ProjectOnPlane(desiredDirection, groundNormal).normalized;
        }

        if (crouching && IsGrounded && !IsSliding &&
            Time.time >= nextSlideAt && horizontalVelocity.magnitude >= 4f)
        {
            slideDirection = horizontalVelocity.normalized;
            horizontalVelocity = slideDirection * Mathf.Max(horizontalVelocity.magnitude, targetSpeed * 1.25f);
            slideUntil = Time.time + SlideDuration;
            nextSlideAt = Time.time + 1.6f;
        }

        bool sliding = IsSliding && IsGrounded;
        if (sliding)
        {
            if (desiredDirection.sqrMagnitude > 0.01f)
            {
                slideDirection = Vector3.Slerp(slideDirection, desiredDirection, 1.5f * deltaTime).normalized;
            }

            horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, Vector3.zero, 4.5f * deltaTime);
            horizontalVelocity = Vector3.MoveTowards(
                horizontalVelocity,
                slideDirection * horizontalVelocity.magnitude,
                7f * deltaTime);
        }
        else
        {
            Vector3 targetVelocity = desiredDirection * (parachuteDeployed ? targetSpeed * 0.72f : targetSpeed);
            float acceleration = IsGrounded
                ? desiredDirection.sqrMagnitude > 0.001f ? groundAcceleration : groundBraking
                : airAcceleration;
            horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, targetVelocity, acceleration * deltaTime);

            if (sprinting && desiredDirection.sqrMagnitude > 0.001f)
            {
                horizontalVelocity += desiredDirection * (2.5f * deltaTime);
            }
        }

        if (jumpBufferedUntil >= Time.time &&
            (IsGrounded || Time.time - lastGroundedTime <= CoyoteSeconds))
        {
            verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
            jumpBufferedUntil = -10f;
        }
        else if (IsGrounded && verticalVelocity < 0f)
        {
            verticalVelocity = -2f;
        }

        float gravityMultiplier = parachuteDeployed
            ? 0.2f
            : verticalVelocity < 0f ? 1.65f : 1f;
        if (lastCollisionFlags.HasFlag(CollisionFlags.Sides) && !IsGrounded && verticalVelocity < 0f)
        {
            gravityMultiplier = 0.55f;
            verticalVelocity = Mathf.Max(verticalVelocity, -6.5f);
        }

        float fallLimit = parachuteDeployed ? -7.5f : terminalVelocity;
        verticalVelocity = Mathf.Max(fallLimit, verticalVelocity + gravity * gravityMultiplier * deltaTime);
        if (!jumpHeld && verticalVelocity > 0f)
        {
            verticalVelocity *= 0.55f;
        }

        if (IsDashing)
        {
            dashVelocity = Vector3.MoveTowards(dashVelocity, Vector3.zero, 24f * deltaTime);
        }
        else
        {
            dashVelocity = Vector3.zero;
        }

        Vector3 platformVelocity = GetPlatformVelocity();
        Vector3 velocity = horizontalVelocity + dashVelocity + Vector3.up * verticalVelocity + platformVelocity;
        float fallSpeed = verticalVelocity;
        lastCollisionFlags = controller.Move(velocity * deltaTime);
        bool groundedAfterMove = controller.isGrounded;

        if (!previousGrounded && groundedAfterMove)
        {
            Landed?.Invoke(Mathf.Abs(fallSpeed));
        }

        if (groundedAfterMove && verticalVelocity < 0f)
        {
            verticalVelocity = -2f;
        }

        previousGrounded = groundedAfterMove;
        IsGrounded = groundedAfterMove;
    }

    private Vector3 GetGroundNormal()
    {
        if (controller == null)
        {
            return Vector3.up;
        }

        Vector3 origin = transform.position + Vector3.up * 0.18f;
        float radius = Mathf.Max(0.05f, controller.radius * 0.8f);
        float distance = controller.stepOffset + 0.28f;
        if (Physics.SphereCast(
                origin,
                radius,
                Vector3.down,
                out RaycastHit hit,
                distance,
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore) &&
            Vector3.Angle(hit.normal, Vector3.up) <= controller.slopeLimit)
        {
            return hit.normal;
        }

        return Vector3.up;
    }

    private Vector3 GetPlatformVelocity()
    {
        Vector3 velocity = lastPlatformVelocity;
        lastPlatformVelocity = Vector3.zero;
        return velocity;
    }

    private Vector3 lastPlatformVelocity;

    private void OnControllerColliderHit(ControllerColliderHit hit)
    {
        Rigidbody body = hit.collider.attachedRigidbody;
        lastPlatformVelocity = body != null && !body.isKinematic
            ? body.linearVelocity
            : Vector3.zero;
    }
}
