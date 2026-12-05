using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class Lobby : MonoBehaviour
{
    private enum GameMode
    {
        BattleRoyale,
        Squad
    }

    private sealed class NavigationItem
    {
        public string Name;
        public Button Button;
        public Image Background;
        public Image Indicator;
        public TextMeshProUGUI Label;
        public RawImage Icon;
    }

    private sealed class VerticalGradient : BaseMeshEffect
    {
        private Color bottomColor = Color.white;
        private Color topColor = Color.white;

        public void SetColors(Color bottom, Color top)
        {
            bottomColor = bottom;
            topColor = top;
            graphic.SetVerticesDirty();
        }

        public override void ModifyMesh(VertexHelper vertexHelper)
        {
            if (!IsActive() || vertexHelper.currentVertCount == 0)
            {
                return;
            }

            Rect rect = graphic.rectTransform.rect;
            if (Mathf.Approximately(rect.height, 0f))
            {
                return;
            }

            Color tint = graphic.color;
            UIVertex vertex = default;
            for (int i = 0; i < vertexHelper.currentVertCount; i++)
            {
                vertexHelper.PopulateUIVertex(ref vertex, i);
                float amount = Mathf.InverseLerp(rect.yMin, rect.yMax, vertex.position.y);
                vertex.color = Color.Lerp(bottomColor, topColor, amount) * tint;
                vertexHelper.SetUIVertex(vertex, i);
            }
        }
    }

    private sealed class LobbyButtonFeedback : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        private Vector3 targetScale = Vector3.one;

        private void Update()
        {
            transform.localScale = Vector3.Lerp(transform.localScale, targetScale, Time.unscaledDeltaTime * 14f);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            targetScale = Vector3.one * 1.03f;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            targetScale = Vector3.one;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            targetScale = Vector3.one * 0.97f;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            targetScale = eventData.pointerEnter == gameObject ? Vector3.one * 1.03f : Vector3.one;
        }
    }

    private sealed class CutCorners : BaseMeshEffect
    {
        public float size = 8f;

        public override void ModifyMesh(VertexHelper vertexHelper)
        {
            if (!IsActive() || vertexHelper.currentVertCount < 4)
            {
                return;
            }

            Rect rect = graphic.rectTransform.rect;
            Color bottomColor = Color.clear;
            Color topColor = Color.clear;
            int bottomCount = 0;
            int topCount = 0;
            float minY = float.MaxValue;
            float maxY = float.MinValue;
            for (int i = 0; i < vertexHelper.currentVertCount; i++)
            {
                UIVertex source = default;
                vertexHelper.PopulateUIVertex(ref source, i);
                minY = Mathf.Min(minY, source.position.y);
                maxY = Mathf.Max(maxY, source.position.y);
            }

            float edgeTolerance = Mathf.Max(0.01f, (maxY - minY) * 0.001f);
            for (int i = 0; i < vertexHelper.currentVertCount; i++)
            {
                UIVertex source = default;
                vertexHelper.PopulateUIVertex(ref source, i);
                if (source.position.y <= minY + edgeTolerance)
                {
                    bottomColor += source.color;
                    bottomCount++;
                }

                if (source.position.y >= maxY - edgeTolerance)
                {
                    topColor += source.color;
                    topCount++;
                }
            }

            bottomColor = bottomCount > 0 ? bottomColor / bottomCount : graphic.color;
            topColor = topCount > 0 ? topColor / topCount : bottomColor;
            vertexHelper.Clear();

            float cut = Mathf.Min(size, Mathf.Min(rect.width, rect.height) * 0.2f);
            Vector2[] points =
            {
                new Vector2(rect.xMin + cut, rect.yMin),
                new Vector2(rect.xMax - cut, rect.yMin),
                new Vector2(rect.xMax, rect.yMin + cut),
                new Vector2(rect.xMax, rect.yMax - cut),
                new Vector2(rect.xMax - cut, rect.yMax),
                new Vector2(rect.xMin + cut, rect.yMax),
                new Vector2(rect.xMin, rect.yMax - cut),
                new Vector2(rect.xMin, rect.yMin + cut)
            };

            for (int i = 0; i < points.Length; i++)
            {
                UIVertex vertex = UIVertex.simpleVert;
                vertex.position = points[i];
                float verticalAmount = Mathf.InverseLerp(rect.yMin, rect.yMax, points[i].y);
                vertex.color = Color.Lerp(bottomColor, topColor, verticalAmount);
                vertex.uv0 = new Vector2(0.5f, 0.5f);
                vertexHelper.AddVert(vertex);
            }

            for (int i = 1; i < points.Length - 1; i++)
            {
                vertexHelper.AddTriangle(0, i, i + 1);
            }
        }
    }

    private sealed class PulseDot : MonoBehaviour
    {
        private Image image;

        private void Awake()
        {
            image = GetComponent<Image>();
        }

        private void Update()
        {
            float pulse = (Mathf.Sin(Time.unscaledTime * 3f) + 1f) * 0.5f;
            transform.localScale = Vector3.one * Mathf.Lerp(0.9f, 1.12f, pulse);
            if (image != null)
            {
                Color color = image.color;
                color.a = Mathf.Lerp(0.65f, 1f, pulse);
                image.color = color;
            }
        }
    }

    private static readonly Color DeepBlack = new Color(8f / 255f, 10f / 255f, 14f / 255f, 1f);
    private static readonly Color PanelColor = new Color(14f / 255f, 19f / 255f, 31f / 255f, 0.86f);
    private static readonly Color SecondarySurface = new Color(21f / 255f, 26f / 255f, 36f / 255f, 1f);
    private static readonly Color PrimaryText = Color.white;
    private static readonly Color YellowAccent = new Color(1f, 198f / 255f, 26f / 255f, 1f);
    private static readonly Color BlueAccent = new Color(45f / 255f, 180f / 255f, 1f, 1f);
    private static readonly Color GreenAccent = new Color(61f / 255f, 220f / 255f, 78f / 255f, 1f);
    private static readonly Color PurpleAccent = new Color(106f / 255f, 47f / 255f, 214f / 255f, 1f);
    private static readonly Color SecondaryText = new Color(185f / 255f, 191f / 255f, 204f / 255f, 1f);
    private static readonly Color BorderColor = new Color(1f, 1f, 1f, 0.08f);
    private static readonly string[] TopSections = { "HOME", "BATTLE PASS", "STORE", "LOADOUT", "PROFILE", "SETTINGS" };
    private static readonly string[] SideSections = { "HOME", "OPERATORS", "LOADOUT", "ARMORY", "MISSIONS", "PROGRESSION", "BATTLE PASS", "DOWNLOADS" };
    private static readonly int[] SideIconIndices = { 3, 7, 2, 1, 0, 6, 10, 9 };
    private static Sprite whiteSprite;
    private static Sprite coinSprite;

    [SerializeField] private Texture2D[] icons;
    [SerializeField] private Font uiFont;
    [SerializeField] private AudioClip lobbyMusic;
    [SerializeField] private Sprite brandLogo;

    private readonly List<NavigationItem> topNavigationItems = new List<NavigationItem>();
    private readonly List<NavigationItem> sideNavigationItems = new List<NavigationItem>();
    private readonly List<NavigationItem> leftMenuItems = new List<NavigationItem>();
    private readonly List<Image> modeCardBackgrounds = new List<Image>();
    private readonly List<Outline> modeCardOutlines = new List<Outline>();
    private readonly List<Button> modeCardButtons = new List<Button>();
    private readonly List<Image> modeCardIndicators = new List<Image>();

    private TMP_FontAsset fontAsset;
    private AudioSource musicSource;
    private RectTransform safeAreaRoot;
    private Rect lastSafeArea;
    private bool hasAppliedSafeArea;
    private string selectedSection = "HOME";
    private GameMode selectedMode = GameMode.BattleRoyale;
    private TextMeshProUGUI sectionTitle;
    private TextMeshProUGUI sectionHint;
    private TextMeshProUGUI matchStatusText;
    private TextMeshProUGUI socialStatusText;
    private TextMeshProUGUI playButtonLabel;
    private TextMeshProUGUI qualityButtonLabel;
    private TextMeshProUGUI fullscreenButtonLabel;
    private TextMeshProUGUI vSyncButtonLabel;
    private GameObject socialPanel;
    private GameObject notificationPanel;
    private GameObject settingsPanel;
    private TextMeshProUGUI loginTimerText;
    private TextMeshProUGUI seasonTitleText;
    private TextMeshProUGUI seasonSubtitleText;
    private TextMeshProUGUI modeTitleText;
    private TextMeshProUGUI modeMapText;
    private readonly List<Image> seasonDots = new List<Image>();
    private float loginSecondsRemaining = 23f * 60f * 60f + 17f * 60f;
    private float seasonRotationTimer;
    private int seasonPage;
    private int modePage;
    private bool loadingSceneTransitionStarted;

    private void Start()
    {
        if (uiFont == null)
        {
            uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        if (uiFont == null)
        {
            Debug.LogError("The lobby has no usable UI font assigned or available as a built-in resource.", this);
            enabled = false;
            return;
        }

        fontAsset = TMP_FontAsset.CreateFontAsset(
            uiFont,
            90,
            8,
            UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA,
            1024,
            1024,
            AtlasPopulationMode.Dynamic,
            true);

        if (fontAsset == null)
        {
            Debug.LogError("TextMeshPro could not create a dynamic font asset from the assigned UI font.", this);
            enabled = false;
            return;
        }

        fontAsset.atlasPopulationMode = AtlasPopulationMode.Dynamic;
        CreateEventSystemIfNeeded();
        StartLobbyMusic();
        BuildLobbyUI();
    }

    private void Update()
    {
        UpdateSafeArea();
        UpdateLiveLobbyDetails();
    }

    private void OnDestroy()
    {
        if (fontAsset != null)
        {
            foreach (Texture2D atlas in fontAsset.atlasTextures)
            {
                if (atlas != null)
                {
                    Destroy(atlas);
                }
            }

            Destroy(fontAsset);
        }

        PlayerPrefs.Save();
    }

    private void CreateEventSystemIfNeeded()
    {
        EventSystem eventSystem = FindAnyObjectByType<EventSystem>();
        if (eventSystem == null)
        {
            GameObject eventSystemObject = new GameObject(
                "Lobby EventSystem",
                typeof(EventSystem),
                typeof(InputSystemUIInputModule));
            eventSystem = eventSystemObject.GetComponent<EventSystem>();
        }

        InputSystemUIInputModule inputModule = eventSystem.GetComponent<InputSystemUIInputModule>();
        if (inputModule == null)
        {
            BaseInputModule[] existingModules = eventSystem.GetComponents<BaseInputModule>();
            for (int i = 0; i < existingModules.Length; i++)
            {
                existingModules[i].enabled = false;
            }

            inputModule = eventSystem.gameObject.AddComponent<InputSystemUIInputModule>();
            inputModule.AssignDefaultActions();
        }
    }

    private void StartLobbyMusic()
    {
        AudioListener.volume = PlayerPrefs.GetFloat("MasterVolume", 0.75f);
        if (lobbyMusic == null)
        {
            Debug.LogWarning("Lobby music is not assigned; the lobby will continue without music.", this);
            return;
        }

        musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.clip = lobbyMusic;
        musicSource.loop = true;
        musicSource.playOnAwake = false;
        musicSource.spatialBlend = 0f;
        musicSource.volume = PlayerPrefs.GetFloat("LobbyMusicVolume", 0.35f);
        musicSource.Play();
    }

    private void BuildLobbyUI()
    {
        GameObject canvasObject = new GameObject(
            "Lobby Canvas",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1672f, 941f);
        scaler.matchWidthOrHeight = 0.5f;

        Image scrim = CreateImage("Environment Scrim", canvas.transform, new Color(5f / 255f, 11f / 255f, 20f / 255f, 0.23f));
        SetAnchors(scrim.rectTransform, Vector2.zero, Vector2.one);

        safeAreaRoot = new GameObject("Lobby Safe Area", typeof(RectTransform)).GetComponent<RectTransform>();
        safeAreaRoot.SetParent(canvas.transform, false);
        SetAnchors(safeAreaRoot, Vector2.zero, Vector2.one);
        UpdateSafeArea(true);
        BuildEdgeVignette();

        BuildModernTopNavigation();
        BuildPlayerCard();
        LobbyVisualEnhancements.Create(safeAreaRoot);
        BuildModernLeftNavigation();
        BuildDailyLoginBanner();
        BuildChatAndNewsBar();
        BuildSeasonBanner();
        BuildFriendsCard();
        BuildGameModeArea();
        BuildSocialPanel();
        BuildNotificationPanel();
        BuildSettingsPanel();

        socialPanel.transform.SetAsLastSibling();
        notificationPanel.transform.SetAsLastSibling();
        settingsPanel.transform.SetAsLastSibling();
        settingsPanel.SetActive(false);
        notificationPanel.SetActive(false);
        SelectSection("HOME");
    }

    private void UpdateLiveLobbyDetails()
    {
        loginSecondsRemaining = Mathf.Max(0f, loginSecondsRemaining - Time.unscaledDeltaTime);
        if (loginTimerText != null)
        {
            int totalMinutes = Mathf.CeilToInt(loginSecondsRemaining / 60f);
            loginTimerText.text = string.Format("{0}h {1:00}m left", totalMinutes / 60, totalMinutes % 60);
        }

        seasonRotationTimer += Time.unscaledDeltaTime;
        if (seasonRotationTimer >= 5f)
        {
            seasonRotationTimer %= 5f;
            SetSeasonPage((seasonPage + 1) % 3);
        }
    }

    private void BuildEdgeVignette()
    {
        CreatePixelPanel("Left Screen Vignette", safeAreaRoot, 0f, 90f, 180f, 851f, new Color(0f, 0f, 0f, 0.18f));
        CreatePixelPanel("Right Screen Vignette", safeAreaRoot, 1492f, 90f, 180f, 851f, new Color(0f, 0f, 0f, 0.18f));
        Image bottom = CreatePixelPanel("Bottom Screen Vignette", safeAreaRoot, 0f, 720f, 1672f, 221f, Color.white);
        bottom.gameObject.AddComponent<VerticalGradient>().SetColors(
            new Color(0f, 0f, 0f, 0.42f),
            new Color(0f, 0f, 0f, 0f));
    }

    private void BuildModernTopNavigation()
    {
        Image topBar = CreatePixelPanel("Top Navigation", safeAreaRoot, 0f, 0f, 1672f, 90f, new Color(10f / 255f, 14f / 255f, 24f / 255f, 0.98f));
        AddOutline(topBar, BorderColor);

        Image logoMark = CreatePixelPanel("DarkOps Emblem", topBar.transform, 24f, 16f, 68f, 54f, YellowAccent);
        logoMark.gameObject.AddComponent<CutCorners>().size = 15f;
        CreatePixelText(topBar.transform, "Logo Letter", "D", 31f, 19f, 54f, 50f, 38f, DeepBlack, TextAlignmentOptions.Center, true);

        CreatePixelText(topBar.transform, "Wordmark DARKOPS", "DARKOPS", 111f, 12f, 160f, 39f, 34f, PrimaryText, TextAlignmentOptions.MidlineLeft, true);
        CreatePixelText(topBar.transform, "Wordmark MAX", "MAX", 269f, 12f, 79f, 39f, 34f, YellowAccent, TextAlignmentOptions.MidlineLeft, true);
        CreatePixelText(topBar.transform, "Wordmark Tagline", "PLAY  •  COMPETE  •  RANK UP", 116f, 57f, 238f, 22f, 11f, SecondaryText, TextAlignmentOptions.MidlineLeft, false);

        string[] labels = { "HOME", "BATTLE PASS", "STORE", "LOADOUT", "PROFILE", "SETTINGS" };
        int[] iconIndices = { 2, 10, 12, 3, 7, 8 };
        float[] leftEdges = { 380f, 520f, 663f, 796f, 932f, 1064f };
        float[] widths = { 136f, 142f, 132f, 134f, 130f, 132f };
        for (int i = 0; i < labels.Length; i++)
        {
            float left = leftEdges[i];
            float width = widths[i];
            NavigationItem item = CreateNavigationItem(
                topBar.transform,
                labels[i],
                GetIcon(iconIndices[i]),
                new Vector2(left / 1672f, 0.04f),
                new Vector2((left + width) / 1672f, 0.96f),
                true);
            item.Indicator.color = YellowAccent;
            item.Indicator.rectTransform.anchorMin = new Vector2(0.08f, 0f);
            item.Indicator.rectTransform.anchorMax = new Vector2(0.92f, 0.05f);
            item.Label.fontSize = 16f;
            item.Label.fontSizeMin = 14f;
            item.Label.fontSizeMax = 16f;
            item.Button.onClick.RemoveAllListeners();
            string section = labels[i];
            item.Button.onClick.AddListener(() =>
            {
                SelectSection(section);
                if (section == "SETTINGS")
                {
                    TogglePanel(settingsPanel);
                }
            });
            topNavigationItems.Add(item);

            if (i > 0)
            {
                CreatePixelPanel("Navigation Divider " + i, topBar.transform, left - 2f, 20f, 1f, 50f, new Color(1f, 1f, 1f, 0.12f), 1672f, 90f);
            }
        }

        CreateCurrency(topBar.transform, "Credits", "12,450", 1248f, false);
        CreateCurrency(topBar.transform, "Gems", "750", 1404f, true);

        CreateIconAction(topBar.transform, "Notifications", 1550f, () => TogglePanel(notificationPanel));
        CreateIconAction(topBar.transform, "Friends", 1615f, () => TogglePanel(socialPanel));
    }

    private void CreateCurrency(Transform parent, string label, string amount, float x, bool blue)
    {
        Image icon = CreateImage(label + " Currency Icon", parent, blue ? BlueAccent : YellowAccent);
        SetPixelRect(icon.rectTransform, 1672f, 90f, x, 30f, 24f, 24f);
        if (blue)
        {
            SetPixelRect(icon.rectTransform, 1672f, 90f, x + 4f, 34f, 16f, 16f);
            icon.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
        }
        else
        {
            icon.sprite = GetCoinSprite();
        }

        CreatePixelText(parent, label + " Balance", amount, x + 31f, 26f, 78f, 29f, 18f, PrimaryText, TextAlignmentOptions.MidlineLeft, true, 1672f, 90f);
        CreatePixelText(parent, label + " Add", "+", x + 111f, 25f, 22f, 29f, 22f, blue ? PrimaryText : YellowAccent, TextAlignmentOptions.Center, true, 1672f, 90f);
    }

    private void CreateIconAction(Transform parent, string label, float x, Action action)
    {
        Button button = CreateButton(label + " Action", string.Empty, parent,
            new Vector2(x / 1672f, 0.15f), new Vector2((x + 45f) / 1672f, 0.85f),
            new Color(0f, 0f, 0f, 0f), action, out Image background, out _, 12, 10);
        background.color = new Color(0f, 0f, 0f, 0f);
        if (label == "Notifications")
        {
            Image bellTop = CreateImage("Notification Bell Top", background.transform, SecondaryText);
            bellTop.sprite = GetCoinSprite();
            SetPixelRect(bellTop.rectTransform, 45f, 63f, 16f, 11f, 13f, 13f);
            CreatePixelPanel("Notification Bell Body", background.transform, 12f, 20f, 21f, 13f, SecondaryText, 45f, 63f);
            CreatePixelPanel("Notification Bell Base", background.transform, 10f, 32f, 25f, 3f, SecondaryText, 45f, 63f);
            Image clapper = CreateImage("Notification Bell Clapper", background.transform, SecondaryText);
            clapper.sprite = GetCoinSprite();
            SetPixelRect(clapper.rectTransform, 45f, 63f, 20f, 36f, 5f, 5f);
        }
        else if (label == "Friends")
        {
            float[] headX = { 8f, 17f, 27f };
            float[] headY = { 14f, 10f, 14f };
            for (int i = 0; i < headX.Length; i++)
            {
                Image head = CreateImage("Friend Icon Head " + i, background.transform, SecondaryText);
                head.sprite = GetCoinSprite();
                SetPixelRect(head.rectTransform, 45f, 63f, headX[i], headY[i], 10f, 10f);
            }

            CreatePixelPanel("Friend Icon Left Shoulder", background.transform, 5f, 27f, 14f, 9f, SecondaryText, 45f, 63f);
            CreatePixelPanel("Friend Icon Body", background.transform, 13f, 23f, 19f, 14f, SecondaryText, 45f, 63f);
            CreatePixelPanel("Friend Icon Right Shoulder", background.transform, 26f, 27f, 14f, 9f, SecondaryText, 45f, 63f);
        }
        if (label == "Notifications")
        {
            Image dot = CreateImage("Notification Pulse", background.transform, new Color(1f, 45f / 255f, 45f / 255f, 1f));
            SetPixelRect(dot.rectTransform, 45f, 63f, 29f, 3f, 9f, 9f);
            dot.gameObject.AddComponent<PulseDot>();
        }
    }

    private void BuildPlayerCard()
    {
        Image card = CreatePixelPanel("Player Card", safeAreaRoot, 18f, 108f, 382f, 87f, PanelColor);
        card.gameObject.AddComponent<CutCorners>().size = 11f;
        AddOutline(card, BorderColor);

        Image avatarFrame = CreatePixelPanel("Player Avatar Frame", card.transform, 10f, 6f, 76f, 76f, YellowAccent, 382f, 87f);
        Image avatar = CreateImage("Player Avatar", avatarFrame.transform, SecondarySurface);
        SetPixelRect(avatar.rectTransform, 72f, 72f, 2f, 2f, 72f, 72f);
        Texture2D avatarTexture = GetIcon(0);
        if (avatarTexture != null)
        {
            RawImage avatarArtwork = CreateRawImage("Player Avatar Logo", avatarTexture, avatar.transform);
            SetAnchors(avatarArtwork.rectTransform, new Vector2(0.18f, 0.18f), new Vector2(0.82f, 0.82f));
            AddAspectFitter(avatarArtwork.rectTransform, avatarTexture);
        }

        CreatePixelText(card.transform, "Player Name", "LeonGames", 101f, 15f, 190f, 29f, 22f, PrimaryText, TextAlignmentOptions.MidlineLeft, true, 382f, 87f);
        CreatePixelText(card.transform, "Player Level", "Level 23", 101f, 42f, 120f, 23f, 18f, SecondaryText, TextAlignmentOptions.MidlineLeft, false, 382f, 87f);
        Image xpTrack = CreatePixelPanel("XP Track", card.transform, 101f, 68f, 160f, 8f, new Color(0.12f, 0.14f, 0.19f, 1f), 382f, 87f);
        Image xpFill = CreateImage("XP Fill", xpTrack.transform, YellowAccent);
        xpFill.rectTransform.anchorMin = Vector2.zero;
        xpFill.rectTransform.anchorMax = new Vector2(0.4167f, 1f);
        xpFill.rectTransform.offsetMin = Vector2.zero;
        xpFill.rectTransform.offsetMax = Vector2.zero;
        CreatePixelText(card.transform, "XP Value", "1,250 / 3,000 XP", 270f, 61f, 105f, 20f, 15f, SecondaryText, TextAlignmentOptions.MidlineLeft, false, 382f, 87f);
    }

    private void BuildModernLeftNavigation()
    {
        Button playButton = CreateButton("Primary Play", string.Empty, safeAreaRoot, Vector2.zero, Vector2.one, Color.white, StartSelectedMode, out Image playBackground, out _, 20, 16);
        SetPixelRect(playBackground.rectTransform, 1672f, 941f, 18f, 227f, 326f, 99f);
        VerticalGradient playGradient = playBackground.gameObject.AddComponent<VerticalGradient>();
        playGradient.SetColors(new Color(242f / 255f, 174f / 255f, 0f, 1f), YellowAccent);
        playBackground.gameObject.AddComponent<CutCorners>().size = 12f;
        Shadow glow = playBackground.gameObject.AddComponent<Shadow>();
        glow.effectColor = new Color(1f, 198f / 255f, 26f / 255f, 0.45f);
        glow.effectDistance = new Vector2(0f, -4f);
        TextMeshProUGUI triangle =         CreatePixelText(playBackground.transform, "Play Triangle", ">", 32f, 22f, 50f, 46f, 30f, DeepBlack, TextAlignmentOptions.Center, true, 326f, 99f);
        triangle.raycastTarget = false;
        playButtonLabel = CreatePixelText(playBackground.transform, "Play Label", "PLAY", 100f, 22f, 205f, 40f, 36f, DeepBlack, TextAlignmentOptions.MidlineLeft, true, 326f, 99f);
        CreatePixelText(playBackground.transform, "Play Subtitle", "Jump into action!", 101f, 59f, 205f, 25f, 18f, new Color(47f / 255f, 41f / 255f, 28f / 255f, 1f), TextAlignmentOptions.MidlineLeft, false, 326f, 99f);

        string[] labels = { "MULTIPLAYER", "BATTLE ROYALE", "CUSTOM MATCH", "TRAINING" };
        string[] symbols = { "M", "B", "C", "T" };
        float[] tops = { 338f, 418f, 491f, 565f };
        float[] heights = { 70f, 69f, 69f, 65f };
        for (int i = 0; i < labels.Length; i++)
        {
            string section = labels[i];
            Action onClick;
            switch (section)
            {
                case "BATTLE ROYALE":
                    onClick = () =>
                    {
                        SetModePage(0);
                        StartGameplay();
                    };
                    break;
                case "TRAINING":
                    onClick = () =>
                    {
                        SetModePage(1);
                        StartTraining();
                    };
                    break;
                case "MULTIPLAYER":
                    onClick = () => SetLobbyStatus("ONLINE MULTIPLAYER SERVICE NOT CONNECTED");
                    break;
                default:
                    onClick = () => SetLobbyStatus("CUSTOM MATCH SERVICE NOT CONNECTED");
                    break;
            }

            Button button = CreateButton(labels[i], string.Empty, safeAreaRoot, Vector2.zero, Vector2.one, new Color(20f / 255f, 23f / 255f, 31f / 255f, 0.9f),
                () =>
                {
                    SelectSection(section);
                    onClick();
                }, out Image row, out _, 18, 14);
            SetPixelRect(row.rectTransform, 1672f, 941f, 18f, tops[i], 326f, heights[i]);
            row.gameObject.AddComponent<CutCorners>().size = 8f;
            AddOutline(row, BorderColor);
            Image iconCell = CreatePixelPanel(labels[i] + " Icon Cell", row.transform, 0f, 0f, 88f, heights[i], new Color(1f, 1f, 1f, 0.045f), 326f, heights[i]);
            CreatePixelText(iconCell.transform, labels[i] + " Icon", symbols[i], 0f, 0f, 88f, heights[i], 31f, SecondaryText, TextAlignmentOptions.Center, true, 88f, heights[i]);
            TextMeshProUGUI rowLabel = CreatePixelText(row.transform, labels[i] + " Label", labels[i], 99f, 0f, 215f, heights[i], 24f, PrimaryText, TextAlignmentOptions.MidlineLeft, true, 326f, heights[i]);
            Image activeIndicator = CreatePixelPanel(
                labels[i] + " Active Indicator",
                row.transform,
                0f,
                0f,
                4f,
                heights[i],
                YellowAccent,
                326f,
                heights[i]);
            activeIndicator.enabled = false;
            leftMenuItems.Add(new NavigationItem
            {
                Name = labels[i],
                Button = button,
                Background = row,
                Indicator = activeIndicator,
                Label = rowLabel
            });
        }

        matchStatusText = CreatePixelText(
            safeAreaRoot,
            "Lobby Action Status",
            "SELECT A GAME MODE",
            18f,
            632f,
            326f,
            16f,
            10f,
            SecondaryText,
            TextAlignmentOptions.MidlineLeft,
            false);
    }

    private void BuildDailyLoginBanner()
    {
        Image banner = CreatePixelPanel("Daily Login Banner", safeAreaRoot, 18f, 710f, 460f, 117f, new Color(42f / 255f, 18f / 255f, 80f / 255f, 0.96f));
        VerticalGradient gradient = banner.gameObject.AddComponent<VerticalGradient>();
        gradient.SetColors(new Color(75f / 255f, 31f / 255f, 160f / 255f, 0.95f), new Color(42f / 255f, 18f / 255f, 80f / 255f, 0.95f));
        banner.gameObject.AddComponent<CutCorners>().size = 12f;
        AddOutline(banner, new Color(157f / 255f, 99f / 255f, 1f, 0.8f));

        Image crate = CreatePixelPanel("Daily Reward Crate", banner.transform, 18f, 20f, 144f, 78f, new Color(0.22f, 0.1f, 0.42f, 1f), 460f, 117f);
        crate.gameObject.AddComponent<CutCorners>().size = 10f;
        CreatePixelText(crate.transform, "Reward Emblem", "*", 0f, 0f, 144f, 78f, 44f, YellowAccent, TextAlignmentOptions.Center, true, 144f, 78f);
        CreatePixelText(banner.transform, "Daily Login Title", "DAILY LOGIN", 194f, 18f, 230f, 29f, 24f, PrimaryText, TextAlignmentOptions.MidlineLeft, true, 460f, 117f);
        CreatePixelText(banner.transform, "Daily Login Subtitle", "Get awesome rewards!", 194f, 47f, 236f, 25f, 16f, PrimaryText, TextAlignmentOptions.MidlineLeft, false, 460f, 117f);
        Image clock = CreateImage("Daily Login Clock", banner.transform, YellowAccent);
        clock.sprite = GetCoinSprite();
        SetPixelRect(clock.rectTransform, 460f, 117f, 197f, 80f, 18f, 18f);
        Image clockFace = CreateImage("Daily Login Clock Face", clock.transform, PurpleAccent);
        clockFace.sprite = GetCoinSprite();
        SetPixelRect(clockFace.rectTransform, 18f, 18f, 3f, 3f, 12f, 12f);
        CreatePixelPanel("Daily Login Clock Hand", clock.transform, 8f, 5f, 1.5f, 6f, YellowAccent, 18f, 18f);
        CreatePixelPanel("Daily Login Clock Hand Base", clock.transform, 8f, 10f, 5f, 1.5f, YellowAccent, 18f, 18f);
        loginTimerText = CreatePixelText(banner.transform, "Daily Login Timer", "23h 17m left", 222f, 76f, 170f, 25f, 16f, YellowAccent, TextAlignmentOptions.MidlineLeft, true, 460f, 117f);
        Button rewardButton = CreateButton("Daily Reward Open", ">", banner.transform, Vector2.zero, Vector2.one, YellowAccent, () => SetSeasonPage((seasonPage + 1) % 3), out Image rewardArrow, out TextMeshProUGUI arrowText, 31, 24);
        SetPixelRect(rewardArrow.rectTransform, 460f, 117f, 410f, 69f, 45f, 42f);
        arrowText.color = DeepBlack;
        arrowText.fontSize = 30f;
        rewardArrow.gameObject.AddComponent<CutCorners>().size = 8f;
    }

    private void BuildChatAndNewsBar()
    {
        Image chatIcon = CreatePixelPanel("Chat Icon Box", safeAreaRoot, 18f, 851f, 54f, 51f, PanelColor);
        Image chatBubble = CreatePixelPanel("Chat Bubble Icon", chatIcon.transform, 13f, 12f, 28f, 21f, SecondaryText, 54f, 51f);
        chatBubble.gameObject.AddComponent<CutCorners>().size = 5f;
        Image chatTail = CreatePixelPanel("Chat Bubble Tail", chatIcon.transform, 17f, 30f, 7f, 4f, SecondaryText, 54f, 51f);
        chatTail.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -35f);
        Image input = CreatePixelPanel("Chat Input", safeAreaRoot, 72f, 851f, 294f, 51f, PanelColor);
        CreatePixelText(input.transform, "Chat Placeholder", "Tap to chat...", 18f, 0f, 260f, 51f, 18f, SecondaryText, TextAlignmentOptions.MidlineLeft, false, 294f, 51f);

        Button news = CreateButton("News Button", string.Empty, safeAreaRoot, Vector2.zero, Vector2.one, PanelColor, () => TogglePanel(notificationPanel), out Image newsBackground, out _, 18, 14);
        SetPixelRect(newsBackground.rectTransform, 1672f, 941f, 376f, 851f, 148f, 51f);
        CreatePixelText(newsBackground.transform, "News Megaphone", "!", 12f, 0f, 32f, 51f, 24f, YellowAccent, TextAlignmentOptions.Center, true, 148f, 51f);
        CreatePixelText(newsBackground.transform, "News Label", "NEWS", 45f, 0f, 92f, 51f, 20f, PrimaryText, TextAlignmentOptions.MidlineLeft, true, 148f, 51f);
        Image newsDot = CreateImage("News Notification Dot", newsBackground.transform, new Color(1f, 45f / 255f, 45f / 255f, 1f));
        SetPixelRect(newsDot.rectTransform, 148f, 51f, 126f, 12f, 9f, 9f);
        newsDot.gameObject.AddComponent<PulseDot>();
    }

    private void BuildSeasonBanner()
    {
        Image banner = CreatePixelPanel("Season Banner", safeAreaRoot, 1241f, 121f, 411f, 197f, new Color(11f / 255f, 19f / 255f, 31f / 255f, 0.95f));
        banner.gameObject.AddComponent<CutCorners>().size = 9f;
        AddOutline(banner, BorderColor);
        Image artPanel = CreatePixelPanel("Season Artwork", banner.transform, 0f, 0f, 411f, 197f, new Color(31f / 255f, 45f / 255f, 62f / 255f, 1f), 411f, 197f);
        VerticalGradient darken = artPanel.gameObject.AddComponent<VerticalGradient>();
        darken.SetColors(new Color(6f / 255f, 10f / 255f, 19f / 255f, 0.92f), new Color(6f / 255f, 10f / 255f, 19f, 0.12f));
        Image stripe = CreatePixelPanel("Season Art Stripe", artPanel.transform, 254f, 0f, 157f, 197f, new Color(1f, 198f / 255f, 26f / 255f, 0.12f), 411f, 197f);
        stripe.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 22f);
        CreatePixelText(artPanel.transform, "Season Label", "DARK OPS  /  FIELD REPORT", 20f, 19f, 260f, 20f, 12f, YellowAccent, TextAlignmentOptions.MidlineLeft, true, 411f, 197f);
        seasonTitleText = CreatePixelText(artPanel.transform, "Season Title", "SEASON 1", 20f, 109f, 370f, 48f, 40f, PrimaryText, TextAlignmentOptions.MidlineLeft, true, 411f, 197f);
        seasonSubtitleText = CreatePixelText(artPanel.transform, "Season Subtitle", "NEW SEASON. NEW REWARDS.", 21f, 151f, 350f, 24f, 20f, YellowAccent, TextAlignmentOptions.MidlineLeft, true, 411f, 197f);
        Button viewPass = CreateButton("View Pass", string.Empty, artPanel.transform, Vector2.zero, Vector2.one, YellowAccent, () => SetSeasonPage((seasonPage + 1) % 3), out Image passBackground, out _, 16, 13);
        SetPixelRect(passBackground.rectTransform, 411f, 197f, 282f, 176f, 120f, 28f);
        passBackground.gameObject.AddComponent<CutCorners>().size = 7f;
        CreatePixelText(passBackground.transform, "View Pass Label", "VIEW PASS  >", 0f, 0f, 120f, 28f, 16f, DeepBlack, TextAlignmentOptions.Center, true, 120f, 28f);
        Button carousel = CreateButton(
            "Season Carousel",
            string.Empty,
            safeAreaRoot,
            Vector2.zero,
            Vector2.one,
            new Color(0f, 0f, 0f, 0f),
            () => SetSeasonPage((seasonPage + 1) % 3),
            out Image carouselBackground,
            out _,
            12,
            10);
        SetPixelRect(carouselBackground.rectTransform, 1672f, 941f, 1394f, 319f, 95f, 30f);
        carouselBackground.color = new Color(0f, 0f, 0f, 0f);
        float[] dotX = { 1408f, 1437f, 1465f };
        for (int i = 0; i < dotX.Length; i++)
        {
            Image dot = CreatePixelPanel("Season Carousel Dot " + i, safeAreaRoot, dotX[i], 333f, 9f, 9f, i == 0 ? YellowAccent : new Color(0.7f, 0.73f, 0.78f, 0.7f));
            seasonDots.Add(dot);
        }
    }

    private void SetSeasonPage(int page)
    {
        seasonPage = page;
        seasonRotationTimer = 0f;
        string[] titles = { "SEASON 1", "OPERATION FROST", "ELITE REWARDS" };
        string[] subtitles = { "NEW SEASON. NEW REWARDS.", "DEPLOY INTO THE COLD.", "GEAR UP. RANK UP." };
        if (seasonTitleText != null)
        {
            seasonTitleText.text = titles[page];
            seasonSubtitleText.text = subtitles[page];
        }

        for (int i = 0; i < seasonDots.Count; i++)
        {
            seasonDots[i].color = i == page ? YellowAccent : new Color(0.7f, 0.73f, 0.78f, 0.7f);
        }
    }

    private void BuildFriendsCard()
    {
        Image panel = CreatePixelPanel("Online Friends Panel", safeAreaRoot, 1249f, 360f, 403f, 267f, PanelColor);
        AddOutline(panel, BorderColor);
        CreateImage("Friends Online Status", panel.transform, GreenAccent);
        Image statusDot = panel.transform.Find("Friends Online Status").GetComponent<Image>();
        SetPixelRect(statusDot.rectTransform, 403f, 267f, 18f, 17f, 9f, 9f);
        CreatePixelText(panel.transform, "Friends Header", "ONLINE (12)", 37f, 10f, 165f, 30f, 17f, PrimaryText, TextAlignmentOptions.MidlineLeft, true, 403f, 267f);
        CreatePixelText(panel.transform, "Friends See All", "SEE ALL  >", 275f, 10f, 112f, 30f, 14f, SecondaryText, TextAlignmentOptions.MidlineRight, false, 403f, 267f);
        CreatePixelPanel("Friends Divider", panel.transform, 17f, 45f, 369f, 1f, new Color(1f, 1f, 1f, 0.13f), 403f, 267f);

        string[] names = { "DarkRaven", "AlphaSniper", "GhostTech" };
        string[] statuses = { "In Lobby", "In Game", "Online" };
        Color[] statusColors = { GreenAccent, BlueAccent, GreenAccent };
        int[] avatars = { 0, 7, 2 };
        float[] rowY = { 55f, 125f, 195f };
        for (int i = 0; i < names.Length; i++)
        {
            Image avatarFrame = CreatePixelPanel(names[i] + " Avatar Frame", panel.transform, 17f, rowY[i], 58f, 58f, i == 0 ? GreenAccent : new Color(1f, 1f, 1f, 0.14f), 403f, 267f);
            Image avatarBack = CreateImage(names[i] + " Avatar", avatarFrame.transform, SecondarySurface);
            SetPixelRect(avatarBack.rectTransform, 54f, 54f, 2f, 2f, 54f, 54f);
            Texture2D imageTexture = GetIcon(avatars[i]);
            if (imageTexture != null)
            {
                RawImage image = CreateRawImage(names[i] + " Artwork", imageTexture, avatarBack.transform);
                SetAnchors(image.rectTransform, new Vector2(0.08f, 0.08f), new Vector2(0.92f, 0.92f));
                AddAspectFitter(image.rectTransform, imageTexture);
            }

            CreatePixelText(panel.transform, names[i] + " Name", names[i], 97f, rowY[i] + 4f, 205f, 26f, 20f, PrimaryText, TextAlignmentOptions.MidlineLeft, true, 403f, 267f);
            CreatePixelText(panel.transform, names[i] + " Status", statuses[i], 97f, rowY[i] + 30f, 190f, 23f, 18f, statusColors[i], TextAlignmentOptions.MidlineLeft, false, 403f, 267f);
            Button invite = CreateButton(names[i] + " Invite", "+", panel.transform,
                new Vector2(336f / 403f, 1f - (rowY[i] + 54f) / 267f),
                new Vector2(384f / 403f, 1f - (rowY[i] + 6f) / 267f),
                SecondarySurface, ShowInviteUnavailable, out Image inviteBackground, out TextMeshProUGUI inviteLabel, 24, 20);
            AddOutline(inviteBackground, BorderColor);
            inviteLabel.color = PrimaryText;
        }
    }

    private Image CreatePixelPanel(string name, Transform parent, float x, float y, float width, float height, Color color, float parentWidth = 1672f, float parentHeight = 941f)
    {
        Image image = CreateImage(name, parent, color);
        SetPixelRect(image.rectTransform, parentWidth, parentHeight, x, y, width, height);
        return image;
    }

    private TextMeshProUGUI CreatePixelText(
        Transform parent,
        string name,
        string value,
        float x,
        float y,
        float width,
        float height,
        float fontSize,
        Color color,
        TextAlignmentOptions alignment,
        bool bold,
        float parentWidth = 1672f,
        float parentHeight = 941f)
    {
        TextMeshProUGUI text = CreateText(parent, name, value, fontSize, Mathf.Max(8f, fontSize - 2f), color, alignment,
            Vector2.zero, Vector2.one, bold);
        SetPixelRect(text.rectTransform, parentWidth, parentHeight, x, y, width, height);
        return text;
    }

    private static void SetPixelRect(RectTransform rectTransform, float parentWidth, float parentHeight, float x, float y, float width, float height)
    {
        rectTransform.anchorMin = new Vector2(x / parentWidth, 1f - (y + height) / parentHeight);
        rectTransform.anchorMax = new Vector2((x + width) / parentWidth, 1f - y / parentHeight);
        rectTransform.offsetMin = Vector2.zero;
        rectTransform.offsetMax = Vector2.zero;
    }

    private void BuildTopNavigation()
    {
        Image topBar = CreatePanel(
            "Top Navigation",
            safeAreaRoot,
            new Vector2(0.012f, 0.915f),
            new Vector2(0.988f, 0.988f),
            PanelColor);
        AddOutline(topBar, BorderColor);

        if (brandLogo != null)
        {
            Image logoImage = CreateImage("DarkOpsMax Logo", topBar.transform, Color.white);
            logoImage.sprite = brandLogo;
            logoImage.preserveAspect = true;
            SetAnchors(logoImage.rectTransform, new Vector2(0.018f, 0.13f), new Vector2(0.105f, 0.88f));
        }

        CreateText(
            topBar.transform,
            "Game Title",
            "DARKOPSMAX",
            21,
            15,
            PrimaryText,
            TextAlignmentOptions.MidlineLeft,
            new Vector2(0.11f, 0.54f),
            new Vector2(0.225f, 0.95f),
            true);
        CreateText(
            topBar.transform,
            "Season and Level",
            "SEASON 01  /  LEVEL 01",
            11,
            9,
            SecondaryText,
            TextAlignmentOptions.MidlineLeft,
            new Vector2(0.11f, 0.1f),
            new Vector2(0.23f, 0.52f));

        for (int i = 0; i < TopSections.Length; i++)
        {
            float left = 0.235f + i * 0.058f;
            NavigationItem item = CreateNavigationItem(
                topBar.transform,
                TopSections[i],
                GetIcon(i),
                new Vector2(left, 0.12f),
                new Vector2(left + 0.056f, 0.88f),
                true);
            topNavigationItems.Add(item);
        }

        CreateCurrencyChip(topBar.transform, "COIN", "1,250", 0.65f, 0.72f, true);
        CreateCurrencyChip(topBar.transform, "GEMS", "350", 0.725f, 0.795f, false);

        CreateTopActionButton(topBar.transform, "SQUAD", 12, 0.81f, 0.855f, () => TogglePanel(socialPanel));
        CreateTopActionButton(topBar.transform, "ALERT", 10, 0.86f, 0.905f, () => TogglePanel(notificationPanel));
        CreateTopActionButton(topBar.transform, "SET", 8, 0.91f, 0.955f, () => TogglePanel(settingsPanel));

        RawImage avatar = CreateRawImage("Top Profile Icon", GetIcon(7), topBar.transform);
        SetAnchors(avatar.rectTransform, new Vector2(0.96f, 0.2f), new Vector2(0.99f, 0.8f));
        AddAspectFitter(avatar.rectTransform, GetIcon(7));
    }

    private void BuildLeftNavigation()
    {
        Image panel = CreatePanel(
            "Left Navigation Panel",
            safeAreaRoot,
            new Vector2(0.012f, 0.245f),
            new Vector2(0.162f, 0.902f),
            PanelColor);
        AddOutline(panel, BorderColor);

        CreateText(
            panel.transform,
            "Navigation Heading",
            "COMMAND",
            17,
            13,
            PrimaryText,
            TextAlignmentOptions.MidlineLeft,
            new Vector2(0.09f, 0.91f),
            new Vector2(0.92f, 0.98f),
            true);
        CreateText(
            panel.transform,
            "Navigation Subheading",
            "TACTICAL SYSTEMS",
            10,
            9,
            SecondaryText,
            TextAlignmentOptions.MidlineLeft,
            new Vector2(0.09f, 0.86f),
            new Vector2(0.92f, 0.91f));

        for (int i = 0; i < SideSections.Length; i++)
        {
            float top = 0.82f - i * 0.095f;
            NavigationItem item = CreateNavigationItem(
                panel.transform,
                SideSections[i],
                GetIcon(SideIconIndices[i]),
                new Vector2(0.04f, top - 0.075f),
                new Vector2(0.96f, top),
                false);
            sideNavigationItems.Add(item);
        }

        CreateText(
            panel.transform,
            "System Status",
            "BUILD  /  PREVIEW",
            10,
            9,
            SecondaryText,
            TextAlignmentOptions.MidlineLeft,
            new Vector2(0.08f, 0.025f),
            new Vector2(0.92f, 0.08f));
    }

    private void BuildCenterShowcaseLabels()
    {
        CreateText(
            safeAreaRoot,
            "Showcase Eyebrow",
            "SEASON 01  /  BATTLE ROYALE",
            13,
            11,
            BlueAccent,
            TextAlignmentOptions.MidlineLeft,
            new Vector2(0.08f, 0.83f),
            new Vector2(0.55f, 0.89f),
            true);

        sectionTitle = CreateText(
            safeAreaRoot,
            "Selected Section",
            "DARK OPS",
            64,
            34,
            PrimaryText,
            TextAlignmentOptions.MidlineLeft,
            new Vector2(0.08f, 0.68f),
            new Vector2(0.72f, 0.82f),
            true);

        sectionHint = CreateText(
            safeAreaRoot,
            "Section Description",
            "LAST OPERATOR STANDING",
            18,
            13,
            SecondaryText,
            TextAlignmentOptions.MidlineLeft,
            new Vector2(0.08f, 0.635f),
            new Vector2(0.62f, 0.69f));

        Image heroAccent = CreateImage("Hero Accent", safeAreaRoot, BlueAccent);
        SetAnchors(heroAccent.rectTransform, new Vector2(0.08f, 0.605f), new Vector2(0.2f, 0.613f));

        CreateText(
            safeAreaRoot,
            "Operator Rotation Hint",
            "SELECT YOUR MODE  /  DEPLOY TO TRAINING",
            11,
            9,
            SecondaryText,
            TextAlignmentOptions.MidlineLeft,
            new Vector2(0.08f, 0.26f),
            new Vector2(0.52f, 0.3f));
    }

    private void BuildRightInformationPanel()
    {
        Image panel = CreatePanel(
            "Player Information Panel",
            safeAreaRoot,
            new Vector2(0.785f, 0.245f),
            new Vector2(0.988f, 0.902f),
            PanelColor);
        AddOutline(panel, BorderColor);

        CreateText(
            panel.transform,
            "Operator Intel Heading",
            "OPERATIVE INTEL",
            17,
            13,
            PrimaryText,
            TextAlignmentOptions.MidlineLeft,
            new Vector2(0.055f, 0.92f),
            new Vector2(0.95f, 0.98f),
            true);

        string playerName = PlayerPrefs.GetString("PlayerName", "OPERATOR").Trim();
        if (string.IsNullOrEmpty(playerName))
        {
            playerName = "OPERATOR";
        }

        RawImage profileIcon = CreateRawImage("Operator Profile Picture", GetIcon(7), panel.transform);
        SetAnchors(profileIcon.rectTransform, new Vector2(0.75f, 0.79f), new Vector2(0.95f, 0.94f));
        AddAspectFitter(profileIcon.rectTransform, GetIcon(7));

        CreateText(
            panel.transform,
            "Player Name",
            playerName.ToUpperInvariant(),
            24,
            17,
            PrimaryText,
            TextAlignmentOptions.MidlineLeft,
            new Vector2(0.055f, 0.82f),
            new Vector2(0.72f, 0.92f),
            true);
        CreateText(
            panel.transform,
            "Rank and Level",
            "RECRUIT  /  LEVEL 01  /  PREVIEW",
            11,
            9,
            SecondaryText,
            TextAlignmentOptions.MidlineLeft,
            new Vector2(0.055f, 0.76f),
            new Vector2(0.95f, 0.82f));

        CreateText(
            panel.transform,
            "Experience Label",
            "SEASON XP  ·  PREVIEW",
            11,
            9,
            SecondaryText,
            TextAlignmentOptions.MidlineLeft,
            new Vector2(0.055f, 0.69f),
            new Vector2(0.95f, 0.75f));
        CreateProgressBar(
            panel.transform,
            "Experience Progress",
            new Vector2(0.055f, 0.655f),
            new Vector2(0.95f, 0.685f),
            0.36f,
            SecondarySurface,
            BlueAccent);

        CreateText(
            panel.transform,
            "Daily Missions Heading",
            "DAILY MISSIONS  /  PREVIEW",
            13,
            10,
            PrimaryText,
            TextAlignmentOptions.MidlineLeft,
            new Vector2(0.055f, 0.585f),
            new Vector2(0.95f, 0.64f),
            true);
        CreateMissionCard(panel.transform, "MISSION 01", "Complete 3 objectives", "0 / 3  ·  PREVIEW", 5, 0.08f, 0.455f, 0.57f);
        CreateMissionCard(panel.transform, "MISSION 02", "Win an operation", "0 / 1  ·  PREVIEW", 13, 0.08f, 0.325f, 0.44f);
        CreateMissionCard(panel.transform, "MISSION 03", "Play with a squad", "0 / 1  ·  PREVIEW", 11, 0.08f, 0.195f, 0.31f);

        CreateText(
            panel.transform,
            "Notifications Preview",
            "ACCOUNT FEED  /  NOT CONNECTED",
            10,
            9,
            SecondaryText,
            TextAlignmentOptions.MidlineLeft,
            new Vector2(0.055f, 0.055f),
            new Vector2(0.95f, 0.12f));
    }

    private void BuildGameModeArea()
    {
        Image card = CreatePixelPanel("Selected Game Mode", safeAreaRoot, 1249f, 651f, 403f, 139f, PanelColor);
        AddOutline(card, BorderColor);
        card.gameObject.AddComponent<CutCorners>().size = 8f;
        Image mapArtwork = CreatePixelPanel("Military Base Map Preview", card.transform, 1f, 1f, 401f, 137f, new Color(34f / 255f, 46f / 255f, 52f / 255f, 1f), 403f, 139f);
        VerticalGradient mapShade = mapArtwork.gameObject.AddComponent<VerticalGradient>();
        mapShade.SetColors(new Color(4f / 255f, 8f / 255f, 13f / 255f, 0.96f), new Color(8f / 255f, 15f / 255f, 22f / 255f, 0.12f));
        CreatePixelText(mapArtwork.transform, "Mode Eyebrow", "CURRENT ROTATION  /  01", 18f, 75f, 255f, 18f, 11f, YellowAccent, TextAlignmentOptions.MidlineLeft, true, 401f, 137f);
        modeTitleText = CreatePixelText(mapArtwork.transform, "Mode Name", "BATTLE ROYALE", 18f, 94f, 315f, 32f, 24f, PrimaryText, TextAlignmentOptions.MidlineLeft, true, 401f, 137f);
        modeMapText = CreatePixelText(mapArtwork.transform, "Mode Map", "o  Military Base", 18f, 116f, 250f, 21f, 17f, PrimaryText, TextAlignmentOptions.MidlineLeft, false, 401f, 137f);
        matchStatusText.text = "BATTLE ROYALE READY";

        Button swap = CreateButton("Swap Game Mode", "<>", card.transform,
            new Vector2(341f / 403f, 1f - 139f / 139f),
            new Vector2(1f, 1f - 77f / 139f),
            new Color(12f / 255f, 16f / 255f, 23f / 255f, 0.86f),
            CycleGameMode, out Image swapBackground, out TextMeshProUGUI swapLabel, 28, 22);
        AddOutline(swapBackground, BorderColor);
        swapLabel.color = PrimaryText;

        Button deploy = CreateButton("Play Now", string.Empty, safeAreaRoot, Vector2.zero, Vector2.one, Color.white, StartSelectedMode, out Image deployBackground, out _, 20, 16);
        SetPixelRect(deployBackground.rectTransform, 1672f, 941f, 1215f, 805f, 437f, 83f);
        VerticalGradient gradient = deployBackground.gameObject.AddComponent<VerticalGradient>();
        gradient.SetColors(new Color(242f / 255f, 174f / 255f, 0f, 1f), YellowAccent);
        deployBackground.gameObject.AddComponent<CutCorners>().size = 18f;
        Shadow glow = deployBackground.gameObject.AddComponent<Shadow>();
        glow.effectColor = new Color(1f, 198f / 255f, 26f / 255f, 0.45f);
        glow.effectDistance = new Vector2(0f, -5f);
        AddOutline(deployBackground, new Color(1f, 198f / 255f, 26f / 255f, 0.55f));
        CreatePixelText(deployBackground.transform, "Play Now Label", "PLAY NOW", 79f, 0f, 292f, 83f, 46f, DeepBlack, TextAlignmentOptions.Center, true, 437f, 83f);
        CreatePixelText(deployBackground.transform, "Play Now Chevron", ">", 360f, 0f, 58f, 83f, 42f, DeepBlack, TextAlignmentOptions.Center, true, 437f, 83f);
    }

    private void CycleGameMode()
    {
        SetModePage((modePage + 1) % 2);
    }

    private void SetModePage(int page)
    {
        modePage = Mathf.Clamp(page, 0, 1);
        bool trainingSelected = modePage == 1;
        if (modeTitleText != null)
        {
            modeTitleText.text = trainingSelected ? "TRAINING RANGE" : "BATTLE ROYALE";
            modeMapText.text = trainingSelected ? "o  Practice Facility" : "o  Military Base";
        }

        if (matchStatusText != null)
        {
            matchStatusText.text = trainingSelected ? "TRAINING RANGE READY" : "BATTLE ROYALE READY";
        }
    }

    private void CreateModeCard(
        string objectName,
        string title,
        string description,
        int iconIndex,
        Vector2 anchorMin,
        Vector2 anchorMax,
        GameMode mode)
    {
        Image card = CreatePanel(objectName, safeAreaRoot, anchorMin, anchorMax, SecondarySurface);
        card.raycastTarget = true;
        Outline outline = AddOutline(card, BorderColor);
        Button button = card.gameObject.AddComponent<Button>();
        button.targetGraphic = card;
        button.transition = Selectable.Transition.ColorTint;
        button.onClick.AddListener(() => SelectGameMode(mode));

        ColorBlock colors = button.colors;
        colors.normalColor = SecondarySurface;
        colors.highlightedColor = new Color(0.27f, 0.43f, 0.55f, 1f);
        colors.pressedColor = new Color(0.19f, 0.32f, 0.43f, 1f);
        button.colors = colors;

        Texture2D texture = GetIcon(iconIndex);
        if (texture != null)
        {
            RawImage icon = CreateRawImage(title + " Artwork", texture, card.transform);
            SetAnchors(icon.rectTransform, new Vector2(0.04f, 0.16f), new Vector2(0.27f, 0.84f));
            AddAspectFitter(icon.rectTransform, texture);
        }

        CreateText(
            card.transform,
            title + " Title",
            title,
            19,
            14,
            PrimaryText,
            TextAlignmentOptions.MidlineLeft,
            new Vector2(0.31f, 0.57f),
            new Vector2(0.96f, 0.9f),
            true);
        CreateText(
            card.transform,
            title + " Description",
            description,
            11,
            9,
            SecondaryText,
            TextAlignmentOptions.MidlineLeft,
            new Vector2(0.31f, 0.16f),
            new Vector2(0.96f, 0.55f));

        Image indicator = CreateImage(title + " Selection Indicator", card.transform, BlueAccent);
        SetAnchors(indicator.rectTransform, new Vector2(0.31f, 0.06f), new Vector2(0.53f, 0.09f));
        indicator.enabled = false;

        modeCardBackgrounds.Add(card);
        modeCardOutlines.Add(outline);
        modeCardButtons.Add(button);
        modeCardIndicators.Add(indicator);
    }

    private void BuildSocialPanel()
    {
        RectTransform panel;
        socialPanel = CreateOverlay(
            "Squad and Friends Overlay",
            "SQUAD  /  FRIENDS",
            new Vector2(0.6f, 0.24f),
            new Vector2(0.985f, 0.88f),
            out panel);

        socialStatusText = CreateText(
            panel,
            "Social Connection Status",
            "FRIEND SERVICE NOT CONNECTED",
            13,
            10,
            SecondaryText,
            TextAlignmentOptions.MidlineLeft,
            new Vector2(0.05f, 0.81f),
            new Vector2(0.92f, 0.87f));

        string playerName = PlayerPrefs.GetString("PlayerName", "OPERATOR").Trim();
        if (string.IsNullOrEmpty(playerName))
        {
            playerName = "OPERATOR";
        }

        for (int i = 0; i < 5; i++)
        {
            float top = 0.78f - i * 0.13f;
            Image slot = CreatePanel(
                "Squad Slot " + (i + 1),
                panel,
                new Vector2(0.05f, top - 0.105f),
                new Vector2(0.95f, top),
                SecondarySurface);
            string slotName = i == 0 ? playerName.ToUpperInvariant() + "  /  YOU" : "EMPTY SQUAD SLOT";
            CreateText(
                slot.transform,
                "Squad Member",
                slotName,
                14,
                11,
                PrimaryText,
                TextAlignmentOptions.MidlineLeft,
                new Vector2(0.05f, 0.2f),
                new Vector2(0.66f, 0.8f),
                i == 0);

            if (i > 0)
            {
                CreateButton(
                    "Invite Squad Member",
                    "INVITE",
                    slot.transform,
                    new Vector2(0.7f, 0.18f),
                    new Vector2(0.96f, 0.82f),
                    BlueAccent,
                    ShowInviteUnavailable,
                    out _,
                    out _,
                    12,
                    10);
            }
        }

        socialPanel.SetActive(false);
    }

    private void BuildNotificationPanel()
    {
        RectTransform panel;
        notificationPanel = CreateOverlay(
            "Notifications Overlay",
            "NOTIFICATIONS",
            new Vector2(0.63f, 0.45f),
            new Vector2(0.985f, 0.88f),
            out panel);

        CreateText(
            panel,
            "Notifications Connection Status",
            "ACCOUNT NOT CONNECTED",
            13,
            10,
            SecondaryText,
            TextAlignmentOptions.MidlineLeft,
            new Vector2(0.06f, 0.75f),
            new Vector2(0.94f, 0.87f));
        CreateText(
            panel,
            "Notifications Empty State",
            "No account notifications are available yet.",
            16,
            12,
            PrimaryText,
            TextAlignmentOptions.TopLeft,
            new Vector2(0.06f, 0.35f),
            new Vector2(0.94f, 0.72f));

        notificationPanel.SetActive(false);
    }

    private void BuildSettingsPanel()
    {
        RectTransform panel;
        settingsPanel = CreateOverlay(
            "Settings Overlay",
            "SETTINGS",
            new Vector2(0.27f, 0.16f),
            new Vector2(0.73f, 0.87f),
            out panel);

        CreateSettingsValueButton(
            panel,
            "Graphics Quality",
            new Vector2(0.06f, 0.68f),
            new Vector2(0.94f, 0.78f),
            out qualityButtonLabel,
            CycleGraphicsQuality);
        CreateSettingsValueButton(
            panel,
            "Display Mode",
            new Vector2(0.06f, 0.55f),
            new Vector2(0.94f, 0.65f),
            out fullscreenButtonLabel,
            ToggleFullscreen);
        CreateSettingsValueButton(
            panel,
            "V-Sync",
            new Vector2(0.06f, 0.42f),
            new Vector2(0.94f, 0.52f),
            out vSyncButtonLabel,
            ToggleVSync);

        CreateSliderRow(
            panel,
            "MASTER VOLUME",
            new Vector2(0.06f, 0.29f),
            new Vector2(0.94f, 0.39f),
            PlayerPrefs.GetFloat("MasterVolume", 0.75f),
            value =>
            {
                AudioListener.volume = value;
                PlayerPrefs.SetFloat("MasterVolume", value);
            });
        CreateSliderRow(
            panel,
            "MUSIC VOLUME",
            new Vector2(0.06f, 0.16f),
            new Vector2(0.94f, 0.26f),
            PlayerPrefs.GetFloat("LobbyMusicVolume", 0.35f),
            value =>
            {
                if (musicSource != null)
                {
                    musicSource.volume = value;
                }

                PlayerPrefs.SetFloat("LobbyMusicVolume", value);
            });
        CreateSliderRow(
            panel,
            "MOUSE SENSITIVITY",
            new Vector2(0.06f, 0.03f),
            new Vector2(0.94f, 0.13f),
            PlayerPrefs.GetFloat("MouseSensitivity", 0.5f),
            value => PlayerPrefs.SetFloat("MouseSensitivity", value));

        UpdateSettingsValueLabels();
        settingsPanel.SetActive(false);
    }

    private GameObject CreateOverlay(
        string objectName,
        string heading,
        Vector2 panelAnchorMin,
        Vector2 panelAnchorMax,
        out RectTransform content)
    {
        GameObject overlay = new GameObject(objectName, typeof(RectTransform));
        overlay.transform.SetParent(safeAreaRoot, false);
        RectTransform overlayRect = overlay.GetComponent<RectTransform>();
        SetAnchors(overlayRect, Vector2.zero, Vector2.one);

        Image dimmer = CreateImage(objectName + " Dimmer", overlay.transform, new Color(0f, 0f, 0f, 0.58f));
        dimmer.raycastTarget = true;
        SetAnchors(dimmer.rectTransform, Vector2.zero, Vector2.one);

        Image panel = CreatePanel(
            objectName + " Panel",
            overlay.transform,
            panelAnchorMin,
            panelAnchorMax,
            PanelColor);
        AddOutline(panel, BorderColor);
        content = panel.rectTransform;

        CreateText(
            content,
            objectName + " Heading",
            heading,
            22,
            17,
            PrimaryText,
            TextAlignmentOptions.MidlineLeft,
            new Vector2(0.05f, 0.88f),
            new Vector2(0.78f, 0.98f),
            true);
        CreateButton(
            objectName + " Close",
            "CLOSE",
            content,
            new Vector2(0.8f, 0.9f),
            new Vector2(0.96f, 0.98f),
            SecondarySurface,
            () => overlay.SetActive(false),
            out _,
            out _,
            11,
            9);

        return overlay;
    }

    private NavigationItem CreateNavigationItem(
        Transform parent,
        string label,
        Texture2D icon,
        Vector2 anchorMin,
        Vector2 anchorMax,
        bool compact)
    {
        Image background = CreatePanel(
            label + " Navigation Item",
            parent,
            anchorMin,
            anchorMax,
            new Color(SecondarySurface.r, SecondarySurface.g, SecondarySurface.b, 0.16f));
        background.raycastTarget = true;
        Button button = background.gameObject.AddComponent<Button>();
        button.targetGraphic = background;
        button.transition = Selectable.Transition.ColorTint;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        background.gameObject.AddComponent<LobbyButtonFeedback>();

        Image indicator = CreateImage(label + " Active Indicator", background.transform, YellowAccent);
        if (compact)
        {
            SetAnchors(indicator.rectTransform, new Vector2(0.1f, 0.01f), new Vector2(0.9f, 0.035f));
        }
        else
        {
            SetAnchors(indicator.rectTransform, new Vector2(0.015f, 0.12f), new Vector2(0.035f, 0.88f));
        }
        indicator.enabled = false;

        RawImage navigationIcon = null;
        if (icon != null)
        {
            navigationIcon = CreateRawImage(label + " Icon", icon, background.transform);
            Vector2 iconMin = compact ? new Vector2(0.34f, 0.48f) : new Vector2(0.08f, 0.22f);
            Vector2 iconMax = compact ? new Vector2(0.66f, 0.88f) : new Vector2(0.26f, 0.78f);
            SetAnchors(navigationIcon.rectTransform, iconMin, iconMax);
            AddAspectFitter(navigationIcon.rectTransform, icon);
        }

        Vector2 textMin = compact ? new Vector2(0.02f, 0.08f) : new Vector2(0.32f, 0.12f);
        Vector2 textMax = compact ? new Vector2(0.98f, 0.43f) : new Vector2(0.94f, 0.92f);
        TextMeshProUGUI text = CreateText(
            background.transform,
            label + " Navigation Label",
            label,
            compact ? 12 : 14,
            compact ? 10 : 11,
            SecondaryText,
            compact ? TextAlignmentOptions.Center : TextAlignmentOptions.MidlineLeft,
            textMin,
            textMax,
            true);

        NavigationItem item = new NavigationItem
        {
            Name = label,
            Button = button,
            Background = background,
            Indicator = indicator,
            Label = text,
            Icon = navigationIcon
        };
        button.onClick.AddListener(() => SelectSection(label));

        ColorBlock colors = button.colors;
        colors.normalColor = background.color;
        colors.highlightedColor = new Color(YellowAccent.r, YellowAccent.g, YellowAccent.b, 0.16f);
        colors.pressedColor = new Color(YellowAccent.r, YellowAccent.g, YellowAccent.b, 0.28f);
        button.colors = colors;
        return item;
    }

    private void CreateTopActionButton(
        Transform parent,
        string label,
        int iconIndex,
        float xMin,
        float xMax,
        Action action)
    {
        Button button = CreateButton(
            label + " Action",
            label,
            parent,
            new Vector2(xMin, 0.14f),
            new Vector2(xMax, 0.86f),
            SecondarySurface,
            action,
            out Image background,
            out TextMeshProUGUI text,
            10,
            9);
        text.alignment = TextAlignmentOptions.Bottom;
        text.rectTransform.anchorMin = new Vector2(0.02f, 0.03f);
        text.rectTransform.anchorMax = new Vector2(0.98f, 0.38f);

        Texture2D texture = GetIcon(iconIndex);
        if (texture != null)
        {
            RawImage icon = CreateRawImage(label + " Icon", texture, background.transform);
            SetAnchors(icon.rectTransform, new Vector2(0.25f, 0.4f), new Vector2(0.75f, 0.93f));
            AddAspectFitter(icon.rectTransform, texture);
        }
    }

    private void CreateCurrencyChip(Transform parent, string label, string amount, float xMin, float xMax, bool coin)
    {
        Image chip = CreatePanel(
            label + " Currency",
            parent,
            new Vector2(xMin, 0.16f),
            new Vector2(xMax, 0.84f),
            new Color(DeepBlack.r, DeepBlack.g, DeepBlack.b, 0.82f));
        if (coin)
        {
            Image icon = CreateImage(label + " Icon", chip.transform, new Color(0.89f, 0.67f, 0.26f, 1f));
            icon.sprite = GetCoinSprite();
            SetAnchors(icon.rectTransform, new Vector2(0.06f, 0.22f), new Vector2(0.31f, 0.78f));
        }
        else
        {
            Texture2D texture = GetIcon(4);
            if (texture != null)
            {
                RawImage icon = CreateRawImage(label + " Icon", texture, chip.transform);
                SetAnchors(icon.rectTransform, new Vector2(0.06f, 0.22f), new Vector2(0.31f, 0.78f));
                AddAspectFitter(icon.rectTransform, texture);
            }
        }

        CreateText(
            chip.transform,
            label + " Balance",
            amount,
            13,
            10,
            PrimaryText,
            TextAlignmentOptions.Midline,
            new Vector2(0.33f, 0.35f),
            new Vector2(0.96f, 0.9f),
            true);
        CreateText(
            chip.transform,
            label + " Label",
            label + "  /  DEMO",
            8,
            7,
            SecondaryText,
            TextAlignmentOptions.Midline,
            new Vector2(0.33f, 0.04f),
            new Vector2(0.96f, 0.4f));
    }

    private void CreateMissionCard(
        Transform parent,
        string title,
        string description,
        string progress,
        int iconIndex,
        float progressAmount,
        float yMin,
        float yMax)
    {
        Image card = CreatePanel(
            title + " Card",
            parent,
            new Vector2(0.045f, yMin),
            new Vector2(0.955f, yMax),
            new Color(SecondarySurface.r, SecondarySurface.g, SecondarySurface.b, 0.58f));
        Texture2D texture = GetIcon(iconIndex);
        if (texture != null)
        {
            RawImage icon = CreateRawImage(title + " Icon", texture, card.transform);
            SetAnchors(icon.rectTransform, new Vector2(0.05f, 0.24f), new Vector2(0.19f, 0.82f));
            AddAspectFitter(icon.rectTransform, texture);
        }

        CreateText(
            card.transform,
            title + " Title",
            title,
            11,
            9,
            BlueAccent,
            TextAlignmentOptions.MidlineLeft,
            new Vector2(0.23f, 0.65f),
            new Vector2(0.95f, 0.95f),
            true);
        CreateText(
            card.transform,
            title + " Description",
            description,
            12,
            9,
            PrimaryText,
            TextAlignmentOptions.MidlineLeft,
            new Vector2(0.23f, 0.36f),
            new Vector2(0.95f, 0.68f));
        CreateText(
            card.transform,
            title + " Progress",
            progress,
            9,
            8,
            SecondaryText,
            TextAlignmentOptions.MidlineLeft,
            new Vector2(0.23f, 0.12f),
            new Vector2(0.95f, 0.32f));
        CreateProgressBar(
            card.transform,
            title + " Mission Progress",
            new Vector2(0.05f, 0.035f),
            new Vector2(0.95f, 0.095f),
            progressAmount,
            new Color(DeepBlack.r, DeepBlack.g, DeepBlack.b, 0.68f),
            BlueAccent);
    }

    private void CreateProgressBar(
        Transform parent,
        string objectName,
        Vector2 anchorMin,
        Vector2 anchorMax,
        float amount,
        Color trackColor,
        Color fillColor)
    {
        Image track = CreateImage(objectName + " Track", parent, trackColor);
        SetAnchors(track.rectTransform, anchorMin, anchorMax);
        Image fill = CreateImage(objectName + " Fill", track.transform, fillColor);
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;
        fill.fillOrigin = (int)Image.OriginHorizontal.Left;
        fill.fillAmount = Mathf.Clamp01(amount);
        SetAnchors(fill.rectTransform, Vector2.zero, Vector2.one);
    }

    private void CreateSettingsValueButton(
        Transform parent,
        string label,
        Vector2 anchorMin,
        Vector2 anchorMax,
        out TextMeshProUGUI buttonText,
        Action action)
    {
        CreateText(
            parent,
            label + " Label",
            label.ToUpperInvariant(),
            13,
            10,
            SecondaryText,
            TextAlignmentOptions.MidlineLeft,
            new Vector2(anchorMin.x, anchorMin.y + 0.1f),
            new Vector2(anchorMin.x + 0.38f, anchorMax.y - 0.1f));
        CreateButton(
            label + " Setting",
            string.Empty,
            parent,
            new Vector2(anchorMin.x + 0.4f, anchorMin.y),
            new Vector2(anchorMax.x, anchorMax.y),
            SecondarySurface,
            action,
            out _,
            out buttonText,
            13,
            10);
    }

    private Slider CreateSliderRow(
        Transform parent,
        string label,
        Vector2 anchorMin,
        Vector2 anchorMax,
        float initialValue,
        Action<float> changed)
    {
        CreateText(
            parent,
            label + " Label",
            label,
            12,
            10,
            SecondaryText,
            TextAlignmentOptions.MidlineLeft,
            new Vector2(anchorMin.x, anchorMin.y + 0.08f),
            new Vector2(anchorMin.x + 0.36f, anchorMax.y - 0.08f));

        Image track = CreateImage(label + " Track", parent, new Color(0.09f, 0.14f, 0.18f, 1f));
        track.raycastTarget = true;
        SetAnchors(track.rectTransform, new Vector2(anchorMin.x + 0.38f, anchorMin.y + 0.25f), new Vector2(anchorMax.x, anchorMax.y - 0.25f));
        Image fill = CreateImage(label + " Fill", track.transform, BlueAccent);
        SetAnchors(fill.rectTransform, new Vector2(0f, 0.18f), new Vector2(Mathf.Clamp01(initialValue), 0.82f));
        Image handle = CreateImage(label + " Handle", track.transform, PrimaryText);
        handle.raycastTarget = true;
        SetAnchors(handle.rectTransform, new Vector2(Mathf.Clamp01(initialValue), 0f), new Vector2(Mathf.Clamp01(initialValue), 1f));
        handle.rectTransform.sizeDelta = new Vector2(14f, 0f);

        Slider slider = track.gameObject.AddComponent<Slider>();
        slider.fillRect = fill.rectTransform;
        slider.handleRect = handle.rectTransform;
        slider.targetGraphic = handle;
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.SetValueWithoutNotify(Mathf.Clamp01(initialValue));
        slider.onValueChanged.AddListener(value => changed(value));
        return slider;
    }

    private Button CreateButton(
        string objectName,
        string label,
        Transform parent,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Color backgroundColor,
        Action action,
        out Image background,
        out TextMeshProUGUI buttonText,
        int fontSize,
        int minimumFontSize)
    {
        background = CreateImage(objectName, parent, backgroundColor);
        SetAnchors(background.rectTransform, anchorMin, anchorMax);
        background.raycastTarget = true;

        Button button = background.gameObject.AddComponent<Button>();
        button.targetGraphic = background;
        background.gameObject.AddComponent<LobbyButtonFeedback>();
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        button.onClick.AddListener(() => action());
        ColorBlock colors = button.colors;
        colors.normalColor = backgroundColor;
        colors.highlightedColor = Color.Lerp(backgroundColor, YellowAccent, 0.22f);
        colors.pressedColor = Color.Lerp(backgroundColor, DeepBlack, 0.3f);
        colors.disabledColor = new Color(SecondaryText.r, SecondaryText.g, SecondaryText.b, 0.35f);
        button.colors = colors;

        buttonText = CreateText(
            background.transform,
            objectName + " Label",
            label,
            fontSize,
            minimumFontSize,
            PrimaryText,
            TextAlignmentOptions.Center,
            new Vector2(0.04f, 0.04f),
            new Vector2(0.96f, 0.96f),
            true);
        return button;
    }

    private TextMeshProUGUI CreateText(
        Transform parent,
        string objectName,
        string value,
        float fontSize,
        float minimumFontSize,
        Color color,
        TextAlignmentOptions alignment,
        Vector2 anchorMin,
        Vector2 anchorMax,
        bool bold = true)
    {
        GameObject textObject = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(TextMeshProUGUI));
        textObject.transform.SetParent(parent, false);
        TextMeshProUGUI text = textObject.GetComponent<TextMeshProUGUI>();
        text.font = fontAsset;
        text.text = value;
        text.fontSize = fontSize;
        text.fontSizeMin = minimumFontSize;
        text.fontSizeMax = fontSize;
        text.enableAutoSizing = true;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.overflowMode = TextOverflowModes.Truncate;
        text.alignment = alignment;
        text.color = color;
        text.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
        text.raycastTarget = false;
        Shadow shadow = textObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.5f);
        shadow.effectDistance = new Vector2(1f, -1f);
        SetAnchors(text.rectTransform, anchorMin, anchorMax);
        return text;
    }

    private Image CreatePanel(
        string objectName,
        Transform parent,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Color color)
    {
        Image panel = CreateImage(objectName, parent, color);
        SetAnchors(panel.rectTransform, anchorMin, anchorMax);
        return panel;
    }

    private Image CreateImage(string objectName, Transform parent, Color color)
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

    private RawImage CreateRawImage(string objectName, Texture texture, Transform parent)
    {
        GameObject imageObject = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(RawImage));
        imageObject.transform.SetParent(parent, false);
        RawImage image = imageObject.GetComponent<RawImage>();
        image.texture = texture;
        image.raycastTarget = false;
        return image;
    }

    private Texture2D GetIcon(int index)
    {
        if (icons == null || index < 0 || index >= icons.Length)
        {
            return null;
        }

        return icons[index];
    }

    private void AddAspectFitter(RectTransform rectTransform, Texture texture)
    {
        if (texture == null || texture.height <= 0)
        {
            return;
        }

        AspectRatioFitter fitter = rectTransform.gameObject.AddComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        fitter.aspectRatio = texture.width / (float)texture.height;
    }

    private Outline AddOutline(Graphic graphic, Color color)
    {
        Outline outline = graphic.gameObject.AddComponent<Outline>();
        outline.effectColor = color;
        outline.effectDistance = new Vector2(1f, -1f);
        return outline;
    }

    private void SelectSection(string section)
    {
        selectedSection = section;
        if (sectionTitle != null)
        {
            sectionTitle.text = section == "HOME" ? "DARK OPS" : section;
        }

        if (sectionHint != null)
        {
            sectionHint.text = section == "HOME" ? "LAST OPERATOR STANDING" : GetSectionDescription(section);
        }

        if (matchStatusText != null)
        {
            matchStatusText.text = GetSectionDescription(section);
        }

        UpdateNavigationVisuals(topNavigationItems);
        UpdateNavigationVisuals(sideNavigationItems);
        UpdateNavigationVisuals(leftMenuItems);
    }

    private string GetSectionDescription(string section)
    {
        switch (section)
        {
            case "HOME":
                return "BATTLE ROYALE READY  /  SELECT TRAINING TO PRACTICE";
            case "OPERATORS":
                return "OPERATOR SHOWCASE  /  CHARACTER SELECTION PREVIEW";
            case "LOADOUT":
                return "EQUIPMENT CONFIGURATION  /  PREVIEW";
            case "ARMORY":
                return "WEAPONS AND EQUIPMENT  /  PREVIEW";
            case "MAPS":
                return "MAP ROTATION  /  TRAINING PREVIEW";
            case "MISSIONS":
                return "DAILY AND WEEKLY OBJECTIVES  /  PREVIEW";
            case "DOWNLOADS":
                return "DOWNLOADS  /  SERVICE NOT CONNECTED";
            case "PROGRESSION":
                return "PLAYER ADVANCEMENT  /  PREVIEW";
            case "BATTLE PASS":
                return "SEASONAL REWARDS  /  PREVIEW";
            case "STORE":
                return "STORE  /  ACCOUNT SERVICE NOT CONNECTED";
            case "EVENTS":
                return "EVENTS  /  ACCOUNT SERVICE NOT CONNECTED";
            case "PROFILE":
                return "OPERATOR BATTLE CARD  /  CAREER STATS";
            case "SETTINGS":
                return "DISPLAY AND AUDIO CONFIGURATION";
            default:
                return "COMMAND CENTRE  /  SELECT A SYSTEM";
        }
    }

    private void UpdateNavigationVisuals(List<NavigationItem> items)
    {
        foreach (NavigationItem item in items)
        {
            bool active = item.Name == selectedSection;
            item.Indicator.enabled = active;
            item.Label.color = active ? YellowAccent : SecondaryText;
            if (item.Icon != null)
            {
                item.Icon.color = active ? YellowAccent : Color.white;
            }

            Color normalColor = active
                ? new Color(YellowAccent.r, YellowAccent.g, YellowAccent.b, 0.12f)
                : new Color(SecondarySurface.r, SecondarySurface.g, SecondarySurface.b, 0.16f);
            ColorBlock colors = item.Button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 1f, 1f, 1f);
            colors.pressedColor = new Color(0.82f, 0.82f, 0.82f, 1f);
            item.Button.colors = colors;
            item.Background.color = normalColor;
            item.Indicator.color = YellowAccent;
        }
    }

    private void SelectGameMode(GameMode mode)
    {
        selectedMode = mode;
        UpdateModeSelection();
        if (matchStatusText != null)
        {
            matchStatusText.text = "TRAINING RANGE READY";
        }
    }

    private void UpdateModeSelection()
    {
        for (int i = 0; i < modeCardBackgrounds.Count; i++)
        {
            bool selected = (i == 0 && selectedMode == GameMode.BattleRoyale) ||
                            (i == 1 && selectedMode == GameMode.Squad);
            modeCardOutlines[i].effectColor = selected ? BlueAccent : BorderColor;
            modeCardIndicators[i].enabled = selected;
            ColorBlock colors = modeCardButtons[i].colors;
            colors.normalColor = selected ? new Color(BlueAccent.r, BlueAccent.g, BlueAccent.b, 0.34f) : SecondarySurface;
            colors.highlightedColor = new Color(BlueAccent.r, BlueAccent.g, BlueAccent.b, 0.48f);
            colors.pressedColor = new Color(BlueAccent.r, BlueAccent.g, BlueAccent.b, 0.62f);
            modeCardButtons[i].colors = colors;
        }
    }

    private void StartSelectedMode()
    {
        if (modePage == 1)
        {
            StartTraining();
        }
        else
        {
            StartGameplay();
        }
    }

    private void StartGameplay()
    {
        if (loadingSceneTransitionStarted)
        {
            return;
        }

        loadingSceneTransitionStarted = true;
        if (matchStatusText != null)
        {
            matchStatusText.text = "ENTERING BATTLE ROYALE";
        }

        if (playButtonLabel != null)
        {
            playButtonLabel.text = "LOADING...";
        }

        GameStartLoadingScreen.LoadGameplayAfterTraining();
    }

    private void StartTraining()
    {
        if (loadingSceneTransitionStarted)
        {
            return;
        }

        SetModePage(1);
        loadingSceneTransitionStarted = true;
        if (matchStatusText != null)
        {
            matchStatusText.text = "ENTERING TRAINING RANGE";
        }

        if (playButtonLabel != null)
        {
            playButtonLabel.text = "LOADING...";
        }

        GameStartLoadingScreen.LoadTraining();
    }

    private void SetLobbyStatus(string message)
    {
        if (matchStatusText != null)
        {
            matchStatusText.text = message;
        }
    }

    private void ShowInviteUnavailable()
    {
        if (socialStatusText != null)
        {
            socialStatusText.text = "INVITES UNAVAILABLE  /  FRIEND SERVICE NOT CONNECTED";
        }

        Debug.LogWarning("Squad invites are unavailable because no friend service is configured.", this);
    }

    private void TogglePanel(GameObject panel)
    {
        if (panel == null)
        {
            return;
        }

        bool shouldOpen = !panel.activeSelf;
        socialPanel.SetActive(false);
        notificationPanel.SetActive(false);
        settingsPanel.SetActive(false);

        if (shouldOpen)
        {
            panel.SetActive(true);
            panel.transform.SetAsLastSibling();
        }
    }

    private void CycleGraphicsQuality()
    {
        string[] levels = QualitySettings.names;
        if (levels == null || levels.Length == 0)
        {
            Debug.LogError("No graphics quality levels are configured in the project.", this);
            return;
        }

        int nextLevel = (QualitySettings.GetQualityLevel() + 1) % levels.Length;
        QualitySettings.SetQualityLevel(nextLevel, true);
        UpdateSettingsValueLabels();
    }

    private void ToggleFullscreen()
    {
        Screen.fullScreen = !Screen.fullScreen;
        UpdateSettingsValueLabels();
    }

    private void ToggleVSync()
    {
        QualitySettings.vSyncCount = QualitySettings.vSyncCount == 0 ? 1 : 0;
        UpdateSettingsValueLabels();
    }

    private void UpdateSettingsValueLabels()
    {
        if (qualityButtonLabel != null)
        {
            string[] levels = QualitySettings.names;
            int current = QualitySettings.GetQualityLevel();
            qualityButtonLabel.text = levels.Length > current ? levels[current].ToUpperInvariant() : "UNAVAILABLE";
        }

        if (fullscreenButtonLabel != null)
        {
            fullscreenButtonLabel.text = Screen.fullScreen ? "FULLSCREEN" : "WINDOWED";
        }

        if (vSyncButtonLabel != null)
        {
            vSyncButtonLabel.text = QualitySettings.vSyncCount == 0 ? "OFF" : "ON";
        }
    }

    private void UpdateSafeArea(bool force = false)
    {
        if (safeAreaRoot == null || Screen.width <= 0 || Screen.height <= 0)
        {
            return;
        }

        Rect safeArea = Screen.safeArea;
        if (!force && hasAppliedSafeArea && safeArea == lastSafeArea)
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

    private static void SetAnchors(RectTransform rectTransform, Vector2 anchorMin, Vector2 anchorMax)
    {
        rectTransform.anchorMin = anchorMin;
        rectTransform.anchorMax = anchorMax;
        rectTransform.offsetMin = Vector2.zero;
        rectTransform.offsetMax = Vector2.zero;
    }

    private static Sprite GetWhiteSprite()
    {
        if (whiteSprite == null)
        {
            whiteSprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f));
        }

        return whiteSprite;
    }

    private static Sprite GetCoinSprite()
    {
        if (coinSprite == null)
        {
            const int size = 48;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Bilinear;
            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f - size * 0.5f) / (size * 0.5f);
                    float dy = (y + 0.5f - size * 0.5f) / (size * 0.5f);
                    pixels[y * size + x] = dx * dx + dy * dy <= 0.88f ? Color.white : Color.clear;
                }
            }

            texture.SetPixels(pixels);
            texture.Apply();
            coinSprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f));
        }

        return coinSprite;
    }
}
