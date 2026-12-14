using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Pantalla final de resultados del simulacro FICCT.
/// Muestra tiempo, evacuados, pendientes, rescatados, misiones y permite Reintentar
/// mediante reinicio logico completo de los sistemas existentes.
/// </summary>
public class SimulationResultsUI : MonoBehaviour
{
    [Header("Referencias de sistemas")]
    [SerializeField] private SimulationManager simulationManager;
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private FICCTFirstPersonController playerController;
    [SerializeField] private Transform playerStartPoint;
    [SerializeField] private NPCSpawner npcSpawner;

    [Header("Panel y textos")]
    [SerializeField] private GameObject resultsPanelRoot;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text statusBadgeText;
    [SerializeField] private TMP_Text descriptionText;
    [SerializeField] private TMP_Text timeText;
    [SerializeField] private TMP_Text evacuatedText;
    [SerializeField] private TMP_Text pendingText;
    [SerializeField] private TMP_Text rescuedText;
    [SerializeField] private TMP_Text missionsText;
    [SerializeField] private Image panelAccentImage;

    [Header("Colores de resultado")]
    [SerializeField] private Color successColor = new Color(0.15f, 0.72f, 0.35f, 1f);
    [SerializeField] private Color failColor = new Color(0.85f, 0.18f, 0.18f, 1f);

    [Header("Botones")]
    [SerializeField] private Button retryButton;
    [SerializeField] private Button mainMenuButton;
    [SerializeField] private Button quitButton;
    [SerializeField] private string mainMenuSceneName = "";

    private bool lastResultSuccess;
    private bool isPaused;
    private GameObject pausePanelRoot;
    private static Sprite whiteUISprite;

    private void Awake()
    {
        ResolveSceneReferences();
        ConfigureCanvasScaler();
        EnsureDescriptionText();
        ConfigureReadableResultsLayout();
        EnsureQuitButton();
        EnsurePauseMenu();
        if (resultsPanelRoot != null)
            resultsPanelRoot.SetActive(false);

        if (retryButton != null)
            retryButton.onClick.AddListener(RetrySimulation);

        if (quitButton != null)
            quitButton.onClick.AddListener(QuitSimulation);

        if (mainMenuButton != null)
        {
            mainMenuButton.onClick.AddListener(ReturnToMainMenu);
            bool hasScene = !string.IsNullOrEmpty(mainMenuSceneName) && Application.CanStreamedLevelBeLoaded(mainMenuSceneName);
            mainMenuButton.gameObject.SetActive(hasScene);
        }
    }

    private void ConfigureCanvasScaler()
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null) canvas = FindAnyObjectByType<Canvas>();
        if (canvas == null) return;

        CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
        if (scaler == null) return;

        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
    }

    private void ConfigureReadableResultsLayout()
    {
        if (resultsPanelRoot != null)
        {
            var panelRect = resultsPanelRoot.GetComponent<RectTransform>();
            if (panelRect != null)
            {
                panelRect.anchorMin = new Vector2(0.5f, 0.5f);
                panelRect.anchorMax = new Vector2(0.5f, 0.5f);
                panelRect.pivot = new Vector2(0.5f, 0.5f);
                panelRect.anchoredPosition = Vector2.zero;
                panelRect.sizeDelta = new Vector2(720f, 520f);
                panelRect.localScale = Vector3.one;
            }

            var layout = resultsPanelRoot.GetComponent<VerticalLayoutGroup>();
            if (layout == null) layout = resultsPanelRoot.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(48, 48, 30, 28);
            layout.spacing = 10f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            var fitter = resultsPanelRoot.GetComponent<ContentSizeFitter>();
            if (fitter != null) fitter.enabled = false;
        }

        if (resultsPanelRoot == null) return;
        var texts = resultsPanelRoot.GetComponentsInChildren<TMP_Text>(true);
        for (int i = 0; i < texts.Length; i++)
        {
            TMP_Text text = texts[i];
            if (text == null) continue;
            text.enableAutoSizing = true;
            text.fontSizeMin = 14f;
            text.fontSizeMax = 22f;
            text.fontStyle = FontStyles.Normal;
            text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.Normal;
        }

        if (titleText != null)
        {
            titleText.fontSize = 32f;
            titleText.fontSizeMin = 22f;
            titleText.fontSizeMax = 34f;
            titleText.fontStyle = FontStyles.Bold;
            titleText.alignment = TextAlignmentOptions.Center;
        }
        if (statusBadgeText != null)
        {
            statusBadgeText.fontSize = 16f;
            statusBadgeText.fontStyle = FontStyles.Bold;
            statusBadgeText.alignment = TextAlignmentOptions.Center;
        }
        if (descriptionText != null) descriptionText.fontSize = 20f;

        ConfigureActionButton(retryButton);
    }

    private void EnsureQuitButton()
    {
        if (resultsPanelRoot == null) return;

        if (quitButton == null)
        {
            Transform existing = resultsPanelRoot.transform.Find("QuitButton");
            if (existing != null) quitButton = existing.GetComponent<Button>();
        }

        if (quitButton == null)
            quitButton = CreateActionButton(resultsPanelRoot.transform, "QuitButton", "Salir");

        ConfigureActionButton(quitButton);
    }

    private void EnsurePauseMenu()
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null) canvas = FindAnyObjectByType<Canvas>();
        if (canvas == null) return;

        pausePanelRoot = new GameObject("PausePanel", typeof(RectTransform), typeof(Image));
        pausePanelRoot.transform.SetParent(canvas.transform, false);
        var overlayRect = pausePanelRoot.GetComponent<RectTransform>();
        overlayRect.anchorMin = Vector2.zero;
        overlayRect.anchorMax = Vector2.one;
        overlayRect.offsetMin = Vector2.zero;
        overlayRect.offsetMax = Vector2.zero;
        var overlayImage = pausePanelRoot.GetComponent<Image>();
        overlayImage.sprite = GetWhiteUISprite();
        overlayImage.color = new Color(0.02f, 0.03f, 0.05f, 0.78f);
        overlayImage.raycastTarget = true;

        var card = new GameObject("PauseCard", typeof(RectTransform), typeof(Image));
        card.transform.SetParent(pausePanelRoot.transform, false);
        var cardRect = card.GetComponent<RectTransform>();
        cardRect.anchorMin = new Vector2(0.5f, 0.5f);
        cardRect.anchorMax = new Vector2(0.5f, 0.5f);
        cardRect.pivot = new Vector2(0.5f, 0.5f);
        cardRect.anchoredPosition = Vector2.zero;
        cardRect.sizeDelta = new Vector2(480f, 320f);
        var cardImage = card.GetComponent<Image>();
        cardImage.sprite = GetWhiteUISprite();
        cardImage.color = new Color(0.05f, 0.08f, 0.11f, 0.98f);
        cardImage.raycastTarget = true;

        var layout = card.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(40, 40, 32, 32);
        layout.spacing = 16f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        CreatePanelText(card.transform, "PAUSA", 34f, true);
        CreatePanelText(card.transform, "Simulaci\u00F3n en pausa", 18f, false);

        Button continueButton = CreateActionButton(card.transform, "ContinueButton", "Continuar");
        continueButton.onClick.AddListener(ResumeFromPause);

        Button pauseQuitButton = CreateActionButton(card.transform, "QuitButton", "Salir");
        pauseQuitButton.onClick.AddListener(QuitSimulation);

        pausePanelRoot.SetActive(false);
    }

    private TMP_Text CreatePanelText(Transform parent, string value, float size, bool bold)
    {
        var textObject = new GameObject("Text", typeof(RectTransform));
        textObject.transform.SetParent(parent, false);
        var text = textObject.AddComponent<TextMeshProUGUI>();
        text.font = TMP_Settings.defaultFontAsset != null
            ? TMP_Settings.defaultFontAsset
            : (titleText != null ? titleText.font : null);
        text.text = value;
        text.fontSize = size;
        text.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
        text.alignment = TextAlignmentOptions.Center;
        text.color = Color.white;
        text.raycastTarget = false;
        text.textWrappingMode = TextWrappingModes.Normal;

        var layoutElement = textObject.AddComponent<LayoutElement>();
        layoutElement.preferredHeight = size + 12f;
        return text;
    }

    private Button CreateActionButton(Transform parent, string objectName, string label)
    {
        var buttonObject = new GameObject(objectName, typeof(RectTransform), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(parent, false);

        var image = buttonObject.GetComponent<Image>();
        image.sprite = GetWhiteUISprite();
        image.color = new Color(0.15f, 0.22f, 0.30f, 1f);

        var button = buttonObject.GetComponent<Button>();
        button.targetGraphic = image;
        var colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(0.82f, 0.90f, 1f, 1f);
        colors.pressedColor = new Color(0.68f, 0.78f, 0.92f, 1f);
        colors.selectedColor = Color.white;
        button.colors = colors;

        var labelObject = new GameObject("Label", typeof(RectTransform));
        labelObject.transform.SetParent(buttonObject.transform, false);
        var labelRect = labelObject.GetComponent<RectTransform>();
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = new Vector2(16f, 6f);
        labelRect.offsetMax = new Vector2(-16f, -6f);

        var labelText = labelObject.AddComponent<TextMeshProUGUI>();
        labelText.font = TMP_Settings.defaultFontAsset != null
            ? TMP_Settings.defaultFontAsset
            : (titleText != null ? titleText.font : null);
        labelText.text = label;
        labelText.fontSize = 20f;
        labelText.fontStyle = FontStyles.Bold;
        labelText.alignment = TextAlignmentOptions.Center;
        labelText.color = Color.white;
        labelText.raycastTarget = false;
        labelText.enableAutoSizing = true;
        labelText.fontSizeMin = 15f;
        labelText.fontSizeMax = 22f;

        ConfigureActionButton(button);
        return button;
    }

    private static void ConfigureActionButton(Button button)
    {
        if (button == null) return;

        var rect = button.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(280f, 52f);

        var layoutElement = button.GetComponent<LayoutElement>();
        if (layoutElement == null) layoutElement = button.gameObject.AddComponent<LayoutElement>();
        layoutElement.minHeight = 52f;
        layoutElement.preferredHeight = 52f;
        layoutElement.flexibleHeight = 0f;
        layoutElement.preferredWidth = 280f;
        layoutElement.flexibleWidth = 0f;

        var label = button.GetComponentInChildren<TMP_Text>(true);
        if (label == null) return;
        var labelRect = label.rectTransform;
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = new Vector2(16f, 6f);
        labelRect.offsetMax = new Vector2(-16f, -6f);
        labelRect.anchoredPosition = Vector2.zero;
        label.alignment = TextAlignmentOptions.Center;
        label.fontStyle = FontStyles.Bold;
        label.color = Color.white;
        label.enableAutoSizing = true;
        label.fontSizeMin = 15f;
        label.fontSizeMax = 22f;
        label.raycastTarget = false;
    }

    private void Update()
    {
        if (!Input.GetKeyDown(KeyCode.Escape)) return;
        if (resultsPanelRoot != null && resultsPanelRoot.activeSelf) return;

        var manager = ResolveManager();
        if (manager != null &&
            (manager.CurrentState == SimulationState.Completed || manager.CurrentState == SimulationState.Failed))
            return;

        SetPaused(!isPaused);
    }

    private void SetPaused(bool paused)
    {
        if (isPaused == paused) return;
        if (paused && resultsPanelRoot != null && resultsPanelRoot.activeSelf) return;

        isPaused = paused;
        Time.timeScale = paused ? 0f : 1f;

        if (pausePanelRoot != null)
        {
            pausePanelRoot.SetActive(paused);
            if (paused) pausePanelRoot.transform.SetAsLastSibling();
        }

        if (paused)
        {
            if (playerController != null) playerController.SetControlsEnabled(false);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        else
        {
            if (playerController != null) playerController.SetControlsEnabled(true);
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    private void ResumeFromPause()
    {
        SetPaused(false);
    }

    private void ResetPauseState()
    {
        isPaused = false;
        Time.timeScale = 1f;
        if (pausePanelRoot != null) pausePanelRoot.SetActive(false);
    }

    public void QuitSimulation()
    {
        Time.timeScale = 1f;
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void OnDestroy()
    {
        if (retryButton != null)
            retryButton.onClick.RemoveListener(RetrySimulation);
        if (quitButton != null)
            quitButton.onClick.RemoveListener(QuitSimulation);
        if (mainMenuButton != null)
            mainMenuButton.onClick.RemoveListener(ReturnToMainMenu);
        if (isPaused) Time.timeScale = 1f;
    }

    private void OnEnable()
    {
        ResolveSceneReferences();
        var manager = ResolveManager();
        if (manager != null)
        {
            manager.OnSimulationCompleted -= HandleSimulationCompleted;
            manager.OnSimulationCompleted += HandleSimulationCompleted;
            manager.OnSimulationFailed -= HandleSimulationFailed;
            manager.OnSimulationFailed += HandleSimulationFailed;
            manager.OnSimulationReset -= HandleSimulationReset;
            manager.OnSimulationReset += HandleSimulationReset;
            manager.OnStatsChanged -= HandleStatsChanged;
            manager.OnStatsChanged += HandleStatsChanged;
        }

        if (ResolvePlayerHealth() != null)
        {
            var health = ResolvePlayerHealth();
            health.OnDied -= HandlePlayerDied;
            health.OnDied += HandlePlayerDied;
        }
    }

    private void OnDisable()
    {
        if (simulationManager != null)
        {
            simulationManager.OnSimulationCompleted -= HandleSimulationCompleted;
            simulationManager.OnSimulationFailed -= HandleSimulationFailed;
            simulationManager.OnSimulationReset -= HandleSimulationReset;
            simulationManager.OnStatsChanged -= HandleStatsChanged;
        }

        var health = ResolvePlayerHealth();
        if (health != null)
            health.OnDied -= HandlePlayerDied;

        if (isPaused)
        {
            isPaused = false;
            Time.timeScale = 1f;
        }
    }

    public void RetrySimulation()
    {
        ResetPauseState();

        var health = ResolvePlayerHealth();
        if (health != null)
            health.ResetHealth();

        RepositionPlayerToStart();

        var manager = ResolveManager();
        if (manager != null)
            manager.ResetSimulation();

        if (resultsPanelRoot != null)
            resultsPanelRoot.SetActive(false);

        if (playerController != null)
            playerController.ResetControllerState();

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    public void ReturnToMainMenu()
    {
        if (!string.IsNullOrEmpty(mainMenuSceneName) && Application.CanStreamedLevelBeLoaded(mainMenuSceneName))
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            SceneManager.LoadScene(mainMenuSceneName);
        }
    }

    private void HandlePlayerDied()
    {
        var manager = ResolveManager();
        if (manager != null)
            manager.FailSimulation();
        else
            ShowResults(false);
    }

    private void HandleSimulationCompleted()
    {
        ShowResults(true);
    }

    private void HandleSimulationFailed()
    {
        ShowResults(false);
    }

    private void HandleSimulationReset()
    {
        ResetPauseState();
        if (resultsPanelRoot != null)
            resultsPanelRoot.SetActive(false);
    }

    private void HandleStatsChanged()
    {
        if (resultsPanelRoot == null || !resultsPanelRoot.activeSelf) return;

        var manager = ResolveManager();
        if (manager == null || manager.CurrentState == SimulationState.Ready) return;

        ShowResults(lastResultSuccess);
    }

    private void ShowResults(bool success)
    {
        lastResultSuccess = success;
        ResetPauseState();

        if (resultsPanelRoot != null)
        {
            resultsPanelRoot.SetActive(true);
            resultsPanelRoot.transform.SetAsLastSibling();
        }

        if (playerController != null)
            playerController.SetControlsEnabled(false);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (titleText != null)
            titleText.text = success ? "SIMULACIÓN COMPLETADA" : "SIMULACIÓN FALLIDA";

        if (statusBadgeText != null)
            statusBadgeText.text = success ? "RESULTADO · EVACUACIÓN COMPLETADA" : "RESULTADO · EVACUACIÓN NO COMPLETADA";

        if (descriptionText != null)
            descriptionText.text = success
                ? "La evacuación concluyó. Revisa el resultado de la operación."
                : "El jugador no logró completar la evacuación.";

        if (descriptionText != null)
            descriptionText.gameObject.SetActive(false);

        if (panelAccentImage != null)
            panelAccentImage.color = success ? successColor : failColor;

        var manager = ResolveManager();
        bool hasManager = manager != null;

        int totalEvac = hasManager ? manager.TotalEvacuees : 0;
        int pending = hasManager ? manager.PendingEvacueesCount : 0;
        bool hasNPCData = !hasManager && npcSpawner != null && npcSpawner.SpawnedNPCs != null && npcSpawner.SpawnedNPCs.Count > 0;

        if (hasManager)
        {
            int sec = Mathf.FloorToInt(manager.ElapsedTime);
            if (timeText != null)
                timeText.text = string.Format("Tiempo total: {0:00}:{1:00}", sec / 60, sec % 60);

            if (rescuedText != null)
                rescuedText.text = string.Format("Personas rescatadas: {0} / {1}",
                    manager.SavedPeopleCount, manager.TotalPeopleToSave);

            if (missionsText != null)
                missionsText.text = string.Format("Misiones completadas: {0} / {1}",
                    manager.CompletedMissionsCount, manager.TotalMissions);
        }
        else
        {
            if (timeText != null) timeText.text = "Tiempo total: --";
            if (rescuedText != null && hasNPCData)
            {
                int rescued = 0;
                var list = npcSpawner.SpawnedNPCs;
                for (int i = 0; i < list.Count; i++)
                    if (list[i] != null && list[i].CurrentState == NPCState.Rescued) rescued++;
                rescuedText.text = "Personas rescatadas: " + rescued;
            }
            else if (rescuedText != null) rescuedText.text = "Personas rescatadas: --";
            if (missionsText != null) missionsText.text = "Misiones completadas: --";
        }

        if (evacuatedText != null)
        {
            if (hasManager && totalEvac > 0)
            {
                evacuatedText.text = string.Format("Personas evacuadas: {0} / {1} ({2} por su cuenta + {3} rescatadas)",
                    manager.TotalEvacuatedIncludingRescued, totalEvac,
                    manager.EvacuatedPeopleCount, manager.SavedPeopleCount);
            }
            else if (hasManager)
            {
                evacuatedText.text = "Personas evacuadas: " + manager.TotalEvacuatedIncludingRescued;
            }
            else
            {
                evacuatedText.text = "Personas evacuadas: --";
            }
        }
        if (pendingText != null) pendingText.text = hasManager ? "Personas pendientes: " + pending : "Personas pendientes: --";
    }

    private void RepositionPlayerToStart()
    {
        if (playerController == null || playerStartPoint == null) return;

        var cc = playerController.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;
        playerController.transform.SetPositionAndRotation(playerStartPoint.position, playerStartPoint.rotation);
        if (cc != null) cc.enabled = true;
    }

    private SimulationManager ResolveManager()
    {
        if (simulationManager == null)
            simulationManager = SimulationManager.Instance;
        return simulationManager;
    }

    private void ResolveSceneReferences()
    {
        Transform panel = transform.Find("ResultsPanel");
        if (resultsPanelRoot == null && panel != null) resultsPanelRoot = panel.gameObject;
        if (panel != null)
        {
            titleText ??= FindPanelText(panel, "TitleText");
            statusBadgeText ??= FindPanelText(panel, "BadgeText");
            timeText ??= FindPanelText(panel, "ResTime");
            evacuatedText ??= FindPanelText(panel, "ResEvac");
            pendingText ??= FindPanelText(panel, "ResPend");
            rescuedText ??= FindPanelText(panel, "ResSaved");
            missionsText ??= FindPanelText(panel, "ResMiss");
            Transform accent = panel.Find("PanelAccent");
            if (panelAccentImage == null && accent != null) panelAccentImage = accent.GetComponent<Image>();
            Transform retry = panel.Find("RetryButton");
            if (retryButton == null && retry != null) retryButton = retry.GetComponent<Button>();
            Transform menu = panel.Find("MainMenuButton");
            if (mainMenuButton == null && menu != null) mainMenuButton = menu.GetComponent<Button>();
        }
        if (playerController == null) playerController = FindAnyObjectByType<FICCTFirstPersonController>();
        if (playerStartPoint == null)
        {
            GameObject start = GameObject.Find("PlayerStartPoint");
            if (start != null) playerStartPoint = start.transform;
        }
        if (npcSpawner == null) npcSpawner = FindAnyObjectByType<NPCSpawner>();
    }

    private static TMP_Text FindPanelText(Transform panel, string childName)
    {
        Transform found = panel.Find(childName);
        return found != null ? found.GetComponent<TMP_Text>() : null;
    }

    private PlayerHealth ResolvePlayerHealth()
    {
        if (playerHealth == null)
            playerHealth = PlayerHealth.Instance;
        return playerHealth;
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

    private void EnsureDescriptionText()
    {
        if (descriptionText != null || resultsPanelRoot == null) return;
        var textObject = new GameObject("Descripción del resultado", typeof(RectTransform));
        textObject.transform.SetParent(resultsPanelRoot.transform, false);
        textObject.SetActive(false);
        var rect = textObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 1f);
        rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(0f, -90f);
        rect.sizeDelta = new Vector2(560f, 44f);
        descriptionText = textObject.AddComponent<TextMeshProUGUI>();
        descriptionText.font = TMP_Settings.defaultFontAsset != null
            ? TMP_Settings.defaultFontAsset
            : (titleText != null ? titleText.font : null);
        descriptionText.fontSize = 17f;
        descriptionText.color = new Color(0.82f, 0.87f, 0.9f, 1f);
        descriptionText.alignment = TextAlignmentOptions.Center;
        descriptionText.textWrappingMode = TextWrappingModes.Normal;
        descriptionText.raycastTarget = false;
        textObject.SetActive(true);
    }
}