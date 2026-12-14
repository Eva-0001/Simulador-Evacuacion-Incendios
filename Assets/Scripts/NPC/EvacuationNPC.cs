using System;
using UnityEngine;
using UnityEngine.AI;

public enum NPCState
{
    Routine,
    Evacuating,
    Disoriented,
    Trapped,
    Following,
    Rescued
}

public enum NPCRole
{
    Normal,
    Trapped,
    Disoriented
}

/// <summary>
/// Controla el ciclo completo de cada NPC en el simulacro FICCT:
/// patrullaje previo, evacuacion distribuida entre salidas, rescate con tecla E (Trapped),
/// orientacion manual (Disoriented), recalculo ante bloqueos y registro en SimulationManager.
/// </summary>
[RequireComponent(typeof(NavMeshAgent))]
public class EvacuationNPC : MonoBehaviour, IInteractable
{
    [Header("Rol y referencias")]
    [SerializeField] private NPCRole role = NPCRole.Normal;
    [SerializeField] private SimulationManager simulationManager;
    [SerializeField] private Transform[] exitPoints;
    [SerializeField] private Transform meetingPoint;

    [Header("Velocidades")]
    [SerializeField] private float routineSpeed = 1.6f;
    [SerializeField] private float evacuateSpeed = 3.2f;
    [SerializeField] private float followSpeed = 3.6f;

    [Header("Parametros de navegacion")]
    [SerializeField] private float followDistance = 1.6f;
    [SerializeField] private float meetingArrivalRadius = 3.2f;
    [SerializeField] private float meetingScatterRadius = 3.5f;
    [SerializeField] private float routeCheckInterval = 1.0f;

    [Header("Mensajes de interaccion")]
    [SerializeField] private string trappedPrompt = "Presiona E para rescatar y guiar a la salida";
    [SerializeField] private string disorientedPrompt = "Presiona E para orientar hacia la salida";

    private NavMeshAgent agent;
    private NPCWaypointPatrol patrol;
    private Animator npcAnimator;
    private NPCHumanoidAppearance appearance;
    private Vector3 spawnPosition;
    private Quaternion spawnRotation;
    private Transform followTarget;
    private Transform chosenExit;
    private Vector3 finalMeetingTarget;
    private bool goingToExitFirst;
    private bool hasRegisteredRescue;
    private float nextUpdateTimer;
    private int preferredExitIndex;
    private bool routeRecalcQueued;
    private float routeRecalcDelay;

    public static event Action<EvacuationNPC> OnDisorientedNeedsHelp;

    public NPCState CurrentState { get; private set; } = NPCState.Routine;
    public NPCRole Role => role;

    public string InteractionPrompt
    {
        get
        {
            if (!CanInteract) return string.Empty;
            if (CurrentState == NPCState.Trapped) return trappedPrompt;
            if (CurrentState == NPCState.Disoriented) return disorientedPrompt;
            return string.Empty;
        }
    }

    public bool CanInteract
    {
        get
        {
            var manager = ResolveManager();
            if (manager == null || !manager.IsEmergencyActive) return false;
            return CurrentState == NPCState.Trapped || CurrentState == NPCState.Disoriented;
        }
    }

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        patrol = GetComponent<NPCWaypointPatrol>();
        npcAnimator = GetComponentInChildren<Animator>();
        if (npcAnimator != null) npcAnimator.applyRootMotion = false;
        appearance = GetComponent<NPCHumanoidAppearance>();
        spawnPosition = transform.position;
        spawnRotation = transform.rotation;
        ResolveManager();
        ApplyInitialState();
    }

    private void OnEnable()
    {
        var manager = ResolveManager();
        if (manager != null)
        {
            manager.OnEmergencyStarted -= HandleEmergencyStarted;
            manager.OnEmergencyStarted += HandleEmergencyStarted;
            manager.OnSimulationReset -= ResetNPC;
            manager.OnSimulationReset += ResetNPC;
        }
        DynamicRouteBlocker.OnRouteChanged -= HandleRouteChanged;
        DynamicRouteBlocker.OnRouteChanged += HandleRouteChanged;
    }

    private void OnDisable()
    {
        if (simulationManager != null)
        {
            simulationManager.OnEmergencyStarted -= HandleEmergencyStarted;
            simulationManager.OnSimulationReset -= ResetNPC;
        }
        DynamicRouteBlocker.OnRouteChanged -= HandleRouteChanged;
    }

    public void Configure(
        NPCRole assignedRole,
        SimulationManager manager,
        Transform[] exits,
        Transform meeting,
        float baseRoutineSpeed,
        float baseEvacuateSpeed,
        int exitHintIndex)
    {
        role = assignedRole;
        simulationManager = manager;
        exitPoints = exits;
        meetingPoint = meeting;
        routineSpeed = baseRoutineSpeed;
        evacuateSpeed = baseEvacuateSpeed;
        followSpeed = Mathf.Max(baseEvacuateSpeed, 3.5f);
        preferredExitIndex = exitHintIndex;
        spawnPosition = transform.position;
        spawnRotation = transform.rotation;

        if (agent == null) agent = GetComponent<NavMeshAgent>();
        if (patrol == null) patrol = GetComponent<NPCWaypointPatrol>();
        if (npcAnimator == null)
        {
            npcAnimator = GetComponentInChildren<Animator>();
            if (npcAnimator != null) npcAnimator.applyRootMotion = false;
        }
        if (appearance == null) appearance = GetComponent<NPCHumanoidAppearance>();
        if (appearance != null) appearance.ApplyVariation(exitHintIndex, role);
        ApplyInitialState();
    }

    public void Interact(GameObject interactor)
    {
        if (!CanInteract || interactor == null) return;

        // Atrapados y desorientados siguen al jugador.
        if (CurrentState == NPCState.Trapped || CurrentState == NPCState.Disoriented)
        {
            followTarget = interactor.transform;
            CurrentState = NPCState.Following;
            if (patrol != null) patrol.SetPatrolActive(false);
            if (agent != null && agent.isOnNavMesh)
            {
                agent.speed = followSpeed;
                agent.isStopped = false;
            }
            nextUpdateTimer = 0f;

            if (role == NPCRole.Trapped)
            {
                var manager = ResolveManager();
                if (manager != null)
                    manager.RegisterRescueStarted(this);
            }
        }
    }

    private void Update()
    {
        if (agent == null || !agent.isOnNavMesh) return;

        if (CurrentState == NPCState.Evacuating)
        {
            UpdateEvacuation();
        }
        else if (CurrentState == NPCState.Following)
        {
            UpdateFollowing();
        }

        UpdateAnimator();
    }

    private void UpdateAnimator()
    {
        if (npcAnimator == null || !npcAnimator.isActiveAndEnabled || npcAnimator.runtimeAnimatorController == null)
            return;

        float spd = (agent != null && agent.isOnNavMesh) ? agent.velocity.magnitude : 0f;
        npcAnimator.SetFloat("Speed", spd);
        npcAnimator.SetBool("IsTrapped", CurrentState == NPCState.Trapped);
        npcAnimator.SetBool("IsDisoriented", CurrentState == NPCState.Disoriented);
    }

    private void HandleEmergencyStarted()
    {
        if (CurrentState == NPCState.Rescued) return;

        if (role == NPCRole.Normal)
        {
            StartEvacuation();
        }
        else if (role == NPCRole.Disoriented)
        {
            CurrentState = NPCState.Disoriented;
            if (patrol != null) patrol.SetPatrolActive(false);
            StopAgent();
            OnDisorientedNeedsHelp?.Invoke(this);
        }
        else if (role == NPCRole.Trapped)
        {
            CurrentState = NPCState.Trapped;
            if (patrol != null) patrol.SetPatrolActive(false);
            StopAgent();
        }
    }

    private void HandleRouteChanged()
    {
        if (CurrentState != NPCState.Evacuating) return;

        // El carving del NavMeshObstacle se actualiza al final del frame:
        // recalcular de inmediato puede seguir viendo la ruta antigua.
        routeRecalcQueued = true;
        routeRecalcDelay = 0.2f;
    }

    private void StartEvacuation()
    {
        CurrentState = NPCState.Evacuating;
        if (patrol != null) patrol.SetPatrolActive(false);
        agent.speed = evacuateSpeed;
        agent.isStopped = false;

        ComputeScatteredMeetingTarget();
        SelectBestEvacuationRoute();
    }

    private void UpdateEvacuation()
    {
        if (routeRecalcQueued)
        {
            routeRecalcDelay -= Time.deltaTime;
            if (routeRecalcDelay <= 0f)
            {
                routeRecalcQueued = false;
                nextUpdateTimer = routeCheckInterval;
                SelectBestEvacuationRoute();
            }
        }

        nextUpdateTimer -= Time.deltaTime;
        if (nextUpdateTimer <= 0f)
        {
            nextUpdateTimer = routeCheckInterval;
            if (agent.pathStatus != NavMeshPathStatus.PathComplete && !agent.pathPending)
                SelectBestEvacuationRoute();
        }

        if (agent.pathPending) return;

        if (goingToExitFirst && chosenExit != null)
        {
            if (agent.remainingDistance <= Mathf.Max(agent.stoppingDistance, 1.5f))
            {
                goingToExitFirst = false;
                agent.SetDestination(finalMeetingTarget);
            }
        }
        else if (meetingPoint != null)
        {
            float distToMeeting = Vector3.Distance(transform.position, meetingPoint.position);
            bool arrivedByPath = agent.hasPath &&
                                 agent.pathStatus == NavMeshPathStatus.PathComplete &&
                                 agent.remainingDistance <= Mathf.Max(agent.stoppingDistance, 1.0f);
            if (distToMeeting <= meetingArrivalRadius || arrivedByPath)
                RegisterRescued();
        }
    }

    private void UpdateFollowing()
    {
        if (meetingPoint != null)
        {
            float distToMeeting = Vector3.Distance(transform.position, meetingPoint.position);
            // Margen extra: quien sigue al jugador va un poco por detras.
            if (distToMeeting <= meetingArrivalRadius + 2.5f)
            {
                RegisterRescued();
                return;
            }
        }

        if (followTarget == null) return;

        nextUpdateTimer -= Time.deltaTime;
        if (nextUpdateTimer > 0f) return;
        nextUpdateTimer = 0.25f;

        float dist = Vector3.Distance(transform.position, followTarget.position);
        if (dist > followDistance)
        {
            NavMeshHit hit;
            if (NavMesh.SamplePosition(followTarget.position, out hit, 2.0f, NavMesh.AllAreas))
            {
                agent.isStopped = false;
                agent.SetDestination(hit.position);
            }
        }
        else
        {
            agent.isStopped = true;
        }
    }

    private void SelectBestEvacuationRoute()
    {
        if (agent == null || !agent.isOnNavMesh) return;

        chosenExit = null;
        goingToExitFirst = false;

        if (exitPoints != null && exitPoints.Length > 0)
        {
            int count = exitPoints.Length;
            for (int offset = 0; offset < count; offset++)
            {
                int idx = (preferredExitIndex + offset) % count;
                Transform candidate = exitPoints[idx];
                if (candidate == null) continue;

                NavMeshHit hit;
                if (!NavMesh.SamplePosition(candidate.position, out hit, 3.0f, NavMesh.AllAreas)) continue;

                var testPath = new NavMeshPath();
                if (agent.CalculatePath(hit.position, testPath) && testPath.status == NavMeshPathStatus.PathComplete)
                {
                    chosenExit = candidate;
                    goingToExitFirst = true;
                    agent.SetDestination(hit.position);
                    return;
                }
            }
        }

        if (meetingPoint != null)
            agent.SetDestination(finalMeetingTarget);
    }

    private void ComputeScatteredMeetingTarget()
    {
        if (meetingPoint == null) return;
        Vector2 rnd = UnityEngine.Random.insideUnitCircle * meetingScatterRadius;
        Vector3 candidate = meetingPoint.position + new Vector3(rnd.x, 0f, rnd.y);
        NavMeshHit hit;
        if (NavMesh.SamplePosition(candidate, out hit, 3.0f, NavMesh.AllAreas))
            finalMeetingTarget = hit.position;
        else if (NavMesh.SamplePosition(meetingPoint.position, out hit, 3.0f, NavMesh.AllAreas))
            finalMeetingTarget = hit.position;
        else
            finalMeetingTarget = meetingPoint.position;
    }

    public void RegisterRescued()
    {
        if (hasRegisteredRescue) return;
        if (CurrentState != NPCState.Evacuating && CurrentState != NPCState.Following) return;

        hasRegisteredRescue = true;
        CurrentState = NPCState.Rescued;
        followTarget = null;
        if (patrol != null) patrol.SetPatrolActive(false);
        StopAgent();

        var manager = ResolveManager();
        if (manager != null)
        {
            if (role == NPCRole.Trapped)
                manager.RegisterSavedPerson(this);
            else
                manager.RegisterEvacuatedPerson(1);
        }
    }

    public void ResetNPC()
    {
        hasRegisteredRescue = false;
        followTarget = null;
        chosenExit = null;
        goingToExitFirst = false;
        nextUpdateTimer = 0f;
        routeRecalcQueued = false;
        routeRecalcDelay = 0f;

        if (agent != null)
        {
            if (agent.isOnNavMesh)
            {
                agent.ResetPath();
                agent.Warp(spawnPosition);
            }
            else
            {
                transform.position = spawnPosition;
            }
        }
        else
        {
            transform.position = spawnPosition;
        }
        transform.rotation = spawnRotation;

        ApplyInitialState();
    }

    private void ApplyInitialState()
    {
        // Antes de la alarma ningun NPC puede ser rescatado: los atrapados esperan
        // en su posicion, pero su estado visible sigue siendo Routine hasta la emergencia.
        if (role == NPCRole.Trapped)
        {
            CurrentState = NPCState.Routine;
            if (patrol != null) patrol.SetPatrolActive(false);
            StopAgent();
        }
        else
        {
            CurrentState = NPCState.Routine;
            if (agent != null && agent.isOnNavMesh)
            {
                agent.speed = routineSpeed;
                agent.isStopped = false;
            }
            if (patrol != null) patrol.SetPatrolActive(true);
        }
    }

    private void StopAgent()
    {
        if (agent == null || !agent.isOnNavMesh) return;
        agent.isStopped = true;
        agent.ResetPath();
    }

    private SimulationManager ResolveManager()
    {
        if (simulationManager == null)
            simulationManager = SimulationManager.Instance;
        return simulationManager;
    }
}