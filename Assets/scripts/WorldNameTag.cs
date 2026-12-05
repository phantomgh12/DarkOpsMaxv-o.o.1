using UnityEngine;
using UnityEngine.UI;

public class WorldNameTag : MonoBehaviour
{
    private Camera targetCamera;

    public static WorldNameTag Create(Transform actor, string label, Color color, Camera camera)
    {
        GameObject canvasObject = new GameObject(
            "Name Tag - " + label,
            typeof(RectTransform),
            typeof(Canvas));
        canvasObject.transform.SetParent(actor, false);
        canvasObject.transform.localPosition = Vector3.up * 2.1f;
        canvasObject.transform.localScale = Vector3.one * 0.005f;

        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = camera;
        canvas.sortingOrder = 5;

        RectTransform canvasRect = canvasObject.GetComponent<RectTransform>();
        canvasRect.sizeDelta = new Vector2(260f, 46f);

        GameObject textObject = new GameObject(
            "Name",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Text));
        textObject.transform.SetParent(canvasObject.transform, false);
        RectTransform textRect = textObject.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;

        Text text = textObject.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontStyle = FontStyle.Bold;
        text.fontSize = 30;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = color;
        text.text = label;
        text.raycastTarget = false;
        Shadow shadow = textObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.9f);
        shadow.effectDistance = new Vector2(2f, -2f);

        WorldNameTag nameTag = canvasObject.AddComponent<WorldNameTag>();
        nameTag.targetCamera = camera;
        return nameTag;
    }

    private void LateUpdate()
    {
        if (targetCamera == null)
        {
            targetCamera = Camera.main;
        }

        if (targetCamera != null)
        {
            transform.rotation = targetCamera.transform.rotation;
        }
    }
}
