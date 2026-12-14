using System;
using System.Collections.Generic;
using UnityEngine;

public enum SimulationState
{
    Ready,
    Emergency,
    Completed,
    Failed
}

/// <summary>
/// Administrador central de la simulacion de evacuacion ante incendios FICCT.
/// Controla estado, cronometro de emergencia, contadores y eventos globales.
/// </summary>
public class SimulationManager : MonoBehaviour
{
    private const int SimulationFrameRateLimit = 60;

    public static SimulationManager Instance { get; private set; }

    [Header("Configuracion de misiones y rescate")]
    [SerializeField] private int totalEvacuees = 24;
    [SerializeField] private int totalPeopleToSave = 3;
    [SerializeField] private int totalMissions = 2;
    [SerializeField] private bool autoCompleteRescueMission = true;

    public SimulationState CurrentState { get; private set; } = SimulationState.Ready;
    public bool IsEmergencyActive => CurrentState == SimulationState.Emergency;
    public float ElapsedTime { get; private set; }
    public int EvacuatedPeopleCount { get; private set; }
    public int TotalEvacuees => totalEvacuees;
    public int PendingEvacueesCount => Mathf.Max(0, totalEvacuees - EvacuatedPeopleCount - SavedPeopleCount);
    public int TotalEvacuatedIncludingRescued =>
        Mathf.Clamp(EvacuatedPeopleCount + SavedPeopleCount, 0, Mathf.Max(0, totalEvacuees));
    public int SavedPeopleCount { get; private set; }
    public int TotalPeopleToSave => totalPeopleToSave;
    public int CompletedMissionsCount { get; private set; }
    public int TotalMissions => totalMissions;

    public int FollowingPeopleCount
    {
        get
        {
            followingTrappedRescues.RemoveWhere(npc => npc == null);
            return followingTrappedRescues.Count;
        }
    }

    private bool rescueMissionRegistered;
    private bool alarmMissionRegistered;
    private readonly HashSet<EvacuationNPC> registeredTrappedRescues = new HashSet<EvacuationNPC>();
    private readonly HashSet<EvacuationNPC> followingTrappedRescues = new HashSet<EvacuationNPC>();

    public bool IsRescueMissionCompleted => totalPeopleToSave > 0 && SavedPeopleCount >= totalPeopleToSave;

    public event Action<SimulationState> OnStateChanged;
    public event Action OnEmergencyStarted;
    public event Action OnSimulationCompleted;
    public event Action OnSimulationFailed;
    public event Action OnSimulationReset;
    public event Action OnStatsChanged;
    public event Action<EvacuationNPC> OnRescueStarted;
    public event Action<EvacuationNPC> OnRescueCompleted;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning("[FICCT] Ya existe un SimulationManager activo. Se conserva el primero.", this);
            return;
        }
        Instance = this;
        autoCompleteRescueMission = true;
        // Limita el trabajo de CPU/GPU cuando la escena puede renderizar más
        // rápido que la frecuencia objetivo de 60 FPS.
        Application.targetFrameRate = SimulationFrameRateLimit;
        SanitizeTotals();
        ResetData();
    }

    private void OnValidate()
    {
        autoCompleteRescueMission = true;
        SanitizeTotals();
        EvacuatedPeopleCount = Mathf.Clamp(EvacuatedPeopleCount, 0, totalEvacuees);
        SavedPeopleCount = Mathf.Clamp(SavedPeopleCount, 0, totalPeopleToSave);
        CompletedMissionsCount = Mathf.Clamp(CompletedMissionsCount, 0, totalMissions);
    }

    private void SanitizeTotals()
    {
        totalEvacuees = Mathf.Max(0, totalEvacuees);
        totalPeopleToSave = Mathf.Max(0, totalPeopleToSave);
        totalMissions = Mathf.Max(0, totalMissions);
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void Update()
    {
        if (CurrentState == SimulationState.Emergency)
            ElapsedTime += Time.deltaTime;
    }

    public void StartEmergency()
    {
        if (CurrentState != SimulationState.Ready) return;

        SetState(SimulationState.Emergency);
        OnEmergencyStarted?.Invoke();
    }

    public void CompleteSimulation()
    {
        if (CurrentState == SimulationState.Completed || CurrentState == SimulationState.Failed) return;

        SetState(SimulationState.Completed);
        OnSimulationCompleted?.Invoke();
    }

    public void FailSimulation()
    {
        if (CurrentState == SimulationState.Completed || CurrentState == SimulationState.Failed) return;

        SetState(SimulationState.Failed);
        OnSimulationFailed?.Invoke();
    }

    public void RegisterEvacuatedPerson(int amount = 1)
    {
        if (amount <= 0 || totalEvacuees <= 0 || EvacuatedPeopleCount >= totalEvacuees) return;

        int missing = totalEvacuees - EvacuatedPeopleCount;
        int applied = Mathf.Min(amount, missing);
        if (applied <= 0) return;

        EvacuatedPeopleCount += applied;
        OnStatsChanged?.Invoke();
    }

    public bool RegisterRescueStarted(EvacuationNPC npc)
    {
        if (npc == null || npc.Role != NPCRole.Trapped ||
            npc.CurrentState != NPCState.Following ||
            registeredTrappedRescues.Contains(npc) ||
            !followingTrappedRescues.Add(npc))
            return false;

        OnRescueStarted?.Invoke(npc);
        OnStatsChanged?.Invoke();
        return true;
    }

    public bool RegisterSavedPerson(EvacuationNPC rescuedNPC)
    {
        if (rescuedNPC == null || rescuedNPC.Role != NPCRole.Trapped ||
            rescuedNPC.CurrentState != NPCState.Rescued || totalPeopleToSave <= 0 ||
            SavedPeopleCount >= totalPeopleToSave || !registeredTrappedRescues.Add(rescuedNPC))
            return false;

        SavedPeopleCount++;
        followingTrappedRescues.Remove(rescuedNPC);

        if (autoCompleteRescueMission && !rescueMissionRegistered &&
            SavedPeopleCount >= totalPeopleToSave)
        {
            rescueMissionRegistered = true;
            TryAddMissions(1);
        }

        OnRescueCompleted?.Invoke(rescuedNPC);
        OnStatsChanged?.Invoke();
        return true;
    }

    public void RegisterAlarmMissionCompleted()
    {
        if (alarmMissionRegistered || totalMissions <= 0 || CompletedMissionsCount >= totalMissions) return;

        if (!TryAddMissions(1)) return;

        alarmMissionRegistered = true;
        OnStatsChanged?.Invoke();
    }

    private bool TryAddMissions(int amount)
    {
        if (amount <= 0 || totalMissions <= 0 || CompletedMissionsCount >= totalMissions)
            return false;

        int missing = totalMissions - CompletedMissionsCount;
        int applied = Mathf.Min(amount, missing);
        if (applied <= 0) return false;

        CompletedMissionsCount += applied;
        return true;
    }

    public void ResetSimulation()
    {
        ResetData();
        SetState(SimulationState.Ready);
        OnStatsChanged?.Invoke();
        OnSimulationReset?.Invoke();
    }

    private void ResetData()
    {
        ElapsedTime = 0f;
        EvacuatedPeopleCount = 0;
        SavedPeopleCount = 0;
        CompletedMissionsCount = 0;
        rescueMissionRegistered = false;
        alarmMissionRegistered = false;
        registeredTrappedRescues.Clear();
        followingTrappedRescues.Clear();
    }

    private void SetState(SimulationState newState)
    {
        if (CurrentState == newState) return;
        CurrentState = newState;
        OnStateChanged?.Invoke(CurrentState);
    }
}
