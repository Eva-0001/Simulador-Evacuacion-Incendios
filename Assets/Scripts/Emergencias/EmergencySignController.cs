using System.Collections.Generic;
using UnityEngine;

public enum SignState
{
    Normal,
    Emergency,
    Blocked
}

/// <summary>
/// Controla el estado visual de las senales de salida (Normal, Emergency, Blocked)
/// mediante MaterialPropertyBlock, sin modificar materiales compartidos.
/// Compatible con SenalSalida.mat (URP Lit) y preparado para Shader Graph futuro.
/// </summary>
public class EmergencySignController : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private SimulationManager simulationManager;
    [SerializeField] private Renderer[] signRenderers;

    [Tooltip("Solo las senales cuyo nombre contenga este texto se ponen rojas al bloquearse la ruta.")]
    [SerializeField] private string blockedSignName = "SalidaEmergencia";

    [Header("Colores de estado")]
    [SerializeField] private Color normalColor = new Color(0.1f, 0.85f, 0.3f, 1f);
    [SerializeField] private Color emergencyColor = new Color(0.15f, 1.0f, 0.35f, 1f);
    [SerializeField] private Color blockedColor = new Color(0.95f, 0.12f, 0.12f, 1f);

    [Header("Parpadeo y emision")]
    [SerializeField] private float emissionIntensity = 1.5f;
    [SerializeField] private float blinkSpeed = 4.0f;
    [SerializeField] private float minBlinkFactor = 0.25f;

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    private MaterialPropertyBlock propBlock;
    private readonly List<Renderer> validRenderers = new List<Renderer>();
    private readonly HashSet<object> blockedSources = new HashSet<object>();

    private static readonly List<EmergencySignController> activeControllers = new List<EmergencySignController>();

    public SignState CurrentSignState { get; private set; } = SignState.Normal;

    public static IReadOnlyList<EmergencySignController> ActiveControllers => activeControllers;

    public static EmergencySignController GetSingleActiveController()
    {
        for (int i = activeControllers.Count - 1; i >= 0; i--)
        {
            if (activeControllers[i] == null)
                activeControllers.RemoveAt(i);
        }
        return activeControllers.Count == 1 ? activeControllers[0] : null;
    }

    private void Awake()
    {
        propBlock = new MaterialPropertyBlock();
        CacheRenderers();
        ApplyVisualState(normalColor, 1f);
    }

    private void OnEnable()
    {
        if (!activeControllers.Contains(this))
            activeControllers.Add(this);

        var manager = ResolveManager();
        if (manager != null)
        {
            manager.OnEmergencyStarted -= HandleEmergencyStarted;
            manager.OnEmergencyStarted += HandleEmergencyStarted;
            manager.OnSimulationReset -= HandleSimulationReset;
            manager.OnSimulationReset += HandleSimulationReset;
        }

        RefreshSignState();
    }

    private void OnDisable()
    {
        activeControllers.Remove(this);

        if (simulationManager != null)
        {
            simulationManager.OnEmergencyStarted -= HandleEmergencyStarted;
            simulationManager.OnSimulationReset -= HandleSimulationReset;
        }
    }

    private void Update()
    {
        if (CurrentSignState == SignState.Emergency)
        {
            float pulse = Mathf.Lerp(minBlinkFactor, 1f, 0.5f + 0.5f * Mathf.Sin(Time.time * blinkSpeed));
            ApplyVisualState(emergencyColor, pulse);
        }
        else if (CurrentSignState == SignState.Blocked)
        {
            float pulse = Mathf.Lerp(0.45f, 1f, 0.5f + 0.5f * Mathf.Sin(Time.time * blinkSpeed * 1.4f));
            ApplyVisualState(blockedColor, pulse);
        }
    }

    public void SetSignState(SignState state)
    {
        if (CurrentSignState == state) return;
        CurrentSignState = state;

        if (state == SignState.Normal)
            ApplyVisualState(normalColor, 1f);
        else if (state == SignState.Emergency)
            ApplyVisualState(emergencyColor, 1f);
        else
            ApplyVisualState(blockedColor, 1f);
    }

    /// <summary>
    /// Registra el bloqueo de una ruta. El estado Blocked solo se libera cuando
    /// todos los bloqueadores asociados han notificado su desbloqueo.
    /// </summary>
    public void SetBlockedBy(object source, bool blocked)
    {
        if (source == null) return;

        bool changed = blocked ? blockedSources.Add(source) : blockedSources.Remove(source);
        if (changed)
            RefreshSignState();
    }

    private void RefreshSignState()
    {
        if (blockedSources.Count > 0)
        {
            SetSignState(SignState.Blocked);
            return;
        }

        var manager = ResolveManager();
        SetSignState(manager != null && manager.IsEmergencyActive ? SignState.Emergency : SignState.Normal);
    }

    private void HandleEmergencyStarted()
    {
        RefreshSignState();
    }

    private void HandleSimulationReset()
    {
        blockedSources.Clear();
        SetSignState(SignState.Normal);
    }

    private void CacheRenderers()
    {
        validRenderers.Clear();
        if (signRenderers == null) return;
        for (int i = 0; i < signRenderers.Length; i++)
            if (signRenderers[i] != null) validRenderers.Add(signRenderers[i]);
    }

    private void ApplyVisualState(Color baseColor, float intensityMultiplier)
    {
        if (propBlock == null) propBlock = new MaterialPropertyBlock();
        Color emission = baseColor * (emissionIntensity * intensityMultiplier);

        for (int i = 0; i < validRenderers.Count; i++)
        {
            Renderer r = validRenderers[i];
            if (r == null) continue;
            Color color = baseColor;
            Color glow = emission;
            if (CurrentSignState == SignState.Blocked && !r.name.Contains(blockedSignName))
            {
                color = emergencyColor;
                glow = emergencyColor * emissionIntensity;
            }
            r.GetPropertyBlock(propBlock);
            propBlock.SetColor(BaseColorId, color);
            propBlock.SetColor(EmissionColorId, glow);
            r.SetPropertyBlock(propBlock);
        }
    }

    private SimulationManager ResolveManager()
    {
        if (simulationManager == null)
            simulationManager = SimulationManager.Instance;
        return simulationManager;
    }
}
