using UnityEngine;

public enum EnemyArchetype
{
    Scout,
    Rusher,
    Bruiser
}

public class Enemies : MonoBehaviour
{
    private enum BehaviorState
    {
        Roam,
        Pursue,
        Attack,
        Dead
    }

    private const float Gravity = -20f;

    private GameplayManager gameplayManager;
    private CharacterController characterController;
    private Animator animator;
    private ProceduralCombatAnimator animationDriver;
    private CombatImpulseReceiver impulseReceiver;
    private Transform target;
    private Vector3 roamDestination;
    private float maximumHealth = 100f;
    private float walkSpeed = 3.4f;
    private float attackRange = 2.2f;
    private float attackCooldown = 1.15f;
    private float attackDamage = 15f;
    private float health = 100f;
    private float verticalSpeed;
    private float nextTargetScanTime;
    private float nextRoamTime;
    private float nextAttackTime;
    private EnemyArchetype archetype;
    private bool combatActive;
    private BehaviorState state = BehaviorState.Roam;

    public float Health => health;
    public bool IsAlive => state != BehaviorState.Dead;
    public EnemyArchetype Archetype => archetype;

    public void Initialize(
        GameplayManager manager,
        CharacterController controller,
        RuntimeAnimatorController idleController,
        EnemyArchetype enemyArchetype)
    {
        gameplayManager = manager;
        characterController = controller;
        archetype = enemyArchetype;
        switch (archetype)
        {
            case EnemyArchetype.Scout:
                maximumHealth = 75f;
                walkSpeed = 4.4f;
                attackRange = 2f;
                attackCooldown = 0.9f;
                attackDamage = 11f;
                break;
            case EnemyArchetype.Bruiser:
                maximumHealth = 155f;
                walkSpeed = 2.6f;
                attackRange = 2.5f;
                attackCooldown = 1.4f;
                attackDamage = 23f;
                break;
            default:
                maximumHealth = 100f;
                walkSpeed = 3.5f;
                attackRange = 2.2f;
                attackCooldown = 1.05f;
                attackDamage = 15f;
                break;
        }

        health = maximumHealth;
        animator = GetComponentInChildren<Animator>(true);
        if (animator == null)
        {
            animator = gameObject.AddComponent<Animator>();
        }

        animationDriver = GetComponent<ProceduralCombatAnimator>();
        if (animationDriver == null)
        {
            animationDriver = gameObject.AddComponent<ProceduralCombatAnimator>();
        }

        animationDriver.Initialize(animator.transform);
        impulseReceiver = GetComponent<CombatImpulseReceiver>();
        if (impulseReceiver == null)
        {
            impulseReceiver = gameObject.AddComponent<CombatImpulseReceiver>();
        }

        if (idleController != null)
        {
            animator.runtimeAnimatorController = idleController;
            int idleHash = Animator.StringToHash("Base Layer.scene");
            if (animator.HasState(0, idleHash))
            {
                animator.Play(idleHash, 0, 0f);
            }
        }

        SetCombatActive(false);
    }

    public void SetCombatActive(bool active)
    {
        combatActive = active && IsAlive;
        if (!combatActive)
        {
            target = null;
            state = BehaviorState.Roam;
        }
    }

    public float ReceiveDamage(float amount, bool headshot, Player attacker, Enemies enemyAttacker = null)
    {
        if (!IsAlive || amount <= 0f)
        {
            return 0f;
        }

        float appliedDamage = Mathf.Min(health, amount);
        health = Mathf.Max(0f, health - amount);
        Vector3 sourcePosition = attacker != null
            ? attacker.Root.position
            : enemyAttacker != null ? enemyAttacker.transform.position : transform.position - transform.forward;
        animationDriver?.PlayHit(sourcePosition - transform.position);
        Vector3 knockback = transform.position - sourcePosition;
        knockback.y = 0f;
        impulseReceiver?.ApplyImpulse(knockback.normalized * Mathf.Clamp(amount * 0.1f, 1.5f, 7f) + Vector3.up, 0.2f);
        if (attacker != null)
        {
            attacker.RecordDamageDealt(appliedDamage);
        }

        if (health > 0f)
        {
            return appliedDamage;
        }

        animationDriver?.Play(CombatAnimationState.Death);
        state = BehaviorState.Dead;
        combatActive = false;
        if (characterController != null)
        {
            characterController.enabled = false;
        }

        Transform headHitbox = transform.Find("HeadHitbox");
        if (headHitbox != null)
        {
            Collider hitboxCollider = headHitbox.GetComponent<Collider>();
            if (hitboxCollider != null)
            {
                hitboxCollider.enabled = false;
            }
        }

        if (gameplayManager != null)
        {
            gameplayManager.OnEnemyEliminated(this, attacker, enemyAttacker);
        }

        enabled = false;
        return appliedDamage;
    }

    private void Update()
    {
        if (!combatActive || !IsAlive || gameplayManager == null)
        {
            return;
        }

        if (Time.time >= nextTargetScanTime)
        {
            target = gameplayManager.FindNearestTarget(transform, this);
            nextTargetScanTime = Time.time + 0.45f;
        }

        if (target == null)
        {
            state = BehaviorState.Roam;
            UpdateRoam();
            return;
        }

        if (impulseReceiver != null && impulseReceiver.IsStunned)
        {
            Move(Vector3.zero);
            return;
        }

        Vector3 toTarget = target.position - transform.position;
        toTarget.y = 0f;
        float distance = toTarget.magnitude;
        state = distance <= attackRange ? BehaviorState.Attack : BehaviorState.Pursue;

        if (state == BehaviorState.Attack)
        {
            FaceTarget(toTarget);
            if (Time.time >= nextAttackTime)
            {
                AttackTarget();
                nextAttackTime = Time.time + attackCooldown;
            }

            Move(Vector3.zero);
            return;
        }

        Vector3 direction = GetSteeredDirection(toTarget.normalized);
        FaceTarget(direction);
        Move(direction * walkSpeed);
    }

    private void UpdateRoam()
    {
        if (Time.time >= nextRoamTime || Vector3.Distance(transform.position, roamDestination) < 1.5f)
        {
            Vector2 offset = Random.insideUnitCircle * 12f;
            roamDestination = transform.position + new Vector3(offset.x, 0f, offset.y);
            nextRoamTime = Time.time + Random.Range(2f, 4f);
        }

        Vector3 direction = roamDestination - transform.position;
        direction.y = 0f;
        Move(direction.sqrMagnitude > 1f ? GetSteeredDirection(direction.normalized) * walkSpeed * 0.65f : Vector3.zero);
    }

    private Vector3 GetSteeredDirection(Vector3 desiredDirection)
    {
        Vector3 origin = transform.position + Vector3.up * 0.75f;
        if (!Physics.SphereCast(
                origin,
                0.3f,
                desiredDirection,
                out RaycastHit hit,
                2.2f,
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore) ||
            (target != null && hit.transform.IsChildOf(target)))
        {
            return desiredDirection;
        }

        Vector3 left = Vector3.Cross(Vector3.up, desiredDirection).normalized;
        Vector3 right = -left;
        bool leftBlocked = Physics.Raycast(origin, left, 1.5f, Physics.DefaultRaycastLayers);
        bool rightBlocked = Physics.Raycast(origin, right, 1.5f, Physics.DefaultRaycastLayers);
        if (leftBlocked && !rightBlocked)
        {
            return right;
        }

        if (rightBlocked && !leftBlocked)
        {
            return left;
        }

        return Random.value < 0.5f ? left : right;
    }

    private void Move(Vector3 horizontalVelocity)
    {
        if (characterController == null || !characterController.enabled)
        {
            return;
        }

        if (characterController.isGrounded)
        {
            verticalSpeed = -2f;
        }
        else
        {
            verticalSpeed += Gravity * Time.deltaTime;
        }

        characterController.Move((horizontalVelocity + Vector3.up * verticalSpeed) * Time.deltaTime);
        animationDriver?.SetLocomotion(
            horizontalVelocity.sqrMagnitude > 0.1f,
            false,
            false,
            characterController.isGrounded,
            horizontalVelocity.magnitude,
            verticalSpeed);
    }

    private void FaceTarget(Vector3 direction)
    {
        if (direction.sqrMagnitude > 0.001f)
        {
            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                Quaternion.LookRotation(direction, Vector3.up),
                8f * Time.deltaTime);
        }
    }

    private void AttackTarget()
    {
        animationDriver?.Play(CombatAnimationState.LightAttackStrike);
        Player player = target.GetComponent<Player>();
        if (player != null)
        {
            player.ReceiveDamage(attackDamage, false, transform.position, this);
            return;
        }

        Enemies enemy = target.GetComponent<Enemies>();
        if (enemy != null && enemy.IsAlive)
        {
            enemy.ReceiveDamage(attackDamage, false, null, this);
        }
    }
}