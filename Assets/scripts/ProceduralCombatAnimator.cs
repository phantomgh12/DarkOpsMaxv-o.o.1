using UnityEngine;

public enum CombatAnimationState
{
    IdleBreathing,
    WalkCycle,
    SprintLean,
    CrouchIdle,
    CrouchWalk,
    Jump,
    Fall,
    Landing,
    Slide,
    DodgeLeft,
    DodgeRight,
    LightAttackWindup,
    LightAttackStrike,
    HeavyCharge,
    HeavyStrike,
    HitReaction,
    Death,
    Victory,
    Parry,
    Pickup,
    ReadyStance,
    AimRaise,
    AimIdle,
    AimLower,
    FireRecoil,
    ReloadStart,
    ReloadInsert,
    ReloadFinish,
    WeaponSwap,
    DryFire,
    GrenadeThrow,
    GrenadeFollowThrough,
    ParachuteDeploy,
    ParachuteGlide,
    ParachuteTurnLeft,
    ParachuteTurnRight,
    ParachuteLanding,
    FreefallSpread,
    FreefallTuck,
    CombatRoll,
    Vault,
    Mantle,
    Climb,
    Kneel,
    RadioCall,
    HeadHit,
    BodyHit,
    DeathFront,
    DeathBack,
    KillConfirmed
}

public sealed class ProceduralCombatAnimator : MonoBehaviour
{
    private sealed class BoneMotion
    {
        public Transform Bone;
        public Quaternion BaseRotation;
    }

    [SerializeField] private Transform animatedRoot;

    private readonly BoneMotion[] bones = new BoneMotion[6];
    private Vector3 basePosition;
    private Quaternion baseRotation;
    private CombatAnimationState locomotionState = CombatAnimationState.IdleBreathing;
    private CombatAnimationState oneShotState;
    private float oneShotStartedAt;
    private float oneShotDuration;
    private float oneShotStrength;
    private float oneShotDirection;
    private float movementAmount;
    private float verticalSpeed;
    private Vector3 smoothedPositionOffset;
    private Quaternion smoothedRotationOffset = Quaternion.identity;
    private bool aiming;
    private bool oneShotActive;

    public void Initialize(Transform root)
    {
        animatedRoot = root;
        if (animatedRoot == null)
        {
            return;
        }

        basePosition = animatedRoot.localPosition;
        baseRotation = animatedRoot.localRotation;

        Transform[] hierarchy = animatedRoot.GetComponentsInChildren<Transform>(true);
        bones[0] = new BoneMotion { Bone = FindBone(hierarchy, "spine", "chest", "torso") };
        bones[1] = new BoneMotion { Bone = FindBone(hierarchy, "leftupperarm", "leftarm", "arm_l", "upperarm_l") };
        bones[2] = new BoneMotion { Bone = FindBone(hierarchy, "rightupperarm", "rightarm", "arm_r", "upperarm_r") };
        bones[3] = new BoneMotion { Bone = FindBone(hierarchy, "leftupleg", "leftthigh", "thigh_l", "upperleg_l") };
        bones[4] = new BoneMotion { Bone = FindBone(hierarchy, "rightupleg", "rightthigh", "thigh_r", "upperleg_r") };
        bones[5] = new BoneMotion { Bone = FindBone(hierarchy, "head", "helmet") };
        for (int i = 0; i < bones.Length; i++)
        {
            if (bones[i].Bone != null)
            {
                bones[i].BaseRotation = bones[i].Bone.localRotation;
            }
        }
    }

    public void SetLocomotion(
        bool moving,
        bool sprinting,
        bool crouching,
        bool grounded,
        float speed,
        float vertical,
        bool parachuteDeployed = false)
    {
        movementAmount = Mathf.Clamp01(speed / 8f);
        verticalSpeed = vertical;

        if (oneShotActive && oneShotState == CombatAnimationState.Death)
        {
            return;
        }

        if (parachuteDeployed)
        {
            locomotionState = vertical < -6f
                ? CombatAnimationState.ParachuteTurnLeft
                : CombatAnimationState.ParachuteGlide;
        }
        else if (!grounded)
        {
            locomotionState = vertical > 0.2f
                ? CombatAnimationState.Jump
                : vertical < -9f ? CombatAnimationState.FreefallTuck : CombatAnimationState.FreefallSpread;
        }
        else if (crouching)
        {
            locomotionState = moving ? CombatAnimationState.CrouchWalk : CombatAnimationState.CrouchIdle;
        }
        else if (aiming)
        {
            locomotionState = CombatAnimationState.AimIdle;
        }
        else if (sprinting && moving)
        {
            locomotionState = CombatAnimationState.SprintLean;
        }
        else
        {
            locomotionState = moving ? CombatAnimationState.WalkCycle : CombatAnimationState.IdleBreathing;
        }
    }

    public void Play(CombatAnimationState state, float strength = 1f)
    {
        if (animatedRoot == null)
        {
            return;
        }

        oneShotState = state;
        oneShotStartedAt = Time.time;
        oneShotDuration = DurationFor(state);
        oneShotStrength = Mathf.Clamp01(strength);
        oneShotDirection = 0f;
        oneShotActive = true;
    }

    public void SetChargeStrength(float strength)
    {
        if (oneShotActive && oneShotState == CombatAnimationState.HeavyCharge)
        {
            oneShotStrength = Mathf.Clamp01(strength);
        }
    }

    public void PlayHit(Vector3 sourceDirection)
    {
        PlayHit(sourceDirection, false);
    }

    public void PlayHit(Vector3 sourceDirection, bool headshot)
    {
        sourceDirection.y = 0f;
        if (sourceDirection.sqrMagnitude > 0.001f)
        {
            oneShotDirection = Vector3.SignedAngle(animatedRoot.forward, sourceDirection.normalized, Vector3.up);
        }

        oneShotState = headshot ? CombatAnimationState.HeadHit : CombatAnimationState.BodyHit;
        oneShotStartedAt = Time.time;
        oneShotDuration = DurationFor(oneShotState);
        oneShotStrength = 1f;
        oneShotActive = true;
    }

    public void SetAiming(bool isAiming)
    {
        if (aiming == isAiming)
        {
            return;
        }

        aiming = isAiming;
        Play(isAiming ? CombatAnimationState.AimRaise : CombatAnimationState.AimLower);
    }

    private void LateUpdate()
    {
        if (animatedRoot == null)
        {
            return;
        }

        float progress = 0f;
        CombatAnimationState state = locomotionState;
        if (oneShotActive)
        {
            progress = Mathf.Clamp01((Time.time - oneShotStartedAt) / oneShotDuration);
            state = oneShotState;
            if (progress >= 1f && state != CombatAnimationState.Death)
            {
                oneShotActive = false;
                state = locomotionState;
            }
        }

        float phase = Time.time * (state == CombatAnimationState.SprintLean ? 12f : 7f);
        Vector3 positionOffset = Vector3.zero;
        Vector3 rotationOffset = Vector3.zero;
        float envelope = oneShotActive
            ? state == CombatAnimationState.Death ||
              state == CombatAnimationState.DeathFront ||
              state == CombatAnimationState.DeathBack
                ? 1f
                : Mathf.Sin(progress * Mathf.PI)
            : 1f;
        float strength = oneShotStrength * envelope;
        Vector3 spine = Vector3.zero;
        Vector3 leftArm = Vector3.zero;
        Vector3 rightArm = Vector3.zero;
        Vector3 leftLeg = Vector3.zero;
        Vector3 rightLeg = Vector3.zero;
        Vector3 head = Vector3.zero;
        float stride = Mathf.Sin(phase) * movementAmount;

        switch (state)
        {
            case CombatAnimationState.IdleBreathing:
                positionOffset.y = Mathf.Sin(phase * 0.42f) * 0.018f;
                spine.x = Mathf.Sin(phase * 0.42f) * 1.2f;
                break;
            case CombatAnimationState.WalkCycle:
                positionOffset.y = Mathf.Abs(stride) * 0.035f;
                rotationOffset.y = stride * 1.6f;
                leftArm.x = stride * 18f;
                rightArm.x = -stride * 18f;
                leftLeg.x = -stride * 20f;
                rightLeg.x = stride * 20f;
                break;
            case CombatAnimationState.SprintLean:
                positionOffset.y = Mathf.Abs(stride) * 0.055f;
                rotationOffset.x = 9f + Mathf.Abs(stride) * 2f;
                spine.x = -8f;
                leftArm.x = stride * 32f;
                rightArm.x = -stride * 32f;
                leftLeg.x = -stride * 28f;
                rightLeg.x = stride * 28f;
                break;
            case CombatAnimationState.CrouchIdle:
                positionOffset.y = -0.16f;
                rotationOffset.x = -5f;
                spine.x = 8f;
                break;
            case CombatAnimationState.CrouchWalk:
                positionOffset.y = -0.16f + Mathf.Abs(stride) * 0.02f;
                rotationOffset.x = -7f;
                leftArm.x = stride * 12f;
                rightArm.x = -stride * 12f;
                leftLeg.x = -stride * 16f;
                rightLeg.x = stride * 16f;
                break;
            case CombatAnimationState.Jump:
                rotationOffset.x = -7f;
                leftArm.x = -24f;
                rightArm.x = -24f;
                break;
            case CombatAnimationState.Fall:
                rotationOffset.x = 12f;
                leftArm.z = -18f;
                rightArm.z = 18f;
                break;
            case CombatAnimationState.Landing:
                positionOffset.y = -0.14f * envelope;
                rotationOffset.x = 12f * envelope;
                leftLeg.x = 16f * envelope;
                rightLeg.x = 16f * envelope;
                break;
            case CombatAnimationState.Slide:
                positionOffset.y = -0.25f * envelope;
                rotationOffset.x = 20f * envelope;
                rotationOffset.z = 7f * envelope;
                leftArm.z = -24f * envelope;
                rightArm.z = 24f * envelope;
                break;
            case CombatAnimationState.DodgeLeft:
            case CombatAnimationState.DodgeRight:
                float dodgeSign = state == CombatAnimationState.DodgeLeft ? -1f : 1f;
                positionOffset.x = dodgeSign * 0.22f * envelope;
                rotationOffset.z = -dodgeSign * 22f * envelope;
                leftArm.z = -dodgeSign * 18f * envelope;
                rightArm.z = -dodgeSign * 18f * envelope;
                break;
            case CombatAnimationState.LightAttackWindup:
                rotationOffset.y = -12f * strength;
                rightArm.x = -38f * strength;
                spine.x = -7f * strength;
                break;
            case CombatAnimationState.LightAttackStrike:
                positionOffset.z = 0.1f * envelope;
                rotationOffset.x = -12f * envelope;
                rightArm.x = 72f * envelope;
                spine.y = 14f * envelope;
                break;
            case CombatAnimationState.HeavyCharge:
                positionOffset.y = -0.08f * strength;
                rotationOffset.x = 8f * strength;
                rightArm.x = -52f * strength;
                leftArm.x = -28f * strength;
                spine.x = -10f * strength;
                break;
            case CombatAnimationState.HeavyStrike:
                positionOffset.z = 0.18f * envelope;
                rotationOffset.x = -20f * envelope;
                rightArm.x = 92f * envelope;
                leftArm.x = 38f * envelope;
                spine.y = 22f * envelope;
                break;
            case CombatAnimationState.HitReaction:
                float hitAngle = oneShotDirection * Mathf.Deg2Rad;
                float hitFrontness = Mathf.Cos(hitAngle);
                float hitSide = Mathf.Sin(hitAngle);
                positionOffset.z = -hitFrontness * 0.08f * envelope;
                rotationOffset.x = hitFrontness * 18f * envelope;
                rotationOffset.z = -hitSide * 18f * envelope;
                leftArm.z = hitSide * 16f * envelope;
                rightArm.z = hitSide * 16f * envelope;
                head.x = -hitFrontness * 10f * envelope;
                break;
            case CombatAnimationState.Death:
                positionOffset.y = -0.45f * progress;
                rotationOffset.z = 78f * strength * progress;
                leftArm.z = -45f * progress;
                rightArm.z = 45f * progress;
                break;
            case CombatAnimationState.Victory:
                rotationOffset.x = -6f * envelope;
                leftArm.x = -150f * envelope;
                rightArm.x = -150f * envelope;
                break;
            case CombatAnimationState.Parry:
                rotationOffset.x = -4f * envelope;
                leftArm.x = -68f * envelope;
                rightArm.x = -68f * envelope;
                break;
            case CombatAnimationState.Pickup:
                positionOffset.y = -0.08f * envelope;
                rotationOffset.x = 12f * envelope;
                rightArm.x = -45f * envelope;
                break;
            case CombatAnimationState.ReadyStance:
                spine.x = -3f;
                leftArm.x = -12f;
                rightArm.x = -18f;
                break;
            case CombatAnimationState.AimRaise:
            case CombatAnimationState.AimIdle:
                spine.x = -5f;
                leftArm.x = -31f;
                rightArm.x = -28f;
                head.x = -3f;
                break;
            case CombatAnimationState.AimLower:
                spine.x = 4f * envelope;
                leftArm.x = -20f * envelope;
                rightArm.x = -18f * envelope;
                break;
            case CombatAnimationState.FireRecoil:
                positionOffset.z = -0.025f * strength;
                rotationOffset.x = 4f * strength;
                spine.x = 7f * strength;
                rightArm.x = 11f * strength;
                break;
            case CombatAnimationState.ReloadStart:
            case CombatAnimationState.ReloadInsert:
                rotationOffset.y = 8f * envelope;
                leftArm.x = 30f * envelope;
                rightArm.x = -15f * envelope;
                head.y = -7f * envelope;
                break;
            case CombatAnimationState.ReloadFinish:
                rotationOffset.y = -4f * envelope;
                leftArm.x = -22f * envelope;
                rightArm.x = -24f * envelope;
                break;
            case CombatAnimationState.WeaponSwap:
                rotationOffset.y = 10f * envelope;
                leftArm.z = -14f * envelope;
                rightArm.z = 16f * envelope;
                break;
            case CombatAnimationState.DryFire:
                head.x = -4f * envelope;
                rightArm.x = -3f * envelope;
                break;
            case CombatAnimationState.GrenadeThrow:
                spine.x = -8f * strength;
                rotationOffset.y = -14f * strength;
                rightArm.x = -70f * envelope;
                rightArm.z = -24f * envelope;
                break;
            case CombatAnimationState.GrenadeFollowThrough:
                positionOffset.z = 0.08f * envelope;
                rotationOffset.y = 12f * envelope;
                rightArm.x = 42f * envelope;
                break;
            case CombatAnimationState.ParachuteDeploy:
                positionOffset.y = -0.12f * envelope;
                rotationOffset.x = 9f * envelope;
                leftArm.z = -35f * envelope;
                rightArm.z = 35f * envelope;
                break;
            case CombatAnimationState.ParachuteGlide:
                rotationOffset.x = -4f;
                leftArm.z = -20f;
                rightArm.z = 20f;
                leftLeg.x = 8f;
                rightLeg.x = -8f;
                break;
            case CombatAnimationState.ParachuteTurnLeft:
            case CombatAnimationState.ParachuteTurnRight:
                float glideSign = state == CombatAnimationState.ParachuteTurnLeft ? -1f : 1f;
                rotationOffset.z = glideSign * 9f;
                leftArm.z = -20f - glideSign * 8f;
                rightArm.z = 20f - glideSign * 8f;
                break;
            case CombatAnimationState.ParachuteLanding:
                positionOffset.y = -0.18f * envelope;
                leftLeg.x = 22f * envelope;
                rightLeg.x = 22f * envelope;
                break;
            case CombatAnimationState.FreefallSpread:
                rotationOffset.x = 8f;
                leftArm.z = -48f;
                rightArm.z = 48f;
                leftLeg.z = -8f;
                rightLeg.z = 8f;
                break;
            case CombatAnimationState.FreefallTuck:
                rotationOffset.x = 24f;
                leftArm.x = 18f;
                rightArm.x = 18f;
                leftLeg.x = -24f;
                rightLeg.x = -24f;
                break;
            case CombatAnimationState.CombatRoll:
                positionOffset.y = -0.24f * envelope;
                rotationOffset.z = 84f * envelope;
                leftArm.x = 32f * envelope;
                rightArm.x = 32f * envelope;
                break;
            case CombatAnimationState.Vault:
            case CombatAnimationState.Mantle:
            case CombatAnimationState.Climb:
                positionOffset.y = 0.24f * envelope;
                rotationOffset.x = -18f * envelope;
                leftArm.x = -52f * envelope;
                rightArm.x = -52f * envelope;
                leftLeg.x = 20f * envelope;
                rightLeg.x = 20f * envelope;
                break;
            case CombatAnimationState.Kneel:
                positionOffset.y = -0.22f;
                rotationOffset.x = -8f;
                spine.x = 10f;
                rightArm.x = -15f;
                break;
            case CombatAnimationState.RadioCall:
                rightArm.x = -66f * envelope;
                rightArm.z = 20f * envelope;
                head.y = 10f * envelope;
                break;
            case CombatAnimationState.HeadHit:
                positionOffset.z = -0.08f * envelope;
                rotationOffset.x = 22f * envelope;
                head.x = -20f * envelope;
                leftArm.z = -14f * envelope;
                rightArm.z = 14f * envelope;
                break;
            case CombatAnimationState.BodyHit:
                rotationOffset.x = 16f * envelope;
                rotationOffset.z = oneShotDirection >= 0f ? 12f * envelope : -12f * envelope;
                leftArm.z = 22f * envelope;
                rightArm.z = -22f * envelope;
                break;
            case CombatAnimationState.DeathFront:
                positionOffset.y = -0.48f * progress;
                rotationOffset.x = 88f * progress;
                leftArm.z = -52f * progress;
                rightArm.z = 52f * progress;
                break;
            case CombatAnimationState.DeathBack:
                positionOffset.y = -0.4f * progress;
                rotationOffset.x = -82f * progress;
                leftArm.z = 48f * progress;
                rightArm.z = -48f * progress;
                break;
            case CombatAnimationState.KillConfirmed:
                rotationOffset.x = -5f * envelope;
                rightArm.x = -42f * envelope;
                leftArm.x = -22f * envelope;
                spine.y = 6f * envelope;
                break;
        }

        float blend = 1f - Mathf.Exp(-Time.deltaTime * 13f);
        smoothedPositionOffset = Vector3.Lerp(smoothedPositionOffset, positionOffset, blend);
        smoothedRotationOffset = Quaternion.Slerp(smoothedRotationOffset, Quaternion.Euler(rotationOffset), blend);
        animatedRoot.localPosition = basePosition + smoothedPositionOffset;
        animatedRoot.localRotation = baseRotation * smoothedRotationOffset;
        ApplyBone(0, spine, blend);
        ApplyBone(1, leftArm, blend);
        ApplyBone(2, rightArm, blend);
        ApplyBone(3, leftLeg, blend);
        ApplyBone(4, rightLeg, blend);
        ApplyBone(5, head, blend);
    }

    private void ApplyBone(int index, Vector3 eulerOffset, float blend)
    {
        BoneMotion motion = bones[index];
        if (motion == null || motion.Bone == null)
        {
            return;
        }

        Quaternion targetRotation = motion.BaseRotation * Quaternion.Euler(eulerOffset);
        motion.Bone.localRotation = Quaternion.Slerp(motion.Bone.localRotation, targetRotation, blend);
    }

    private static Transform FindBone(Transform[] hierarchy, params string[] aliases)
    {
        for (int i = 0; i < hierarchy.Length; i++)
        {
            string candidate = hierarchy[i].name.ToLowerInvariant().Replace(" ", string.Empty);
            for (int aliasIndex = 0; aliasIndex < aliases.Length; aliasIndex++)
            {
                if (candidate.Contains(aliases[aliasIndex]))
                {
                    return hierarchy[i];
                }
            }
        }

        return null;
    }

    private static float DurationFor(CombatAnimationState state)
    {
        switch (state)
        {
            case CombatAnimationState.Landing:
            case CombatAnimationState.DodgeLeft:
            case CombatAnimationState.DodgeRight:
            case CombatAnimationState.Slide:
            case CombatAnimationState.CombatRoll:
                return 0.48f;
            case CombatAnimationState.LightAttackWindup:
            case CombatAnimationState.LightAttackStrike:
            case CombatAnimationState.HeavyStrike:
            case CombatAnimationState.Parry:
                return 0.32f;
            case CombatAnimationState.Death:
                return 1f;
            case CombatAnimationState.Victory:
                return 1.25f;
            case CombatAnimationState.Pickup:
                return 0.42f;
            case CombatAnimationState.HeavyCharge:
                return 1.5f;
            case CombatAnimationState.AimRaise:
            case CombatAnimationState.AimLower:
            case CombatAnimationState.FireRecoil:
            case CombatAnimationState.ReloadStart:
            case CombatAnimationState.ReloadInsert:
            case CombatAnimationState.ReloadFinish:
            case CombatAnimationState.WeaponSwap:
            case CombatAnimationState.DryFire:
            case CombatAnimationState.GrenadeThrow:
            case CombatAnimationState.GrenadeFollowThrough:
            case CombatAnimationState.ParachuteDeploy:
            case CombatAnimationState.ParachuteLanding:
            case CombatAnimationState.HeadHit:
            case CombatAnimationState.BodyHit:
            case CombatAnimationState.KillConfirmed:
                return 0.55f;
            case CombatAnimationState.DeathFront:
            case CombatAnimationState.DeathBack:
                return 1f;
            default:
                return 0.3f;
        }
    }
}
