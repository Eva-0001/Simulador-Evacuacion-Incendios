using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Bloqueo dinamico de ruta mediante NavMeshObstacle con Carving.
/// Se activa durante la emergencia tras un retardo configurable, obligando a los NPCs
/// a recalcular hacia rutas alternativas, y se restaura al reiniciar.
/// </summary>
[RequireComponent(typeof(NavMeshObstacle))]
public class DynamicRouteBlocker : MonoBehaviour
{
    public static event Action OnRouteChanged;
    public static event Action<DynamicRouteBlocker, bool> OnRouteBlockStateChanged;

    [Header("Referencias")]
    [SerializeField] private SimulationManager simulationManager;
    [SerializeField] private GameObject visualObstacle;
    [Tooltip("Senales que deben reflejar el bloqueo de esta ruta. Si se deja vacio se intenta resolver una unica EmergencySignController activa.")]
    [SerializeField] private EmergencySignController[] associatedSigns;

    [Header("Configuracion de bloqueo")]
    [SerializeField] private float activationDelay = 5.0f;
    [SerializeField] private Vector3 obstacleSize = new Vector3(3.0f, 2.5f, 1.0f);

    private NavMeshObstacle obstacle;
    private Coroutine activationRoutine;
    private readonly List<EmergencySignController> resolvedSigns = new List<EmergencySignController>();
    private bool signsResolved;
    private bool warnedMissingSigns;

    private static readonly List<DynamicRouteBlocker> activeBlockers = new List<DynamicRouteBlocker>();

    public bool IsBlocked { get; private set; }

    public static int RegisteredBlockersCount
    {
        get
        {
            CleanupRegistry();
            return activeBlockers.Count;
        }
    }

    public static int BlockedRoutesCount
    {
        get
        {
            CleanupRegistry();
            int count = 0;
            for (int i = 0; i < activeBlockers.Count; i++)
                if (activeBlockers[i].IsBlocked)
                    count++;
            return count;
        }
    }

    public static bool HasRegisteredBlockers => RegisteredBlockersCount > 0;

    private static void CleanupRegistry()
    {
        for (int i = activeBlockers.Count - 1; i >= 0; i--)
            if (activeBlockers[i] == null)
                activeBlockers.RemoveAt(i);
    }

    private void Awake()
    {
        obstacle = GetComponent<NavMeshObstacle>();
        obstacle.shape = NavMeshObstacleShape.Box;
        obstacle.size = obstacleSize;

        // Los escombros toman el mismo ancho que el bloqueo.
        if (visualObstacle != null)
        {
            Vector3 scale = visualObstacle.transform.localScale;
            scale.x = obstacleSize.x;
            visualObstacle.transform.localScale = scale;
        }

        obstacle.carving = true;
        obstacle.carveOnlyStationary = true;
        IsBlocked = false;
        ApplyObstacleState(false);
    }

    private void OnEnable()
    {
        if (!activeBlockers.Contains(this))
            activeBlockers.Add(this);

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
        activeBlockers.Remove(this);

        if (simulationManager != null)
        {
            simulationManager.OnEmergencyStarted -= HandleEmergencyStarted;
            simulationManager.OnSimulationReset -= HandleSimulationReset;
        }

        StopPendingRoutine();

        if (IsBlocked)
        {
            IsBlocked = false;
            ApplyObstacleState(false);
            NotifySigns(false);
        }
    }

    public void ActivateBlockNow()
    {
        StopPendingRoutine();
        SetBlocked(true);
    }

    public void ClearBlock()
    {
        StopPendingRoutine();
        SetBlocked(false);
    }

    private void HandleEmergencyStarted()
    {
        StopPendingRoutine();
        if (activationDelay <= 0f)
            ActivateBlockNow();
        else
            activationRoutine = StartCoroutine(ActivateAfterDelay());
    }

    private void HandleSimulationReset()
    {
        ClearBlock();
    }

    private IEnumerator ActivateAfterDelay()
    {
        yield return new WaitForSeconds(activationDelay);
        activationRoutine = null;
        if (simulationManager != null && simulationManager.IsEmergencyActive)
            ActivateBlockNow();
    }

    private void StopPendingRoutine()
    {
        if (activationRoutine != null)
        {
            StopCoroutine(activationRoutine);
            activationRoutine = null;
        }
    }

    private void SetBlocked(bool blocked)
    {
        if (IsBlocked == blocked)
        {
            ApplyObstacleState(blocked);
            if (!blocked)
                NotifySigns(false);
            return;
        }

        IsBlocked = blocked;
        ApplyObstacleState(blocked);
        NotifySigns(blocked);

        OnRouteChanged?.Invoke();
        OnRouteBlockStateChanged?.Invoke(this, blocked);
    }

    private void ApplyObstacleState(bool blocked)
    {
        if (obstacle != null) obstacle.enabled = blocked;
        if (visualObstacle != null) visualObstacle.SetActive(blocked);
    }

    private void NotifySigns(bool blocked)
    {
        EnsureSignsResolved();

        for (int i = 0; i < resolvedSigns.Count; i++)
        {
            EmergencySignController sign = resolvedSigns[i];
            if (sign != null)
                sign.SetBlockedBy(this, blocked);
        }
    }

    private void EnsureSignsResolved()
    {
        if (signsResolved) return;

        resolvedSigns.Clear();

        if (associatedSigns != null)
        {
            for (int i = 0; i < associatedSigns.Length; i++)
                if (associatedSigns[i] != null && !resolvedSigns.Contains(associatedSigns[i]))
                    resolvedSigns.Add(associatedSigns[i]);
        }

        if (resolvedSigns.Count == 0)
        {
            var parentSign = GetComponentInParent<EmergencySignController>();
            if (parentSign != null)
                resolvedSigns.Add(parentSign);
        }

        if (resolvedSigns.Count == 0)
        {
            var childSigns = GetComponentsInChildren<EmergencySignController>(true);
            for (int i = 0; i < childSigns.Length; i++)
                if (childSigns[i] != null && !resolvedSigns.Contains(childSigns[i]))
                    resolvedSigns.Add(childSigns[i]);
        }

        if (resolvedSigns.Count == 0)
        {
            var singleSign = EmergencySignController.GetSingleActiveController();
            if (singleSign != null)
                resolvedSigns.Add(singleSign);
        }

        if (resolvedSigns.Count > 0)
        {
            signsResolved = true;
            return;
        }

        if (!warnedMissingSigns && IsBlocked)
        {
            warnedMissingSigns = true;
            Debug.LogWarning("[FICCT] DynamicRouteBlocker sin EmergencySignController asociada. " +
                             "Asigne 'associatedSigns' en el inspector para sincronizar la senalizacion.", this);
        }
    }

    private SimulationManager ResolveManager()
    {
        if (simulationManager == null)
            simulationManager = SimulationManager.Instance;
        return simulationManager;
    }
}