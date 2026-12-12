using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Comportamiento de patrullaje previo a la alarma para NPCs normales y desorientados.
/// Recorre waypoints alcanzables en NavMesh con pausas aleatorias y cede el control al sonar la alarma.
/// </summary>
[RequireComponent(typeof(NavMeshAgent))]
public class NPCWaypointPatrol : MonoBehaviour
{
    [Header("Waypoints y tiempos")]
    [SerializeField] private Transform[] waypoints;
    [SerializeField] private float minWaitTime = 1.5f;
    [SerializeField] private float maxWaitTime = 4.5f;
    [SerializeField] private float arrivalDistance = 0.8f;

    private NavMeshAgent agent;
    private readonly List<Vector3> validWaypoints = new List<Vector3>();
    private bool patrolActive = true;
    private float waitTimer;
    private int currentIndex = -1;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        CacheValidWaypoints();
    }

    public void SetWaypoints(Transform[] points)
    {
        waypoints = points;
        CacheValidWaypoints();
        if (patrolActive) PickNextDestination();
    }

    public void SetPatrolActive(bool active)
    {
        patrolActive = active;
        if (!patrolActive)
        {
            waitTimer = 0f;
            return;
        }

        if (validWaypoints.Count == 0) CacheValidWaypoints();
        if (agent != null && agent.isOnNavMesh)
        {
            agent.isStopped = false;
            PickNextDestination();
        }
    }

    private void Update()
    {
        if (!patrolActive || agent == null || !agent.isOnNavMesh || validWaypoints.Count == 0)
            return;

        if (agent.pathPending) return;

        if (!agent.hasPath || agent.remainingDistance <= Mathf.Max(agent.stoppingDistance, arrivalDistance))
        {
            if (waitTimer <= 0f)
                waitTimer = Random.Range(minWaitTime, maxWaitTime);

            waitTimer -= Time.deltaTime;
            if (waitTimer <= 0f)
                PickNextDestination();
        }
    }

    private void CacheValidWaypoints()
    {
        validWaypoints.Clear();
        if (waypoints == null) return;

        for (int i = 0; i < waypoints.Length; i++)
        {
            if (waypoints[i] == null) continue;
            NavMeshHit hit;
            if (NavMesh.SamplePosition(waypoints[i].position, out hit, 2.0f, NavMesh.AllAreas))
                validWaypoints.Add(hit.position);
        }
    }

    private void PickNextDestination()
    {
        if (validWaypoints.Count == 0 || agent == null || !agent.isOnNavMesh) return;

        for (int attempt = 0; attempt < 6; attempt++)
        {
            int idx = Random.Range(0, validWaypoints.Count);
            if (validWaypoints.Count > 1 && idx == currentIndex) continue;

            var path = new NavMeshPath();
            if (agent.CalculatePath(validWaypoints[idx], path) && path.status == NavMeshPathStatus.PathComplete)
            {
                currentIndex = idx;
                agent.SetDestination(validWaypoints[idx]);
                return;
            }
        }
    }
}
