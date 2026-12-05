using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class LobbyWorldShowcase : MonoBehaviour
{
    private static readonly Color EnvironmentColor = new Color(16f / 255f, 24f / 255f, 32f / 255f, 1f);
    private static readonly Color HangarColor = new Color(29f / 255f, 41f / 255f, 53f / 255f, 1f);
    private static readonly Color AccentColor = new Color(76f / 255f, 145f / 255f, 200f / 255f, 1f);

    [SerializeField] private UnityEngine.Object hangarPrefab;
    [SerializeField] private UnityEngine.Object operatorPrefab;

    private Camera lobbyCamera;
    private Transform operatorRoot;
    private Vector3 operatorBasePosition;
    private Quaternion operatorBaseRotation;
    private float targetFieldOfView = 17f;
    private bool draggingOperator;

    private void Awake()
    {
        lobbyCamera = Camera.main;
        if (lobbyCamera == null)
        {
            Debug.LogError("The lobby showcase requires a camera tagged MainCamera.", this);
            return;
        }

        ConfigureSceneLighting();
        ConfigureCamera();
        CreateHangar();
        CreateOperator();
        CreateStage();
    }

    private void Update()
    {
        if (operatorRoot == null)
        {
            return;
        }

        UpdateOperatorIdle();
        UpdateOperatorInput();
    }

    private void ConfigureSceneLighting()
    {
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.27f, 0.34f, 0.42f, 1f);
        RenderSettings.ambientIntensity = 0.8f;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Exponential;
        RenderSettings.fogColor = EnvironmentColor;
        RenderSettings.fogDensity = 0.012f;
    }

    private void ConfigureCamera()
    {
        lobbyCamera.clearFlags = CameraClearFlags.SolidColor;
        lobbyCamera.backgroundColor = EnvironmentColor;
        lobbyCamera.fieldOfView = targetFieldOfView;
        lobbyCamera.nearClipPlane = 0.1f;
        lobbyCamera.farClipPlane = 250f;
        lobbyCamera.transform.position = new Vector3(0f, 1.65f, -7.5f);
        lobbyCamera.transform.LookAt(new Vector3(0.06f, 1.05f, 0.5f));
    }

    private void CreateHangar()
    {
        if (hangarPrefab == null)
        {
            Debug.LogWarning("No hangar model is assigned; using a simple procedural environment.", this);
            CreateProceduralHangar();
            return;
        }

        GameObject hangar = UnityEngine.Object.Instantiate(hangarPrefab, transform) as GameObject;
        if (hangar == null)
        {
            Debug.LogWarning("The hangar asset is not a GameObject; using a simple procedural environment.", this);
            CreateProceduralHangar();
            return;
        }

        hangar.name = "Lobby Hangar";
        if (!TryGetRenderBounds(hangar.transform, out Bounds bounds) || bounds.size.sqrMagnitude < 0.01f)
        {
            Debug.LogWarning("The hangar model has no visible renderers; using a simple procedural environment.", this);
            Destroy(hangar);
            CreateProceduralHangar();
            return;
        }

        float horizontalSize = Mathf.Max(bounds.size.x, bounds.size.z);
        if (horizontalSize > 0.01f)
        {
            hangar.transform.localScale *= 24f / horizontalSize;
        }

        if (TryGetRenderBounds(hangar.transform, out bounds))
        {
            hangar.transform.position += new Vector3(-bounds.center.x, -bounds.min.y, 7f - bounds.center.z);
        }
    }

    private void CreateOperator()
    {
        if (operatorPrefab == null)
        {
            Debug.LogWarning("No operator model is assigned; using a procedural placeholder.", this);
            CreateProceduralOperator();
            return;
        }

        GameObject model = UnityEngine.Object.Instantiate(operatorPrefab, transform) as GameObject;
        if (model == null)
        {
            Debug.LogWarning("The operator asset is not a GameObject; using a procedural placeholder.", this);
            CreateProceduralOperator();
            return;
        }

        model.name = "Lobby Operator";
        operatorRoot = model.transform;

        if (!TryGetRenderBounds(operatorRoot, out Bounds bounds) || bounds.size.y < 0.1f)
        {
            Debug.LogWarning("The operator model has no usable renderers; using a procedural placeholder.", this);
            Destroy(model);
            operatorRoot = null;
            CreateProceduralOperator();
            return;
        }

        float scale = 1.9f / bounds.size.y;
        operatorRoot.localScale *= scale;
        if (TryGetRenderBounds(operatorRoot, out bounds))
        {
            operatorRoot.position += new Vector3(-bounds.center.x, 0.02f - bounds.min.y, 0.35f - bounds.center.z);
        }

        operatorRoot.rotation = Quaternion.Euler(0f, 180f, 0f);
        operatorBasePosition = operatorRoot.position;
        operatorBaseRotation = operatorRoot.rotation;
    }

    private void CreateStage()
    {
        GameObject stage = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        stage.name = "Operator Display Platform";
        stage.transform.SetParent(transform, false);
        stage.transform.position = new Vector3(0f, -0.16f, 0.35f);
        stage.transform.localScale = new Vector3(1.45f, 0.12f, 1.45f);
        ApplyMaterial(stage, HangarColor);

        GameObject trim = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        trim.name = "Platform Accent Ring";
        trim.transform.SetParent(transform, false);
        trim.transform.position = new Vector3(0f, -0.205f, 0.35f);
        trim.transform.localScale = new Vector3(1.55f, 0.025f, 1.55f);
        ApplyMaterial(trim, AccentColor);
    }

    private void CreateProceduralHangar()
    {
        CreatePrimitive("Hangar Floor", PrimitiveType.Cube, new Vector3(0f, -0.24f, 5f), new Vector3(28f, 0.35f, 42f), HangarColor);
        CreatePrimitive("Hangar Rear Wall", PrimitiveType.Cube, new Vector3(0f, 5f, 20f), new Vector3(28f, 10f, 0.45f), EnvironmentColor);
        CreatePrimitive("Hangar Left Wall", PrimitiveType.Cube, new Vector3(-14f, 4f, 7f), new Vector3(0.4f, 8f, 26f), HangarColor);
        CreatePrimitive("Hangar Right Wall", PrimitiveType.Cube, new Vector3(14f, 4f, 7f), new Vector3(0.4f, 8f, 26f), HangarColor);

        for (int i = -2; i <= 2; i++)
        {
            CreatePrimitive(
                "Hangar Support",
                PrimitiveType.Cube,
                new Vector3(i * 5f, 4f, 7f),
                new Vector3(0.28f, 8f, 0.35f),
                AccentColor);
        }

        CreatePrimitive("Hangar Ceiling Beam", PrimitiveType.Cube, new Vector3(0f, 8f, 7f), new Vector3(28f, 0.3f, 0.35f), HangarColor);
    }

    private void CreateProceduralOperator()
    {
        GameObject placeholder = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        placeholder.name = "Procedural Operator Placeholder";
        placeholder.transform.SetParent(transform, false);
        placeholder.transform.position = new Vector3(0f, 0.95f, 0.35f);
        placeholder.transform.localScale = new Vector3(0.72f, 0.95f, 0.48f);
        ApplyMaterial(placeholder, new Color(0.2f, 0.27f, 0.31f, 1f));

        GameObject helmet = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        helmet.name = "Operator Helmet Placeholder";
        helmet.transform.SetParent(placeholder.transform, false);
        helmet.transform.localPosition = new Vector3(0f, 0.78f, 0f);
        helmet.transform.localScale = new Vector3(0.7f, 0.38f, 0.65f);
        ApplyMaterial(helmet, HangarColor);

        operatorRoot = placeholder.transform;
        operatorBasePosition = operatorRoot.position;
        operatorBaseRotation = operatorRoot.rotation;
    }

    private void CreatePrimitive(string objectName, PrimitiveType type, Vector3 position, Vector3 scale, Color color)
    {
        GameObject primitive = GameObject.CreatePrimitive(type);
        primitive.name = objectName;
        primitive.transform.SetParent(transform, false);
        primitive.transform.position = position;
        primitive.transform.localScale = scale;
        ApplyMaterial(primitive, color);
    }

    private void ApplyMaterial(GameObject target, Color color)
    {
        Renderer renderer = target.GetComponent<Renderer>();
        if (renderer == null)
        {
            return;
        }

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
        {
            shader = Shader.Find("Standard");
        }

        if (shader == null)
        {
            Debug.LogError("No compatible shader was found for the lobby showcase.", target);
            return;
        }

        Material material = new Material(shader);
        material.color = color;
        renderer.sharedMaterial = material;
    }

    private bool TryGetRenderBounds(Transform root, out Bounds bounds)
    {
        Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
        {
            bounds = default;
            return false;
        }

        bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
        {
            bounds.Encapsulate(renderers[i].bounds);
        }

        return true;
    }

    private void UpdateOperatorIdle()
    {
        if (draggingOperator)
        {
            return;
        }

        float sway = Mathf.Sin(Time.time * 0.6f) * 1.2f;
        operatorRoot.rotation = operatorBaseRotation * Quaternion.Euler(0f, sway, 0f);
        operatorRoot.position = operatorBasePosition + Vector3.up * (Mathf.Sin(Time.time * 1.1f) * 0.018f);
    }

    private void UpdateOperatorInput()
    {
        Mouse mouse = Mouse.current;
        if (mouse == null)
        {
            return;
        }

        bool pointerOverUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        if (mouse.leftButton.wasPressedThisFrame)
        {
            draggingOperator = !pointerOverUI;
        }

        if (mouse.leftButton.wasReleasedThisFrame)
        {
            draggingOperator = false;
        }

        if (draggingOperator)
        {
            Vector2 delta = mouse.delta.ReadValue();
            operatorRoot.Rotate(0f, -delta.x * 0.2f, 0f, Space.World);
            operatorBaseRotation = operatorRoot.rotation;
        }

        if (!pointerOverUI && Mathf.Abs(mouse.scroll.ReadValue().y) > 0.01f)
        {
            targetFieldOfView = Mathf.Clamp(targetFieldOfView - mouse.scroll.ReadValue().y * 0.01f, 12f, 38f);
            lobbyCamera.fieldOfView = Mathf.Lerp(lobbyCamera.fieldOfView, targetFieldOfView, Time.deltaTime * 8f);
        }
    }
}
