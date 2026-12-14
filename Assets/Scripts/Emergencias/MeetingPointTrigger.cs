using UnityEngine;

/// <summary>
/// Detector del Punto de Encuentro para completar la simulacion cuando el jugador
/// evacua durante el estado Emergency. Ignora NPCs y se reinicia con OnSimulationReset.
/// </summary>
public class MeetingPointTrigger : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private SimulationManager simulationManager;
    [SerializeField] private Collider triggerCollider;

    private bool hasCompleted;

    private void Awake()
    {
        if (triggerCollider == null)
            triggerCollider = GetComponent<Collider>();
        if (triggerCollider != null && !triggerCollider.isTrigger)
            triggerCollider.isTrigger = true;
    }

    private void OnEnable()
    {
        var manager = ResolveManager();
        if (manager != null)
        {
            manager.OnSimulationReset -= HandleSimulationReset;
            manager.OnSimulationReset += HandleSimulationReset;
        }
    }

    private void OnDisable()
    {
        if (simulationManager != null)
            simulationManager.OnSimulationReset -= HandleSimulationReset;
    }

    // Stay: el simulacro termina cuando el jugador esta aqui y ya llegaron los rescatados.
    private void OnTriggerStay(Collider other)
    {
        if (hasCompleted || other == null) return;

        var manager = ResolveManager();
        if (manager == null || manager.CurrentState != SimulationState.Emergency) return;

        // Solo el jugador completa la simulacion (ignora NPCs)
        var player = other.GetComponentInParent<FICCTFirstPersonController>();
        if (player == null) return;

        if (!manager.IsRescueMissionCompleted) return;

        hasCompleted = true;
        manager.CompleteSimulation();
    }

    private void HandleSimulationReset()
    {
        hasCompleted = false;
    }

    private SimulationManager ResolveManager()
    {
        if (simulationManager == null)
            simulationManager = SimulationManager.Instance;
        return simulationManager;
    }
}