using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameStartLoadingScreen : MonoBehaviour
{
    private const float LoadingDuration = 10f;
    private static readonly Color BackgroundColor = new Color(0.015f, 0.02f, 0.03f, 1f);
    private static readonly Color AccentColor = new Color(1f, 198f / 255f, 26f / 255f, 1f);
    private static readonly Color AshColor = new Color(0.42f, 0.43f, 0.46f, 1f);
    private static Sprite whiteSprite;
    private static bool loadingGameplay;

    [SerializeField] private Sprite logo;
    [SerializeField] private Font uiFont;

    private RectTransform safeAreaRoot;
    private Rect lastSafeArea;
    private bool hasAppliedSafeArea;
    private Image progressFill;
    private Text percentageLabel;

    private void Start()
    {
        if (uiFont == null)
        {
            uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        CreateLoadingUI();
        StartCoroutine(LoadTrainingAfterDelay());
    }

    private void Update()
    {
        ApplySafeArea();
    }

    private void CreateLoadingUI()
    {
        GameObject canvasObject = new GameObject(
            "Game Start Loading Canvas",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        Image background = CreateImage("Black Background", canvas.transform);
        background.color = BackgroundColor;
        SetAnchors(background.rectTransform, Vector2.zero, Vector2.one);

        safeAreaRoot = new GameObject("Safe Area", typeof(RectTransform)).GetComponent<RectTransform>();
        safeAreaRoot.SetParent(canvas.transform, false);
        ApplySafeArea();
        LoadingScreenEffects.Create(safeAreaRoot);

        if (logo != null)
        {
            Image logoImage = CreateImage("Game Logo", safeAreaRoot);
            logoImage.sprite = logo;
            logoImage.preserveAspect = true;
            SetAnchors(logoImage.rectTransform, new Vector2(0.04f, 0.3f), new Vector2(0.96f, 0.8f));
        }
        else
        {
            Text logoFallback = CreateText(
                "Game Logo Fallback",
                "DARKOPS MAX",
                72,
                112,
                TextAnchor.MiddleCenter,
                Color.white,
                safeAreaRoot);
            logoFallback.fontStyle = FontStyle.BoldAndItalic;
            SetAnchors(logoFallback.rectTransform, new Vector2(0.12f, 0.43f), new Vector2(0.88f, 0.68f));
        }

        Text firstTimeLabel = CreateText(
            "First-Time Setup",
            loadingGameplay ? "FINAL DEPLOYMENT" : "TRAINING PREPARATION",
            30,
            46,
            TextAnchor.MiddleCenter,
            AccentColor,
            safeAreaRoot);
        SetAnchors(firstTimeLabel.rectTransform, new Vector2(0.08f, 0.94f), new Vector2(0.92f, 0.985f));

        Text messageLabel = CreateText(
            "First-Time Message",
            loadingGameplay ? "Preparing your match deployment." : "Preparing your training range.",
            28,
            52,
            TextAnchor.MiddleCenter,
            Color.white,
            safeAreaRoot);
        SetAnchors(messageLabel.rectTransform, new Vector2(0.06f, 0.84f), new Vector2(0.94f, 0.94f));

        Image accentLine = CreateImage("Accent Line", safeAreaRoot);
        accentLine.color = AccentColor;
        SetAnchors(accentLine.rectTransform, new Vector2(0.38f, 0.815f), new Vector2(0.62f, 0.82f));

        Text status = CreateText(
            "Loading Status",
            loadingGameplay ? "LOADING GAMEPLAY" : "PREPARING TRAINING DATA",
            22,
            34,
            TextAnchor.MiddleLeft,
            AshColor,
            safeAreaRoot);
        SetAnchors(status.rectTransform, new Vector2(0.12f, 0.225f), new Vector2(0.88f, 0.27f));

        Image track = CreateImage("Ash Progress Track", safeAreaRoot);
        track.color = AshColor;
        SetAnchors(track.rectTransform, new Vector2(0.12f, 0.18f), new Vector2(0.88f, 0.215f));
        Outline outline = track.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(1f, 1f, 1f, 0.2f);
        outline.effectDistance = new Vector2(1f, -1f);

        progressFill = CreateImage("Progress Fill", track.transform);
        progressFill.color = AccentColor;
        progressFill.type = Image.Type.Filled;
        progressFill.fillMethod = Image.FillMethod.Horizontal;
        progressFill.fillOrigin = (int)Image.OriginHorizontal.Left;
        progressFill.fillAmount = 0f;
        SetAnchors(progressFill.rectTransform, Vector2.zero, Vector2.one);
        progressFill.rectTransform.offsetMin = new Vector2(4f, 4f);
        progressFill.rectTransform.offsetMax = new Vector2(-4f, -4f);

        percentageLabel = CreateText(
            "Loading Percentage",
            "0%",
            30,
            48,
            TextAnchor.MiddleCenter,
            Color.white,
            safeAreaRoot);
        SetAnchors(percentageLabel.rectTransform, new Vector2(0.2f, 0.105f), new Vector2(0.8f, 0.16f));

        Text footer = CreateText(
            "Please Wait",
            "PLEASE WAIT",
            16,
            24,
            TextAnchor.MiddleCenter,
            AshColor,
            safeAreaRoot);
        SetAnchors(footer.rectTransform, new Vector2(0.2f, 0.055f), new Vector2(0.8f, 0.095f));
    }

    private Image CreateImage(string objectName, Transform parent)
    {
        GameObject imageObject = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image));
        imageObject.transform.SetParent(parent, false);
        Image image = imageObject.GetComponent<Image>();
        image.sprite = GetWhiteSprite();
        image.raycastTarget = false;
        return image;
    }

    private Text CreateText(
        string objectName,
        string value,
        int minimumFontSize,
        int maximumFontSize,
        TextAnchor alignment,
        Color color,
        Transform parent)
    {
        GameObject textObject = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Text));
        textObject.transform.SetParent(parent, false);
        Text text = textObject.GetComponent<Text>();
        text.font = uiFont;
        text.text = value;
        text.fontSize = maximumFontSize;
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = minimumFontSize;
        text.resizeTextMaxSize = maximumFontSize;
        text.alignment = alignment;
        text.color = color;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Truncate;
        text.raycastTarget = false;
        Shadow shadow = textObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.85f);
        shadow.effectDistance = new Vector2(2f, -2f);
        return text;
    }

    private void SetAnchors(RectTransform rectTransform, Vector2 anchorMin, Vector2 anchorMax)
    {
        rectTransform.anchorMin = anchorMin;
        rectTransform.anchorMax = anchorMax;
        rectTransform.offsetMin = Vector2.zero;
        rectTransform.offsetMax = Vector2.zero;
    }

    private void ApplySafeArea()
    {
        if (safeAreaRoot == null || Screen.width <= 0 || Screen.height <= 0)
        {
            return;
        }

        Rect safeArea = Screen.safeArea;
        if (hasAppliedSafeArea && safeArea == lastSafeArea)
        {
            return;
        }

        lastSafeArea = safeArea;
        hasAppliedSafeArea = true;
        safeAreaRoot.anchorMin = new Vector2(safeArea.xMin / Screen.width, safeArea.yMin / Screen.height);
        safeAreaRoot.anchorMax = new Vector2(safeArea.xMax / Screen.width, safeArea.yMax / Screen.height);
        safeAreaRoot.offsetMin = Vector2.zero;
        safeAreaRoot.offsetMax = Vector2.zero;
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

    private IEnumerator LoadTrainingAfterDelay()
    {
        float startTime = Time.realtimeSinceStartup;

        while (true)
        {
            float progress = Mathf.Clamp01((Time.realtimeSinceStartup - startTime) / LoadingDuration);
            progressFill.fillAmount = progress;
            percentageLabel.text = Mathf.FloorToInt(progress * 100f) + "%";

            if (progress >= 1f)
            {
                break;
            }

            yield return null;
        }

        string destination = loadingGameplay ? "Gameplay" : "GameTraining";
        loadingGameplay = false;
        SceneManager.LoadScene(destination);
    }

    public static void LoadGameplayAfterTraining()
    {
        loadingGameplay = true;
        SceneManager.LoadScene("GameStartLoadingScreen");
    }

    public static void LoadTraining()
    {
        loadingGameplay = false;
        SceneManager.LoadScene("GameStartLoadingScreen");
    }
}