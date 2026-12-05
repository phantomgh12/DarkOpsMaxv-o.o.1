using UnityEngine;
using UnityEngine.UI;

public sealed class TacticalRadar : MonoBehaviour
{
    private const float RadarRange = 55f;
    private readonly Image[] enemyBlips = new Image[16];
    private Player player;
    private GameplayManager manager;
    private float nextUpdate;
    private RectTransform radarRect;

    public void Initialize(Transform canvasRoot, GameplayManager gameplayManager, Player localPlayer)
    {
        manager = gameplayManager;
        player = localPlayer;
        GameObject panel = new GameObject("Tactical Radar", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline));
        panel.transform.SetParent(canvasRoot, false);
        radarRect = panel.GetComponent<RectTransform>();
        SetAnchors(radarRect, new Vector2(0.82f, 0.7f), new Vector2(0.965f, 0.94f));
        Image background = panel.GetComponent<Image>();
        background.color = new Color(0.025f, 0.045f, 0.06f, 0.8f);
        background.raycastTarget = false;
        Outline outline = panel.GetComponent<Outline>();
        outline.effectColor = new Color(1f, 0.76f, 0.16f, 0.8f);
        outline.effectDistance = new Vector2(1f, -1f);

        CreateBlip(panel.transform, "Player Blip", Color.yellow, Vector2.zero, 10f);
        for (int i = 0; i < enemyBlips.Length; i++)
        {
            enemyBlips[i] = CreateBlip(panel.transform, "Hostile Blip " + (i + 1), new Color(1f, 0.24f, 0.18f), Vector2.zero, 7f);
            enemyBlips[i].gameObject.SetActive(false);
        }

        UpdateRadar();
    }

    private void Update()
    {
        if (Time.unscaledTime >= nextUpdate)
        {
            RefreshNow();
        }
    }

    public void RefreshNow()
    {
        nextUpdate = Time.unscaledTime + 0.2f;
        UpdateRadar();
    }

    private void UpdateRadar()
    {
        if (player == null || manager == null || radarRect == null || !player.IsAlive)
        {
            return;
        }

        int blipIndex = 0;
        for (int i = 0; i < manager.EnemyCountForRadar; i++)
        {
            Enemies enemy = manager.GetEnemyForRadar(i);
            if (enemy == null || !enemy.IsAlive || blipIndex >= enemyBlips.Length)
            {
                continue;
            }

            Vector3 local = player.Root.InverseTransformPoint(enemy.transform.position);
            float distance = new Vector2(local.x, local.z).magnitude;
            if (distance > RadarRange)
            {
                continue;
            }

            RectTransform blip = enemyBlips[blipIndex].rectTransform;
            Vector2 radarSize = radarRect.rect.size;
            blip.anchoredPosition = new Vector2(
                local.x / RadarRange * radarSize.x * 0.42f,
                local.z / RadarRange * radarSize.y * 0.42f);
            enemyBlips[blipIndex].gameObject.SetActive(true);
            blipIndex++;
        }

        for (int i = blipIndex; i < enemyBlips.Length; i++)
        {
            enemyBlips[i].gameObject.SetActive(false);
        }
    }

    private static Image CreateBlip(Transform parent, string name, Color color, Vector2 position, float size)
    {
        GameObject blip = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        blip.transform.SetParent(parent, false);
        RectTransform rect = blip.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = Vector2.one * size;
        rect.anchoredPosition = position;
        Image image = blip.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static void SetAnchors(RectTransform rect, Vector2 minimum, Vector2 maximum)
    {
        rect.anchorMin = minimum;
        rect.anchorMax = maximum;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
