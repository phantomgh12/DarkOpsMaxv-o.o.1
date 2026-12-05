using UnityEngine;
using UnityEngine.UI;

public sealed class LoadingScreenEffects : MonoBehaviour
{
    private static readonly string[] FieldTips =
    {
        "FIELD TIP  /  FOLLOW THE FLIGHT PATH BEFORE DEPLOYING.",
        "FIELD TIP  /  USE COVER TO BREAK LINE OF SIGHT.",
        "FIELD TIP  /  AIM DOWN SIGHTS FOR CONTROLLED BURSTS.",
        "FIELD TIP  /  DEPLOY YOUR PARACHUTE TO STEER YOUR LANDING."
    };

    private Text tipText;
    private float rotationTime;
    private int tipIndex;

    public static void Create(Transform parent)
    {
        GameObject root = new GameObject("Tactical Loading Effects", typeof(RectTransform));
        root.transform.SetParent(parent, false);
        LoadingScreenEffects effects = root.AddComponent<LoadingScreenEffects>();

        RawImage textureOverlay = CreateRawImage(root.transform, "Carbon Texture Overlay");
        textureOverlay.texture = TacticalTextureLibrary.Load("HudCarbon");
        textureOverlay.color = new Color(1f, 1f, 1f, 0.16f);
        Stretch(textureOverlay.rectTransform);

        Image topRule = CreateImage(root.transform, "Top Accent Rule", new Color(1f, 198f / 255f, 26f, 0.8f));
        SetAnchors(topRule.rectTransform, new Vector2(0.08f, 0.802f), new Vector2(0.92f, 0.805f));

        Image bottomRule = CreateImage(root.transform, "Bottom Accent Rule", new Color(1f, 198f / 255f, 26f, 0.55f));
        SetAnchors(bottomRule.rectTransform, new Vector2(0.08f, 0.098f), new Vector2(0.92f, 0.1f));

        effects.tipText = CreateText(root.transform, "Field Tip", FieldTips[0]);
        SetAnchors(effects.tipText.rectTransform, new Vector2(0.12f, 0.272f), new Vector2(0.88f, 0.298f));
    }

    private void Update()
    {
        rotationTime += Time.unscaledDeltaTime;
        if (rotationTime >= 5f)
        {
            rotationTime %= 5f;
            tipIndex = (tipIndex + 1) % FieldTips.Length;
            tipText.text = FieldTips[tipIndex];
        }

        Color color = tipText.color;
        color.a = 0.72f + Mathf.Sin(Time.unscaledTime * 1.7f) * 0.12f;
        tipText.color = color;
    }

    private static RawImage CreateRawImage(Transform parent, string name)
    {
        GameObject child = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage));
        child.transform.SetParent(parent, false);
        RawImage image = child.GetComponent<RawImage>();
        image.raycastTarget = false;
        return image;
    }

    private static Image CreateImage(Transform parent, string name, Color color)
    {
        GameObject child = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        child.transform.SetParent(parent, false);
        Image image = child.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static Text CreateText(Transform parent, string name, string value)
    {
        GameObject child = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        child.transform.SetParent(parent, false);
        Text text = child.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.text = value;
        text.fontSize = 22;
        text.fontStyle = FontStyle.Bold;
        text.color = new Color(1f, 198f / 255f, 26f, 0.84f);
        text.alignment = TextAnchor.MiddleCenter;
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

    private static void SetAnchors(RectTransform rect, Vector2 minimum, Vector2 maximum)
    {
        rect.anchorMin = minimum;
        rect.anchorMax = maximum;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
