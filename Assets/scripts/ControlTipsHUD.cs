using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public sealed class ControlTipsHUD : MonoBehaviour
{
    private static readonly string[] DefaultTips =
    {
        "SHIFT SPRINT  /  C SLIDE  /  E DODGE",
        "R PARRY  /  G THROW A SHOCK GRENADE",
        "X SCAN NEARBY HOSTILES  /  T PLACE A PING",
        "HOLD SPACE FOR A HIGHER JUMP",
        "MELEE HITS CAN BREAK ARENA COVER",
        "CAPTURE THE OBJECTIVE TO EARN SCORE"
    };

    private readonly Queue<string> notifications = new Queue<string>();
    private CanvasGroup toastGroup;
    private RectTransform toastRect;
    private Text toastText;
    private Text objectiveText;
    private int tipIndex;
    private float tipInterval;
    private float visibleUntil;
    private bool showingNotification;

    public void Initialize(Transform parent)
    {
        GameObject toast = new GameObject(
            "Control Tip Notification",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image),
            typeof(CanvasGroup));
        toast.transform.SetParent(parent, false);
        toastRect = toast.GetComponent<RectTransform>();
        SetAnchors(toastRect, new Vector2(0.31f, 0.145f), new Vector2(0.69f, 0.215f));
        Image background = toast.GetComponent<Image>();
        background.color = new Color(0.025f, 0.035f, 0.055f, 0.91f);
        background.raycastTarget = false;
        Outline outline = toast.AddComponent<Outline>();
        outline.effectColor = new Color(1f, 0.76f, 0.16f, 0.85f);
        outline.effectDistance = new Vector2(1f, -1f);
        toastGroup = toast.GetComponent<CanvasGroup>();
        toastGroup.alpha = 0f;
        toastGroup.blocksRaycasts = false;
        toastGroup.interactable = false;

        toastText = CreateText(toast.transform, "Control Tip Text", string.Empty, 18, TextAnchor.MiddleCenter);
        SetAnchors(toastText.rectTransform, new Vector2(0.04f, 0.05f), new Vector2(0.96f, 0.95f));
        toastText.resizeTextForBestFit = true;
        toastText.resizeTextMinSize = 12;
        toastText.resizeTextMaxSize = 18;

        objectiveText = CreateText(parent, "Objective Status", "OBJECTIVE  /  SECURE THE CENTER", 19, TextAnchor.MiddleCenter);
        SetAnchors(objectiveText.rectTransform, new Vector2(0.34f, 0.78f), new Vector2(0.66f, 0.82f));
        objectiveText.color = new Color(1f, 0.79f, 0.22f, 1f);
    }

    public void Notify(string message)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            return;
        }

        notifications.Enqueue(message.ToUpperInvariant());
        if (!showingNotification)
        {
            ShowNextNotification();
        }
    }

    public void SetObjectiveStatus(string message)
    {
        if (objectiveText != null)
        {
            objectiveText.text = message;
        }
    }

    private void Update()
    {
        if (toastGroup == null)
        {
            return;
        }

        if (showingNotification && Time.unscaledTime >= visibleUntil)
        {
            showingNotification = false;
            if (notifications.Count > 0)
            {
                ShowNextNotification();
            }
        }

        if (!showingNotification)
        {
            tipInterval += Time.unscaledDeltaTime;
            if (tipInterval >= 8f)
            {
                tipInterval = 0f;
                toastText.text = DefaultTips[tipIndex];
                tipIndex = (tipIndex + 1) % DefaultTips.Length;
                showingNotification = true;
                visibleUntil = Time.unscaledTime + 4.5f;
            }
        }

        float targetAlpha = showingNotification ? 1f : 0f;
        toastGroup.alpha = Mathf.MoveTowards(toastGroup.alpha, targetAlpha, Time.unscaledDeltaTime * 4f);
        Vector2 targetPosition = showingNotification ? Vector2.zero : new Vector2(0f, -16f);
        toastRect.anchoredPosition = Vector2.Lerp(
            toastRect.anchoredPosition,
            targetPosition,
            Time.unscaledDeltaTime * 10f);
    }

    private void ShowNextNotification()
    {
        if (notifications.Count == 0)
        {
            return;
        }

        toastText.text = notifications.Dequeue();
        visibleUntil = Time.unscaledTime + 3.2f;
        showingNotification = true;
        tipInterval = 0f;
    }

    private static Text CreateText(Transform parent, string name, string value, int fontSize, TextAnchor alignment)
    {
        GameObject textObject = new GameObject(
            name,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Text));
        textObject.transform.SetParent(parent, false);
        Text text = textObject.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = fontSize;
        text.fontStyle = FontStyle.Bold;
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
