using UnityEngine;
using UnityEngine.UI;

public sealed class LobbyVisualEnhancements : MonoBehaviour
{
    private GameObject battleCardPanel;
    private Image pulseAccent;
    private float pulseTime;

    public static void Create(Transform parent)
    {
        GameObject owner = new GameObject("Lobby Visual Enhancements");
        owner.transform.SetParent(parent, false);
        LobbyVisualEnhancements enhancements = owner.AddComponent<LobbyVisualEnhancements>();
        enhancements.Build(parent);
    }

    private void Build(Transform parent)
    {
        GameObject buttonObject = CreateRect("Battle Card Button", parent, 18f, 651f, 460f, 43f);
        Image buttonImage = buttonObject.AddComponent<Image>();
        buttonImage.color = new Color(14f / 255f, 19f / 255f, 31f / 255f, 0.9f);
        buttonObject.AddComponent<Outline>().effectColor = new Color(1f, 198f / 255f, 26f / 255f, 0.55f);
        Button button = buttonObject.AddComponent<Button>();
        button.targetGraphic = buttonImage;
        button.onClick.AddListener(ToggleBattleCard);

        pulseAccent = CreateRect("Battle Card Accent", buttonObject.transform, 0f, 0f, 4f, 43f).AddComponent<Image>();
        pulseAccent.color = new Color(1f, 198f / 255f, 26f, 1f);
        CreateLabel(buttonObject.transform, "BATTLE CARD  /  VIEW OPERATOR STATS", 17, TextAnchor.MiddleCenter);

        battleCardPanel = CreateRect("Operator Battle Card", parent, 525f, 285f, 622f, 330f);
        Image panelImage = battleCardPanel.AddComponent<Image>();
        panelImage.color = new Color(10f / 255f, 14f / 255f, 24f / 255f, 0.97f);
        Outline outline = battleCardPanel.AddComponent<Outline>();
        outline.effectColor = new Color(1f, 198f / 255f, 26f / 255f, 0.85f);
        outline.effectDistance = new Vector2(2f, -2f);

        RawImage texture = new GameObject(
            "Battle Card Texture",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(RawImage)).GetComponent<RawImage>();
        texture.transform.SetParent(battleCardPanel.transform, false);
        texture.texture = TacticalTextureLibrary.Load("HudCarbon");
        texture.color = new Color(1f, 1f, 1f, 0.2f);
        Stretch(texture.rectTransform);
        texture.raycastTarget = false;

        CreatePositionedLabel(
            battleCardPanel.transform,
            "Battle Card Title",
            "OPERATOR BATTLE CARD",
            26,
            TextAnchor.MiddleLeft,
            28f,
            20f,
            520f,
            44f);
        CreatePositionedLabel(
            battleCardPanel.transform,
            "Battle Card Stats",
            string.Format(
                "CAREER  {0} MATCHES   /   {1} WINS\nELIMINATIONS  {2}   /   BEST MATCH  {3}\nBEST SURVIVAL  {4:0}:{5:00}\n\nLAST MATCH\n{6}",
                PlayerStatsPersistence.Matches,
                PlayerStatsPersistence.Wins,
                PlayerStatsPersistence.CareerEliminations,
                PlayerStatsPersistence.BestEliminations,
                Mathf.FloorToInt(PlayerStatsPersistence.BestSurvivalSeconds / 60f),
                Mathf.FloorToInt(PlayerStatsPersistence.BestSurvivalSeconds % 60f),
                PlayerStatsPersistence.LastMatchSummary),
            19,
            TextAnchor.UpperLeft,
            28f,
            76f,
            560f,
            230f);

        GameObject closeObject = CreateRect("Battle Card Close Button", battleCardPanel.transform, 562f, 12f, 44f, 38f);
        Image closeImage = closeObject.AddComponent<Image>();
        closeImage.color = new Color(1f, 198f / 255f, 26f, 1f);
        Button closeButton = closeObject.AddComponent<Button>();
        closeButton.targetGraphic = closeImage;
        closeButton.onClick.AddListener(ToggleBattleCard);
        Text closeLabel = CreateText(closeObject.transform, "X", 20, TextAnchor.MiddleCenter);
        Stretch(closeLabel.rectTransform);
        battleCardPanel.SetActive(false);
    }

    private void Update()
    {
        pulseTime += Time.unscaledDeltaTime;
        if (pulseAccent != null)
        {
            Color color = pulseAccent.color;
            color.a = 0.6f + Mathf.Sin(pulseTime * 2.4f) * 0.35f;
            pulseAccent.color = color;
        }
    }

    private void ToggleBattleCard()
    {
        if (battleCardPanel == null)
        {
            return;
        }

        battleCardPanel.SetActive(!battleCardPanel.activeSelf);
        if (battleCardPanel.activeSelf)
        {
            battleCardPanel.transform.SetAsLastSibling();
        }
    }

    private static GameObject CreateRect(string name, Transform parent, float x, float y, float width, float height)
    {
        GameObject child = new GameObject(name, typeof(RectTransform));
        child.transform.SetParent(parent, false);
        RectTransform rect = child.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(width, height);
        return child;
    }

    private static Text CreateLabel(Transform parent, string value, int fontSize, TextAnchor alignment)
    {
        Text text = CreateText(parent, value, fontSize, alignment);
        RectTransform rect = text.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(18f, 0f);
        rect.offsetMax = new Vector2(-18f, 0f);
        return text;
    }

    private static Text CreatePositionedLabel(
        Transform parent,
        string objectName,
        string value,
        int fontSize,
        TextAnchor alignment,
        float x,
        float y,
        float width,
        float height)
    {
        GameObject textObject = CreateRect(objectName, parent, x, y, width, height);
        return ConfigureText(textObject.AddComponent<Text>(), value, fontSize, alignment);
    }

    private static Text CreateText(Transform parent, string value, int fontSize, TextAnchor alignment)
    {
        GameObject textObject = new GameObject(value, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        textObject.transform.SetParent(parent, false);
        return ConfigureText(textObject.GetComponent<Text>(), value, fontSize, alignment);
    }

    private static Text ConfigureText(Text text, string value, int fontSize, TextAnchor alignment)
    {
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.text = value;
        text.fontSize = fontSize;
        text.fontStyle = FontStyle.Bold;
        text.color = Color.white;
        text.alignment = alignment;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
        return text;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
