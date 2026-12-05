using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class signup : MonoBehaviour
{
    private const int MaximumNameLength = 24;
    private const string PlayerNameKey = "PlayerName";
    private static readonly Color BackgroundColor = new Color(0.015f, 0.015f, 0.02f, 1f);
    private static readonly Color PanelColor = new Color(0.07f, 0.07f, 0.085f, 1f);
    private static readonly Color AccentColor = new Color(0.94f, 0.035f, 0.12f, 1f);
    private static readonly Color MutedColor = new Color(0.55f, 0.56f, 0.59f, 1f);
    private static Sprite whiteSprite;

    [SerializeField] private Font uiFont;

    private RectTransform safeAreaRoot;
    private Rect lastSafeArea;
    private bool hasAppliedSafeArea;
    private Text nameInputText;
    private Text placeholderText;
    private Text feedbackText;
    private string enteredName = string.Empty;
    private bool nameFieldFocused = true;
    private bool hasSubmitted;
    private Keyboard subscribedKeyboard;
    private TouchScreenKeyboard touchKeyboard;

    private void Start()
    {
        if (uiFont == null)
        {
            Debug.LogError("The UI font has not been assigned to the signup screen.", this);
        }

        CreateSignupUI();
        UpdateNameDisplay();
        SubscribeToCurrentKeyboard();
    }

    private void Update()
    {
        UpdateSafeArea();
        SubscribeToCurrentKeyboard();
        UpdateTouchKeyboard();
        HandleKeyboardShortcuts();
    }

    private void OnDisable()
    {
        if (subscribedKeyboard != null)
        {
            subscribedKeyboard.onTextInput -= HandleTextInput;
            subscribedKeyboard = null;
        }
    }

    private void CreateSignupUI()
    {
        CreateEventSystemIfNeeded();

        GameObject canvasObject = new GameObject(
            "Signup Canvas",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        Image background = CreateImage("Black Background", canvas.transform);
        background.color = BackgroundColor;
        background.raycastTarget = false;
        SetAnchors(background.rectTransform, Vector2.zero, Vector2.one);

        safeAreaRoot = new GameObject("Safe Area", typeof(RectTransform)).GetComponent<RectTransform>();
        safeAreaRoot.SetParent(canvas.transform, false);
        UpdateSafeArea();

        Image panel = CreateImage("Signup Panel", safeAreaRoot);
        panel.color = PanelColor;
        panel.raycastTarget = false;
        SetAnchors(panel.rectTransform, new Vector2(0.08f, 0.25f), new Vector2(0.92f, 0.75f));
        Outline panelOutline = panel.gameObject.AddComponent<Outline>();
        panelOutline.effectColor = new Color(AccentColor.r, AccentColor.g, AccentColor.b, 0.7f);
        panelOutline.effectDistance = new Vector2(2f, -2f);

        Text heading = CreateText(
            "Heading",
            "WHAT SHOULD WE CALL YOU?",
            28,
            54,
            TextAnchor.MiddleCenter,
            Color.white,
            panel.transform);
        SetAnchors(heading.rectTransform, new Vector2(0.06f, 0.72f), new Vector2(0.94f, 0.95f));

        Text helper = CreateText(
            "Helper",
            "ENTER YOUR NAME TO JOIN THE LOBBY",
            16,
            28,
            TextAnchor.MiddleCenter,
            MutedColor,
            panel.transform);
        SetAnchors(helper.rectTransform, new Vector2(0.08f, 0.62f), new Vector2(0.92f, 0.72f));

        Image inputBackground = CreateImage("Name Input Background", panel.transform);
        inputBackground.color = new Color(0.025f, 0.025f, 0.03f, 1f);
        inputBackground.raycastTarget = true;
        SetAnchors(inputBackground.rectTransform, new Vector2(0.1f, 0.34f), new Vector2(0.9f, 0.56f));
        Outline inputOutline = inputBackground.gameObject.AddComponent<Outline>();
        inputOutline.effectColor = new Color(1f, 1f, 1f, 0.18f);
        inputOutline.effectDistance = new Vector2(1f, -1f);

        Button inputButton = inputBackground.gameObject.AddComponent<Button>();
        inputButton.targetGraphic = inputBackground;
        inputButton.transition = Selectable.Transition.None;
        inputButton.onClick.AddListener(FocusNameInput);

        placeholderText = CreateText(
            "Name Placeholder",
            "Your name",
            22,
            38,
            TextAnchor.MiddleLeft,
            MutedColor,
            inputBackground.transform);
        SetAnchors(placeholderText.rectTransform, new Vector2(0.04f, 0.05f), new Vector2(0.96f, 0.95f));

        nameInputText = CreateText(
            "Entered Name",
            string.Empty,
            22,
            38,
            TextAnchor.MiddleLeft,
            Color.white,
            inputBackground.transform);
        SetAnchors(nameInputText.rectTransform, new Vector2(0.04f, 0.05f), new Vector2(0.96f, 0.95f));

        Image buttonImage = CreateImage("Set Button", panel.transform);
        buttonImage.color = AccentColor;
        buttonImage.raycastTarget = true;
        SetAnchors(buttonImage.rectTransform, new Vector2(0.32f, 0.08f), new Vector2(0.68f, 0.27f));
        Button setButton = buttonImage.gameObject.AddComponent<Button>();
        setButton.targetGraphic = buttonImage;
        ColorBlock buttonColors = setButton.colors;
        buttonColors.normalColor = AccentColor;
        buttonColors.highlightedColor = new Color(1f, 0.12f, 0.2f, 1f);
        buttonColors.pressedColor = new Color(0.72f, 0.02f, 0.08f, 1f);
        setButton.colors = buttonColors;
        setButton.onClick.AddListener(SubmitName);

        Text buttonLabel = CreateText(
            "Set Button Label",
            "SET",
            24,
            42,
            TextAnchor.MiddleCenter,
            Color.white,
            buttonImage.transform);
        SetAnchors(buttonLabel.rectTransform, Vector2.zero, Vector2.one);

        feedbackText = CreateText(
            "Signup Feedback",
            string.Empty,
            16,
            25,
            TextAnchor.MiddleCenter,
            new Color(1f, 0.35f, 0.4f, 1f),
            panel.transform);
        SetAnchors(feedbackText.rectTransform, new Vector2(0.08f, 0.01f), new Vector2(0.92f, 0.08f));
    }

    private void CreateEventSystemIfNeeded()
    {
        if (FindObjectOfType<EventSystem>() != null)
        {
            return;
        }

        GameObject eventSystemObject = new GameObject(
            "EventSystem",
            typeof(EventSystem),
            typeof(InputSystemUIInputModule));
        eventSystemObject.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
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
        image.raycastTarget = true;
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
        shadow.effectColor = new Color(0f, 0f, 0f, 0.8f);
        shadow.effectDistance = new Vector2(2f, -2f);
        return text;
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

    private void SetAnchors(RectTransform rectTransform, Vector2 anchorMin, Vector2 anchorMax)
    {
        rectTransform.anchorMin = anchorMin;
        rectTransform.anchorMax = anchorMax;
        rectTransform.offsetMin = Vector2.zero;
        rectTransform.offsetMax = Vector2.zero;
    }

    private void UpdateSafeArea()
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

    private void SubscribeToCurrentKeyboard()
    {
        Keyboard currentKeyboard = Keyboard.current;
        if (currentKeyboard == subscribedKeyboard)
        {
            return;
        }

        if (subscribedKeyboard != null)
        {
            subscribedKeyboard.onTextInput -= HandleTextInput;
        }

        subscribedKeyboard = currentKeyboard;
        if (subscribedKeyboard != null)
        {
            subscribedKeyboard.onTextInput += HandleTextInput;
        }
    }

    private void HandleTextInput(char character)
    {
        if (!nameFieldFocused || char.IsControl(character) || enteredName.Length >= MaximumNameLength)
        {
            return;
        }

        enteredName += character;
        feedbackText.text = string.Empty;
        UpdateNameDisplay();
    }

    private void HandleKeyboardShortcuts()
    {
        if (!nameFieldFocused || Keyboard.current == null)
        {
            return;
        }

        if (Keyboard.current.backspaceKey.wasPressedThisFrame && enteredName.Length > 0)
        {
            enteredName = enteredName.Substring(0, enteredName.Length - 1);
            UpdateNameDisplay();
        }

        if (Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.numpadEnterKey.wasPressedThisFrame)
        {
            SubmitName();
        }
    }

    private void FocusNameInput()
    {
        nameFieldFocused = true;
        UpdateNameDisplay();

        if (TouchScreenKeyboard.isSupported)
        {
            touchKeyboard = TouchScreenKeyboard.Open(enteredName, TouchScreenKeyboardType.Default);
        }
    }

    private void UpdateTouchKeyboard()
    {
        if (touchKeyboard == null)
        {
            return;
        }

        enteredName = touchKeyboard.text;
        if (enteredName.Length > MaximumNameLength)
        {
            enteredName = enteredName.Substring(0, MaximumNameLength);
        }

        UpdateNameDisplay();

        if (touchKeyboard.status == TouchScreenKeyboard.Status.Done)
        {
            touchKeyboard = null;
            SubmitName();
        }
        else if (touchKeyboard.status == TouchScreenKeyboard.Status.Canceled)
        {
            touchKeyboard = null;
        }
    }

    private void UpdateNameDisplay()
    {
        if (nameInputText == null)
        {
            return;
        }

        nameInputText.text = enteredName + (nameFieldFocused && enteredName.Length > 0 ? "|" : string.Empty);
        placeholderText.gameObject.SetActive(string.IsNullOrEmpty(enteredName));
    }

    private void SubmitName()
    {
        if (hasSubmitted)
        {
            return;
        }

        string playerName = enteredName.Trim();
        if (string.IsNullOrEmpty(playerName))
        {
            feedbackText.text = "Please enter your name.";
            nameFieldFocused = true;
            UpdateNameDisplay();
            return;
        }

        hasSubmitted = true;
        PlayerPrefs.SetString(PlayerNameKey, playerName);
        PlayerPrefs.Save();
        SceneManager.LoadScene("Lobby");
    }
}