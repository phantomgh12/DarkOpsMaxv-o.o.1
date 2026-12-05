using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class LeonGamesStartinLogo : MonoBehaviour
{
    [SerializeField] private Sprite logo;

    private RectTransform safeAreaRoot;
    private Rect lastSafeArea;
    private bool hasAppliedSafeArea;

    private void Start()
    {
        if (logo == null)
        {
            Debug.LogError("The intro logo sprite has not been assigned.", this);
        }
        else
        {
            CreateLogoUI();
        }

        StartCoroutine(LoadGameLoadingAfterDelay());
    }

    private void Update()
    {
        ApplySafeArea();
    }

    private void CreateLogoUI()
    {
        GameObject canvasObject = new GameObject(
            "Intro Canvas",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        safeAreaRoot = new GameObject("Safe Area", typeof(RectTransform)).GetComponent<RectTransform>();
        safeAreaRoot.SetParent(canvas.transform, false);
        ApplySafeArea();

        GameObject logoObject = new GameObject(
            "Game Logo",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image));
        logoObject.transform.SetParent(safeAreaRoot, false);

        RectTransform logoRect = logoObject.GetComponent<RectTransform>();
        logoRect.anchorMin = Vector2.zero;
        logoRect.anchorMax = Vector2.one;
        logoRect.offsetMin = Vector2.zero;
        logoRect.offsetMax = Vector2.zero;

        Image logoImage = logoObject.GetComponent<Image>();
        logoImage.sprite = logo;
        logoImage.preserveAspect = true;
        logoImage.raycastTarget = false;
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

    private IEnumerator LoadGameLoadingAfterDelay()
    {
        yield return new WaitForSecondsRealtime(5f);
        SceneManager.LoadScene("GameLoading");
    }
}
