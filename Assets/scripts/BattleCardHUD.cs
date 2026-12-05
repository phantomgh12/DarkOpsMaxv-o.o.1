using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed class BattleCardHUD : MonoBehaviour
{
    private Player player;
    private GameplayManager manager;
    private CanvasGroup panelGroup;
    private Text statsText;
    private Text promptText;

    public static BattleCardHUD Create(Transform canvasRoot, Player currentPlayer, GameplayManager gameplayManager)
    {
        GameObject card = new GameObject("Battle Card HUD", typeof(RectTransform), typeof(CanvasGroup));
        card.transform.SetParent(canvasRoot, false);
        RectTransform root = card.GetComponent<RectTransform>();
        root.anchorMin = Vector2.zero;
        root.anchorMax = Vector2.one;
        root.offsetMin = Vector2.zero;
        root.offsetMax = Vector2.zero;
        BattleCardHUD hud = card.AddComponent<BattleCardHUD>();
        hud.Initialize(canvasRoot, currentPlayer, gameplayManager);
        return hud;
    }

    public void Initialize(Transform canvasRoot, Player currentPlayer, GameplayManager gameplayManager)
    {
        player = currentPlayer;
        manager = gameplayManager;
        panelGroup = GetComponent<CanvasGroup>();
        panelGroup.alpha = 0f;
        panelGroup.blocksRaycasts = false;
        panelGroup.interactable = false;

        Image background = CreateImage("Battle Card Panel", transform, new Color(0.025f, 0.035f, 0.055f, 0.96f));
        SetAnchors(background.rectTransform, new Vector2(0.67f, 0.37f), new Vector2(0.965f, 0.68f));
        Outline outline = background.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(1f, 0.76f, 0.16f, 0.9f);
        outline.effectDistance = new Vector2(2f, -2f);

        Text title = CreateText(background.transform, "Battle Card Title", "OPERATOR BATTLE CARD", 22, TextAnchor.MiddleLeft);
        SetAnchors(title.rectTransform, new Vector2(0.07f, 0.82f), new Vector2(0.93f, 0.96f));
        title.color = new Color(1f, 0.76f, 0.16f);
        statsText = CreateText(background.transform, "Battle Card Stats", string.Empty, 18, TextAnchor.UpperLeft);
        SetAnchors(statsText.rectTransform, new Vector2(0.07f, 0.1f), new Vector2(0.93f, 0.8f));
        statsText.horizontalOverflow = HorizontalWrapMode.Wrap;
        statsText.verticalOverflow = VerticalWrapMode.Overflow;

        promptText = CreateText(canvasRoot, "Battle Card Prompt", "HOLD TAB  /  OPERATOR CARD", 14, TextAnchor.MiddleCenter);
        SetAnchors(promptText.rectTransform, new Vector2(0.39f, 0.025f), new Vector2(0.61f, 0.06f));
        promptText.color = new Color(0.82f, 0.85f, 0.9f, 0.85f);
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        bool show = keyboard != null && keyboard.tabKey.isPressed;
        if (panelGroup != null)
        {
            panelGroup.alpha = Mathf.MoveTowards(panelGroup.alpha, show ? 1f : 0f, Time.unscaledDeltaTime * 8f);
            panelGroup.blocksRaycasts = show;
        }

        if (statsText == null || player == null)
        {
            return;
        }

        float duration = manager != null ? manager.ElapsedMatchSeconds : 0f;
        statsText.text = string.Format(
            "HEALTH        {0:0} / {1:0}\nARMOR         {2:0} / {3:0}\nELIMINATIONS  {4}\nDAMAGE DEALT  {5:0}\nDAMAGE TAKEN  {6:0}\nPICKUPS       {7}\nSURVIVAL      {8:00}:{9:00}\n\nCAREER  /  {10} MATCHES  /  {11} WINS\nTOTAL ELIMS  /  {12}",
            player.Health,
            player.MaxHealth,
            player.Armor,
            player.MaxArmor,
            player.Eliminations,
            player.DamageDealt,
            player.DamageTaken,
            player.PickupsCollected,
            Mathf.FloorToInt(duration / 60f),
            Mathf.FloorToInt(duration % 60f),
            PlayerStatsPersistence.Matches,
            PlayerStatsPersistence.Wins,
            PlayerStatsPersistence.CareerEliminations);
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
