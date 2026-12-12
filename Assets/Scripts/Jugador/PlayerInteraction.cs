using UnityEngine;

/// <summary>
/// Sistema de interaccion del jugador mediante raycast desde la camara y tecla E.
/// Detecta componentes IInteractable y expone el texto de interaccion actual para la UI.
/// </summary>
public class PlayerInteraction : MonoBehaviour
{
    [Header("Deteccion")]
    [SerializeField] private Camera playerCamera;
    [SerializeField] private float maxDistance = 3.0f;
    [SerializeField] private KeyCode interactKey = KeyCode.E;
    [SerializeField] private LayerMask interactionLayers = ~0;
    [SerializeField] private QueryTriggerInteraction triggerInteraction = QueryTriggerInteraction.Collide;

    public IInteractable CurrentInteractable { get; private set; }
    public string CurrentPrompt { get; private set; }

    private FICCTFirstPersonController playerController;

    private void Awake()
    {
        playerController = GetComponent<FICCTFirstPersonController>();
        if (playerCamera == null)
            playerCamera = GetComponentInChildren<Camera>();

        if (playerCamera == null)
            Debug.LogError("[FICCT] PlayerInteraction requiere una camara asignada.", this);
    }

    private void Update()
    {
        if (playerController != null && !playerController.ControlsEnabled)
        {
            CurrentInteractable = null;
            CurrentPrompt = string.Empty;
            return;
        }

        UpdateDetection();

        if (CurrentInteractable != null && CurrentInteractable.CanInteract)
        {
            KeyCode requiredKey = CurrentInteractable is ExtinguisherPickup extPickup
                ? extPickup.PickupKey
                : interactKey;

            if (Input.GetKeyDown(requiredKey))
                CurrentInteractable.Interact(gameObject);
        }
    }

    private void UpdateDetection()
    {
        CurrentInteractable = null;
        CurrentPrompt = string.Empty;

        if (playerCamera == null) return;

        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
        RaycastHit[] hits = Physics.RaycastAll(ray, maxDistance, interactionLayers, triggerInteraction);
        if (hits.Length == 0) return;

        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        for (int i = 0; i < hits.Length; i++)
        {
            Collider col = hits[i].collider;
            if (col == null || col.transform.IsChildOf(transform)) continue;

            IInteractable interactable = col.GetComponentInParent<IInteractable>();
            if (interactable != null && interactable.CanInteract)
            {
                CurrentInteractable = interactable;
                CurrentPrompt = interactable.InteractionPrompt;
                return;
            }

            if (!col.isTrigger)
                return; // Un objeto solido bloquea el rayo hacia objetos detras de paredes
        }
    }
}
