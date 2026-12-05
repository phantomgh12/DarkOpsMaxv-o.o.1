using UnityEngine;

public sealed class ParachuteController : MonoBehaviour
{
    private PlayerMovementPhysics movement;
    private ProceduralCombatAnimator animationDriver;
    private GameplayCameraRig cameraRig;
    private Transform operatorRoot;
    private Transform canopy;
    private Transform suspensionLines;
    private Material canopyMaterial;
    private Material suspensionLineMaterial;
    private float freefallStartedAt;
    private bool falling;
    private bool deployed;

    public bool IsDeployed => deployed;

    public void Initialize(
        Transform root,
        PlayerMovementPhysics playerMovement,
        ProceduralCombatAnimator animator,
        GameplayCameraRig gameplayCameraRig)
    {
        operatorRoot = root;
        movement = playerMovement;
        animationDriver = animator;
        cameraRig = gameplayCameraRig;
    }

    public void BeginFreefall()
    {
        falling = true;
        deployed = false;
        freefallStartedAt = Time.time;
        cameraRig?.SetMovement(true, false);
        animationDriver?.Play(CombatAnimationState.FreefallSpread);
    }

    public bool TryDeploy()
    {
        if (!falling || deployed || Time.time - freefallStartedAt < 0.45f || operatorRoot == null)
        {
            return false;
        }

        deployed = true;
        movement?.SetParachuteDeployed(true);
        animationDriver?.Play(CombatAnimationState.ParachuteDeploy);
        BuildCanopy();
        return true;
    }

    public void OnLanded()
    {
        falling = false;
        deployed = false;
        movement?.SetParachuteDeployed(false);
        if (canopy != null)
        {
            Destroy(canopy.gameObject);
            canopy = null;
        }

        if (canopyMaterial != null)
        {
            Destroy(canopyMaterial);
            canopyMaterial = null;
        }

        if (suspensionLines != null)
        {
            Destroy(suspensionLines.gameObject);
            suspensionLines = null;
        }

        if (suspensionLineMaterial != null)
        {
            Destroy(suspensionLineMaterial);
            suspensionLineMaterial = null;
        }

        cameraRig?.SetMovement(false, false);
    }

    private void Update()
    {
        if (!falling)
        {
            return;
        }

        if (!deployed && Time.time - freefallStartedAt >= 2.1f && operatorRoot.position.y > 9f)
        {
            TryDeploy();
        }

        if (deployed && canopy != null)
        {
            float sway = Mathf.Sin(Time.time * 1.7f) * 4f;
            canopy.localRotation = Quaternion.Euler(0f, sway, Mathf.Sin(Time.time * 1.2f) * 2f);
            animationDriver?.SetLocomotion(true, false, false, false, movement.HorizontalSpeed, movement.Velocity.y);
        }
    }

    private void BuildCanopy()
    {
        GameObject canopyObject = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        canopyObject.name = "Deployed Parachute Canopy";
        canopyObject.transform.SetParent(operatorRoot, false);
        canopyObject.transform.localPosition = Vector3.up * 4.1f;
        canopyObject.transform.localScale = new Vector3(5.2f, 1.2f, 2.1f);
        Collider canopyCollider = canopyObject.GetComponent<Collider>();
        if (canopyCollider != null)
        {
            Destroy(canopyCollider);
        }

        Renderer canopyRenderer = canopyObject.GetComponent<Renderer>();
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
        {
            shader = Shader.Find("Standard");
        }

        if (shader != null)
        {
            canopyMaterial = new Material(shader);
            canopyMaterial.color = new Color(0.85f, 0.68f, 0.12f);
            Texture2D fabric = TacticalTextureLibrary.Load("ParachuteFabric");
            if (fabric != null)
            {
                canopyMaterial.mainTexture = fabric;
            }

            canopyRenderer.sharedMaterial = canopyMaterial;
        }

        canopy = canopyObject.transform;
        GameObject linesObject = new GameObject("Parachute Suspension Lines");
        linesObject.transform.SetParent(operatorRoot, false);
        suspensionLines = linesObject.transform;
        Shader lineShader = Shader.Find("Sprites/Default");
        if (lineShader != null)
        {
            suspensionLineMaterial = new Material(lineShader);
        }

        for (int i = 0; i < 6; i++)
        {
            float side = i % 2 == 0 ? -1f : 1f;
            float spread = (i / 2) * 1.3f - 1.3f;
            GameObject suspensionLine = new GameObject("Parachute Suspension Line " + (i + 1));
            suspensionLine.transform.SetParent(suspensionLines, false);
            LineRenderer line = suspensionLine.AddComponent<LineRenderer>();
            line.positionCount = 2;
            line.useWorldSpace = false;
            line.startWidth = 0.018f;
            line.endWidth = 0.012f;
            line.startColor = new Color(0.12f, 0.12f, 0.12f);
            line.endColor = line.startColor;
            if (suspensionLineMaterial != null)
            {
                line.sharedMaterial = suspensionLineMaterial;
            }

            line.SetPosition(0, new Vector3(side * 0.32f, 1.5f, 0.08f));
            line.SetPosition(1, new Vector3(spread, 4.1f, 0f));
        }
    }

    private void OnDestroy()
    {
        if (canopyMaterial != null)
        {
            Destroy(canopyMaterial);
        }

        if (suspensionLineMaterial != null)
        {
            Destroy(suspensionLineMaterial);
        }
    }
}
