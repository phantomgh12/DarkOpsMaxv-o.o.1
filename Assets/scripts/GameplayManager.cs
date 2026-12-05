using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameplayManager : MonoBehaviour
{
    private const int EnemyCount = 49;
    private const float FlightDuration = 5f;
    private const float ArenaSize = 200f;
    private const float InitialZoneRadius = 78f;
    private const float MinimumZoneRadius = 18f;
    private const float ZoneDelaySeconds = 35f;
    private const float ZoneShrinkSpeed = 0.22f;
    private const float ZoneDamagePerSecond = 8f;
    private const int PickupCount = 16;
    private static Sprite whiteSprite;

    [SerializeField] private GameObject characterPrefab;
    [SerializeField] private GameObject airplanePrefab;
    [SerializeField] private RuntimeAnimatorController idleAnimatorController;

    private readonly List<Enemies> enemies = new List<Enemies>();
    private readonly Queue<string> killFeedMessages = new Queue<string>();
    private Player player;
    private Airplane airplane;
    private GameAudioManager gameAudio;
    private Camera playerCamera;
    private Canvas hudCanvas;
    private Text healthText;
    private Text armorText;
    private Text staminaText;
    private Text aliveText;
    private Text killsText;
    private Text zoneText;
    private Text killFeedText;
    private Text damageDirectionText;
    private Text hitMarkerText;
    private Text flightText;
    private Text resultStatsText;
    private ControlTipsHUD controlTips;
    private TacticalRadar tacticalRadar;
    private KillStreakRewards killStreakRewards;
    private TacticalPingSystem tacticalPing;
    private Material hazardMaterial;
    private Image healthFill;
    private Image armorFill;
    private Image staminaFill;
    private Button ejectButton;
    private GameObject resultOverlay;
    private Text resultTitle;
    private GameObject mobileControls;
    private Material groundMaterial;
    private Material coverMaterial;
    private Material zoneMaterial;
    private LineRenderer zoneBoundary;
    private int aliveEnemies;
    private float currentZoneRadius = InitialZoneRadius;
    private float matchStartTime;
    private float nextZoneDamageTime;
    private float nextZoneWarningTime;
    private float damageIndicatorUntil;
    private float hitMarkerUntil;
    private bool matchStarted;
    private bool matchEnded;

    public bool IsMatchEnded => matchEnded;
    public bool IsMatchActive => matchStarted && !matchEnded;
    public int EnemyCountForRadar => enemies.Count;
    public float ElapsedMatchSeconds => matchStarted ? Time.time - matchStartTime : 0f;

    public Enemies GetEnemyForRadar(int index)
    {
        return index >= 0 && index < enemies.Count ? enemies[index] : null;
    }

    public void ShowControlTip(string message)
    {
        controlTips?.Notify(message);
    }

    public void RequestEject()
    {
        OnEjectPressed();
    }

    public void OnPlayerParry()
    {
        gameAudio?.Play(GameplayAudioCue.HeavyHit);
        ShowControlTip("PARRY SUCCESSFUL  /  COUNTERATTACK");
        AddKillFeedMessage("YOU PARRIED AN ATTACK");
    }

    public void ThrowGrenade(Player thrower, Vector3 position, Vector3 direction)
    {
        if (!IsMatchActive || thrower == null || !thrower.IsAlive)
        {
            return;
        }

        TacticalProjectile.Launch(this, thrower, position, direction);
        gameAudio?.Play(GameplayAudioCue.Swing);
        ShowControlTip("SHOCK GRENADE DEPLOYED");
    }

    public void PlaceTacticalPing(Camera sourceCamera)
    {
        if (!IsMatchActive || sourceCamera == null)
        {
            return;
        }

        Vector3 point = sourceCamera.transform.position + sourceCamera.transform.forward * 45f;
        if (Physics.Raycast(
                sourceCamera.transform.position,
                sourceCamera.transform.forward,
                out RaycastHit hit,
                100f,
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore))
        {
            point = hit.point;
        }

        if (tacticalPing != null)
        {
            Destroy(tacticalPing.gameObject);
        }

        tacticalPing = TacticalPingSystem.Place(point);
        ShowControlTip("TACTICAL PING PLACED  /  MARKER EXPIRES IN 10 SEC");
    }

    public void ScanNearbyHostiles()
    {
        if (!IsMatchActive || player == null)
        {
            return;
        }

        tacticalRadar?.RefreshNow();
        int visibleHostiles = 0;
        for (int i = 0; i < enemies.Count; i++)
        {
            Enemies enemy = enemies[i];
            if (enemy != null && enemy.IsAlive &&
                (enemy.transform.position - player.Root.position).sqrMagnitude <= 45f * 45f)
            {
                visibleHostiles++;
            }
        }

        ShowControlTip(visibleHostiles == 0
            ? "TACTICAL SCAN  /  NO HOSTILES NEARBY"
            : "TACTICAL SCAN  /  " + visibleHostiles + " HOSTILE" + (visibleHostiles == 1 ? "" : "S") + " NEARBY");
    }

    public bool IsEnemyInsideObjective(Vector3 position, float radius)
    {
        float radiusSquared = radius * radius;
        for (int i = 0; i < enemies.Count; i++)
        {
            Enemies enemy = enemies[i];
            if (enemy != null && enemy.IsAlive &&
                (enemy.transform.position - position).sqrMagnitude <= radiusSquared)
            {
                return true;
            }
        }

        return false;
    }

    public void SetObjectiveProgress(float progress, bool playerCapturing)
    {
        if (controlTips == null)
        {
            return;
        }

        controlTips.SetObjectiveStatus(playerCapturing
            ? "SECURING OBJECTIVE  /  " + Mathf.RoundToInt(progress * 100f) + "%"
            : "OBJECTIVE  /  SECURE THE CENTER");
    }

    public void OnObjectiveCaptured(Player capturer)
    {
        if (capturer == null || !capturer.IsAlive)
        {
            return;
        }

        capturer.GrantArmor(35f);
        gameAudio?.Play(GameplayAudioCue.Elimination);
        AddKillFeedMessage("YOU SECURED THE OBJECTIVE");
        ShowControlTip("OBJECTIVE SECURED  /  +35 ARMOR");
    }

    private void Start()
    {
        if (characterPrefab == null)
        {
            Debug.LogError("Gameplay requires the Character model asset to be assigned.", this);
            enabled = false;
            return;
        }

        EnsureEventSystem();
        CreateArena();
        gameAudio = GameAudioManager.Create(transform);
        player = CreatePlayer();
        SpawnEnemies();
        SpawnPickups();
        BuildHud();
        StartAirplaneSequence();
    }

    private void Update()
    {
        HandleEjectPointerFallback();
        if (matchStarted && !matchEnded)
        {
            UpdateDangerZone();
        }

        if (player != null && healthFill != null)
        {
            healthFill.fillAmount = player.Health / player.MaxHealth;
            healthText.text = "HEALTH  " + Mathf.CeilToInt(player.Health) + " / " + player.MaxHealth;
            armorFill.fillAmount = player.Armor / player.MaxArmor;
            armorText.text = "ARMOR  " + Mathf.CeilToInt(player.Armor) + " / " + player.MaxArmor;
            staminaFill.fillAmount = player.Stamina / player.MaxStamina;
            staminaText.text = "SPRINT";
            killsText.text = "ELIMINATIONS  " + player.Eliminations;
        }

        if (aliveText != null)
        {
            int alive = (player != null && player.IsAlive ? 1 : 0) + aliveEnemies;
            aliveText.text = "ALIVE  " + alive + " / " + (EnemyCount + 1);
        }

        UpdateCombatIndicators();
    }

    private void HandleEjectPointerFallback()
    {
        if (matchStarted || ejectButton == null || !ejectButton.gameObject.activeInHierarchy)
        {
            return;
        }

        Mouse mouse = Mouse.current;
        if (mouse == null || !mouse.leftButton.wasPressedThisFrame)
        {
            return;
        }

        Vector2 pointerPosition = mouse.position.ReadValue();
        RectTransform buttonRect = ejectButton.GetComponent<RectTransform>();
        if (RectTransformUtility.RectangleContainsScreenPoint(buttonRect, pointerPosition, null))
        {
            OnEjectPressed();
        }
    }

    private void OnDestroy()
    {
        if (groundMaterial != null)
        {
            Destroy(groundMaterial);
        }

        if (coverMaterial != null)
        {
            Destroy(coverMaterial);
        }

        if (zoneMaterial != null)
        {
            Destroy(zoneMaterial);
        }

        if (hazardMaterial != null)
        {
            Destroy(hazardMaterial);
        }
    }

    public Transform FindNearestTarget(Transform seeker, Enemies seekerEnemy)
    {
        Transform nearest = null;
        float nearestDistance = 75f * 75f;

        if (matchStarted && player != null && player.IsAlive)
        {
            float distance = (player.Root.position - seeker.position).sqrMagnitude;
            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                nearest = player.Root;
            }
        }

        for (int i = 0; i < enemies.Count; i++)
        {
            Enemies candidate = enemies[i];
            if (candidate == null || candidate == seekerEnemy || !candidate.IsAlive)
            {
                continue;
            }

            float distance = (candidate.transform.position - seeker.position).sqrMagnitude;
            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                nearest = candidate.transform;
            }
        }

        return nearest;
    }

    public void OnPlayerHealthChanged(Player damagedPlayer)
    {
        if (healthFill != null && damagedPlayer != null)
        {
            healthFill.fillAmount = damagedPlayer.Health / damagedPlayer.MaxHealth;
            healthText.text = "HEALTH  " + Mathf.CeilToInt(damagedPlayer.Health) + " / " + damagedPlayer.MaxHealth;
            armorFill.fillAmount = damagedPlayer.Armor / damagedPlayer.MaxArmor;
            armorText.text = "ARMOR  " + Mathf.CeilToInt(damagedPlayer.Armor) + " / " + damagedPlayer.MaxArmor;
        }
    }

    public void OnPlayerEliminated(Player eliminatedPlayer, Enemies killer)
    {
        if (matchEnded)
        {
            return;
        }

        AddKillFeedMessage(killer != null ? killer.name + " ELIMINATED YOU" : "THE ZONE ELIMINATED YOU");
        killStreakRewards?.RecordElimination(null);
        matchEnded = true;
        ShowMatchResult(false);
    }

    public void OnEnemyEliminated(Enemies eliminatedEnemy, Player attacker, Enemies enemyAttacker)
    {
        if (eliminatedEnemy != null && enemies.Remove(eliminatedEnemy))
        {
            aliveEnemies = Mathf.Max(0, aliveEnemies - 1);
            if (attacker != null)
            {
                attacker.RecordElimination();
                killStreakRewards?.RecordElimination(attacker);
            }
            string killerName = attacker != null
                ? "YOU"
                : enemyAttacker != null ? enemyAttacker.name : "COMBAT";
            AddKillFeedMessage(killerName + " ELIMINATED " + eliminatedEnemy.name);
            gameAudio?.Play(GameplayAudioCue.Elimination);
        }

        if (!matchEnded && matchStarted && aliveEnemies == 0 && player != null && player.IsAlive)
        {
            matchEnded = true;
            ShowMatchResult(true);
        }
    }

    public void OnPickupCollected(ArenaPickupType pickupType)
    {
        gameAudio?.Play(GameplayAudioCue.Pickup);
    }

    public void PlayCombatAudio(GameplayAudioCue cue)
    {
        gameAudio?.Play(cue);
    }

    public void OnPlayerAttackHit(bool headshot, bool charged, bool eliminated)
    {
        hitMarkerText.text = eliminated
            ? "ELIMINATION"
            : headshot ? "HEADSHOT" : charged ? "HEAVY HIT" : "HIT";
        hitMarkerText.color = eliminated || headshot
            ? new Color(1f, 0.76f, 0.18f, 1f)
            : Color.white;
        hitMarkerUntil = Time.time + 0.55f;
        hitMarkerText.enabled = true;

        if (!eliminated)
        {
            gameAudio?.Play(charged ? GameplayAudioCue.HeavyHit : GameplayAudioCue.Hit);
        }
    }

    public void ShowDamageIndicator(Vector3 sourcePosition)
    {
        if (player == null || damageDirectionText == null)
        {
            return;
        }

        Vector3 direction = sourcePosition - player.Root.position;
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.001f)
        {
            direction = -player.Root.forward;
        }

        float angle = Vector3.SignedAngle(player.Root.forward, direction.normalized, Vector3.up);
        string side = Mathf.Abs(angle) <= 45f
            ? "FRONT"
            : angle > 135f || angle < -135f
                ? "BEHIND"
                : angle > 0f ? "RIGHT" : "LEFT";
        damageDirectionText.text = "DAMAGE FROM " + side;
        damageDirectionText.color = new Color(1f, 0.28f, 0.25f, 1f);
        damageDirectionText.enabled = true;
        damageIndicatorUntil = Time.time + 1.15f;
    }

    private void EnsureEventSystem()
    {
        if (FindAnyObjectByType<EventSystem>() != null)
        {
            return;
        }

        GameObject eventSystemObject = new GameObject(
            "Gameplay EventSystem",
            typeof(EventSystem),
            typeof(InputSystemUIInputModule));
        eventSystemObject.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
    }

    private void CreateArena()
    {
        groundMaterial = CreateMaterial(new Color(0.19f, 0.27f, 0.2f, 1f));
        coverMaterial = CreateMaterial(new Color(0.3f, 0.31f, 0.28f, 1f));
        TacticalTextureLibrary.Apply(groundMaterial, "WetTarmac", new Vector2(8f, 8f));
        TacticalTextureLibrary.Apply(coverMaterial, "ConcretePanel", new Vector2(2f, 2f));

        GameObject ground = GameObject.Find("Ground");
        if (ground == null) ground = GameObject.Find("Ground Plane");
        if (ground == null) ground = GameObject.Find("Arena Ground");

        if (ground == null)
        {
            ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Arena Ground";
            ground.transform.position = Vector3.zero;
            ground.transform.localScale = Vector3.one * (ArenaSize / 10f);
            ground.GetComponent<Renderer>().sharedMaterial = groundMaterial;
        }
        else
        {
            if (ground.GetComponent<Collider>() == null)
            {
                ground.AddComponent<BoxCollider>();
            }

            Renderer renderer = ground.GetComponent<Renderer>();
            if (renderer != null && renderer.sharedMaterial == null)
            {
                renderer.sharedMaterial = groundMaterial;
            }
        }

        CreateCover();
        CreateObjective();
        CreateHazards();
        CreateZoneBoundary();
    }

    private void CreateCover()
    {
        for (int i = 0; i < 10; i++)
        {
            float angle = i * Mathf.PI * 2f / 10f;
            float radius = 54f + (i % 2) * 7f;
            GameObject cover = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cover.name = "Arena Cover " + (i + 1).ToString("00");
            cover.transform.position = new Vector3(Mathf.Cos(angle) * radius, 1.25f, Mathf.Sin(angle) * radius);
            cover.transform.localScale = new Vector3(5f, 2.5f, 4f);
            cover.transform.rotation = Quaternion.Euler(0f, -angle * Mathf.Rad2Deg, 0f);
            cover.GetComponent<Renderer>().sharedMaterial = coverMaterial;
            cover.AddComponent<DestructibleCover>();
        }
    }

    private void CreateObjective()
    {
        GameObject objectiveObject = new GameObject("Central Capture Objective");
        objectiveObject.transform.position = new Vector3(0f, 0.08f, 0f);
        objectiveObject.AddComponent<TacticalObjective>().Initialize(this);

        GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        marker.name = "Objective Beacon Visual";
        marker.transform.SetParent(objectiveObject.transform, false);
        marker.transform.localPosition = Vector3.up * 0.25f;
        marker.transform.localScale = new Vector3(0.65f, 0.08f, 0.65f);
        Collider markerCollider = marker.GetComponent<Collider>();
        if (markerCollider != null)
        {
            Destroy(markerCollider);
        }

        marker.GetComponent<Renderer>().sharedMaterial = coverMaterial;
    }

    private void CreateHazards()
    {
        hazardMaterial = CreateMaterial(new Color(0.84f, 0.19f, 0.08f, 0.75f));
        Vector3[] positions =
        {
            new Vector3(-28f, 0.08f, 24f),
            new Vector3(34f, 0.08f, -30f)
        };
        for (int i = 0; i < positions.Length; i++)
        {
            GameObject hazard = new GameObject("Thermal Hazard " + (i + 1));
            hazard.transform.position = positions[i];
            hazard.AddComponent<ArenaHazard>().Initialize(this, 4.5f);
            GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            visual.name = "Hazard Field Visual";
            visual.transform.SetParent(hazard.transform, false);
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localScale = new Vector3(9f, 0.04f, 9f);
            Collider visualCollider = visual.GetComponent<Collider>();
            if (visualCollider != null)
            {
                Destroy(visualCollider);
            }

            visual.GetComponent<Renderer>().sharedMaterial = hazardMaterial;
            hazard.GetComponent<ArenaHazard>().SetVisual(visual.transform);
        }
    }

    private Player CreatePlayer()
    {
        Transform cameraTransform = null;
        Camera mainCamera = Camera.main;
        if (mainCamera == null)
        {
            GameObject cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            cameraObject.tag = "MainCamera";
            mainCamera = cameraObject.GetComponent<Camera>();
        }

        cameraTransform = mainCamera.transform;
        GameObject actor = new GameObject("Player");
        actor.transform.position = new Vector3(-60f, 85f, 0f);

        InstantiateCharacterModel(actor.transform, "Player Character");
        CreateController(actor);
        CreateHeadHitbox(actor.transform);

        cameraTransform.SetParent(actor.transform, false);
        cameraTransform.localPosition = new Vector3(0f, 2.35f, -5.5f);
        cameraTransform.localRotation = Quaternion.Euler(28f, 0f, 0f);
        playerCamera = mainCamera;

        Player playerController = actor.AddComponent<Player>();
        playerController.InitializeForMatch(this, idleAnimatorController);
        playerController.SetInPlane(true);
        WorldNameTag.Create(actor.transform, PlayerPrefs.GetString("PlayerName", "YOU"), Color.white, playerCamera);
        return playerController;
    }

    private void SpawnEnemies()
    {
        for (int i = 0; i < EnemyCount; i++)
        {
            float angle = i * 137.50776f * Mathf.Deg2Rad;
            float radius = 16f + 31f * Mathf.Sqrt((i + 1f) / EnemyCount);
            Vector3 position = new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
            GameObject actor = new GameObject("Enemy " + (i + 1).ToString("00"));
            actor.transform.position = position;

            InstantiateCharacterModel(actor.transform, "Character Model");
            CharacterController controller = CreateController(actor);
            CreateHeadHitbox(actor.transform);

            Enemies enemy = actor.AddComponent<Enemies>();
            EnemyArchetype archetype = (EnemyArchetype)(i % 3);
            enemy.Initialize(this, controller, idleAnimatorController, archetype);
            string label = archetype.ToString().ToUpperInvariant() + " " + (i + 1).ToString("00");
            WorldNameTag.Create(actor.transform, label, new Color(1f, 0.82f, 0.72f), playerCamera);
            enemies.Add(enemy);
        }

        aliveEnemies = enemies.Count;
    }

    private void SpawnPickups()
    {
        for (int i = 0; i < PickupCount; i++)
        {
            ArenaPickupType pickupType = i % 2 == 0 ? ArenaPickupType.Medkit : ArenaPickupType.Armor;
            PrimitiveType shape = pickupType == ArenaPickupType.Medkit ? PrimitiveType.Sphere : PrimitiveType.Cube;
            GameObject pickup = GameObject.CreatePrimitive(shape);
            pickup.name = pickupType == ArenaPickupType.Medkit ? "Medkit Pickup" : "Armor Pickup";
            pickup.layer = LayerMask.NameToLayer("Ignore Raycast");
            Vector2 point = Random.insideUnitCircle * 45f;
            pickup.transform.position = new Vector3(point.x, 0.75f, point.y);
            pickup.transform.localScale = pickupType == ArenaPickupType.Medkit
                ? new Vector3(0.65f, 0.65f, 0.65f)
                : new Vector3(0.7f, 0.7f, 0.7f);

            Collider pickupCollider = pickup.GetComponent<Collider>();
            pickupCollider.isTrigger = true;
            Rigidbody pickupBody = pickup.AddComponent<Rigidbody>();
            pickupBody.isKinematic = true;
            pickupBody.useGravity = false;

            Renderer pickupRenderer = pickup.GetComponent<Renderer>();
            pickupRenderer.material.color = pickupType == ArenaPickupType.Medkit
                ? new Color(0.2f, 0.95f, 0.38f)
                : new Color(0.2f, 0.72f, 1f);

            pickup.AddComponent<ArenaPickup>().Initialize(pickupType, this);
        }
    }

    private void CreateZoneBoundary()
    {
        GameObject boundaryObject = new GameObject("Safe Zone Boundary");
        zoneBoundary = boundaryObject.AddComponent<LineRenderer>();
        zoneBoundary.useWorldSpace = true;
        zoneBoundary.loop = true;
        zoneBoundary.positionCount = 72;
        zoneBoundary.widthMultiplier = 0.45f;
        zoneBoundary.startColor = new Color(1f, 0.36f, 0.1f, 0.9f);
        zoneBoundary.endColor = zoneBoundary.startColor;
        Shader shader = Shader.Find("Sprites/Default");
        if (shader == null)
        {
            shader = Shader.Find("Unlit/Color");
        }

        if (shader != null)
        {
            zoneMaterial = new Material(shader);
            zoneMaterial.color = zoneBoundary.startColor;
            zoneBoundary.sharedMaterial = zoneMaterial;
        }

        zoneBoundary.enabled = false;
        UpdateZoneBoundary();
    }

    private void UpdateZoneBoundary()
    {
        if (zoneBoundary == null)
        {
            return;
        }

        for (int i = 0; i < zoneBoundary.positionCount; i++)
        {
            float angle = i * Mathf.PI * 2f / zoneBoundary.positionCount;
            zoneBoundary.SetPosition(
                i,
                new Vector3(Mathf.Cos(angle) * currentZoneRadius, 0.12f, Mathf.Sin(angle) * currentZoneRadius));
        }
    }

    private void UpdateDangerZone()
    {
        float elapsed = Time.time - matchStartTime;
        if (elapsed < ZoneDelaySeconds)
        {
            zoneText.text = "ZONE CLOSING IN  " + FormatTime(ZoneDelaySeconds - elapsed);
            zoneText.color = new Color(1f, 0.82f, 0.25f, 1f);
            return;
        }

        currentZoneRadius = Mathf.Max(
            MinimumZoneRadius,
            InitialZoneRadius - (elapsed - ZoneDelaySeconds) * ZoneShrinkSpeed);
        UpdateZoneBoundary();

        if (currentZoneRadius > MinimumZoneRadius && Time.time >= nextZoneWarningTime)
        {
            gameAudio?.Play(GameplayAudioCue.ZoneWarning);
            nextZoneWarningTime = Time.time + 30f;
        }

        if (player == null || !player.IsAlive)
        {
            return;
        }

        Vector3 playerPosition = player.Root.position;
        float distanceFromCenter = new Vector2(playerPosition.x, playerPosition.z).magnitude;
        bool outsideZone = distanceFromCenter > currentZoneRadius;
        zoneText.text = outsideZone
            ? "OUTSIDE SAFE ZONE"
            : "SAFE ZONE  " + Mathf.RoundToInt(currentZoneRadius) + "m";
        zoneText.color = outsideZone
            ? new Color(1f, 0.28f, 0.25f, 1f)
            : new Color(0.45f, 0.95f, 0.52f, 1f);

        if (Time.time < nextZoneDamageTime)
        {
            return;
        }

        nextZoneDamageTime = Time.time + 1f;
        if (outsideZone)
        {
            player.ReceiveDamage(ZoneDamagePerSecond, false, new Vector3(0f, playerPosition.y, 0f), null);
        }

        for (int i = enemies.Count - 1; i >= 0; i--)
        {
            Enemies enemy = enemies[i];
            if (enemy == null || !enemy.IsAlive)
            {
                continue;
            }

            Vector3 enemyPosition = enemy.transform.position;
            if (new Vector2(enemyPosition.x, enemyPosition.z).sqrMagnitude > currentZoneRadius * currentZoneRadius)
            {
                enemy.ReceiveDamage(ZoneDamagePerSecond, false, null);
            }
        }
    }

    private void UpdateCombatIndicators()
    {
        if (hitMarkerText != null && hitMarkerText.enabled)
        {
            if (Time.time >= hitMarkerUntil)
            {
                hitMarkerText.enabled = false;
            }
            else
            {
                Color color = hitMarkerText.color;
                color.a = Mathf.Clamp01((hitMarkerUntil - Time.time) / 0.55f);
                hitMarkerText.color = color;
            }
        }

        if (damageDirectionText != null && damageDirectionText.enabled)
        {
            if (Time.time >= damageIndicatorUntil)
            {
                damageDirectionText.enabled = false;
            }
            else
            {
                Color color = damageDirectionText.color;
                color.a = Mathf.Clamp01((damageIndicatorUntil - Time.time) / 1.15f);
                damageDirectionText.color = color;
            }
        }
    }

    private void AddKillFeedMessage(string message)
    {
        if (killFeedText == null)
        {
            return;
        }

        while (killFeedMessages.Count >= 4)
        {
            killFeedMessages.Dequeue();
        }

        killFeedMessages.Enqueue(message);
        killFeedText.text = string.Join("\n", killFeedMessages.ToArray());
    }

    private static string FormatTime(float seconds)
    {
        int totalSeconds = Mathf.Max(0, Mathf.CeilToInt(seconds));
        return string.Format("{0:00}:{1:00}", totalSeconds / 60, totalSeconds % 60);
    }

    private void InstantiateCharacterModel(Transform parent, string instanceName)
    {
        GameObject model = Instantiate(characterPrefab, parent);
        model.name = instanceName;
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.identity;

        Renderer[] renderers = model.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
        {
            Debug.LogWarning("The Character asset has no visible Renderer components.", model);
            return;
        }

        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
        {
            bounds.Encapsulate(renderers[i].bounds);
        }

        if (bounds.size.y > 0.01f)
        {
            model.transform.localScale *= 1.8f / bounds.size.y;
        }

        bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
        {
            bounds.Encapsulate(renderers[i].bounds);
        }

        model.transform.position += Vector3.down * (bounds.min.y - parent.position.y);
    }

    private static CharacterController CreateController(GameObject actor)
    {
        CharacterController controller = actor.AddComponent<CharacterController>();
        controller.height = 1.8f;
        controller.radius = 0.35f;
        controller.center = Vector3.up * 0.9f;
        controller.stepOffset = 0.3f;
        controller.slopeLimit = 45f;
        return controller;
    }

    private static void CreateHeadHitbox(Transform actor)
    {
        GameObject head = new GameObject("HeadHitbox");
        head.transform.SetParent(actor, false);
        head.transform.localPosition = Vector3.up * 1.55f;
        SphereCollider collider = head.AddComponent<SphereCollider>();
        collider.isTrigger = true;
        collider.radius = 0.24f;
    }

    private void BuildHud()
    {
        GameObject canvasObject = new GameObject(
            "Gameplay HUD",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster));
        hudCanvas = canvasObject.GetComponent<Canvas>();
        hudCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        hudCanvas.sortingOrder = 20;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        BuildHealthHud(canvasObject.transform);
        aliveText = CreateText(canvasObject.transform, "Alive Count", "ALIVE  50 / 50", 26, TextAnchor.MiddleRight);
        SetAnchors(aliveText.rectTransform, new Vector2(0.74f, 0.93f), new Vector2(0.97f, 0.985f));
        killsText = CreateText(canvasObject.transform, "Elimination Count", "ELIMINATIONS  0", 22, TextAnchor.MiddleRight);
        SetAnchors(killsText.rectTransform, new Vector2(0.74f, 0.87f), new Vector2(0.97f, 0.93f));
        zoneText = CreateText(canvasObject.transform, "Safe Zone Status", "ZONE CLOSING IN  00:35", 23, TextAnchor.MiddleCenter);
        SetAnchors(zoneText.rectTransform, new Vector2(0.35f, 0.83f), new Vector2(0.65f, 0.88f));
        flightText = CreateText(canvasObject.transform, "Flight Status", "AIRCRAFT INBOUND", 24, TextAnchor.MiddleCenter);
        SetAnchors(flightText.rectTransform, new Vector2(0.38f, 0.9f), new Vector2(0.62f, 0.96f));

        CreateCrosshair(canvasObject.transform);
        hitMarkerText = CreateText(canvasObject.transform, "Hit Marker", "HIT", 26, TextAnchor.MiddleCenter);
        SetAnchors(hitMarkerText.rectTransform, new Vector2(0.43f, 0.54f), new Vector2(0.57f, 0.6f));
        hitMarkerText.enabled = false;
        damageDirectionText = CreateText(canvasObject.transform, "Damage Direction", "DAMAGE FROM FRONT", 24, TextAnchor.MiddleCenter);
        SetAnchors(damageDirectionText.rectTransform, new Vector2(0.34f, 0.46f), new Vector2(0.66f, 0.51f));
        damageDirectionText.enabled = false;
        killFeedText = CreateText(canvasObject.transform, "Elimination Feed", string.Empty, 18, TextAnchor.UpperRight);
        SetAnchors(killFeedText.rectTransform, new Vector2(0.72f, 0.68f), new Vector2(0.97f, 0.84f));
        killFeedText.horizontalOverflow = HorizontalWrapMode.Wrap;
        killFeedText.verticalOverflow = VerticalWrapMode.Overflow;
        CreateCombatTip(canvasObject.transform);
        controlTips = canvasObject.AddComponent<ControlTipsHUD>();
        controlTips.Initialize(canvasObject.transform);
        tacticalRadar = canvasObject.AddComponent<TacticalRadar>();
        tacticalRadar.Initialize(canvasObject.transform, this, player);
        WeaponHUD.CreateForPlayer(player, player.Weapons, canvasObject.transform);
        BattleCardHUD.Create(canvasObject.transform, player, this);
        killStreakRewards = gameObject.AddComponent<KillStreakRewards>();
        killStreakRewards.Initialize(this);

        ejectButton = CreateButton(canvasObject.transform, "EJECT TEST", new Vector2(0.4f, 0.07f), new Vector2(0.6f, 0.15f), OnEjectPressed);
        ejectButton.gameObject.SetActive(false);
        BuildMatchResultOverlay(canvasObject.transform);
        BuildMobileControls(canvasObject.transform);
    }

    private void BuildHealthHud(Transform parent)
    {
        Image panel = CreateImage("Health Panel", parent, new Color(0.025f, 0.035f, 0.045f, 0.82f));
        SetAnchors(panel.rectTransform, new Vector2(0.025f, 0.83f), new Vector2(0.25f, 0.98f));
        healthText = CreateText(panel.transform, "Health Label", "HEALTH  100 / 100", 20, TextAnchor.MiddleLeft);
        SetAnchors(healthText.rectTransform, new Vector2(0.06f, 0.72f), new Vector2(0.94f, 0.96f));

        Image healthTrack = CreateImage("Health Track", panel.transform, new Color(0.08f, 0.09f, 0.1f, 1f));
        SetAnchors(healthTrack.rectTransform, new Vector2(0.06f, 0.62f), new Vector2(0.94f, 0.7f));
        healthFill = CreateImage("Health Fill", healthTrack.transform, new Color(0.83f, 0.12f, 0.16f, 1f));
        healthFill.type = Image.Type.Filled;
        healthFill.fillMethod = Image.FillMethod.Horizontal;
        healthFill.fillOrigin = (int)Image.OriginHorizontal.Left;
        healthFill.fillAmount = 1f;
        SetAnchors(healthFill.rectTransform, Vector2.zero, Vector2.one);

        armorText = CreateText(panel.transform, "Armor Label", "ARMOR  0 / 100", 20, TextAnchor.MiddleLeft);
        SetAnchors(armorText.rectTransform, new Vector2(0.06f, 0.27f), new Vector2(0.94f, 0.55f));
        Image armorTrack = CreateImage("Armor Track", panel.transform, new Color(0.08f, 0.09f, 0.1f, 1f));
        SetAnchors(armorTrack.rectTransform, new Vector2(0.06f, 0.12f), new Vector2(0.94f, 0.22f));
        armorFill = CreateImage("Armor Fill", armorTrack.transform, new Color(0.16f, 0.68f, 1f, 1f));
        armorFill.type = Image.Type.Filled;
        armorFill.fillMethod = Image.FillMethod.Horizontal;
        armorFill.fillOrigin = (int)Image.OriginHorizontal.Left;
        armorFill.fillAmount = 0f;
        SetAnchors(armorFill.rectTransform, Vector2.zero, Vector2.one);

        Image staminaPanel = CreateImage("Stamina Panel", parent, new Color(0.025f, 0.035f, 0.045f, 0.82f));
        SetAnchors(staminaPanel.rectTransform, new Vector2(0.025f, 0.12f), new Vector2(0.25f, 0.17f));
        staminaText = CreateText(staminaPanel.transform, "Stamina Label", "SPRINT", 16, TextAnchor.MiddleLeft);
        SetAnchors(staminaText.rectTransform, new Vector2(0.04f, 0.08f), new Vector2(0.3f, 0.92f));
        Image staminaTrack = CreateImage("Stamina Track", staminaPanel.transform, new Color(0.08f, 0.09f, 0.1f, 1f));
        SetAnchors(staminaTrack.rectTransform, new Vector2(0.34f, 0.3f), new Vector2(0.96f, 0.7f));
        staminaFill = CreateImage("Stamina Fill", staminaTrack.transform, new Color(1f, 0.76f, 0.16f, 1f));
        staminaFill.type = Image.Type.Filled;
        staminaFill.fillMethod = Image.FillMethod.Horizontal;
        staminaFill.fillOrigin = (int)Image.OriginHorizontal.Left;
        staminaFill.fillAmount = 1f;
        SetAnchors(staminaFill.rectTransform, Vector2.zero, Vector2.one);
    }

    private void CreateCrosshair(Transform parent)
    {
        Color color = new Color(1f, 1f, 1f, 0.95f);
        CreateCrosshairLine(parent, "Crosshair Top", new Vector2(0.499f, 0.512f), new Vector2(0.501f, 0.526f), color);
        CreateCrosshairLine(parent, "Crosshair Bottom", new Vector2(0.499f, 0.474f), new Vector2(0.501f, 0.488f), color);
        CreateCrosshairLine(parent, "Crosshair Left", new Vector2(0.486f, 0.499f), new Vector2(0.497f, 0.501f), color);
        CreateCrosshairLine(parent, "Crosshair Right", new Vector2(0.503f, 0.499f), new Vector2(0.514f, 0.501f), color);
    }

    private void CreateCrosshairLine(Transform parent, string objectName, Vector2 min, Vector2 max, Color color)
    {
        Image line = CreateImage(objectName, parent, color);
        SetAnchors(line.rectTransform, min, max);
    }

    private void CreateCombatTip(Transform parent)
    {
        Image panel = CreateImage("Combat Tip Panel", parent, new Color(0.025f, 0.035f, 0.045f, 0.76f));
        SetAnchors(panel.rectTransform, new Vector2(0.73f, 0.035f), new Vector2(0.975f, 0.12f));
        Text tip = CreateText(
            panel.transform,
            "Combat Controls",
            "SHIFT SPRINT  ·  LMB FIRE  ·  RMB AIM  ·  R RELOAD\nWASD MOVE  ·  SPACE JUMP / DEPLOY  ·  E DODGE / DROP  ·  F MELEE  ·  G GRENADE",
            19,
            TextAnchor.MiddleLeft);
        SetAnchors(tip.rectTransform, new Vector2(0.05f, 0.08f), new Vector2(0.95f, 0.92f));
        tip.resizeTextForBestFit = true;
        tip.resizeTextMinSize = 12;
        tip.resizeTextMaxSize = 19;
    }

    private void BuildMatchResultOverlay(Transform parent)
    {
        resultOverlay = new GameObject("Match Result Overlay", typeof(RectTransform));
        resultOverlay.transform.SetParent(parent, false);
        RectTransform overlayRect = resultOverlay.GetComponent<RectTransform>();
        SetAnchors(overlayRect, Vector2.zero, Vector2.one);

        Image dimmer = CreateImage("Result Dimmer", resultOverlay.transform, new Color(0f, 0f, 0f, 0.82f));
        SetAnchors(dimmer.rectTransform, Vector2.zero, Vector2.one);

        Image panel = CreateImage("Result Panel", resultOverlay.transform, new Color(0.045f, 0.055f, 0.07f, 0.98f));
        SetAnchors(panel.rectTransform, new Vector2(0.25f, 0.22f), new Vector2(0.75f, 0.78f));
        resultTitle = CreateText(panel.transform, "Result Title", "BOOYAH!", 64, TextAnchor.MiddleCenter);
        SetAnchors(resultTitle.rectTransform, new Vector2(0.06f, 0.72f), new Vector2(0.94f, 0.94f));

        Text resultSubtext = CreateText(panel.transform, "Result Subtext", "LAST OPERATOR STANDING", 25, TextAnchor.MiddleCenter);
        SetAnchors(resultSubtext.rectTransform, new Vector2(0.06f, 0.59f), new Vector2(0.94f, 0.73f));
        resultStatsText = CreateText(panel.transform, "Match Statistics", string.Empty, 22, TextAnchor.MiddleCenter);
        SetAnchors(resultStatsText.rectTransform, new Vector2(0.06f, 0.27f), new Vector2(0.94f, 0.57f));

        Button lobbyButton = CreateButton(panel.transform, "LOBBY", new Vector2(0.1f, 0.07f), new Vector2(0.44f, 0.24f), ReturnToLobby);
        lobbyButton.transform.SetAsLastSibling();
        Button retryButton = CreateButton(
            panel.transform,
            "RETRY",
            new Vector2(0.56f, 0.07f),
            new Vector2(0.9f, 0.24f),
            RetryMatch);
        retryButton.transform.SetAsLastSibling();
        resultOverlay.SetActive(false);
    }

    private void BuildMobileControls(Transform parent)
    {
        mobileControls = new GameObject("Mobile Controls", typeof(RectTransform));
        mobileControls.transform.SetParent(parent, false);
        SetAnchors(mobileControls.GetComponent<RectTransform>(), Vector2.zero, Vector2.one);

        Image lookArea = CreateImage("Touch Look Area", mobileControls.transform, new Color(1f, 1f, 1f, 0.015f));
        lookArea.raycastTarget = true;
        SetAnchors(lookArea.rectTransform, new Vector2(0.52f, 0.18f), new Vector2(0.98f, 0.85f));
        EventTrigger lookTrigger = lookArea.gameObject.AddComponent<EventTrigger>();
        AddTrigger(lookTrigger, EventTriggerType.Drag, eventData => player.AddMobileLookDelta(eventData.delta));

        Image stick = CreateImage("Movement Joystick", mobileControls.transform, new Color(0.04f, 0.06f, 0.08f, 0.64f));
        SetAnchors(stick.rectTransform, new Vector2(0.035f, 0.06f), new Vector2(0.2f, 0.34f));
        EventTrigger stickTrigger = stick.gameObject.AddComponent<EventTrigger>();
        Image knob = CreateImage("Joystick Knob", stick.transform, new Color(0.9f, 0.92f, 0.95f, 0.74f));
        SetAnchors(knob.rectTransform, new Vector2(0.32f, 0.32f), new Vector2(0.68f, 0.68f));
        AddTrigger(stickTrigger, EventTriggerType.PointerDown, eventData => UpdateJoystick(stick.rectTransform, knob.rectTransform, eventData));
        AddTrigger(stickTrigger, EventTriggerType.Drag, eventData => UpdateJoystick(stick.rectTransform, knob.rectTransform, eventData));
        AddTrigger(stickTrigger, EventTriggerType.PointerUp, eventData =>
        {
            knob.rectTransform.anchoredPosition = Vector2.zero;
            player.SetMobileMovement(Vector2.zero);
        });

        CreateMobileButton(mobileControls.transform, "JUMP", new Vector2(0.83f, 0.08f), new Vector2(0.96f, 0.21f), player.RequestJump);
        CreateMobileButton(mobileControls.transform, "CROUCH", new Vector2(0.68f, 0.08f), new Vector2(0.81f, 0.21f), player.ToggleCrouch);
        CreateMobileButton(mobileControls.transform, "FIST", new Vector2(0.83f, 0.23f), new Vector2(0.96f, 0.36f), player.RequestPunch);
        CreateMobileButton(mobileControls.transform, "HEAVY", new Vector2(0.68f, 0.23f), new Vector2(0.81f, 0.36f), player.RequestChargedPunch);
        CreateMobileHoldButton(
            mobileControls.transform,
            "SPRINT",
            new Vector2(0.68f, 0.38f),
            new Vector2(0.81f, 0.51f),
            player.SetMobileSprinting);
        mobileControls.SetActive(Application.isMobilePlatform || SystemInfo.deviceType == DeviceType.Handheld);
    }

    private void UpdateJoystick(RectTransform background, RectTransform knob, PointerEventData eventData)
    {
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                background,
                eventData.position,
                eventData.pressEventCamera,
                out Vector2 localPoint))
        {
            return;
        }

        float radius = background.rect.width * 0.38f;
        Vector2 value = Vector2.ClampMagnitude(localPoint / Mathf.Max(1f, radius), 1f);
        knob.anchoredPosition = value * radius;
        player.SetMobileMovement(value);
    }

    private void CreateMobileButton(
        Transform parent,
        string label,
        Vector2 anchorMin,
        Vector2 anchorMax,
        UnityEngine.Events.UnityAction action)
    {
        Button button = CreateButton(parent, label, anchorMin, anchorMax, action);
        button.GetComponent<Image>().color = new Color(0.08f, 0.1f, 0.13f, 0.76f);
        Text text = button.GetComponentInChildren<Text>();
        text.fontSize = 18;
        text.resizeTextForBestFit = true;
    }

    private void CreateMobileHoldButton(
        Transform parent,
        string label,
        Vector2 anchorMin,
        Vector2 anchorMax,
        System.Action<bool> stateChanged)
    {
        Button button = CreateButton(parent, label, anchorMin, anchorMax, () => { });
        button.GetComponent<Image>().color = new Color(0.08f, 0.1f, 0.13f, 0.76f);
        Text text = button.GetComponentInChildren<Text>();
        text.fontSize = 18;
        text.resizeTextForBestFit = true;

        EventTrigger trigger = button.gameObject.AddComponent<EventTrigger>();
        AddTrigger(trigger, EventTriggerType.PointerDown, eventData => stateChanged(true));
        AddTrigger(trigger, EventTriggerType.PointerUp, eventData => stateChanged(false));
        AddTrigger(trigger, EventTriggerType.PointerExit, eventData => stateChanged(false));
    }

    private void StartAirplaneSequence()
    {
        GameObject planeObject = FindExistingAirplane();
        if (planeObject == null)
        {
            if (airplanePrefab == null)
            {
                Debug.LogError("No airplane object is in Gameplay and the Airplane model asset is not assigned.", this);
                enabled = false;
                return;
            }

            planeObject = Instantiate(airplanePrefab);
            planeObject.name = "Airplane";
            FitAirplaneModel(planeObject.transform);
        }

        airplane = planeObject.GetComponent<Airplane>();
        if (airplane == null)
        {
            airplane = planeObject.AddComponent<Airplane>();
        }

        airplane.BeginFlight(
            player.Root,
            new Vector3(-40f, 85f, 0f),
            new Vector3(40f, 85f, 0f),
            FlightDuration,
            OnFlightComplete);
    }

    private static void FitAirplaneModel(Transform plane)
    {
        Renderer[] renderers = plane.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
        {
            Debug.LogWarning("The Airplane model has no visible Renderer components.", plane);
            return;
        }

        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
        {
            bounds.Encapsulate(renderers[i].bounds);
        }

        float largestDimension = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
        if (largestDimension > 0.01f)
        {
            plane.localScale *= 14f / largestDimension;
        }
    }

    private GameObject FindExistingAirplane()
    {
        Airplane existing = FindAnyObjectByType<Airplane>();
        if (existing != null)
        {
            return existing.gameObject;
        }

        GameObject[] sceneObjects = FindObjectsByType<GameObject>();
        for (int i = 0; i < sceneObjects.Length; i++)
        {
            string objectName = sceneObjects[i].name.ToLowerInvariant();
            if (objectName.Contains("airplane") || objectName.Contains("air plane"))
            {
                return sceneObjects[i];
            }
        }

        return null;
    }

    private void OnFlightComplete()
    {
        flightText.text = "SPACE / E  OR CLICK TO DROP";
        ejectButton.gameObject.SetActive(true);
        ejectButton.transform.SetAsLastSibling();
    }

    private void OnEjectPressed()
    {
        if (airplane == null || player == null || matchStarted)
        {
            return;
        }

        Vector3 aircraftVelocity = airplane.EjectRider();
        player.BeginFall(aircraftVelocity);
        matchStarted = true;
        matchStartTime = Time.time;
        currentZoneRadius = InitialZoneRadius;
        nextZoneDamageTime = Time.time;
        nextZoneWarningTime = Time.time + ZoneDelaySeconds;
        zoneBoundary.enabled = true;
        UpdateZoneBoundary();
        flightText.text = "DROP IN  /  SURVIVE";
        ejectButton.gameObject.SetActive(false);

        for (int i = 0; i < enemies.Count; i++)
        {
            if (enemies[i] != null)
            {
                enemies[i].SetCombatActive(true);
            }
        }
    }

    private void ShowMatchResult(bool victory)
    {
        if (resultOverlay == null)
        {
            return;
        }

        resultTitle.text = victory ? "BOOYAH!" : "ELIMINATED";
        resultTitle.color = victory ? new Color(1f, 0.76f, 0.18f) : new Color(0.92f, 0.22f, 0.26f);
        Text subtext = resultTitle.transform.parent.Find("Result Subtext").GetComponent<Text>();
        subtext.text = victory ? "LAST OPERATOR STANDING" : "RETURN TO THE LOBBY AND TRY AGAIN";
        resultStatsText.text = string.Format(
            "ELIMINATIONS  {0}     PICKUPS  {1}\nDAMAGE DEALT  {2:0}     DAMAGE TAKEN  {3:0}\nSURVIVAL TIME  {4}",
            player.Eliminations,
            player.PickupsCollected,
            player.DamageDealt,
            player.DamageTaken,
            FormatTime(matchStarted ? Time.time - matchStartTime : 0f));
        PlayerStatsPersistence.RecordMatch(player, victory, matchStarted ? Time.time - matchStartTime : 0f);
        if (victory)
        {
            player.TriggerAnimation(CombatAnimationState.Victory);
        }

        resultOverlay.SetActive(true);
        resultOverlay.transform.SetAsLastSibling();
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        gameAudio?.Play(victory ? GameplayAudioCue.Victory : GameplayAudioCue.Defeat);
    }

    private void ReturnToLobby()
    {
        SceneManager.LoadScene("Lobby");
    }

    private void RetryMatch()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    private static Material CreateMaterial(Color color)
    {
        Shader shader = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline == null
            ? Shader.Find("Standard")
            : Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
        {
            Debug.LogError("No compatible shader is available for the gameplay arena.");
            return null;
        }

        Material material = new Material(shader);
        material.color = color;
        return material;
    }

    private static Image CreateImage(string objectName, Transform parent, Color color)
    {
        GameObject imageObject = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image));
        imageObject.transform.SetParent(parent, false);
        Image image = imageObject.GetComponent<Image>();
        image.sprite = GetWhiteSprite();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static Sprite GetWhiteSprite()
    {
        if (whiteSprite == null)
        {
            whiteSprite = Sprite.Create(
                Texture2D.whiteTexture,
                new Rect(0f, 0f, 1f, 1f),
                new Vector2(0.5f, 0.5f));
        }

        return whiteSprite;
    }

    private static Text CreateText(Transform parent, string objectName, string value, int fontSize, TextAnchor alignment)
    {
        GameObject textObject = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Text));
        textObject.transform.SetParent(parent, false);
        Text text = textObject.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontStyle = FontStyle.Bold;
        text.fontSize = fontSize;
        text.alignment = alignment;
        text.color = Color.white;
        text.text = value;
        text.raycastTarget = false;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        Shadow shadow = textObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.75f);
        shadow.effectDistance = new Vector2(1f, -1f);
        return text;
    }

    private static Button CreateButton(
        Transform parent,
        string label,
        Vector2 anchorMin,
        Vector2 anchorMax,
        UnityEngine.Events.UnityAction action)
    {
        Image image = CreateImage(label + " Button", parent, new Color(0.78f, 0.1f, 0.15f, 0.96f));
        SetAnchors(image.rectTransform, anchorMin, anchorMax);
        image.raycastTarget = true;
        Button button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        button.onClick.AddListener(action);

        Text text = CreateText(image.transform, label + " Label", label, 30, TextAnchor.MiddleCenter);
        SetAnchors(text.rectTransform, new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.96f));
        return button;
    }

    private static void AddTrigger(
        EventTrigger trigger,
        EventTriggerType eventType,
        System.Action<PointerEventData> callback)
    {
        EventTrigger.Entry entry = new EventTrigger.Entry { eventID = eventType };
        entry.callback.AddListener(data => callback((PointerEventData)data));
        trigger.triggers.Add(entry);
    }

    private static void SetAnchors(RectTransform rectTransform, Vector2 anchorMin, Vector2 anchorMax)
    {
        rectTransform.anchorMin = anchorMin;
        rectTransform.anchorMax = anchorMax;
        rectTransform.offsetMin = Vector2.zero;
        rectTransform.offsetMax = Vector2.zero;
    }
}
