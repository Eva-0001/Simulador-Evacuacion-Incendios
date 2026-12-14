using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Controla el apagado de LucesNormales y el encendido de LucesEmergencia
/// cuando comienza la emergencia, restaurando el estado inicial al reiniciar.
/// </summary>
public class EmergencyLightingController : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private SimulationManager simulationManager;
    [SerializeField] private Transform normalLightsRoot;
    [SerializeField] private Transform emergencyLightsRoot;

    [Header("Luces adicionales opcionales")]
    [SerializeField] private Light[] extraNormalLights;
    [SerializeField] private Light[] extraEmergencyLights;

    // Ajustes de las luces durante la emergencia.
    private const float EmergencyIntensity = 4f;
    private const float EmergencyRange = 1.8f;
    private const float SunDimming = 0.35f;

    private Light sun;
    private float sunIntensity;

    private readonly List<Light> normalLights = new List<Light>();
    private readonly List<Light> emergencyLights = new List<Light>();
    private readonly List<bool> initialNormalStates = new List<bool>();
    private readonly List<bool> initialEmergencyStates = new List<bool>();

    private bool isInitialized;
    private bool isEmergencyLightingActive;

    private void Awake()
    {
        CacheLights();
    }

    private void OnEnable()
    {
        var manager = ResolveManager();
        if (manager != null)
        {
            manager.OnEmergencyStarted -= HandleEmergencyStarted;
            manager.OnEmergencyStarted += HandleEmergencyStarted;
            manager.OnSimulationReset -= HandleSimulationReset;
            manager.OnSimulationReset += HandleSimulationReset;
        }
    }

    private void OnDisable()
    {
        if (simulationManager != null)
        {
            simulationManager.OnEmergencyStarted -= HandleEmergencyStarted;
            simulationManager.OnSimulationReset -= HandleSimulationReset;
        }
    }

    public void SetEmergencyLighting(bool emergencyActive)
    {
        CacheLights();
        if (isEmergencyLightingActive == emergencyActive) return;

        isEmergencyLightingActive = emergencyActive;
        SetLightsEnabled(normalLights, !emergencyActive);
        SetLightsEnabled(emergencyLights, emergencyActive);
        if (sun != null) sun.intensity = emergencyActive ? sunIntensity * SunDimming : sunIntensity;
    }

    public void RestoreInitialLighting()
    {
        CacheLights();
        isEmergencyLightingActive = false;
        if (sun != null) sun.intensity = sunIntensity;

        for (int i = 0; i < normalLights.Count; i++)
            if (normalLights[i] != null) normalLights[i].enabled = initialNormalStates[i];

        for (int i = 0; i < emergencyLights.Count; i++)
            if (emergencyLights[i] != null) emergencyLights[i].enabled = initialEmergencyStates[i];
    }

    private void HandleEmergencyStarted()
    {
        SetEmergencyLighting(true);
    }

    private void HandleSimulationReset()
    {
        RestoreInitialLighting();
    }

    private void CacheLights()
    {
        if (isInitialized) return;
        isInitialized = true;

        CollectLights(normalLightsRoot, extraNormalLights, normalLights, initialNormalStates);
        CollectLights(emergencyLightsRoot, extraEmergencyLights, emergencyLights, initialEmergencyStates);

        foreach (var l in emergencyLights)
        {
            l.color = Color.red;
            l.intensity *= EmergencyIntensity;
            l.range *= EmergencyRange;
        }

        foreach (var l in FindObjectsByType<Light>())
        {
            if (l.type != LightType.Directional) continue;
            sun = l;
            sunIntensity = l.intensity;
            break;
        }
    }

    private static void CollectLights(Transform root, Light[] extras, List<Light> target, List<bool> initialStates)
    {
        var seen = new HashSet<Light>();
        if (root != null)
        {
            foreach (var l in root.GetComponentsInChildren<Light>(true))
            {
                if (l != null && seen.Add(l))
                {
                    target.Add(l);
                    initialStates.Add(l.enabled);
                }
            }
        }
        if (extras != null)
        {
            foreach (var l in extras)
            {
                if (l != null && seen.Add(l))
                {
                    target.Add(l);
                    initialStates.Add(l.enabled);
                }
            }
        }
    }

    private static void SetLightsEnabled(List<Light> lights, bool enabled)
    {
        for (int i = 0; i < lights.Count; i++)
            if (lights[i] != null) lights[i].enabled = enabled;
    }

    private SimulationManager ResolveManager()
    {
        if (simulationManager == null)
            simulationManager = SimulationManager.Instance;
        return simulationManager;
    }
}