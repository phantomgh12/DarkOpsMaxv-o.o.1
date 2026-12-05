using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class Player : MonoBehaviour
{
    private const int TrainingDurationSeconds = 30;
    private const float StandingHeight = 1.8f;
    private const float CrouchedHeight = 1.1f;
    private const float WalkSpeed = 5f;
    private const float SprintSpeed = 8f;
    private const float CrouchSpeed = 2.5f;
    private const float MaximumStamina = 100f;
    private const float StaminaDrainPerSecond = 32f;
    private const float StaminaRecoveryPerSecond = 24f;
    private const float MaximumArmor = 100f;
    private const float ArmorAbsorption = 0.7f;
    private const float MouseSensitivity = 0.12f;
    private const float CameraCrouchOffset = 0.8f;
    private const float MaximumHealth = 100f;
    private const string IdleAnimationName = "scene";

    [SerializeField] private RuntimeAnimatorController idleAnimatorController;

    private Transform playerRoot;
    private CharacterController characterController;
    private Camera playerCamera;
    private Animator animator;
    private Animation legacyAnimation;
    private PlayerMovementPhysics movementPhysics;
    private CombatImpulseReceiver impulseReceiver;
    private ProceduralCombatAnimator animationDriver;
    private GameplayCameraRig cameraRig;
    private ParachuteController parachuteController;
    private WeaponController weaponController;
    private AudioSource countdownAudio;
    private AudioSource groundAmbienceAudio;
    private AudioClip countdownTick;
    private AudioClip groundAmbienceClip;
    private Text countdownLabel;
    private Image trainingStaminaFill;
    private Vector3 cameraStartingPosition;
    private Vector2 mobileMovement;
    private Vector2 mobileLookDelta;
    private float cameraPitch;
    private float health = MaximumHealth;
    private float armor;
    private float stamina = MaximumStamina;
    private float nextPunchTime;
    private float nextStaminaRecoveryTime;
    private float punchChargeStartedAt;
    private float pendingChargeStrength;
    private float lastPunchTime = -10f;
    private float damageDealt;
    private float damageTaken;
    private int comboCount;
    private int eliminations;
    private int pickupsCollected;
    private bool trainingMode = true;
    private bool isCrouching;
    private bool mobileCrouching;
    private bool mobileSprinting;
    private bool isInPlane;
    private bool isDead;
    private bool jumpRequested;
    private bool punchRequested;
    private bool chargingPunch;
    private bool chargedPunchRequested;
    private bool dashRequested;
    private bool parryRequested;
    private bool grenadeRequested;
    private float parryActiveUntil;
    private float nextParryTime;
    private float nextGrenadeTime;
    private bool idleStateWarningLogged;
    private GameplayManager gameplayManager;

    public float Health => health;
    public float MaxHealth => MaximumHealth;
    public float Armor => armor;
    public float MaxArmor => MaximumArmor;
    public float Stamina => stamina;
    public float MaxStamina => MaximumStamina;
    public float DamageDealt => damageDealt;
    public float DamageTaken => damageTaken;
    public int Eliminations => eliminations;
    public int PickupsCollected => pickupsCollected;
    public bool IsAlive => !isDead;
    public bool CanControl => !isInPlane && !isDead;
    public bool IsTrainingMode => trainingMode;
    public Transform Root => playerRoot;
    public Camera ViewCamera => playerCamera;
    public ProceduralCombatAnimator AnimationDriver => animationDriver;
    public WeaponController Weapons => weaponController;
    public GameplayManager MatchManager => gameplayManager;

    private void Awake()
    {
        playerRoot = transform.parent != null ? transform.parent : transform;

        characterController = playerRoot.GetComponent<CharacterController>();
        if (characterController == null)
        {
            characterController = playerRoot.gameObject.AddComponent<CharacterController>();
        }

        characterController.height = StandingHeight;
        characterController.radius = 0.35f;
        characterController.center = Vector3.up * (StandingHeight * 0.5f);
        characterController.stepOffset = 0.3f;
        movementPhysics = playerRoot.GetComponent<PlayerMovementPhysics>();
        if (movementPhysics == null)
        {
            movementPhysics = playerRoot.gameObject.AddComponent<PlayerMovementPhysics>();
        }

        movementPhysics.Initialize(characterController);
        movementPhysics.Landed += OnLanded;
        impulseReceiver = playerRoot.GetComponent<CombatImpulseReceiver>();
        if (impulseReceiver == null)
        {
            impulseReceiver = playerRoot.gameObject.AddComponent<CombatImpulseReceiver>();
        }

        playerCamera = GetComponent<Camera>();
        if (playerCamera == null)
        {
            playerCamera = playerRoot.GetComponentInChildren<Camera>(true);
        }

        if (playerCamera == null)
        {
            Debug.LogError("The player camera could not be found.", this);
            enabled = false;
            return;
        }

        cameraStartingPosition = playerCamera.transform.localPosition;
        cameraPitch = playerCamera.transform.localEulerAngles.x;
        if (cameraPitch > 180f)
        {
            cameraPitch -= 360f;
        }
        ApplyIdleAnimatorController();
        legacyAnimation = playerRoot.GetComponentInChildren<Animation>(true);
        animator = playerRoot.GetComponentInChildren<Animator>(true);
        animationDriver = playerRoot.GetComponent<ProceduralCombatAnimator>();
        if (animationDriver == null)
        {
            animationDriver = playerRoot.gameObject.AddComponent<ProceduralCombatAnimator>();
        }

        animationDriver.Initialize(animator != null ? animator.transform : playerRoot);
        cameraRig = playerCamera.GetComponent<GameplayCameraRig>();
        if (cameraRig == null)
        {
            cameraRig = playerCamera.gameObject.AddComponent<GameplayCameraRig>();
        }

        cameraRig.Initialize(playerRoot, playerCamera);
        parachuteController = playerRoot.GetComponent<ParachuteController>();
        if (parachuteController == null)
        {
            parachuteController = playerRoot.gameObject.AddComponent<ParachuteController>();
        }

        parachuteController.Initialize(playerRoot, movementPhysics, animationDriver, cameraRig);
        weaponController = playerRoot.GetComponent<WeaponController>();
        if (weaponController == null)
        {
            weaponController = playerRoot.gameObject.AddComponent<WeaponController>();
        }

        weaponController.Initialize(this);
    }

    private void Start()
    {
        if (trainingMode || !isInPlane)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
        else
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        if (trainingMode)
        {
            TrainingRangeDirector range = playerRoot.gameObject.AddComponent<TrainingRangeDirector>();
            range.Initialize(playerRoot, this);
            WeaponHUD.CreateForPlayer(this, weaponController);
            countdownAudio = gameObject.AddComponent<AudioSource>();
            countdownAudio.playOnAwake = false;
            countdownAudio.spatialBlend = 0f;
            countdownTick = CreateCountdownTick();
            CreateCountdownUI();
            StartCoroutine(RunTrainingCountdown());
        }
        else
        {
            CreateGroundAmbience();
        }
    }

    private void Update()
    {
        UpdateCursorLock();
        UpdateMouseLook();

        if (isInPlane)
        {
            Keyboard flightKeyboard = Keyboard.current;
            if (flightKeyboard != null &&
                (flightKeyboard.spaceKey.wasPressedThisFrame || flightKeyboard.eKey.wasPressedThisFrame))
            {
                gameplayManager?.RequestEject();
            }

            return;
        }

        if (isDead)
        {
            return;
        }

        Vector2 input = ReadMovementInput();
        bool moving = input.sqrMagnitude > 0.001f;
        UpdateCrouch();

        Vector3 movement = playerRoot.forward * input.y + playerRoot.right * input.x;
        Keyboard keyboard = Keyboard.current;
        bool sprintRequested = mobileSprinting ||
                               (keyboard != null &&
                                (keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed));
        bool sprinting = sprintRequested && moving && !isCrouching && stamina > 0f;
        if (sprinting)
        {
            stamina = Mathf.Max(0f, stamina - StaminaDrainPerSecond * Time.deltaTime);
            nextStaminaRecoveryTime = Time.time + 0.8f;
        }
        else if (Time.time >= nextStaminaRecoveryTime)
        {
            stamina = Mathf.Min(MaximumStamina, stamina + StaminaRecoveryPerSecond * Time.deltaTime);
        }

        if (trainingStaminaFill != null)
        {
            trainingStaminaFill.fillAmount = stamina / MaximumStamina;
        }

        float speed = isCrouching ? CrouchSpeed : sprinting ? SprintSpeed : WalkSpeed;
        bool jumpPressed = !isCrouching &&
                           (jumpRequested || (keyboard != null && keyboard.spaceKey.wasPressedThisFrame));
        bool jumpHeld = jumpRequested || (keyboard != null && keyboard.spaceKey.isPressed);
        if (jumpPressed && !movementPhysics.IsGrounded &&
            parachuteController != null && parachuteController.TryDeploy())
        {
            jumpPressed = false;
        }

        if (dashRequested || (keyboard != null && keyboard.eKey.wasPressedThisFrame))
        {
            Vector3 dashDirection = movement.sqrMagnitude > 0.01f ? movement : playerRoot.forward;
            if (movementPhysics.TryStartDash(dashDirection))
            {
                animationDriver.Play(Vector3.Dot(dashDirection.normalized, playerRoot.right) < -0.35f
                    ? CombatAnimationState.DodgeLeft
                    : CombatAnimationState.DodgeRight);
                gameplayManager?.ShowControlTip("DODGE READY  /  E");
            }
        }

        if (parryRequested || (keyboard != null && keyboard.rKey.wasPressedThisFrame))
        {
            TryBeginParry();
        }

        if (grenadeRequested || (keyboard != null && keyboard.gKey.wasPressedThisFrame))
        {
            ThrowGrenade();
        }

        if (keyboard != null && keyboard.xKey.wasPressedThisFrame)
        {
            gameplayManager?.ScanNearbyHostiles();
        }

        if (keyboard != null && keyboard.tKey.wasPressedThisFrame)
        {
            gameplayManager?.PlaceTacticalPing(playerCamera);
        }

        bool wasSliding = movementPhysics.IsSliding;
        movementPhysics.Move(movement, speed, sprinting, isCrouching, jumpPressed, jumpHeld);
        if (!wasSliding && movementPhysics.IsSliding)
        {
            animationDriver.Play(CombatAnimationState.Slide);
            gameplayManager?.ShowControlTip("SLIDE  /  HOLD CROUCH WHILE MOVING");
        }
        jumpRequested = false;
        dashRequested = false;
        parryRequested = false;
        grenadeRequested = false;

        if (!trainingMode && groundAmbienceAudio != null)
        {
            float proximity = 1f - Mathf.InverseLerp(8f, 50f, Mathf.Max(0f, playerRoot.position.y));
            groundAmbienceAudio.volume = Mathf.Lerp(0f, 0.3f, proximity);
        }

        if (!trainingMode)
        {
            Mouse mouse = Mouse.current;
            bool heavyAttackHeld = keyboard != null && keyboard.qKey.isPressed;
            if (heavyAttackHeld && !chargingPunch)
            {
                chargingPunch = true;
                punchChargeStartedAt = Time.time;
                animationDriver.Play(CombatAnimationState.HeavyCharge);
            }
            else if (heavyAttackHeld && chargingPunch)
            {
                animationDriver.SetChargeStrength(Mathf.InverseLerp(0.25f, 1.1f, Time.time - punchChargeStartedAt));
            }
            else if (!heavyAttackHeld && chargingPunch)
            {
                chargingPunch = false;
                float heldDuration = Time.time - punchChargeStartedAt;
                if (heldDuration >= 0.25f)
                {
                    pendingChargeStrength = Mathf.InverseLerp(0.25f, 1.1f, heldDuration);
                    chargedPunchRequested = true;
                }
            }

            if (chargedPunchRequested)
            {
                TryPunch(true, pendingChargeStrength);
                chargedPunchRequested = false;
            }
            else if (punchRequested || (keyboard != null && keyboard.fKey.wasPressedThisFrame))
            {
                TryPunch(false, 0f);
            }

            punchRequested = false;
        }

        bool grounded = movementPhysics.IsGrounded;
        animationDriver.SetLocomotion(
            movementPhysics.HorizontalSpeed > 0.15f,
            sprinting,
            isCrouching,
            grounded,
            movementPhysics.HorizontalSpeed,
            movementPhysics.Velocity.y,
            parachuteController != null && parachuteController.IsDeployed);
        cameraRig?.SetMovement(!grounded, sprinting);
        UpdateIdleAnimation(!moving && grounded && !isCrouching);
    }

    private void OnDestroy()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (countdownTick != null)
        {
            Destroy(countdownTick);
        }

        if (groundAmbienceClip != null)
        {
            Destroy(groundAmbienceClip);
        }

        if (movementPhysics != null)
        {
            movementPhysics.Landed -= OnLanded;
        }
    }

    public void InitializeForMatch(GameplayManager manager, RuntimeAnimatorController idleController)
    {
        trainingMode = false;
        gameplayManager = manager;
        idleAnimatorController = idleController;
        ApplyIdleAnimatorController();
        health = MaximumHealth;
        armor = 0f;
        stamina = MaximumStamina;
        nextStaminaRecoveryTime = 0f;
        damageDealt = 0f;
        damageTaken = 0f;
        eliminations = 0;
        pickupsCollected = 0;
        isDead = false;
        comboCount = 0;
        lastPunchTime = -10f;
        chargedPunchRequested = false;
        chargingPunch = false;
        parryActiveUntil = 0f;
        nextParryTime = 0f;
    }

    public void SetInPlane(bool value)
    {
        isInPlane = value;
        if (value)
        {
            movementPhysics.ResetVelocity();
        }
    }

    public void BeginFall(Vector3 initialVelocity)
    {
        isInPlane = false;
        if (characterController != null)
        {
            characterController.enabled = false;
        }

        Physics.SyncTransforms();
        movementPhysics.BeginFall(initialVelocity);
        jumpRequested = false;
        punchRequested = false;
        chargedPunchRequested = false;
        chargingPunch = false;
        mobileSprinting = false;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        if (characterController != null)
        {
            characterController.enabled = true;
        }

        parachuteController?.BeginFreefall();
    }

    public void TriggerAnimation(CombatAnimationState state, float strength = 1f)
    {
        animationDriver?.Play(state, strength);
    }

    public void SetMobileMovement(Vector2 movement)
    {
        mobileMovement = Vector2.ClampMagnitude(movement, 1f);
    }

    public void AddMobileLookDelta(Vector2 delta)
    {
        mobileLookDelta += delta;
    }

    public void RequestJump()
    {
        jumpRequested = true;
    }

    public void ToggleCrouch()
    {
        mobileCrouching = !mobileCrouching;
    }

    public void RequestPunch()
    {
        punchRequested = true;
    }

    public void RequestChargedPunch()
    {
        chargedPunchRequested = true;
        pendingChargeStrength = 1f;
    }

    public void RequestDash()
    {
        dashRequested = true;
    }

    public void RequestParry()
    {
        parryRequested = true;
    }

    public void RequestGrenade()
    {
        grenadeRequested = true;
    }

    public void SetMobileSprinting(bool sprinting)
    {
        mobileSprinting = sprinting;
    }

    public bool TryCollectPickup(ArenaPickupType pickupType)
    {
        if (isDead)
        {
            return false;
        }

        if (pickupType == ArenaPickupType.Medkit && health < MaximumHealth)
        {
            health = Mathf.Min(MaximumHealth, health + 35f);
        }
        else if (pickupType == ArenaPickupType.Armor && armor < MaximumArmor)
        {
            armor = Mathf.Min(MaximumArmor, armor + 45f);
        }
        else
        {
            return false;
        }

        pickupsCollected++;
        animationDriver.Play(CombatAnimationState.Pickup);
        if (gameplayManager != null)
        {
            gameplayManager.OnPlayerHealthChanged(this);
        }

        return true;
    }

    public void RecordDamageDealt(float amount)
    {
        damageDealt += Mathf.Max(0f, amount);
    }

    public void RecordElimination()
    {
        eliminations++;
    }

    public void ReceiveDamage(float amount, bool headshot, Vector3 sourcePosition, Enemies killer)
    {
        if (trainingMode || isDead || amount <= 0f)
        {
            return;
        }

        if (killer != null && Time.time <= parryActiveUntil)
        {
            parryActiveUntil = 0f;
            killer.ReceiveDamage(30f, false, this);
            Vector3 counterDirection = killer.transform.position - playerRoot.position;
            counterDirection.y = 0f;
            killer.GetComponent<CombatImpulseReceiver>()?.ApplyImpulse(
                counterDirection.normalized * 7f + Vector3.up * 2f,
                0.42f);
            gameplayManager?.OnPlayerParry();
            return;
        }

        float previousHealth = health;
        float previousArmor = armor;
        float armorAbsorption = headshot ? ArmorAbsorption * 0.5f : ArmorAbsorption;
        float armorDamage = Mathf.Min(armor, amount * armorAbsorption);
        armor -= armorDamage;
        float healthDamage = amount - armorDamage;
        health = Mathf.Max(0f, health - healthDamage);
        damageTaken += previousHealth - health + previousArmor - armor;
        if (gameplayManager != null)
        {
            gameplayManager.OnPlayerHealthChanged(this);
            gameplayManager.ShowDamageIndicator(sourcePosition);
        }

        animationDriver.PlayHit(sourcePosition - playerRoot.position);
        Vector3 knockback = playerRoot.position - sourcePosition;
        knockback.y = 0f;
        impulseReceiver?.ApplyImpulse(knockback.normalized * Mathf.Clamp(amount * 0.12f, 1.5f, 6f) + Vector3.up * 1.1f);

        if (health <= 0f)
        {
            isDead = true;
            animationDriver.Play(headshot ? CombatAnimationState.DeathFront : CombatAnimationState.DeathBack);
            if (characterController != null)
            {
                characterController.enabled = false;
            }

            if (gameplayManager != null)
            {
                gameplayManager.OnPlayerEliminated(this, killer);
            }
        }
    }

    private void ApplyIdleAnimatorController()
    {
        if (idleAnimatorController == null || playerRoot == null)
        {
            return;
        }

        if (animator == null)
        {
            animator = playerRoot.GetComponentInChildren<Animator>(true);
        }

        if (animator == null)
        {
            animator = playerRoot.gameObject.AddComponent<Animator>();
        }

        animator.runtimeAnimatorController = idleAnimatorController;
    }

    private void CreateGroundAmbience()
    {
        groundAmbienceAudio = gameObject.AddComponent<AudioSource>();
        groundAmbienceAudio.playOnAwake = false;
        groundAmbienceAudio.loop = true;
        groundAmbienceAudio.spatialBlend = 0f;
        groundAmbienceAudio.volume = 0f;
        groundAmbienceClip = CreateGroundAmbienceClip();
        groundAmbienceAudio.clip = groundAmbienceClip;
        groundAmbienceAudio.Play();
    }

    private static AudioClip CreateGroundAmbienceClip()
    {
        const int sampleRate = 22050;
        const float duration = 4f;
        int sampleCount = Mathf.CeilToInt(sampleRate * duration);
        float[] samples = new float[sampleCount];

        for (int i = 0; i < samples.Length; i++)
        {
            float time = (float)i / sampleRate;
            float swell = 0.72f + 0.28f * Mathf.Sin(2f * Mathf.PI * 0.18f * time);
            samples[i] = swell * (
                Mathf.Sin(2f * Mathf.PI * 72f * time) * 0.035f +
                Mathf.Sin(2f * Mathf.PI * 107f * time) * 0.018f +
                Mathf.Sin(2f * Mathf.PI * 153f * time) * 0.009f);
        }

        AudioClip clip = AudioClip.Create("Ground Approach Ambience", sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private Vector2 ReadMovementInput()
    {
        Keyboard keyboard = Keyboard.current;
        float horizontal = 0f;
        float vertical = 0f;

        if (keyboard != null)
        {
            if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) horizontal -= 1f;
            if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) horizontal += 1f;
            if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) vertical -= 1f;
            if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) vertical += 1f;
        }

        return Vector2.ClampMagnitude(new Vector2(horizontal, vertical) + mobileMovement, 1f);
    }

    private void UpdateMouseLook()
    {
        Vector2 look = mobileLookDelta;
        mobileLookDelta = Vector2.zero;

        Mouse mouse = Mouse.current;
        if (mouse != null && Cursor.lockState == CursorLockMode.Locked)
        {
            look += mouse.delta.ReadValue();
        }

        if (look.sqrMagnitude <= 0f)
        {
            return;
        }

        look *= MouseSensitivity;
        playerRoot.Rotate(Vector3.up, look.x, Space.World);
        cameraPitch = Mathf.Clamp(cameraPitch - look.y, -75f, 75f);
        playerCamera.transform.localRotation = Quaternion.Euler(cameraPitch, 0f, 0f);
    }

    private void UpdateCursorLock()
    {
        Keyboard keyboard = Keyboard.current;
        Mouse mouse = Mouse.current;
        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        else if (!isInPlane &&
                 (gameplayManager == null || !gameplayManager.IsMatchEnded) &&
                 mouse != null && mouse.leftButton.wasPressedThisFrame &&
                 Cursor.lockState != CursorLockMode.Locked)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    private void UpdateCrouch()
    {
        Keyboard keyboard = Keyboard.current;
        bool crouching = mobileCrouching ||
                         (keyboard != null &&
                          (keyboard.leftCtrlKey.isPressed || keyboard.rightCtrlKey.isPressed ||
                           keyboard.cKey.isPressed));
        if (crouching == isCrouching)
        {
            return;
        }

        if (!crouching && !movementPhysics.HasStandingHeadroom(StandingHeight))
        {
            return;
        }

        isCrouching = crouching;
        float height = isCrouching ? CrouchedHeight : StandingHeight;
        characterController.height = height;
        characterController.center = Vector3.up * (height * 0.5f);

        Vector3 cameraPosition = cameraStartingPosition;
        if (isCrouching)
        {
            cameraPosition.y = Mathf.Max(0.5f, cameraPosition.y - CameraCrouchOffset);
        }

        playerCamera.transform.localPosition = cameraPosition;
        cameraRig?.SetCrouching(isCrouching);
    }

    private void TryPunch(bool charged, float chargeStrength)
    {
        if (Time.time < nextPunchTime || playerCamera == null)
        {
            return;
        }

        bool comboContinues = Time.time - lastPunchTime <= 1.1f;
        comboCount = comboContinues ? comboCount % 3 + 1 : 1;
        lastPunchTime = Time.time;
        chargeStrength = charged ? Mathf.Clamp01(chargeStrength) : 0f;
        float comboMultiplier = 1f + (comboCount - 1) * 0.15f;
        float chargeMultiplier = 1f + chargeStrength * 0.8f;
        float attackRange = 3.2f + chargeStrength * 1.2f;
        nextPunchTime = Time.time + (charged ? 0.75f + chargeStrength * 0.35f : 0.38f);
        StartCoroutine(PlayAttackAnimation(charged, chargeStrength));

        if (gameplayManager != null)
        {
            gameplayManager.PlayCombatAudio(GameplayAudioCue.Swing);
        }

        if (Physics.Raycast(
                playerCamera.transform.position,
                playerCamera.transform.forward,
                out RaycastHit hit,
                8f,
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Collide) &&
            Vector3.Distance(playerRoot.position, hit.point) <= attackRange)
        {
            bool headshot = hit.collider.name.IndexOf("head", System.StringComparison.OrdinalIgnoreCase) >= 0;
            float damage = (headshot ? 25f : 15f) * comboMultiplier * chargeMultiplier;
            Enemies enemy = hit.collider.GetComponentInParent<Enemies>();
            if (enemy != null)
            {
                enemy.ReceiveDamage(damage, headshot, this);
                gameplayManager?.OnPlayerAttackHit(headshot, charged, !enemy.IsAlive);
                return;
            }

            DestructibleCover cover = hit.collider.GetComponentInParent<DestructibleCover>();
            if (cover != null)
            {
                cover.ApplyDamage(charged ? 55f : 25f, hit.point, playerCamera.transform.forward);
                gameplayManager?.OnPlayerAttackHit(false, charged, false);
                return;
            }

            Player otherPlayer = hit.collider.GetComponentInParent<Player>();
            if (otherPlayer != null && otherPlayer != this)
            {
                otherPlayer.ReceiveDamage(damage, headshot, playerRoot.position, null);
                RecordDamageDealt(damage);
                gameplayManager?.OnPlayerAttackHit(headshot, charged, !otherPlayer.IsAlive);
            }
        }
    }

    public void GrantArmor(float amount)
    {
        armor = Mathf.Min(MaximumArmor, armor + Mathf.Max(0f, amount));
        gameplayManager?.OnPlayerHealthChanged(this);
    }

    public void GrantHealth(float amount)
    {
        health = Mathf.Min(MaximumHealth, health + Mathf.Max(0f, amount));
        gameplayManager?.OnPlayerHealthChanged(this);
    }

    private void TryBeginParry()
    {
        if (Time.time < nextParryTime || isDead)
        {
            return;
        }

        parryActiveUntil = Time.time + 0.42f;
        nextParryTime = Time.time + 2.4f;
        animationDriver.Play(CombatAnimationState.Parry);
        gameplayManager?.ShowControlTip("PARRY WINDOW  /  0.4 SEC");
    }

    private void ThrowGrenade()
    {
        if (gameplayManager == null || playerCamera == null || isDead || Time.time < nextGrenadeTime)
        {
            return;
        }

        nextGrenadeTime = Time.time + 8f;
        gameplayManager.ThrowGrenade(
            this,
            playerCamera.transform.position + playerCamera.transform.forward * 0.8f,
            playerCamera.transform.forward);
    }

    private IEnumerator PlayAttackAnimation(bool charged, float chargeStrength)
    {
        if (charged)
        {
            animationDriver.Play(CombatAnimationState.HeavyCharge, chargeStrength);
            yield return new WaitForSeconds(0.12f);
            animationDriver.Play(CombatAnimationState.HeavyStrike, chargeStrength);
        }
        else
        {
            animationDriver.Play(CombatAnimationState.LightAttackWindup);
            yield return new WaitForSeconds(0.07f);
            animationDriver.Play(CombatAnimationState.LightAttackStrike);
        }
    }

    private void OnLanded(float impactSpeed)
    {
        bool parachuteLanding = parachuteController != null && parachuteController.IsDeployed;
        parachuteController?.OnLanded();
        cameraRig?.SetMovement(false, false);
        animationDriver.Play(
            parachuteLanding ? CombatAnimationState.ParachuteLanding : CombatAnimationState.Landing,
            Mathf.InverseLerp(2f, 18f, impactSpeed));
        if (impactSpeed > 12f)
        {
            gameplayManager?.ShowControlTip("HARD LANDING  /  REDUCE FALL DAMAGE WITH A SLIDE");
        }

        if (!trainingMode && !parachuteLanding && impactSpeed > 19f)
        {
            ReceiveDamage(Mathf.Clamp((impactSpeed - 19f) * 3.5f, 5f, 55f), false, playerRoot.position - Vector3.up, null);
        }
    }

    private void UpdateIdleAnimation(bool shouldPlay)
    {
        bool foundIdle = false;
        if (legacyAnimation != null)
        {
            AnimationState idle = legacyAnimation[IdleAnimationName];
            if (idle != null)
            {
                foundIdle = true;
                idle.wrapMode = WrapMode.Loop;
                if (shouldPlay && !legacyAnimation.IsPlaying(IdleAnimationName))
                {
                    legacyAnimation.Play(IdleAnimationName);
                }
                else if (!shouldPlay && legacyAnimation.IsPlaying(IdleAnimationName))
                {
                    legacyAnimation.Stop(IdleAnimationName);
                }
            }
        }

        if (animator != null)
        {
            int fullPathHash = Animator.StringToHash("Base Layer." + IdleAnimationName);
            int shortNameHash = Animator.StringToHash(IdleAnimationName);
            bool hasIdleState = animator.runtimeAnimatorController != null &&
                                (animator.HasState(0, fullPathHash) || animator.HasState(0, shortNameHash));
            if (hasIdleState)
            {
                foundIdle = true;
                animator.speed = shouldPlay ? 1f : 0f;
                if (shouldPlay && !animator.GetCurrentAnimatorStateInfo(0).IsName(IdleAnimationName))
                {
                    animator.Play(fullPathHash, 0, 0f);
                }
            }
        }

        if (!foundIdle && idleAnimatorController != null && !idleStateWarningLogged)
        {
            Debug.LogWarning("No Animation clip or Animator state named 'scene' was found for the player.", this);
            idleStateWarningLogged = true;
        }
    }

    private void CreateCountdownUI()
    {
        GameObject canvasObject = new GameObject(
            "Training Countdown Canvas",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        GameObject panelObject = new GameObject(
            "Countdown Panel",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image),
            typeof(Outline));
        panelObject.transform.SetParent(canvas.transform, false);
        Image panel = panelObject.GetComponent<Image>();
        panel.color = new Color(0.035f, 0.045f, 0.06f, 0.9f);
        panel.raycastTarget = false;
        Outline outline = panelObject.GetComponent<Outline>();
        outline.effectColor = new Color(0.9f, 0.08f, 0.13f, 0.95f);
        outline.effectDistance = new Vector2(2f, -2f);
        SetAnchors(panel.rectTransform, new Vector2(0.36f, 0.905f), new Vector2(0.64f, 0.985f));

        GameObject textObject = new GameObject(
            "Training Countdown",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Text));
        textObject.transform.SetParent(panel.transform, false);
        countdownLabel = textObject.GetComponent<Text>();
        countdownLabel.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        countdownLabel.fontStyle = FontStyle.Bold;
        countdownLabel.fontSize = 38;
        countdownLabel.alignment = TextAnchor.MiddleCenter;
        countdownLabel.color = Color.white;
        countdownLabel.raycastTarget = false;
        Shadow shadow = textObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.8f);
        shadow.effectDistance = new Vector2(2f, -2f);
        SetAnchors(countdownLabel.rectTransform, Vector2.zero, Vector2.one);

        GameObject staminaPanel = new GameObject(
            "Training Stamina Panel",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image));
        staminaPanel.transform.SetParent(canvas.transform, false);
        Image staminaPanelImage = staminaPanel.GetComponent<Image>();
        staminaPanelImage.color = new Color(0.035f, 0.045f, 0.06f, 0.86f);
        staminaPanelImage.raycastTarget = false;
        SetAnchors(staminaPanel.GetComponent<RectTransform>(), new Vector2(0.025f, 0.12f), new Vector2(0.25f, 0.17f));

        GameObject staminaLabelObject = new GameObject(
            "Stamina Label",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Text));
        staminaLabelObject.transform.SetParent(staminaPanel.transform, false);
        Text staminaLabel = staminaLabelObject.GetComponent<Text>();
        staminaLabel.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        staminaLabel.fontStyle = FontStyle.Bold;
        staminaLabel.fontSize = 16;
        staminaLabel.alignment = TextAnchor.MiddleLeft;
        staminaLabel.color = Color.white;
        staminaLabel.text = "SPRINT";
        staminaLabel.raycastTarget = false;
        SetAnchors(staminaLabel.rectTransform, new Vector2(0.04f, 0.08f), new Vector2(0.3f, 0.92f));

        GameObject staminaTrack = new GameObject(
            "Stamina Track",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image));
        staminaTrack.transform.SetParent(staminaPanel.transform, false);
        Image staminaTrackImage = staminaTrack.GetComponent<Image>();
        staminaTrackImage.color = new Color(0.08f, 0.09f, 0.1f, 1f);
        staminaTrackImage.raycastTarget = false;
        SetAnchors(staminaTrack.GetComponent<RectTransform>(), new Vector2(0.34f, 0.3f), new Vector2(0.96f, 0.7f));

        GameObject staminaFill = new GameObject(
            "Stamina Fill",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image));
        staminaFill.transform.SetParent(staminaTrack.transform, false);
        trainingStaminaFill = staminaFill.GetComponent<Image>();
        trainingStaminaFill.color = new Color(1f, 0.76f, 0.16f, 1f);
        trainingStaminaFill.type = Image.Type.Filled;
        trainingStaminaFill.fillMethod = Image.FillMethod.Horizontal;
        trainingStaminaFill.fillOrigin = (int)Image.OriginHorizontal.Left;
        trainingStaminaFill.fillAmount = 1f;
        trainingStaminaFill.raycastTarget = false;
        SetAnchors(trainingStaminaFill.rectTransform, Vector2.zero, Vector2.one);
    }

    private IEnumerator RunTrainingCountdown()
    {
        for (int remaining = TrainingDurationSeconds; remaining > 0; remaining--)
        {
            countdownLabel.text = string.Format(
                "TRAINING  {0:00}:{1:00}",
                remaining / 60,
                remaining % 60);
            countdownAudio.PlayOneShot(countdownTick);
            yield return new WaitForSecondsRealtime(1f);
        }

        GameStartLoadingScreen.LoadGameplayAfterTraining();
    }

    private static AudioClip CreateCountdownTick()
    {
        const int sampleRate = 44100;
        const float duration = 0.12f;
        int sampleCount = Mathf.CeilToInt(sampleRate * duration);
        float[] samples = new float[sampleCount];

        for (int i = 0; i < samples.Length; i++)
        {
            float envelope = 1f - (float)i / samples.Length;
            samples[i] = Mathf.Sin(2f * Mathf.PI * 880f * i / sampleRate) * envelope * 0.2f;
        }

        AudioClip clip = AudioClip.Create("Training Countdown Tick", sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private static void SetAnchors(RectTransform rectTransform, Vector2 anchorMin, Vector2 anchorMax)
    {
        rectTransform.anchorMin = anchorMin;
        rectTransform.anchorMax = anchorMax;
        rectTransform.offsetMin = Vector2.zero;
        rectTransform.offsetMax = Vector2.zero;
    }
}
