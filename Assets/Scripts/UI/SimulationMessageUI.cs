using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public enum MessagePriority
{
    Low = 0,
    Normal = 1,
    High = 2,
    Critical = 3
}

/// <summary>
/// Sistema de mensajes temporales en pantalla con prioridad y duracion configurable.
/// Reutiliza un unico contenedor UI sin instanciar ni destruir objetos.
/// </summary>
public class SimulationMessageUI : MonoBehaviour
{
    [Header("Referencias de sistemas")]
    [SerializeField] private SimulationManager simulationManager;
    [SerializeField] private ExtinguisherTool extinguisherTool;
    [SerializeField] private PlayerHealth playerHealth;

    [Header("Componentes UI")]
    [SerializeField] private GameObject panelRoot;
    [SerializeField] private TMP_Text messageText;
    [SerializeField] private Image backgroundImage;

    [Header("Configuracion")]
    [SerializeField] private float defaultDuration = 4.0f;
    [SerializeField] private Color normalBgColor = new Color(0.10f, 0.14f, 0.20f, 0.88f);
    [SerializeField] private Color warningBgColor = new Color(0.65f, 0.35f, 0.05f, 0.92f);
    [SerializeField] private Color criticalBgColor = new Color(0.68f, 0.10f, 0.10f, 0.95f);

    private Coroutine hideRoutine;
    private MessagePriority currentPriority = MessagePriority.Low;
    private bool isShowing;
    private int lastSavedCount;
    private bool wasEquipped;
    private bool warnedEmptyExtinguisher;
    private float largeFireMessageCooldown;
    private float routeMessageCooldown;
    private int healthWarningStage;

    private void Awake()
    {
        ConfigureReadableMessageLayout();
        ClearMessage();
    }

    private void ConfigureReadableMessageLayout()
    {
        if (panelRoot != null)
        {
            var panelRect = panelRoot.GetComponent<RectTransform>();
            if (panelRect != null)
            {
                panelRect.anchorMin = new Vector2(0.5f, 0.68f);
                panelRect.anchorMax = new Vector2(0.5f, 0.68f);
                panelRect.pivot = new Vector2(0.5f, 0.5f);
                panelRect.anchoredPosition = Vector2.zero;
                panelRect.sizeDelta = new Vector2(900f, 152f);
            }
        }

        if (messageText != null)
        {
            var textRect = messageText.rectTransform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(30f, 18f);
            textRect.offsetMax = new Vector2(-30f, -18f);
            messageText.fontSize = 30f;
            messageText.fontSizeMin = 23f;
            messageText.fontSizeMax = 32f;
            messageText.enableAutoSizing = true;
            messageText.fontStyle = FontStyles.Bold;
            messageText.alignment = TextAlignmentOptions.Center;
            messageText.textWrappingMode = TextWrappingModes.Normal;
            messageText.color = Color.white;
            messageText.outlineColor = new Color(0f, 0f, 0f, 0.85f);
            messageText.outlineWidth = 0.15f;
            messageText.raycastTarget = false;
        }

        if (backgroundImage != null)
        {
            backgroundImage.raycastTarget = false;
            backgroundImage.color = new Color(0.07f, 0.10f, 0.14f, 0.94f);
        }
    }

    private void Start()
    {
        // Garantiza la suscripcion aunque PlayerHealth.Instance no estuviera
        // inicializado durante OnEnable por el orden de carga de la escena.
        SubscribePlayerHealth();
    }

    private void OnEnable()
    {
        var manager = ResolveManager();
        if (manager != null)
        {
            manager.OnEmergencyStarted -= HandleEmergencyStarted;
            manager.OnEmergencyStarted += HandleEmergencyStarted;
            manager.OnStatsChanged -= HandleStatsChanged;
            manager.OnStatsChanged += HandleStatsChanged;
            manager.OnRescueStarted -= HandleRescueStarted;
            manager.OnRescueStarted += HandleRescueStarted;
            manager.OnRescueCompleted -= HandleRescueCompleted;
            manager.OnRescueCompleted += HandleRescueCompleted;
            manager.OnSimulationCompleted -= HandleSimulationCompleted;
            manager.OnSimulationCompleted += HandleSimulationCompleted;
            manager.OnSimulationFailed -= HandleSimulationFailed;
            manager.OnSimulationFailed += HandleSimulationFailed;
            manager.OnSimulationReset -= HandleSimulationReset;
            manager.OnSimulationReset += HandleSimulationReset;
            lastSavedCount = manager.SavedPeopleCount;
        }

        DynamicRouteBlocker.OnRouteBlockStateChanged -= HandleRouteBlockStateChanged;
        DynamicRouteBlocker.OnRouteBlockStateChanged += HandleRouteBlockStateChanged;
        EvacuationNPC.OnDisorientedNeedsHelp -= HandleDisorientedNeedsHelp;
        EvacuationNPC.OnDisorientedNeedsHelp += HandleDisorientedNeedsHelp;

        SubscribePlayerHealth();

        if (extinguisherTool != null)
        {
            wasEquipped = extinguisherTool.IsEquipped;
            extinguisherTool.OnEquippedChanged -= HandleExtinguisherEquipped;
            extinguisherTool.OnEquippedChanged += HandleExtinguisherEquipped;
            extinguisherTool.OnAgentChanged -= HandleExtinguisherAgentChanged;
            extinguisherTool.OnAgentChanged += HandleExtinguisherAgentChanged;
            extinguisherTool.OnSmallFireExtinguished -= HandleSmallFireExtinguished;
            extinguisherTool.OnSmallFireExtinguished += HandleSmallFireExtinguished;
        }
    }

    private void OnDisable()
    {
        if (simulationManager != null)
        {
            simulationManager.OnEmergencyStarted -= HandleEmergencyStarted;
            simulationManager.OnStatsChanged -= HandleStatsChanged;
            simulationManager.OnRescueStarted -= HandleRescueStarted;
            simulationManager.OnRescueCompleted -= HandleRescueCompleted;
            simulationManager.OnSimulationCompleted -= HandleSimulationCompleted;
            simulationManager.OnSimulationFailed -= HandleSimulationFailed;
            simulationManager.OnSimulationReset -= HandleSimulationReset;
        }

        DynamicRouteBlocker.OnRouteBlockStateChanged -= HandleRouteBlockStateChanged;
        EvacuationNPC.OnDisorientedNeedsHelp -= HandleDisorientedNeedsHelp;

        if (playerHealth != null)
            playerHealth.OnHealthChanged -= HandlePlayerHealthChanged;

        if (extinguisherTool != null)
        {
            extinguisherTool.OnEquippedChanged -= HandleExtinguisherEquipped;
            extinguisherTool.OnAgentChanged -= HandleExtinguisherAgentChanged;
            extinguisherTool.OnSmallFireExtinguished -= HandleSmallFireExtinguished;
        }

        StopHideRoutine();
    }

    private void Update()
    {
        if (largeFireMessageCooldown > 0f)
            largeFireMessageCooldown -= Time.deltaTime;
        if (routeMessageCooldown > 0f)
            routeMessageCooldown -= Time.deltaTime;

        if (extinguisherTool != null && extinguisherTool.LastHitLargeFire && largeFireMessageCooldown <= 0f)
        {
            largeFireMessageCooldown = 2.5f;
            ShowMessage("Incendio demasiado grande: evacue.", 3.5f, MessagePriority.High);
        }
    }

    public void ShowMessage(string text, float duration = -1f, MessagePriority priority = MessagePriority.Normal)
    {
        if (string.IsNullOrEmpty(text)) return;
        if (isShowing && priority < currentPriority) return;

        currentPriority = priority;
        isShowing = true;

        if (messageText != null) messageText.text = text;
        if (backgroundImage != null)
        {
            if (priority >= MessagePriority.Critical) backgroundImage.color = criticalBgColor;
            else if (priority == MessagePriority.High) backgroundImage.color = warningBgColor;
            else backgroundImage.color = normalBgColor;
        }
        if (messageText != null)
            messageText.fontSize = priority >= MessagePriority.Critical ? 32f : priority == MessagePriority.High ? 30f : 27f;
        if (panelRoot != null)
        {
            panelRoot.SetActive(true);
            panelRoot.transform.SetAsLastSibling();
        }

        StopHideRoutine();
        float time = duration > 0f ? duration : defaultDuration;
        hideRoutine = StartCoroutine(HideAfterDelay(time));
    }

    public void ClearMessage()
    {
        StopHideRoutine();
        isShowing = false;
        currentPriority = MessagePriority.Low;
        if (messageText != null) messageText.text = string.Empty;
        if (panelRoot != null) panelRoot.SetActive(false);
    }

    private IEnumerator HideAfterDelay(float seconds)
    {
        yield return new WaitForSeconds(seconds);
        hideRoutine = null;
        ClearMessage();
    }

    private void StopHideRoutine()
    {
        if (hideRoutine != null)
        {
            StopCoroutine(hideRoutine);
            hideRoutine = null;
        }
    }

    private void HandleEmergencyStarted()
    {
        if (simulationManager != null)
            lastSavedCount = simulationManager.SavedPeopleCount;
        ShowMessage("\u00A1EMERGENCIA ACTIVADA! EVAC\u00DAA EL EDIFICIO.", 6.0f, MessagePriority.Critical);
    }

    private void HandleRouteBlockStateChanged(DynamicRouteBlocker blocker, bool blocked)
    {
        if (simulationManager == null || !simulationManager.IsEmergencyActive) return;
        if (routeMessageCooldown > 0f) return;

        routeMessageCooldown = 1.5f;
        if (blocked)
            ShowMessage("\u00A1RUTA BLOQUEADA! BUSCA UNA SALIDA ALTERNATIVA.", 5.0f, MessagePriority.High);
        else
            ShowMessage("RUTA DISPONIBLE NUEVAMENTE.", 4.0f, MessagePriority.Normal);
    }

    private void HandleDisorientedNeedsHelp(EvacuationNPC npc)
    {
        if (simulationManager == null || !simulationManager.IsEmergencyActive) return;
        ShowMessage("Persona desorientada necesita ayuda (E).", 4.5f, MessagePriority.High);
    }

    private void HandleSimulationCompleted()
    {
        ShowMessage("\u00A1SIMULACI\u00D3N COMPLETADA! EVACUACI\u00D3N FINALIZADA.", 6.0f, MessagePriority.Critical);
    }

    private void HandleSimulationFailed()
    {
        ShowMessage("SIMULACI\u00D3N FALLIDA. EL JUGADOR NO PUEDE CONTINUAR.", 6.0f, MessagePriority.Critical);
    }

    private void HandlePlayerHealthChanged(float current, float max)
    {
        if (simulationManager == null || !simulationManager.IsEmergencyActive) return;

        float ratio = max > 0f ? current / max : 0f;
        if (ratio > 0.6f)
        {
            healthWarningStage = 0;
            return;
        }

        if (ratio <= 0.25f && healthWarningStage < 2)
        {
            healthWarningStage = 2;
            ShowMessage("\u00A1SALUD CR\u00CDTICA! AG\u00C1CHATE O BUSCA UNA SALIDA.", 6.0f, MessagePriority.Critical);
        }
        else if (ratio <= 0.5f && healthWarningStage < 1)
        {
            healthWarningStage = 1;
            ShowMessage("\u00A1HAY HUMO EN ESTA ZONA! TU SALUD EST\u00C1 BAJANDO.", 4.5f, MessagePriority.High);
        }
    }

    private void HandleExtinguisherEquipped(bool equipped)
    {
        if (equipped)
        {
            bool refilled = wasEquipped;
            wasEquipped = true;
            warnedEmptyExtinguisher = false;
            ShowMessage(refilled
                ? "EXTINTOR RECARGADO. APUNTA AL FUEGO Y MANT\u00C9N CLIC IZQUIERDO."
                : "\u00A1EXTINTOR RECOGIDO! APUNTA AL FUEGO Y MANT\u00C9N CLIC IZQUIERDO.",
                5.5f, MessagePriority.Normal);
        }
        else
        {
            wasEquipped = false;
        }
    }

    private void HandleExtinguisherAgentChanged(float current, float max)
    {
        if (wasEquipped && current <= 0f && !warnedEmptyExtinguisher)
        {
            warnedEmptyExtinguisher = true;
            ShowMessage("Extintor agotado.", 3.5f, MessagePriority.High);
        }
    }

    private void HandleSmallFireExtinguished(FireZone fire)
    {
        ShowMessage("INCENDIO PEQUENO EXTINGUIDO.", 4.0f, MessagePriority.Normal);
    }

    private void HandleRescueStarted(EvacuationNPC npc)
    {
        if (simulationManager == null) return;

        int progress = Mathf.Min(
            simulationManager.SavedPeopleCount + simulationManager.FollowingPeopleCount,
            simulationManager.TotalPeopleToSave);

        ShowMessage(string.Format("Persona encontrada. Ll\u00E9vala al punto de encuentro ({0}/{1})",
            progress, simulationManager.TotalPeopleToSave), 4.5f, MessagePriority.High);
    }

    private void HandleRescueCompleted(EvacuationNPC npc)
    {
        if (simulationManager == null) return;

        ShowMessage(string.Format("Persona rescatada ({0}/{1})",
            simulationManager.SavedPeopleCount, simulationManager.TotalPeopleToSave), 4.0f, MessagePriority.Normal);
    }

    private void HandleStatsChanged()
    {
        if (simulationManager == null) return;
        lastSavedCount = simulationManager.SavedPeopleCount;
    }

    private void HandleSimulationReset()
    {
        lastSavedCount = 0;
        wasEquipped = false;
        warnedEmptyExtinguisher = false;
        largeFireMessageCooldown = 0f;
        routeMessageCooldown = 0f;
        healthWarningStage = 0;
        ClearMessage();
    }

    private SimulationManager ResolveManager()
    {
        if (simulationManager == null)
            simulationManager = SimulationManager.Instance;
        return simulationManager;
    }

    private void SubscribePlayerHealth()
    {
        var health = ResolvePlayerHealth();
        if (health == null) return;

        health.OnHealthChanged -= HandlePlayerHealthChanged;
        health.OnHealthChanged += HandlePlayerHealthChanged;
    }

    private PlayerHealth ResolvePlayerHealth()
    {
        if (playerHealth == null)
            playerHealth = PlayerHealth.Instance;
        return playerHealth;
    }
}
