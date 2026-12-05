using UnityEngine;
using UnityEngine.UI;

public sealed class TrainingRangeDirector : MonoBehaviour
{
    private static readonly Color TacticalYellow = new Color(1f, 0.76f, 0.16f);
    private Transform playerRoot;
    private Player player;
    private Text objectiveText;
    private int hits;

    public void Initialize(Transform root, Player localPlayer)
    {
        playerRoot = root;
        player = localPlayer;
        BuildRange();
        BuildTrainingHud();
    }

    private void BuildRange()
    {
        Vector3 forward = playerRoot.forward;
        forward.y = 0f;
        forward.Normalize();
        Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
        for (int i = 0; i < 5; i++)
        {
            float distance = 14f + i * 5f;
            float lateral = (i - 2) * 3.2f;
            Vector3 position = playerRoot.position + forward * distance + right * lateral;
            GameObject stand = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            stand.name = "Training Target Stand " + (i + 1);
            stand.transform.position = new Vector3(position.x, 0.55f, position.z);
            stand.transform.localScale = new Vector3(0.24f, 0.55f, 0.24f);
            SetSurface(stand, new Color(0.16f, 0.19f, 0.18f), "CrateOlive");

            GameObject target = GameObject.CreatePrimitive(PrimitiveType.Cube);
            target.name = "Training Target " + (i + 1);
            target.transform.position = new Vector3(position.x, 1.5f, position.z);
            target.transform.localScale = new Vector3(1.05f, 1.25f, 0.16f);
            target.transform.rotation = Quaternion.LookRotation(-forward, Vector3.up);
            SetSurface(target, new Color(0.72f, 0.73f, 0.68f), "BallisticCloth");
            target.AddComponent<TrainingTarget>().Initialize(RegisterHit, i);
            CreateTargetBullseye(target.transform);
        }

        for (int i = 0; i < 3; i++)
        {
            GameObject cover = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cover.name = "Training Destructible Cover " + (i + 1);
            cover.transform.position = playerRoot.position + forward * (9f + i * 6f) + right * (i % 2 == 0 ? -4f : 4f);
            cover.transform.localScale = new Vector3(2f, 1.5f, 0.35f);
            SetSurface(cover, new Color(0.22f, 0.28f, 0.2f), "CrateOlive");
            cover.AddComponent<DestructibleCover>();
        }

        GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        marker.name = "Training Firing Line";
        marker.transform.position = playerRoot.position + forward * 5f;
        marker.transform.localScale = new Vector3(3.2f, 0.025f, 0.12f);
        Material markerMaterial = marker.GetComponent<Renderer>().material;
        markerMaterial.color = TacticalYellow;
        TacticalTextureLibrary.Apply(markerMaterial, "SignalHazard", new Vector2(1f, 4f));
        Collider markerCollider = marker.GetComponent<Collider>();
        if (markerCollider != null)
        {
            Destroy(markerCollider);
        }
    }

    private void BuildTrainingHud()
    {
        GameObject canvasObject = new GameObject(
            "Training HUD Canvas",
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

        objectiveText = CreateText(canvas.transform, "Training Objective", "TRAINING RANGE  /  HIT 5 TARGETS", 22);
        SetAnchors(objectiveText.rectTransform, new Vector2(0.03f, 0.84f), new Vector2(0.42f, 0.9f));
        objectiveText.color = TacticalYellow;
        Text hint = CreateText(
            canvas.transform,
            "Training Controls",
            "WASD MOVE  /  SPACE JUMP  /  SHIFT SPRINT  /  C SLIDE\nLMB FIRE  /  RMB AIM  /  R RELOAD  /  1-2 SWITCH  /  F MELEE",
            16);
        SetAnchors(hint.rectTransform, new Vector2(0.03f, 0.75f), new Vector2(0.5f, 0.84f));
        hint.color = Color.white;

        WeaponHUD.CreateForPlayer(player, player.Weapons, canvas.transform);
        ControlTipsHUD tips = canvasObject.AddComponent<ControlTipsHUD>();
        tips.Initialize(canvas.transform);
    }

    private void RegisterHit()
    {
        hits++;
        if (objectiveText != null)
        {
            objectiveText.text = "TRAINING RANGE  /  TARGET HITS  " + hits;
            if (hits >= 5)
            {
                objectiveText.text = "TRAINING COMPLETE  /  TARGETS RESET AUTOMATICALLY";
            }
        }
    }

    private static void CreateTargetBullseye(Transform target)
    {
        GameObject plate = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        plate.name = "Training Target Center";
        plate.transform.SetParent(target, false);
        plate.transform.localPosition = new Vector3(0f, 0f, -0.51f);
        plate.transform.localScale = new Vector3(0.38f, 0.38f, 0.035f);
        Collider collider = plate.GetComponent<Collider>();
        if (collider != null)
        {
            Destroy(collider);
        }

        plate.GetComponent<Renderer>().material.color = TacticalYellow;
    }

    private static void SetSurface(GameObject target, Color tint, string texturePath)
    {
        Renderer renderer = target.GetComponent<Renderer>();
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        if (shader == null) return;

        Material material = new Material(shader);
        material.color = tint;
        TacticalTextureLibrary.Apply(material, texturePath, new Vector2(2f, 2f));

        renderer.sharedMaterial = material;
    }

    private static Text CreateText(Transform parent, string name, string value, int size)
    {
        GameObject textObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        textObject.transform.SetParent(parent, false);
        Text text = textObject.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = size;
        text.fontStyle = FontStyle.Bold;
        text.color = Color.white;
        text.text = value;
        text.raycastTarget = false;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        return text;
    }

    private static void SetAnchors(RectTransform rect, Vector2 minimum, Vector2 maximum)
    {
        rect.anchorMin = minimum;
        rect.anchorMax = maximum;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
