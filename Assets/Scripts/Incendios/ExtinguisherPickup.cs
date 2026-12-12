using UnityEngine;

/// <summary>
/// Objeto interactuable (tecla F) para recoger el extintor en la escena
/// y equipar ExtinguisherTool sin duplicar raycast ni recogidas.
/// </summary>
public class ExtinguisherPickup : MonoBehaviour, IInteractable
{
    [Header("Referencias")]
    [SerializeField] private ExtinguisherTool extinguisherTool;
    [SerializeField] private GameObject pickupVisual;
    [SerializeField] private Collider pickupCollider;
    [SerializeField] private SimulationManager simulationManager;

    [Header("Interaccion")]
    [SerializeField] private KeyCode pickupKey = KeyCode.F;
    [SerializeField] private string promptMessage = "Presiona F para recoger el extintor";

    private bool isPickedUp;

    public KeyCode PickupKey => pickupKey;
    public string InteractionPrompt => promptMessage;
    public bool CanInteract => !isPickedUp && extinguisherTool != null;

    private void Awake()
    {
        if (pickupCollider == null) pickupCollider = GetComponent<Collider>();
    }

    private void OnEnable()
    {
        var manager = ResolveManager();
        if (manager != null)
        {
            manager.OnSimulationReset -= ResetPickup;
            manager.OnSimulationReset += ResetPickup;
        }
    }

    private void OnDisable()
    {
        if (simulationManager != null)
            simulationManager.OnSimulationReset -= ResetPickup;
    }

    public void Interact(GameObject interactor)
    {
        if (!CanInteract) return;

        isPickedUp = true;
        if (pickupVisual != null) pickupVisual.SetActive(false);
        if (pickupCollider != null) pickupCollider.enabled = false;
        extinguisherTool.Equip();
    }

    public void ResetPickup()
    {
        isPickedUp = false;
        if (pickupVisual != null) pickupVisual.SetActive(true);
        if (pickupCollider != null) pickupCollider.enabled = true;
    }

    private SimulationManager ResolveManager()
    {
        if (simulationManager == null)
            simulationManager = SimulationManager.Instance;
        return simulationManager;
    }
}
