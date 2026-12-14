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
    [SerializeField] private string mainMenuSceneName = "";

    private bool lastResultSuccess;

    private void Awake()
    {
        ResolveSceneReferences();
        EnsureDescriptionText();
        ConfigureReadableResultsLayout();
        if (resultsPanelRoot != null)
            resultsPanelRoot.SetActive(false);

        if (retryButton != null)
            retryButton.onClick.AddListener(RetrySimulation);

        if (mainMenuButton != null)
        {
            mainMenuButton.onClick.AddListener(ReturnToMainMenu);
            bool hasScene = !string.IsNullOrEmpty(mainMenuSceneName) && Application.CanStreamedLevelBeLoaded(mainMenuSceneName);
            mainMenuButton.gameObject.SetActive(hasScene);
        }
    }

    private void ConfigureReadableResultsLayout()
    {
        if (resultsPanelRoot != null)
        {
            var panelRect = resultsPanelRoot.GetComponent<RectTransform>();
            if (panelRect != null) panelRect.localScale = Vector3.one * 1.25f;
        }

        if (resultsPanelRoot == null) return;
        var texts = resultsPanelRoot.GetComponentsInChildren<TMP_Text>(true);
        for (int i = 0; i < texts.Length; i++)
        {
            TMP_Text text = texts[i];
            if (text == null) continue;
            text.enableAutoSizing = true;
            text.fontSizeMin = 16f;
            text.fontSizeMax = 22f;
            text.fontStyle = FontStyles.Normal;
            text.raycastTarget = false;
        }

        if (titleText != null)
        {
            titleText.fontSize = 32f;
            titleText.fontSizeMin = 25f;
            titleText.fontSizeMax = 34f;
            titleText.fontStyle = FontStyles.Bold;
        }
        if (statusBadgeText != null)
        {
            statusBadgeText.fontSize = 16f;
            statusBadgeText.fontStyle = FontStyles.Bold;
        }
        if (descriptionText != null) descriptionText.fontSize = 20f;
    }

    private void OnDestroy()
    {
        if (retryButton != null)
            retryButton.onClick.RemoveListener(RetrySimulation);
        if (mainMenuButton != null)
            mainMenuButton.onClick.RemoveListener(ReturnToMainMenu);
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
    }

    public void RetrySimulation()
    {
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
        else
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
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

        if (resultsPanelRoot != null)
        {
            resultsPanelRoot.SetActive(true);
            resultsPanelRoot.transform.SetAsLastSibling();
        }

        if (playerController != null)
            playerController.SetControlsEnabled(false);
        else
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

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