using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public sealed class WeaponController : MonoBehaviour
{
    private const float ReloadDuration = 1.15f;

    private readonly WeaponDefinition[] weapons = new WeaponDefinition[2];
    private readonly int[] magazines = new int[2];
    private readonly int[] reserves = new int[2];
    private readonly GameObject[] weaponViews = new GameObject[2];
    private Player owner;
    private Camera viewCamera;
    private AudioSource audioSource;
    private AudioClip rifleShot;
    private AudioClip pistolShot;
    private AudioClip reloadClick;
    private Material weaponMaterial;
    private Material polymerMaterial;
    private Material tracerMaterial;
    private int selectedWeapon;
    private float nextShotAt;
    private bool aiming;
    private bool reloading;

    public string WeaponName => weapons[selectedWeapon] != null ? weapons[selectedWeapon].DisplayName : "UNARMED";
    public int MagazineAmmo => magazines[selectedWeapon];
    public int ReserveAmmo => reserves[selectedWeapon];
    public bool IsAiming => aiming;
    public float ReloadProgress { get; private set; }

    public void Initialize(Player player)
    {
        owner = player;
        viewCamera = player != null ? player.ViewCamera : null;
        if (owner == null || viewCamera == null)
        {
            Debug.LogError("WeaponController requires an initialized player and camera.", this);
            enabled = false;
            return;
        }

        weapons[0] = CreateWeapon("ASSAULT RIFLE", 22f, 115f, 8.5f, 30, 120, 0.55f, true);
        weapons[1] = CreateWeapon("SIDEARM", 34f, 72f, 3.2f, 12, 48, 0.3f, false);
        for (int i = 0; i < weapons.Length; i++)
        {
            magazines[i] = weapons[i].MagazineSize;
            reserves[i] = weapons[i].ReserveAmmo;
        }

        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f;
        audioSource.volume = 0.7f;
        rifleShot = ProceduralGunAudio.CreateShot("Assault Rifle Report", true);
        pistolShot = ProceduralGunAudio.CreateShot("Sidearm Report", false);
        reloadClick = ProceduralGunAudio.CreateReload();
        BuildViewModels();
        NotifyHud();
    }

    private void Update()
    {
        if (owner == null || viewCamera == null)
        {
            return;
        }

        bool canUseWeapon = owner.CanControl &&
                            (owner.IsTrainingMode ||
                             (owner.MatchManager != null && owner.MatchManager.IsMatchActive));
        if (!canUseWeapon)
        {
            SetAiming(false);
            return;
        }

        Keyboard keyboard = Keyboard.current;
        Mouse mouse = Mouse.current;
        if (keyboard != null)
        {
            if (keyboard.digit1Key.wasPressedThisFrame) SelectWeapon(0);
            if (keyboard.digit2Key.wasPressedThisFrame) SelectWeapon(1);
            if (keyboard.rKey.wasPressedThisFrame) StartReload();
        }

        SetAiming(mouse != null && mouse.rightButton.isPressed);
        if (reloading || mouse == null || EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
        {
            return;
        }

        bool triggerPulled = weapons[selectedWeapon].Automatic
            ? mouse.leftButton.isPressed
            : mouse.leftButton.wasPressedThisFrame;
        if (triggerPulled && Time.time >= nextShotAt)
        {
            Fire();
        }
    }

    private void SetAiming(bool value)
    {
        if (aiming == value)
        {
            return;
        }

        aiming = value;
        owner.AnimationDriver?.SetAiming(value);
        owner.ViewCamera.GetComponent<GameplayCameraRig>()?.SetAiming(value);
    }

    private void SelectWeapon(int index)
    {
        if (index < 0 || index >= weapons.Length || index == selectedWeapon || reloading)
        {
            return;
        }

        selectedWeapon = index;
        for (int i = 0; i < weaponViews.Length; i++)
        {
            if (weaponViews[i] != null)
            {
                weaponViews[i].SetActive(i == selectedWeapon);
            }
        }

        owner.TriggerAnimation(CombatAnimationState.WeaponSwap);
        NotifyHud();
    }

    private void Fire()
    {
        WeaponDefinition definition = weapons[selectedWeapon];
        nextShotAt = Time.time + 1f / Mathf.Max(0.1f, definition.ShotsPerSecond);
        if (magazines[selectedWeapon] <= 0)
        {
            owner.TriggerAnimation(CombatAnimationState.DryFire);
            return;
        }

        magazines[selectedWeapon]--;
        owner.TriggerAnimation(CombatAnimationState.FireRecoil);
        audioSource.PlayOneShot(selectedWeapon == 0 ? rifleShot : pistolShot);
        Vector3 direction = viewCamera.transform.forward;
        float spread = definition.SpreadDegrees * (aiming ? 0.3f : 1f);
        direction = Quaternion.Euler(
            Random.Range(-spread, spread),
            Random.Range(-spread, spread),
            0f) * direction;

        Vector3 origin = viewCamera.transform.position;
        Vector3 endPoint = origin + direction * definition.Range;
        bool hitTarget = Physics.Raycast(
            origin,
            direction,
            out RaycastHit hit,
            definition.Range,
            Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore);
        if (hitTarget)
        {
            endPoint = hit.point;
            ApplyHit(hit, definition.Damage);
        }

        SpawnTracer(origin + viewCamera.transform.forward * 0.85f, endPoint);
        ArenaVisualEffects.SpawnFlash(
            origin + viewCamera.transform.forward * 1.05f,
            new Color(1f, 0.76f, 0.32f),
            0.12f,
            0.055f);
        NotifyHud();
    }

    private void ApplyHit(RaycastHit hit, float damage)
    {
        bool headshot = hit.collider.name.ToLowerInvariant().Contains("head");
        Enemies enemy = hit.collider.GetComponentInParent<Enemies>();
        if (enemy != null)
        {
            enemy.ReceiveDamage(damage * (headshot ? 1.8f : 1f), headshot, owner);
            bool eliminated = !enemy.IsAlive;
            owner.MatchManager?.OnPlayerAttackHit(headshot, false, eliminated);
            if (eliminated)
            {
                owner.TriggerAnimation(CombatAnimationState.KillConfirmed);
            }

            return;
        }

        Player otherPlayer = hit.collider.GetComponentInParent<Player>();
        if (otherPlayer != null && otherPlayer != owner)
        {
            otherPlayer.ReceiveDamage(damage * (headshot ? 1.8f : 1f), headshot, owner.Root.position, null);
            owner.RecordDamageDealt(damage);
            owner.MatchManager?.OnPlayerAttackHit(headshot, false, !otherPlayer.IsAlive);
            return;
        }

        DestructibleCover cover = hit.collider.GetComponentInParent<DestructibleCover>();
        if (cover != null)
        {
            cover.ApplyDamage(damage, hit.point, viewCamera.transform.forward);
            return;
        }

        TrainingTarget trainingTarget = hit.collider.GetComponentInParent<TrainingTarget>();
        if (trainingTarget != null)
        {
            trainingTarget.ApplyHit(damage, hit.point);
        }
    }

    private void StartReload()
    {
        if (!reloading &&
            magazines[selectedWeapon] < weapons[selectedWeapon].MagazineSize &&
            reserves[selectedWeapon] > 0)
        {
            StartCoroutine(ReloadRoutine());
        }
    }

    private IEnumerator ReloadRoutine()
    {
        reloading = true;
        owner.TriggerAnimation(CombatAnimationState.ReloadStart);
        ReloadProgress = 0f;
        audioSource.PlayOneShot(reloadClick);
        float elapsed = 0f;
        bool insertPlayed = false;
        while (elapsed < ReloadDuration)
        {
            elapsed += Time.deltaTime;
            ReloadProgress = Mathf.Clamp01(elapsed / ReloadDuration);
            if (!insertPlayed && elapsed >= ReloadDuration * 0.45f)
            {
                owner.AnimationDriver?.Play(CombatAnimationState.ReloadInsert);
                insertPlayed = true;
            }

            yield return null;
        }

        int missing = weapons[selectedWeapon].MagazineSize - magazines[selectedWeapon];
        int loaded = Mathf.Min(missing, reserves[selectedWeapon]);
        magazines[selectedWeapon] += loaded;
        reserves[selectedWeapon] -= loaded;
        ReloadProgress = 0f;
        reloading = false;
        owner.TriggerAnimation(CombatAnimationState.ReloadFinish);
        NotifyHud();
    }

    private void BuildViewModels()
    {
        weaponMaterial = CreateWeaponMaterial();
        Transform parent = viewCamera.transform;
        weaponViews[0] = CreateViewRoot("Rifle View Model", parent, new Vector3(0.43f, -0.37f, 0.78f));
        weaponViews[1] = CreateViewRoot("Sidearm View Model", parent, new Vector3(0.39f, -0.34f, 0.72f));
        BuildRifle(weaponViews[0].transform);
        BuildSidearm(weaponViews[1].transform);
        weaponViews[1].SetActive(false);
    }

    private static GameObject CreateViewRoot(string name, Transform parent, Vector3 localPosition)
    {
        GameObject root = new GameObject(name);
        root.transform.SetParent(parent, false);
        root.transform.localPosition = localPosition;
        root.transform.localRotation = Quaternion.Euler(-6f, -8f, 0f);
        return root;
    }

    private void BuildRifle(Transform root)
    {
        CreatePart(root, "Rifle Receiver", Vector3.zero, new Vector3(0.16f, 0.16f, 0.46f), new Vector3(0f, 0f, 0.02f));
        CreatePart(root, "Rifle Barrel", Vector3.zero, new Vector3(0.055f, 0.055f, 0.52f), new Vector3(0f, 0.01f, 0.48f));
        CreatePart(root, "Rifle Handguard", Vector3.zero, new Vector3(0.12f, 0.13f, 0.33f), new Vector3(0f, 0f, 0.28f));
        CreatePart(root, "Rifle Stock", Vector3.zero, new Vector3(0.11f, 0.13f, 0.25f), new Vector3(0f, 0.015f, -0.33f));
        CreatePart(root, "Rifle Magazine", Vector3.zero, new Vector3(0.09f, 0.23f, 0.14f), new Vector3(0f, -0.18f, 0.06f));
        CreatePart(root, "Rifle Optic", Vector3.zero, new Vector3(0.095f, 0.08f, 0.13f), new Vector3(0f, 0.115f, 0.07f));
        CreatePart(root, "Rifle Grip", Vector3.zero, new Vector3(0.08f, 0.16f, 0.09f), new Vector3(0f, -0.14f, -0.13f));
        CreatePart(root, "Rifle Muzzle", new Vector3(0.5f, 0.5f, 0.5f), new Vector3(0.075f, 0.075f, 0.085f), new Vector3(0f, 0.01f, 0.76f));
    }

    private void BuildSidearm(Transform root)
    {
        CreatePart(root, "Sidearm Slide", Vector3.zero, new Vector3(0.12f, 0.11f, 0.33f), new Vector3(0f, 0.045f, 0.07f));
        CreatePart(root, "Sidearm Barrel", Vector3.zero, new Vector3(0.055f, 0.055f, 0.27f), new Vector3(0f, 0.055f, 0.22f));
        CreatePart(root, "Sidearm Grip", Vector3.zero, new Vector3(0.09f, 0.21f, 0.1f), new Vector3(0f, -0.09f, -0.1f));
        CreatePart(root, "Sidearm Sight", Vector3.zero, new Vector3(0.035f, 0.045f, 0.035f), new Vector3(0f, 0.12f, 0.09f));
    }

    private void CreatePart(Transform parent, string partName, Vector3 rotation, Vector3 scale, Vector3 position)
    {
        GameObject part = GameObject.CreatePrimitive(PrimitiveType.Cube);
        part.name = partName;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = position;
        part.transform.localRotation = Quaternion.Euler(rotation);
        part.transform.localScale = scale;
        Collider partCollider = part.GetComponent<Collider>();
        if (partCollider != null)
        {
            Destroy(partCollider);
        }

        Renderer renderer = part.GetComponent<Renderer>();
        bool polymer = partName.Contains("Grip") || partName.Contains("Stock") || partName.Contains("Magazine");
        renderer.sharedMaterial = polymer && polymerMaterial != null ? polymerMaterial : weaponMaterial;
    }

    private Material CreateWeaponMaterial()
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
        {
            shader = Shader.Find("Standard");
        }

        if (shader == null)
        {
            Debug.LogError("No compatible shader is available for weapon rendering.", this);
            return null;
        }

        Material material = new Material(shader);
        material.color = new Color(0.11f, 0.13f, 0.12f);
        TacticalTextureLibrary.Apply(material, "WeaponBlackMetal", Vector2.one);

        polymerMaterial = new Material(shader);
        polymerMaterial.color = new Color(0.38f, 0.43f, 0.31f);
        TacticalTextureLibrary.Apply(polymerMaterial, "WeaponOlivePolymer", Vector2.one);

        return material;
    }

    private void SpawnTracer(Vector3 start, Vector3 end)
    {
        GameObject tracer = new GameObject("Ballistic Tracer");
        LineRenderer line = tracer.AddComponent<LineRenderer>();
        line.positionCount = 2;
        line.useWorldSpace = true;
        line.startWidth = 0.018f;
        line.endWidth = 0.002f;
        line.startColor = new Color(1f, 0.78f, 0.28f, 0.95f);
        line.endColor = new Color(1f, 0.38f, 0.1f, 0.05f);
        Shader shader = Shader.Find("Sprites/Default");
        if (shader != null)
        {
            tracerMaterial = tracerMaterial != null ? tracerMaterial : new Material(shader);
            line.sharedMaterial = tracerMaterial;
        }

        line.SetPosition(0, start);
        line.SetPosition(1, end);
        Destroy(tracer, 0.055f);
    }

    private void NotifyHud()
    {
        WeaponHUD hud = FindAnyObjectByType<WeaponHUD>();
        hud?.Refresh(this);
    }

    private static WeaponDefinition CreateWeapon(
        string weaponName,
        float damage,
        float range,
        float rate,
        int magazine,
        int reserve,
        float spread,
        bool automatic)
    {
        WeaponDefinition definition = ScriptableObject.CreateInstance<WeaponDefinition>();
        definition.ConfigureRuntime(weaponName, damage, range, rate, magazine, reserve, spread, automatic);
        return definition;
    }

    private void OnDestroy()
    {
        for (int i = 0; i < weapons.Length; i++)
        {
            if (weapons[i] != null)
            {
                Destroy(weapons[i]);
            }
        }

        if (weaponMaterial != null) Destroy(weaponMaterial);
        if (polymerMaterial != null) Destroy(polymerMaterial);
        if (tracerMaterial != null) Destroy(tracerMaterial);
        if (rifleShot != null) Destroy(rifleShot);
        if (pistolShot != null) Destroy(pistolShot);
        if (reloadClick != null) Destroy(reloadClick);
    }
}
