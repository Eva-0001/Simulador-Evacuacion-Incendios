using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Administra la activacion y propagacion controlada de las FireZones durante la emergencia.
/// Evita ciclos, activaciones duplicadas y detiene todas las coroutines al finalizar o reiniciar.
/// </summary>
public class FirePropagationManager : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private SimulationManager simulationManager;
    [SerializeField] private FireZone[] fireZones;
    [SerializeField] private FireZone[] initialEmergencyFires;

    [Header("Control de propagacion")]
    [SerializeField] private float checkInterval = 0.5f;
    [SerializeField] private float secondsBetweenNewFires = 12f;

    private float newFireTimer;

    private readonly Dictionary<FireZone, float> burnTimers = new Dictionary<FireZone, float>();
    private Coroutine propagationRoutine;

    public bool IsPropagating => propagationRoutine != null;

    private void OnEnable()
    {
        var manager = ResolveManager();
        if (manager != null)
        {
            manager.OnEmergencyStarted -= StartPropagation;
            manager.OnEmergencyStarted += StartPropagation;
            manager.OnSimulationCompleted -= StopPropagation;
            manager.OnSimulationCompleted += StopPropagation;
            manager.OnSimulationFailed -= StopPropagation;
            manager.OnSimulationFailed += StopPropagation;
            manager.OnSimulationReset -= ResetAllFires;
            manager.OnSimulationReset += ResetAllFires;
        }
    }

    private void OnDisable()
    {
        if (simulationManager != null)
        {
            simulationManager.OnEmergencyStarted -= StartPropagation;
            simulationManager.OnSimulationCompleted -= StopPropagation;
            simulationManager.OnSimulationFailed -= StopPropagation;
            simulationManager.OnSimulationReset -= ResetAllFires;
        }
        StopPropagation();
    }

    public void StartPropagation()
    {
        StopPropagation();
        burnTimers.Clear();
        newFireTimer = 0f;

        if (initialEmergencyFires != null)
        {
            for (int i = 0; i < initialEmergencyFires.Length; i++)
                if (initialEmergencyFires[i] != null) initialEmergencyFires[i].Ignite();
        }

        propagationRoutine = StartCoroutine(PropagationLoop());
    }

    public void StopPropagation()
    {
        if (propagationRoutine != null)
        {
            StopCoroutine(propagationRoutine);
            propagationRoutine = null;
        }
    }

    public void ResetAllFires()
    {
        StopPropagation();
        burnTimers.Clear();

        if (fireZones != null)
        {
            for (int i = 0; i < fireZones.Length; i++)
                if (fireZones[i] != null) fireZones[i].ResetZone();
        }
        if (initialEmergencyFires != null)
        {
            for (int i = 0; i < initialEmergencyFires.Length; i++)
                if (initialEmergencyFires[i] != null) initialEmergencyFires[i].ResetZone();
        }
    }

    private IEnumerator PropagationLoop()
    {
        var wait = new WaitForSeconds(Mathf.Max(0.1f, checkInterval));
        while (true)
        {
            yield return wait;
            if (simulationManager != null && !simulationManager.IsEmergencyActive)
                continue;

            StepPropagation(checkInterval);

            newFireTimer += Mathf.Max(0.1f, checkInterval);
            if (newFireTimer >= secondsBetweenNewFires)
            {
                newFireTimer = 0f;
                IgniteNextZone();
            }
        }
    }

    // Enciende la siguiente zona apagada, sin importar la distancia.
    private void IgniteNextZone()
    {
        if (fireZones == null) return;

        for (int i = 0; i < fireZones.Length; i++)
        {
            FireZone zone = fireZones[i];
            if (zone == null || zone.IsActive || zone.IsExtinguished) continue;
            zone.Ignite();
            return;
        }
    }

    private void StepPropagation(float dt)
    {
        if (fireZones == null) return;

        for (int i = 0; i < fireZones.Length; i++)
        {
            FireZone zone = fireZones[i];
            if (zone == null || !zone.IsActive || zone.HasPropagated) continue;

            float elapsed = 0f;
            burnTimers.TryGetValue(zone, out elapsed);
            elapsed += dt;
            burnTimers[zone] = elapsed;

            if (elapsed >= zone.PropagationDelay)
            {
                zone.MarkPropagated();
                IgniteNearby(zone);
            }
        }
    }

    private static void IgniteNearby(FireZone source)
    {
        var nearby = source.NearbyZones;
        if (nearby == null) return;

        float maxDistSqr = source.PropagationRadius * source.PropagationRadius;
        for (int i = 0; i < nearby.Length; i++)
        {
            FireZone target = nearby[i];
            if (target == null || target == source || target.IsActive || target.IsExtinguished) continue;

            if (source.PropagationRadius <= 0f ||
                (target.transform.position - source.transform.position).sqrMagnitude <= maxDistSqr)
            {
                target.Ignite();
            }
        }
    }

    private SimulationManager ResolveManager()
    {
        if (simulationManager == null)
            simulationManager = SimulationManager.Instance;
        return simulationManager;
    }
}
