using UnityEngine;
using UnityEngine.UI;

public sealed class WeaponHUD : MonoBehaviour
{
    private Text weaponName;
    private Text ammunition;
    private Text controls;
    private Image ammunitionAccent;
    private WeaponController controller;
    private float nextRefreshAt;

    public static WeaponHUD CreateForPlayer(
        Player player,
        WeaponController weaponController,
        Transform canvasRoot = null)
    {
        WeaponHUD existing = FindAnyObjectByType<WeaponHUD>();
        if (existing != null)
        {
            existing.Initialize(canvasRoot != null ? canvasRoot : existing.transform.parent, weaponController);
            return existing;
        }

        Transform parent = canvasRoot;
        if (parent == null)
        {
            GameObject canvasObject = new GameObject(
                "Combat HUD Canvas",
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
            parent = canvasObject.transform;
        }

        GameObject hudObject = new GameObject("Weapon HUD", typeof(RectTransform));
        hudObject.transform.SetParent(parent, false);
        WeaponHUD hud = hudObject.AddComponent<WeaponHUD>();
        hud.Initialize(parent, weaponController);
        return hud;
    }

    public void Initialize(Transform canvasRoot, WeaponController weaponController)
    {
        controller = weaponController;
        if (weaponName != null)
        {
            Refresh(controller);
            return;
        }

        GameObject panel = new GameObject(
            "Weapon Status Panel",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image),
            typeof(Outline));
        panel.transform.SetParent(transform, false);
        RectTransform panelRect = panel.GetComponent<RectTransform>();
        SetAnchors(panelRect, new Vector2(0.73f, 0.035f), new Vector2(0.975f, 0.125f));
        Image background = panel.GetComponent<Image>();
        background.color = new Color(0.025f, 0.035f, 0.055f, 0.9f);
        background.raycastTarget = false;
        Outline outline = panel.GetComponent<Outline>();
        outline.effectColor = new Color(1f, 0.76f, 0.16f, 0.6f);
        outline.effectDistance = new Vector2(1f, -1f);

        ammunitionAccent = CreateImage("Ammo Accent", panel.transform, new Color(1f, 0.76f, 0.16f));
        SetAnchors(ammunitionAccent.rectTransform, new Vector2(0f, 0f), new Vector2(0.012f, 1f));
        weaponName = CreateText(panel.transform, "Weapon Name", string.Empty, 17, TextAnchor.MiddleLeft);
        SetAnchors(weaponName.rectTransform, new Vector2(0.07f, 0.55f), new Vector2(0.93f, 0.95f));
        ammunition = CreateText(panel.transform, "Ammunition Count", string.Empty, 25, TextAnchor.MiddleRight);
        SetAnchors(ammunition.rectTransform, new Vector2(0.07f, 0.08f), new Vector2(0.94f, 0.62f));
        controls = CreateText(canvasRoot != null ? canvasRoot : transform, "Weapon Control Hint", "LMB FIRE  /  R RELOAD  /  1-2 WEAPONS",
            15, TextAnchor.MiddleRight);
        SetAnchors(controls.rectTransform, new Vector2(0.70f, 0.13f), new Vector2(0.975f, 0.165f));
        controls.color = new Color(0.8f, 0.83f, 0.87f, 0.88f);
        Refresh(controller);
    }

    public void Refresh(WeaponController weaponController)
    {
        if (weaponController == null || weaponName == null || ammunition == null)
        {
            return;
        }

        controller = weaponController;
        weaponName.text = controller.WeaponName;
        ammunition.text = string.Format("{0:00}  /  {1:000}", controller.MagazineAmmo, controller.ReserveAmmo);
    }

    private void Update()
    {
        if (controller != null && Time.unscaledTime >= nextRefreshAt)
        {
            nextRefreshAt = Time.unscaledTime + 0.1f;
            Refresh(controller);
            if (ammunitionAccent != null)
            {
                ammunitionAccent.color = controller.MagazineAmmo == 0
                    ? new Color(1f, 0.22f, 0.2f)
                    : new Color(1f, 0.76f, 0.16f);
            }
        }
    }

    private static Image CreateImage(string name, Transform parent, Color color)
    {
        GameObject imageObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        imageObject.transform.SetParent(parent, false);
        Image image = imageObject.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static Text CreateText(Transform parent, string name, string value, int fontSize, TextAnchor alignment)
    {
        GameObject textObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        textObject.transform.SetParent(parent, false);
        Text text = textObject.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontStyle = FontStyle.Bold;
        text.fontSize = fontSize;
        text.alignment = alignment;
        text.color = Color.white;
        text.text = value;
        text.raycastTarget = false;
        Shadow shadow = textObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.9f);
        shadow.effectDistance = new Vector2(1f, -1f);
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
