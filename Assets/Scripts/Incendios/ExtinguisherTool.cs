using System;
using UnityEngine;

/// <summary>
/// Herramienta de extintor del jugador con raycast desde la camara, particulas y consumo de agente.
/// Apaga fuegos pequenos bloqueado por paredes solidas; los fuegos grandes no se extinguen.
/// </summary>
public class ExtinguisherTool : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private Camera playerCamera;
    [SerializeField] private ParticleSystem sprayParticles;
    [SerializeField] private GameObject heldExtinguisherVisual;
    [SerializeField] private SimulationManager simulationManager;

    [Header("Parametros de extincion")]
    [SerializeField] private float maxRange = 6.0f;
    [SerializeField] private float maxAgentAmount = 100f;
    [SerializeField] private float consumptionPerSecond = 14f;
    [SerializeField] private float extinguishPowerPerSecond = 45f;
    [SerializeField] private LayerMask raycastLayers = ~0;
    [SerializeField] private bool startEquipped = false;

    public bool IsEquipped { get; private set; }
    public float CurrentAgent { get; private set; }
    public float MaxAgent => maxAgentAmount;
    public float NormalizedAgent => maxAgentAmount > 0f ? CurrentAgent / maxAgentAmount : 0f;
    public bool IsSpraying { get; private set; }
    public bool LastHitLargeFire { get; private set; }
    public FireZone AimedFireZone { get; private set; }
    public bool IsAimingAtFire => AimedFireZone != null;

    public event Action<float, float> OnAgentChanged;
    public event Action<bool> OnEquippedChanged;
    public event Action<FireZone> OnSmallFireExtinguished;
    public event Action<FireZone> OnLargeFireHit;

    private FICCTFirstPersonController playerController;

    private void Awake()
    {
        playerController = GetComponent<FICCTFirstPersonController>();
        if (playerCamera == null)
            playerCamera = GetComponentInChildren<Camera>();
        ResetTool();
    }

    private void OnEnable()
    {
        var manager = ResolveManager();
        if (manager != null)
        {
            manager.OnSimulationReset -= ResetTool;
            manager.OnSimulationReset += ResetTool;
        }
    }

    private void OnDisable()
    {
        if (simulationManager != null)
            simulationManager.OnSimulationReset -= ResetTool;
        SetSpraying(false);
    }

    public void Equip()
    {
        SetSpraying(false);
        maxAgentAmount = Mathf.Max(1f, maxAgentAmount);
        CurrentAgent = maxAgentAmount;
        LastHitLargeFire = false;
        AimedFireZone = null;
        IsEquipped = true;
        if (heldExtinguisherVisual != null) heldExtinguisherVisual.SetActive(true);
        OnEquippedChanged?.Invoke(true);
        OnAgentChanged?.Invoke(CurrentAgent, maxAgentAmount);
    }

    public void ResetTool()
    {
        SetSpraying(false);
        maxAgentAmount = Mathf.Max(1f, maxAgentAmount);
        CurrentAgent = maxAgentAmount;
        LastHitLargeFire = false;
        AimedFireZone = null;

        IsEquipped = startEquipped;
        if (heldExtinguisherVisual != null) heldExtinguisherVisual.SetActive(IsEquipped);

        // El reinicio no debe anunciarse como una recogida nueva: OnAgentChanged
        // refresca el HUD y OnSimulationReset limpia el estado de los mensajes.
        OnAgentChanged?.Invoke(CurrentAgent, maxAgentAmount);
    }

    private void Update()
    {
        LastHitLargeFire = false;
        AimedFireZone = null;

        bool controlsAllowed = playerController == null || playerController.ControlsEnabled;
        if (controlsAllowed && IsEquipped)
            AimedFireZone = DetectAimedFire();

        bool wantsSpray = controlsAllowed && IsEquipped && CurrentAgent > 0f && Input.GetMouseButton(0);
        if (!wantsSpray)
        {
            SetSpraying(false);
            return;
        }

        SetSpraying(true);
        CurrentAgent = Mathf.Max(0f, CurrentAgent - consumptionPerSecond * Time.deltaTime);
        OnAgentChanged?.Invoke(CurrentAgent, maxAgentAmount);

        ApplyExtinguisherToAimedFire();

        if (CurrentAgent <= 0f)
            SetSpraying(false);
    }

    private FireZone DetectAimedFire()
    {
        if (playerCamera == null) return null;

        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
        RaycastHit[] hits = Physics.RaycastAll(ray, maxRange, raycastLayers, QueryTriggerInteraction.Collide);
        if (hits.Length == 0) return null;

        Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        for (int i = 0; i < hits.Length; i++)
        {
            Collider col = hits[i].collider;
            if (col == null || col.transform.IsChildOf(transform)) continue;

            FireZone fire = col.GetComponentInParent<FireZone>();
            if (fire != null && fire.IsActive)
                return fire;

            if (!col.isTrigger)
                return null; // Paredes u objetos solidos bloquean el chorro del extintor
        }
        return null;
    }

    private void ApplyExtinguisherToAimedFire()
    {
        FireZone fire = AimedFireZone;
        if (fire == null || !fire.IsActive) return;

        if (fire.Size == FireSize.Large)
        {
            LastHitLargeFire = true;
            OnLargeFireHit?.Invoke(fire);
        }
        else
        {
            fire.ApplyExtinguisher(extinguishPowerPerSecond * Time.deltaTime);
            if (!fire.IsActive)
            {
                AimedFireZone = null;
                OnSmallFireExtinguished?.Invoke(fire);
            }
        }
    }

    private void SetSpraying(bool active)
    {
        if (IsSpraying == active) return;
        IsSpraying = active;

        if (sprayParticles != null)
        {
            if (active) sprayParticles.Play(true);
            else sprayParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
    }

    private SimulationManager ResolveManager()
    {
        if (simulationManager == null)
            simulationManager = SimulationManager.Instance;
        return simulationManager;
    }
}
