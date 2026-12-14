using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// HUD principal del simulador FICCT: muestra tiempo, estado, salud, evacuados,
/// pendientes, atrapados, extintor y mensaje de interaccion (tecla E).
/// </summary>
public class SimulationHUD : MonoBehaviour
{
    [Header("Referencias de sistemas")]
    [SerializeField] private SimulationManager simulationManager;
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private PlayerInteraction playerInteraction;
    [SerializeField] private ExtinguisherTool extinguisherTool;
    [SerializeField] private NPCSpawner npcSpawner;

    [Header("Contenedor y textos principales")]
    [SerializeField] private GameObject hudRoot;
    [SerializeField] private TMP_Text timerText;
    [SerializeField] private TMP_Text stateText;
    [SerializeField] private TMP_Text evacuatedText;
    [SerializeField] private TMP_Text pendingText;
    [SerializeField] private TMP_Text trappedText;

    [Header("Detalle de rescate y misiones (opcional)")]
    [SerializeField] private TMP_Text rescuedText;
    [SerializeField] private TMP_Text followingText;
    [SerializeField] private TMP_Text missionsText;

    [Header("Incendios y rutas (opcional)")]
    [SerializeField] private TMP_Text smallFiresText;
    [SerializeField] private TMP_Text largeFiresText;
    [SerializeField] private TMP_Text routesText;

    [Header("Salud y extintor")]
    [SerializeField] private TMP_Text healthText;
    [SerializeField] private TMP_Text healthPercentText;
    [SerializeField] private Slider healthSlider;
    [SerializeField] private Image healthFillImage;
    [SerializeField] private TMP_Text healthStatusText;
    [SerializeField] private TMP_Text extinguisherText;
    [SerializeField] private Slider extinguisherSlider;

    [Header("Interaccion e indicador de emergencia")]
    [SerializeField] private GameObject interactionPromptRoot;
    [SerializeField] private TMP_Text interactionPromptText;
    [SerializeField] private Image emergencyIndicatorImage;
    [SerializeField] private Color readyColor = new Color(0.18f, 0.65f, 0.35f, 1f);
    [SerializeField] private Color emergencyColor = new Color(0.88f, 0.22f, 0.15f, 1f);
    [SerializeField] private Color finishedColor = new Color(0.25f, 0.45f, 0.78f, 1f);

    [Header("Comportamiento")]
    [SerializeField] private bool hideOnSimulationEnd = true;
    [SerializeField] private float statsRefreshInterval = 0.25f;

    private float refreshTimer;
    private string lastPrompt;
    private float healthTarget;
    private float healthDisplayed;
    private float maxHealthValue = 100f;
    private Image exposureOverlay;
    private Image exposurePanel;
    private TMP_Text exposureText;
    private TMP_Text fireSummaryText;
    private float exposureBlend;
    private SmokeZone[] smokeZones;
    private static TMP_FontAsset hudFontAsset;
    private static Sprite whiteUISprite;
    private GameObject generatedHealthRoot;
    private GameObject generatedOperationsRoot;
    private static readonly Color HealthNormal = new Color(0.20f, 0.78f, 0.48f, 1f);
    private static readonly Color HealthWarning = new Color(1f, 0.68f, 0.18f, 1f);
    private static readonly Color HealthDanger = new Color(1f, 0.36f, 0.20f, 1f);
    private static readonly Color HealthCritical = new Color(0.91f, 0.20f, 0.20f, 1f);

    private void Awake()
    {
        ResolveSceneReferences();
        smokeZones = FindObjectsByType<SmokeZone>();
        EnsureHealthWidget();
        EnsureExposureIndicators();
        EnsureOperationalWidget();
    }

    private void Start()
    {
        SetHUDVisible(true);
        RefreshAll();
    }

    private void OnEnable()
    {
        ResolveSceneReferences();
        var manager = ResolveManager();
        if (manager != null)
        {
            manager.OnStateChanged -= HandleStateChanged;
            manager.OnStateChanged += HandleStateChanged;
            manager.OnStatsChanged -= HandleStatsChanged;
            manager.OnStatsChanged += HandleStatsChanged;
            manager.OnSimulationReset -= HandleSimulationReset;
            manager.OnSimulationReset += HandleSimulationReset;
            manager.OnRescueStarted -= HandleRescueStarted;
            manager.OnRescueStarted += HandleRescueStarted;
            manager.OnRescueCompleted -= HandleRescueCompleted;
            manager.OnRescueCompleted += HandleRescueCompleted;
        }

        var health = ResolvePlayerHealth();
        if (health != null)
        {
            health.OnHealthChanged -= HandleHealthChanged;
            health.OnHealthChanged += HandleHealthChanged;
        }

        if (extinguisherTool != null)
        {
            extinguisherTool.OnAgentChanged -= HandleExtinguisherChanged;
            extinguisherTool.OnAgentChanged += HandleExtinguisherChanged;
            extinguisherTool.OnEquippedChanged -= HandleExtinguisherEquipped;
            extinguisherTool.OnEquippedChanged += HandleExtinguisherEquipped;
        }
    }

    private void OnDisable()
    {
        if (simulationManager != null)
        {
            simulationManager.OnStateChanged -= HandleStateChanged;
            simulationManager.OnStatsChanged -= HandleStatsChanged;
            simulationManager.OnSimulationReset -= HandleSimulationReset;
            simulationManager.OnRescueStarted -= HandleRescueStarted;
            simulationManager.OnRescueCompleted -= HandleRescueCompleted;
        }

        if (playerHealth != null)
            playerHealth.OnHealthChanged -= HandleHealthChanged;

        if (extinguisherTool != null)
        {
            extinguisherTool.OnAgentChanged -= HandleExtinguisherChanged;
            extinguisherTool.OnEquippedChanged -= HandleExtinguisherEquipped;
        }
    }

    private void Update()
    {
        UpdateInteractionPrompt();
        UpdateHealthPresentation();

        refreshTimer -= Time.deltaTime;
        if (refreshTimer <= 0f)
        {
            refreshTimer = statsRefreshInterval;
            UpdateTimerAndState();
            UpdateNPCCounts();
        }
    }

    public void SetHUDVisible(bool visible)
    {
        bool hasRuntimeDashboard = generatedHealthRoot != null || generatedOperationsRoot != null;
        if (hudRoot != null) hudRoot.SetActive(!hasRuntimeDashboard && visible);
        if (generatedHealthRoot != null) generatedHealthRoot.SetActive(visible);
        if (generatedOperationsRoot != null) generatedOperationsRoot.SetActive(visible);
    }

    public void RefreshAll()
    {
        UpdateTimerAndState();
        UpdateNPCCounts();

        var health = ResolvePlayerHealth();
        if (health != null) HandleHealthChanged(health.CurrentHealth, health.MaxHealth);
        else if (healthText != null) healthText.text = "Salud: --";

        if (extinguisherTool != null) HandleExtinguisherChanged(extinguisherTool.CurrentAgent, extinguisherTool.MaxAgent);
        else if (extinguisherText != null) extinguisherText.text = "Extintor: --";

        UpdateInteractionPrompt();
    }

    private void HandleStateChanged(SimulationState state)
    {
        UpdateTimerAndState();
        PlayerHealth health = ResolvePlayerHealth();
        bool playerIsDead = state == SimulationState.Failed && health != null && health.IsDead;
        if (hideOnSimulationEnd && (state == SimulationState.Completed || (state == SimulationState.Failed && !playerIsDead)))
            SetHUDVisible(false);
        else
            SetHUDVisible(true);
    }

    private void HandleStatsChanged()
    {
        UpdateNPCCounts();
        UpdateTimerAndState();
    }

    private void HandleRescueStarted(EvacuationNPC npc)
    {
        UpdateNPCCounts();
        UpdateTimerAndState();
    }

    private void HandleRescueCompleted(EvacuationNPC npc)
    {
        UpdateNPCCounts();
        UpdateTimerAndState();
    }

    private void HandleSimulationReset()
    {
        SetHUDVisible(true);
        RefreshAll();
    }

    private void HandleHealthChanged(float current, float max)
    {
        maxHealthValue = Mathf.Max(1f, max);
        healthTarget = Mathf.Clamp(current, 0f, maxHealthValue);
        healthDisplayed = healthTarget;
        if (healthText != null)
            healthText.text = string.Format("{0:0}/{1:0}", healthTarget, maxHealthValue);
        if (healthPercentText != null)
            healthPercentText.text = string.Format("{0:0}%", healthTarget / maxHealthValue * 100f);
        if (healthSlider != null)
        {
            healthSlider.maxValue = maxHealthValue;
            healthSlider.value = healthTarget;
        }
        UpdateHealthStatus(healthTarget / maxHealthValue);
    }

    private void UpdateHealthPresentation()
    {
        healthDisplayed = healthTarget;
        if (healthSlider != null) healthSlider.value = healthDisplayed;
        if (healthFillImage != null)
        {
            float ratio = maxHealthValue > 0f ? healthTarget / maxHealthValue : 0f;
            healthFillImage.color = Color.Lerp(healthFillImage.color, HealthColor(ratio), Time.deltaTime * 2.5f);
        }

        bool inSmoke = false;
        if (smokeZones == null) smokeZones = FindObjectsByType<SmokeZone>();
        for (int i = 0; i < smokeZones.Length; i++)
            if (smokeZones[i] != null && smokeZones[i].IsPlayerInside) { inSmoke = true; break; }

        float desired = inSmoke ? 1f : 0f;
        exposureBlend = Mathf.MoveTowards(exposureBlend, desired, Time.deltaTime * 1.6f);
        if (exposureOverlay != null)
        {
            float healthRatio = maxHealthValue > 0f ? healthTarget / maxHealthValue : 0f;
            float lowHealth = Mathf.InverseLerp(0.72f, 0.20f, healthRatio);
            Color c = new Color(0.72f, 0.08f, 0.08f, Mathf.Clamp01(lowHealth * 0.20f + exposureBlend * 0.04f));
            exposureOverlay.color = c;
            exposureOverlay.gameObject.SetActive(c.a > 0.003f);
        }
        if (exposureText != null)
        {
            var manager = ResolveManager();
            bool ended = manager != null && (manager.CurrentState == SimulationState.Completed || manager.CurrentState == SimulationState.Failed);
            bool dead = healthTarget <= 0f;
            bool critical = !dead && healthTarget / maxHealthValue <= 0.19f;
            bool showWarning = !ended && (inSmoke || critical || dead);
            exposureText.text = dead
                ? "JUGADOR SIN VIDA"
                : critical
                    ? "\u00A1SALUD CR\u00CDTICA! BUSCA UNA SALIDA."
                    : "\u00A1HAY HUMO EN ESTA ZONA!\n\u00A1AG\u00C1CHATE PARA REDUCIR LA EXPOSICI\u00D3N!";
            exposureText.color = inSmoke && !critical && !dead ? new Color(1f, 0.88f, 0.35f, 1f) : Color.white;
            exposureText.gameObject.SetActive(showWarning);
            if (exposurePanel != null)
            {
                exposurePanel.color = critical || dead
                    ? new Color(0.45f, 0.025f, 0.035f, 0.94f)
                    : new Color(0.16f, 0.12f, 0.035f, 0.94f);
                exposurePanel.gameObject.SetActive(showWarning);
                if (showWarning) exposurePanel.transform.SetAsLastSibling();
            }
        }
    }

    private void UpdateHealthStatus(float ratio)
    {
        if (healthStatusText == null) return;
        if (ratio <= 0f) healthStatusText.text = "JUGADOR SIN VIDA";
        else if (ratio <= 0.19f) healthStatusText.text = "CR\u00CDTICO";
        else if (ratio <= 0.39f) healthStatusText.text = "PELIGRO";
        else if (ratio <= 0.69f) healthStatusText.text = "PRECAUCI\u00D3N";
        else healthStatusText.text = "ESTABLE";
        healthStatusText.color = HealthColor(ratio);
        if (healthPercentText != null) healthPercentText.color = HealthColor(ratio);
    }

    private static Color HealthColor(float ratio)
    {
        if (ratio <= 0.19f) return HealthCritical;
        if (ratio <= 0.39f) return HealthDanger;
        if (ratio <= 0.69f) return HealthWarning;
        return HealthNormal;
    }

    private void EnsureHealthWidget()
    {
        if (healthText != null) healthText.gameObject.SetActive(false);
        if (healthSlider != null) healthSlider.gameObject.SetActive(false);
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null) canvas = FindAnyObjectByType<Canvas>();
        if (canvas == null) return;

        var root = new GameObject("HUD_Salud_Profesional", typeof(RectTransform), typeof(Image));
        root.transform.SetParent(canvas.transform, false);
        generatedHealthRoot = root;
        var rt = root.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f); rt.anchoredPosition = new Vector2(32f, -32f); rt.sizeDelta = new Vector2(440f, 148f);
        var cardImage = root.GetComponent<Image>(); cardImage.sprite = GetWhiteUISprite(); cardImage.color = new Color(0.035f, 0.055f, 0.075f, 0.88f);

        var title = CreateHUDText(root.transform, "SALUD DEL JUGADOR", 19, new Vector2(18f, -12f), new Vector2(300f, 30f));
        title.color = new Color(0.72f, 0.82f, 0.88f, 1f);
        healthText = CreateHUDText(root.transform, "100/100", 38, new Vector2(18f, -43f), new Vector2(245f, 48f));
        healthText.fontStyle = FontStyles.Bold;
        healthPercentText = CreateHUDText(root.transform, "100%", 22, new Vector2(326f, -50f), new Vector2(96f, 34f));
        healthPercentText.alignment = TextAlignmentOptions.Right;
        healthPercentText.color = HealthNormal;
        healthStatusText = CreateHUDText(root.transform, "ESTABLE", 17, new Vector2(20f, -94f), new Vector2(240f, 28f));
        healthStatusText.fontStyle = FontStyles.Bold;
        var sliderObject = new GameObject("Barra de salud", typeof(RectTransform), typeof(Slider));
        sliderObject.transform.SetParent(root.transform, false);
        var sliderRect = sliderObject.GetComponent<RectTransform>();
        sliderRect.anchorMin = new Vector2(0f, 0f); sliderRect.anchorMax = new Vector2(1f, 0f);
        sliderRect.pivot = new Vector2(0.5f, 0f); sliderRect.anchoredPosition = new Vector2(0f, 16f); sliderRect.sizeDelta = new Vector2(-36f, 18f);
        var track = new GameObject("Fondo", typeof(RectTransform), typeof(Image)); track.transform.SetParent(sliderObject.transform, false);
        var trackRect = track.GetComponent<RectTransform>(); trackRect.anchorMin = Vector2.zero; trackRect.anchorMax = Vector2.one; trackRect.offsetMin = Vector2.zero; trackRect.offsetMax = Vector2.zero;
        track.GetComponent<Image>().sprite = GetWhiteUISprite(); track.GetComponent<Image>().color = new Color(0.12f, 0.16f, 0.19f, 1f);
        var fill = new GameObject("Relleno", typeof(RectTransform), typeof(Image)); fill.transform.SetParent(track.transform, false);
        var fillRect = fill.GetComponent<RectTransform>(); fillRect.anchorMin = Vector2.zero; fillRect.anchorMax = Vector2.one; fillRect.offsetMin = Vector2.zero; fillRect.offsetMax = Vector2.zero;
        healthFillImage = fill.GetComponent<Image>(); healthFillImage.sprite = GetWhiteUISprite(); healthFillImage.color = HealthNormal;
        healthSlider = sliderObject.GetComponent<Slider>(); healthSlider.targetGraphic = track.GetComponent<Image>(); healthSlider.fillRect = fillRect; healthSlider.minValue = 0f; healthSlider.maxValue = 100f; healthSlider.value = 100f;
    }

    private void EnsureOperationalWidget()
    {
        if (timerText != null) timerText.gameObject.SetActive(false);
        if (stateText != null) stateText.gameObject.SetActive(false);
        if (evacuatedText != null) evacuatedText.gameObject.SetActive(false);
        if (pendingText != null) pendingText.gameObject.SetActive(false);
        if (rescuedText != null) rescuedText.gameObject.SetActive(false);
        if (missionsText != null) missionsText.gameObject.SetActive(false);
        if (extinguisherText != null) extinguisherText.gameObject.SetActive(false);
        if (extinguisherSlider != null) extinguisherSlider.gameObject.SetActive(false);
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null) canvas = FindAnyObjectByType<Canvas>();
        if (canvas == null) return;
        var root = new GameObject("HUD_Resumen_Operativo", typeof(RectTransform), typeof(Image));
        root.transform.SetParent(canvas.transform, false);
        generatedOperationsRoot = root;
        var rt = root.GetComponent<RectTransform>(); rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(0f, 1f); rt.pivot = new Vector2(0f, 1f); rt.anchoredPosition = new Vector2(32f, -196f); rt.sizeDelta = new Vector2(480f, 331f);
        var cardImage = root.GetComponent<Image>(); cardImage.sprite = GetWhiteUISprite(); cardImage.color = new Color(0.035f, 0.055f, 0.075f, 0.84f);
        var heading = CreateHUDText(root.transform, "ESTADO DE LA OPERACI\u00D3N", 18, new Vector2(16f, -10f), new Vector2(440f, 28f));
        heading.fontStyle = FontStyles.Bold;
        heading.color = new Color(0.58f, 0.72f, 0.78f, 1f);
        timerText = CreateHUDText(root.transform, "Tiempo de simulaci\u00F3n: --", 24, new Vector2(16f, -43f), new Vector2(440f, 28f));
        stateText = CreateHUDText(root.transform, "Estado: NORMAL", 24, new Vector2(16f, -74f), new Vector2(440f, 28f));
        evacuatedText = CreateHUDText(root.transform, "Evacuados: --", 24, new Vector2(16f, -105f), new Vector2(440f, 28f));
        evacuatedText.enableAutoSizing = true;
        evacuatedText.fontSizeMin = 15f;
        evacuatedText.fontSizeMax = 24f;
        pendingText = CreateHUDText(root.transform, "Pendientes: --", 24, new Vector2(16f, -136f), new Vector2(440f, 28f));
        rescuedText = CreateHUDText(root.transform, "Rescatados: --", 24, new Vector2(16f, -167f), new Vector2(440f, 28f));
        followingText = CreateHUDText(root.transform, "Sigui\u00E9ndote: --", 24, new Vector2(16f, -198f), new Vector2(440f, 28f));
        missionsText = CreateHUDText(root.transform, "Misiones: --", 24, new Vector2(16f, -229f), new Vector2(440f, 28f));
        missionsText.enableAutoSizing = true;
        missionsText.fontSizeMin = 15f;
        missionsText.fontSizeMax = 24f;
        fireSummaryText = CreateHUDText(root.transform, "Incendios: 0 peque\u00F1os - 0 grandes", 24, new Vector2(16f, -260f), new Vector2(440f, 28f));
        if (trappedText != null) trappedText.gameObject.SetActive(false);
        extinguisherText = CreateHUDText(root.transform, "Extintor: --", 24, new Vector2(16f, -291f), new Vector2(440f, 28f));
        if (smallFiresText != null) smallFiresText.gameObject.SetActive(false);
        if (largeFiresText != null) largeFiresText.gameObject.SetActive(false);
    }

    private void ResolveSceneReferences()
    {
        Transform hud = transform.Find("HUD_Panel");
        if (hudRoot == null && hud != null) hudRoot = hud.gameObject;
        timerText ??= FindSceneText("HUD_Panel/TimerText");
        stateText ??= FindSceneText("HUD_Panel/StateText");
        evacuatedText ??= FindSceneText("HUD_Panel/EvacuatedText");
        pendingText ??= FindSceneText("HUD_Panel/PendingText");
        trappedText ??= FindSceneText("HUD_Panel/TrappedText");
        healthText ??= FindSceneText("HUD_Panel/HealthText");
        extinguisherText ??= FindSceneText("HUD_Panel/ExtText");
        if (hudFontAsset == null)
        {
            hudFontAsset = TMP_Settings.defaultFontAsset;
            var existingTexts = GetComponentsInChildren<TMP_Text>(true);
            if (hudFontAsset == null)
            {
                for (int i = 0; i < existingTexts.Length; i++)
                    if (existingTexts[i] != null && existingTexts[i].font != null) { hudFontAsset = existingTexts[i].font; break; }
            }
        }
        Transform prompt = transform.Find("InteractionPrompt");
        if (interactionPromptRoot == null && prompt != null) interactionPromptRoot = prompt.gameObject;
        if (interactionPromptText == null && prompt != null) interactionPromptText = prompt.GetComponentInChildren<TMP_Text>(true);
        if (playerInteraction == null) playerInteraction = FindAnyObjectByType<PlayerInteraction>();
        if (extinguisherTool == null) extinguisherTool = FindAnyObjectByType<ExtinguisherTool>();
        if (npcSpawner == null) npcSpawner = FindAnyObjectByType<NPCSpawner>();
    }

    private TMP_Text FindSceneText(string path)
    {
        Transform found = transform.Find(path);
        return found != null ? found.GetComponent<TMP_Text>() : null;
    }

    private void EnsureExposureIndicators()
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null) canvas = FindAnyObjectByType<Canvas>();
        if (canvas == null) return;
        var overlay = new GameObject("HUD_Viñeta_Salud", typeof(RectTransform), typeof(Image));
        overlay.transform.SetParent(canvas.transform, false);
        var rt = overlay.GetComponent<RectTransform>(); rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        exposureOverlay = overlay.GetComponent<Image>(); exposureOverlay.raycastTarget = false; exposureOverlay.sprite = CreateVignetteSprite(); exposureOverlay.color = new Color(1f, 1f, 1f, 0f); overlay.SetActive(false);

        var warning = new GameObject("HUD_Aviso_Contextual", typeof(RectTransform), typeof(Image));
        warning.transform.SetParent(canvas.transform, false);
        exposurePanel = warning.GetComponent<Image>();
        exposurePanel.sprite = GetWhiteUISprite();
        exposurePanel.raycastTarget = false;
        var warningRect = warning.GetComponent<RectTransform>();
        warningRect.anchorMin = new Vector2(0.5f, 0.72f); warningRect.anchorMax = new Vector2(0.5f, 0.72f); warningRect.pivot = new Vector2(0.5f, 0.5f);
        warningRect.anchoredPosition = Vector2.zero; warningRect.sizeDelta = new Vector2(760f, 116f);
        exposureText = CreateHUDText(warning.transform, string.Empty, 25, Vector2.zero, new Vector2(720f, 92f));
        var textRect = exposureText.rectTransform; textRect.anchorMin = new Vector2(0.5f, 0.5f); textRect.anchorMax = new Vector2(0.5f, 0.5f); textRect.pivot = new Vector2(0.5f, 0.5f); textRect.anchoredPosition = Vector2.zero;
        exposureText.alignment = TextAlignmentOptions.Center; exposureText.fontStyle = FontStyles.Bold;
        warning.SetActive(false);
        overlay.transform.SetAsFirstSibling();
    }

    private static TMP_Text CreateHUDText(Transform parent, string value, float size, Vector2 position, Vector2 dimensions)
    {
        var go = new GameObject("Texto", typeof(RectTransform)); go.transform.SetParent(parent, false); go.SetActive(false);
        var text = go.AddComponent<TextMeshProUGUI>();
        if (hudFontAsset != null) text.font = hudFontAsset;
        var rt = go.GetComponent<RectTransform>(); rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(0f, 1f); rt.pivot = new Vector2(0f, 1f); rt.anchoredPosition = position; rt.sizeDelta = dimensions;
        text.text = value; text.fontSize = size; text.color = Color.white; text.raycastTarget = false;
        go.SetActive(true);
        return text;
    }

    private static Sprite GetWhiteUISprite()
    {
        if (whiteUISprite != null) return whiteUISprite;
        var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        texture.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white });
        texture.Apply();
        whiteUISprite = Sprite.Create(texture, new Rect(0f, 0f, 2f, 2f), new Vector2(0.5f, 0.5f));
        return whiteUISprite;
    }

    private static Sprite CreateVignetteSprite()
    {
        const int size = 96;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float nx = (x / (size - 1f) - 0.5f) * 2f;
            float ny = (y / (size - 1f) - 0.5f) * 2f;
            float edge = Mathf.Clamp01(Mathf.Max(Mathf.Abs(nx), Mathf.Abs(ny)));
            float alpha = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.38f, 0.98f, edge));
            texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
        }
        texture.Apply();
        return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f));
    }

    private void HandleExtinguisherEquipped(bool equipped)
    {
        if (extinguisherTool != null)
            HandleExtinguisherChanged(extinguisherTool.CurrentAgent, extinguisherTool.MaxAgent);
    }

    private void HandleExtinguisherChanged(float current, float max)
    {
        if (extinguisherText != null)
        {
            if (extinguisherTool == null)
                extinguisherText.text = "Extintor: --";
            else if (!extinguisherTool.IsEquipped)
                extinguisherText.text = "Extintor: no equipado (F)";
            else if (current <= 0f)
                extinguisherText.text = "Extintor: agotado";
            else
                extinguisherText.text = string.Format("Extintor: {0:0}% (clic izq.)", max > 0f ? (current / max) * 100f : 0f);
        }

        if (extinguisherSlider != null)
        {
            extinguisherSlider.maxValue = max;
            extinguisherSlider.value = (extinguisherTool != null && extinguisherTool.IsEquipped) ? current : 0f;
        }
    }

    private void UpdateTimerAndState()
    {
        int smallFires = FireZone.CountActive(FireSize.Small);
        int largeFires = FireZone.CountActive(FireSize.Large);

        if (smallFiresText != null)
            smallFiresText.text = "Incendios pequenos: " + smallFires;
        if (largeFiresText != null)
            largeFiresText.text = "Incendios grandes: " + largeFires;
        if (fireSummaryText != null) fireSummaryText.text = string.Format("Incendios: {0} peque\u00F1os - {1} grandes", smallFires, largeFires);

        int registeredBlockers = DynamicRouteBlocker.RegisteredBlockersCount;
        bool hasRouteInfo = registeredBlockers > 0;
        int blockedRoutes = hasRouteInfo ? DynamicRouteBlocker.BlockedRoutesCount : 0;
        string routeSummary = blockedRoutes > 0
            ? string.Format("Rutas: BLOQUEADA ({0})", blockedRoutes)
            : "Rutas: OK";

        if (routesText != null)
            routesText.text = hasRouteInfo ? routeSummary : "Rutas: --";

        var manager = ResolveManager();

        if (timerText != null)
        {
            string timerLine = "Tiempo: --";
            if (manager != null)
            {
                int totalSec = Mathf.FloorToInt(manager.ElapsedTime);
                timerLine = string.Format("Tiempo: {0:00}:{1:00}", totalSec / 60, totalSec % 60);
            }
            if (fireSummaryText == null)
                timerLine += string.Format(" | Fuego: {0}P/{1}G", smallFires, largeFires);
            timerText.text = timerLine;
        }

        if (stateText != null)
        {
            string stateLine = "ESTADO: --";
            if (manager != null)
            {
                switch (manager.CurrentState)
                {
                    case SimulationState.Ready: stateLine = "ESTADO: NORMAL"; break;
                    case SimulationState.Emergency: stateLine = "ESTADO: EMERGENCIA"; break;
                    case SimulationState.Completed: stateLine = "ESTADO: COMPLETADO"; break;
                    case SimulationState.Failed: stateLine = "ESTADO: FALLIDO"; break;
                }

                if (missionsText == null)
                    stateLine += string.Format(" | Misiones: {0}/{1}", manager.CompletedMissionsCount, manager.TotalMissions);
            }

            if (routesText == null && hasRouteInfo)
                stateLine += " | " + routeSummary;

            stateText.text = stateLine;
            if (manager != null)
            {
                if (manager.CurrentState == SimulationState.Emergency) stateText.color = emergencyColor;
                else if (manager.CurrentState == SimulationState.Failed) stateText.color = HealthCritical;
                else stateText.color = readyColor;
            }
        }

        if (missionsText != null)
        {
            if (manager != null)
            {
                string rescueStatus = manager.IsRescueMissionCompleted
                    ? "COMPLETADO"
                    : manager.FollowingPeopleCount > 0
                        ? string.Format("EN CURSO ({0} sigui\u00E9ndote)", manager.FollowingPeopleCount)
                        : "PENDIENTE";

                missionsText.text = string.Format("Misiones: {0} / {1} | Rescate: {2}",
                    manager.CompletedMissionsCount, manager.TotalMissions, rescueStatus);
            }
            else
            {
                missionsText.text = "Misiones: --";
            }
        }

        if (emergencyIndicatorImage != null && manager != null)
        {
            if (manager.CurrentState == SimulationState.Emergency)
                emergencyIndicatorImage.color = emergencyColor;
            else if (manager.CurrentState == SimulationState.Ready)
                emergencyIndicatorImage.color = readyColor;
            else
                emergencyIndicatorImage.color = finishedColor;
        }
    }

    private void UpdateNPCCounts()
    {
        var manager = ResolveManager();
        bool hasManager = manager != null;
        var list = npcSpawner != null ? npcSpawner.SpawnedNPCs : null;
        bool hasNpcList = list != null && list.Count > 0;

        int totalEvac = hasManager ? manager.TotalEvacuees : 0;
        int evacuated = hasManager ? manager.EvacuatedPeopleCount : 0;
        int pending = hasManager ? manager.PendingEvacueesCount : 0;
        int saved = hasManager ? manager.SavedPeopleCount : 0;
        int totalSave = hasManager ? manager.TotalPeopleToSave : 0;
        int trapped = 0;
        int following = 0;

        if (hasNpcList)
        {
            int aliveCount = 0;
            int rescuedCount = 0;

            for (int i = 0; i < list.Count; i++)
            {
                var npc = list[i];
                if (npc == null) continue;
                aliveCount++;

                if (npc.CurrentState == NPCState.Rescued)
                {
                    rescuedCount++;
                    continue;
                }

                if (npc.Role == NPCRole.Trapped && npc.CurrentState != NPCState.Following)
                    trapped++;

                if (npc.Role == NPCRole.Trapped && npc.CurrentState == NPCState.Following)
                    following++;
            }

            if (totalEvac <= 0)
                totalEvac = aliveCount;

            if (!hasManager)
            {
                evacuated = rescuedCount;
                pending = Mathf.Max(0, totalEvac - evacuated);
            }
        }

        if (hasManager)
            following = manager.FollowingPeopleCount;

        int accounted = hasManager
            ? manager.TotalEvacuatedIncludingRescued
            : evacuated;

        if (evacuatedText != null)
        {
            if (totalEvac > 0)
            {
                evacuatedText.text = hasManager
                    ? string.Format("Evacuados: {0} / {1} ({2} por su cuenta + {3} rescatadas)",
                        accounted, totalEvac, evacuated, saved)
                    : string.Format("Evacuados: {0} / {1}", accounted, totalEvac);
            }
            else
            {
                evacuatedText.text = "Evacuados: " + accounted;
            }
        }

        if (pendingText != null)
        {
            string pendingLine;
            if (hasManager || hasNpcList)
                pendingLine = "Pendientes: " + pending;
            else
                pendingLine = "Pendientes: --";

            if (rescuedText == null)
            {
                pendingLine += hasManager
                    ? string.Format(" | Rescatados: {0}/{1}", saved, totalSave)
                    : " | Rescatados: --";
            }
            pendingText.text = pendingLine;
        }

        if (rescuedText != null)
            rescuedText.text = hasManager
                ? string.Format("Rescatados: {0} / {1}", saved, totalSave)
                : "Rescatados: --";

        if (trappedText != null)
        {
            string trappedLine = hasNpcList ? "Atrapados: " + trapped : "Atrapados: --";
            if (followingText == null)
                trappedLine += hasNpcList ? " | Sigui\u00E9ndote: " + following : " | Sigui\u00E9ndote: --";
            trappedText.text = trappedLine;
        }

        if (followingText != null)
            followingText.text = (hasNpcList || hasManager)
                ? "Sigui\u00E9ndote: " + following
                : "Sigui\u00E9ndote: --";
    }

    private void UpdateInteractionPrompt()
    {
        string prompt = playerInteraction != null ? playerInteraction.CurrentPrompt : string.Empty;
        if (string.IsNullOrEmpty(prompt) && extinguisherTool != null && extinguisherTool.IsEquipped && extinguisherTool.IsAimingAtFire)
        {
            prompt = extinguisherTool.AimedFireZone.Size == FireSize.Large
                ? "Incendio demasiado grande: evacue"
                : "Apuntando al incendio (mantenga clic izquierdo para apagar)";
        }

        if (prompt == lastPrompt) return;
        lastPrompt = prompt;

        bool hasPrompt = !string.IsNullOrEmpty(prompt);
        if (interactionPromptRoot != null) interactionPromptRoot.SetActive(hasPrompt);
        if (interactionPromptText != null) interactionPromptText.text = hasPrompt ? prompt : string.Empty;
    }

    private SimulationManager ResolveManager()
    {
        if (simulationManager == null)
            simulationManager = SimulationManager.Instance;
        return simulationManager;
    }

    private PlayerHealth ResolvePlayerHealth()
    {
        if (playerHealth == null)
            playerHealth = PlayerHealth.Instance;
        return playerHealth;
    }
}
