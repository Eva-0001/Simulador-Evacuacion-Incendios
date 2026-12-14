using UnityEngine;

/// <summary>
/// Computadora Apple Mac en Aula 11 que actua como disparador de incendio
/// conectada a una FireZone existente mediante la interfaz IInteractable (tecla E).
/// </summary>
public class MacComputerInteractable : MonoBehaviour, IInteractable
{
    [Header("Sistema de incendio")]
    [SerializeField] private FireZone targetFireZone;
    [SerializeField] private bool startEmergencyIfReady = false;

    [Header("Referencias visuales")]
    [SerializeField] private Renderer screenRenderer;
    [SerializeField] private Renderer powerLedRenderer;
    [SerializeField] private GameObject desktopScreenOverlay;

    [Header("Interaccion")]
    [SerializeField] private string promptMessage = "Presiona E para activar";

    [Header("Apariencia al activar")]
    [SerializeField] private Color offScreenColor = new Color(0.04f, 0.045f, 0.055f, 1f);
    [SerializeField] private Color triggeredScreenColor = new Color(0.95f, 0.28f, 0.08f, 1f);
    [SerializeField] private float triggeredEmissionIntensity = 1.8f;
    [SerializeField] private Color offLedColor = new Color(0.15f, 0.15f, 0.15f, 1f);
    [SerializeField] private Color triggeredLedColor = new Color(1.0f, 0.2f, 0.1f, 1f);

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    private MaterialPropertyBlock propBlock;
    private bool hasTriggered;
    private SimulationManager simulationManager;

    public bool HasTriggered => hasTriggered;

    public string InteractionPrompt => CanInteract ? promptMessage : string.Empty;

    public bool CanInteract =>
        !hasTriggered &&
        targetFireZone != null &&
        !targetFireZone.IsActive &&
        !targetFireZone.IsExtinguished;

    private void Awake()
    {
        propBlock = new MaterialPropertyBlock();
        ApplyVisualState();
    }

    private void OnEnable()
    {
        simulationManager = SimulationManager.Instance;
        if (simulationManager != null)
        {
            simulationManager.OnSimulationReset -= HandleSimulationReset;
            simulationManager.OnSimulationReset += HandleSimulationReset;
        }
    }

    private void OnDisable()
    {
        if (simulationManager != null)
            simulationManager.OnSimulationReset -= HandleSimulationReset;
    }

    public void Interact(GameObject interactor)
    {
        if (!CanInteract) return;

        hasTriggered = true;
        targetFireZone.Ignite();

        if (startEmergencyIfReady && simulationManager != null && simulationManager.CurrentState == SimulationState.Ready)
            simulationManager.StartEmergency();

        ApplyVisualState();
    }

    private void HandleSimulationReset()
    {
        hasTriggered = false;
        if (targetFireZone != null)
            targetFireZone.ResetZone();
        ApplyVisualState();
    }

    private void ApplyVisualState()
    {
        if (propBlock == null) propBlock = new MaterialPropertyBlock();

        if (screenRenderer != null)
        {
            Color baseCol = hasTriggered ? triggeredScreenColor : offScreenColor;
            Color emissionCol = hasTriggered ? triggeredScreenColor * triggeredEmissionIntensity : Color.black;
            screenRenderer.GetPropertyBlock(propBlock);
            propBlock.SetColor(BaseColorId, baseCol);
            propBlock.SetColor(EmissionColorId, emissionCol);
            screenRenderer.SetPropertyBlock(propBlock);
        }

        if (powerLedRenderer != null)
        {
            Color ledCol = hasTriggered ? triggeredLedColor : offLedColor;
            Color ledEmission = hasTriggered ? triggeredLedColor * 1.5f : Color.black;
            powerLedRenderer.GetPropertyBlock(propBlock);
            propBlock.SetColor(BaseColorId, ledCol);
            propBlock.SetColor(EmissionColorId, ledEmission);
            powerLedRenderer.SetPropertyBlock(propBlock);
        }

        if (desktopScreenOverlay != null)
            desktopScreenOverlay.SetActive(hasTriggered);
    }
}
