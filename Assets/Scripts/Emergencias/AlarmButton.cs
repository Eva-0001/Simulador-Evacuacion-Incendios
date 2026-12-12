using System;
using UnityEngine;

/// <summary>
/// Pulsador de alarma interactivo (tecla E) que inicia el estado de emergencia
/// en SimulationManager una sola vez hasta que se reinicie la simulacion.
/// </summary>
public class AlarmButton : MonoBehaviour, IInteractable
{
    [Header("Referencias")]
    [SerializeField] private SimulationManager simulationManager;

    [Header("Interaccion")]
    [SerializeField] private string promptMessage = "Presiona E para activar la alarma";
    [SerializeField] private string activatedMessage = "Alarma activada";
    [SerializeField] private bool countsAsMission = true;

    private bool isActivated;
    private bool hasRegisteredMission;

    public bool IsActivated => isActivated;
    public string InteractionPrompt => isActivated ? activatedMessage : promptMessage;
    public bool CanInteract => !isActivated && ResolveManager() != null && ResolveManager().CurrentState == SimulationState.Ready;

    public event Action OnAlarmActivated;

    private void Awake()
    {
        ResolveManager();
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

    public void Interact(GameObject interactor)
    {
        if (!CanInteract) return;

        isActivated = true;
        simulationManager.StartEmergency();
        if (countsAsMission && !hasRegisteredMission)
        {
            hasRegisteredMission = true;
            simulationManager.RegisterAlarmMissionCompleted();
        }
        OnAlarmActivated?.Invoke();
    }

    private void HandleSimulationReset()
    {
        isActivated = false;
        hasRegisteredMission = false;
    }

    private SimulationManager ResolveManager()
    {
        if (simulationManager == null)
            simulationManager = SimulationManager.Instance;
        return simulationManager;
    }
}
