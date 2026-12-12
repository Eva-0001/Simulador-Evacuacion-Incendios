using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Genera y distribuye al menos 20 NPCs (incluyendo 3 atrapados y 1 desorientado)
/// sobre puntos validos del NavMesh, evitando duplicados al reactivarse.
/// </summary>
public class NPCSpawner : MonoBehaviour
{
    [Header("Prefab y cantidad")]
    [SerializeField] private GameObject npcPrefab;
    [SerializeField] private int normalNpcCount = 20;
    [SerializeField] private int trappedNpcCount = 3;
    [SerializeField] private int disorientedNpcCount = 1;
    [SerializeField] private bool spawnOnStart = true;

    [Header("Referencias de escena")]
    [SerializeField] private SimulationManager simulationManager;
    [SerializeField] private Transform spawnPointsRoot;
    [SerializeField] private Transform waypointsRoot;
    [SerializeField] private Transform[] trappedSpawnPoints;
    [SerializeField] private Transform[] disorientedSpawnPoints;
    [SerializeField] private Transform[] exitPoints;
    [SerializeField] private Transform meetingPoint;

    [Header("Variacion de velocidades")]
    [SerializeField] private float minRoutineSpeed = 1.4f;
    [SerializeField] private float maxRoutineSpeed = 2.1f;
    [SerializeField] private float minEvacuateSpeed = 2.8f;
    [SerializeField] private float maxEvacuateSpeed = 4.0f;

    private readonly List<EvacuationNPC> spawnedNPCs = new List<EvacuationNPC>();
    private bool hasSpawned;

    private static readonly Vector3[] Aula22SecondaryOffsets =
    {
        Vector3.right * 1.75f,
        Vector3.left * 1.75f,
        Vector3.forward * 1.75f,
        Vector3.back * 1.75f,
        Vector3.right * 2.25f,
        Vector3.left * 2.25f,
        Vector3.forward * 2.25f,
        Vector3.back * 2.25f
    };

    private const float MinimumTrappedSpawnSeparation = 1.4f;

    public IReadOnlyList<EvacuationNPC> SpawnedNPCs => spawnedNPCs;

    private void Start()
    {
        if (spawnOnStart)
            SpawnAll();
    }

    public void SpawnAll()
    {
        if (hasSpawned) return;

        if (npcPrefab == null)
        {
            Debug.LogError("[FICCT] NPCSpawner requiere asignar un npcPrefab con NavMeshAgent, EvacuationNPC y NPCWaypointPatrol.", this);
            return;
        }

        if (simulationManager == null)
            simulationManager = SimulationManager.Instance;

        var validSpawns = CollectValidNavMeshPoints(spawnPointsRoot);
        var waypointList = CollectChildTransforms(waypointsRoot);

        if (validSpawns.Count == 0 && waypointList.Length > 0)
            validSpawns = CollectValidNavMeshPoints(waypointsRoot);

        if (validSpawns.Count == 0)
        {
            Debug.LogError("[FICCT] No se encontraron puntos de spawn validos sobre el NavMesh.", this);
            return;
        }

        if (!PrepareAula22SecondaryTrappedSpawn())
            return;

        hasSpawned = true;
        int cursor = 0;

        for (int i = 0; i < normalNpcCount; i++)
        {
            Vector3 pos = validSpawns[cursor % validSpawns.Count];
            cursor++;
            SpawnSingleNPC("NPC_Normal_" + (i + 1), pos, NPCRole.Normal, waypointList, i);
        }

        for (int i = 0; i < trappedNpcCount; i++)
        {
            Vector3 pos = GetDedicatedOrFallbackSpawn(trappedSpawnPoints, i, validSpawns, ref cursor);
            SpawnSingleNPC("NPC_Atrapado_" + (i + 1), pos, NPCRole.Trapped, waypointList, i);
        }

        for (int i = 0; i < disorientedNpcCount; i++)
        {
            Vector3 pos = GetDedicatedOrFallbackSpawn(disorientedSpawnPoints, i, validSpawns, ref cursor);
            SpawnSingleNPC("NPC_Desorientado_" + (i + 1), pos, NPCRole.Disoriented, waypointList, i);
        }
    }

    public void ResetAllNPCs()
    {
        for (int i = 0; i < spawnedNPCs.Count; i++)
            if (spawnedNPCs[i] != null) spawnedNPCs[i].ResetNPC();
    }

    private void SpawnSingleNPC(string npcName, Vector3 position, NPCRole role, Transform[] waypoints, int index)
    {
        GameObject go = Instantiate(npcPrefab, position, Quaternion.identity, transform);
        go.name = npcName;

        var agent = go.GetComponent<NavMeshAgent>();
        if (agent == null) agent = go.AddComponent<NavMeshAgent>();

        var patrol = go.GetComponent<NPCWaypointPatrol>();
        if (patrol == null) patrol = go.AddComponent<NPCWaypointPatrol>();
        patrol.SetWaypoints(waypoints);

        var npc = go.GetComponent<EvacuationNPC>();
        if (npc == null) npc = go.AddComponent<EvacuationNPC>();

        float rSpeed = Random.Range(minRoutineSpeed, maxRoutineSpeed);
        float eSpeed = Random.Range(minEvacuateSpeed, maxEvacuateSpeed);
        npc.Configure(role, simulationManager, exitPoints, meetingPoint, rSpeed, eSpeed, index);
        spawnedNPCs.Add(npc);
    }

    private bool PrepareAula22SecondaryTrappedSpawn()
    {
        if (trappedNpcCount < 3) return true;
        if (trappedSpawnPoints == null || trappedSpawnPoints.Length < 2 || trappedSpawnPoints[1] == null)
        {
            Debug.LogError("[FICCT] Se requiere el punto actual de Aula 22 para ubicar al segundo atrapado en P2.", this);
            return false;
        }

        if (trappedSpawnPoints.Length < 3)
            System.Array.Resize(ref trappedSpawnPoints, 3);

        Transform aula22Reference = trappedSpawnPoints[1];
        Transform secondaryPoint = trappedSpawnPoints[2];
        Vector3 resolvedPosition = default;

        bool validExistingPoint = secondaryPoint != null &&
            TryResolveAula22NavMeshPoint(secondaryPoint.position, aula22Reference.position, out resolvedPosition);

        if (!validExistingPoint && !TryFindSeparatedAula22NavMeshPoint(aula22Reference.position, out resolvedPosition))
        {
            Debug.LogError("[FICCT] No se encontro un segundo punto separado dentro del NavMesh de Aula 22, P2. No se generaron NPCs para evitar ubicarlos en P3 o fuera del aula.", this);
            return false;
        }

        if (secondaryPoint == null)
        {
            var marker = new GameObject("FICCT_TrappedSpawns_3");
            marker.transform.SetParent(transform, false);
            secondaryPoint = marker.transform;
        }

        // El tercer punto anterior estaba en P3. Se reutiliza como segundo punto
        // de Aula 22 sin modificar geometria ni NavMesh.
        secondaryPoint.position = resolvedPosition;
        trappedSpawnPoints[2] = secondaryPoint;
        return true;
    }

    private static bool TryFindSeparatedAula22NavMeshPoint(Vector3 aula22Reference, out Vector3 position)
    {
        for (int i = 0; i < Aula22SecondaryOffsets.Length; i++)
        {
            Vector3 candidate = aula22Reference + Aula22SecondaryOffsets[i];
            if (TryResolveAula22NavMeshPoint(candidate, aula22Reference, out position))
                return true;
        }

        position = default;
        return false;
    }

    private static bool TryResolveAula22NavMeshPoint(Vector3 candidate, Vector3 aula22Reference, out Vector3 position)
    {
        const float sampleRadius = 0.8f;
        const float floorTolerance = 0.65f;
        if (!NavMesh.SamplePosition(candidate, out NavMeshHit hit, sampleRadius, NavMesh.AllAreas))
        {
            position = default;
            return false;
        }

        Vector3 resolved = hit.position;
        bool insideAula22 = resolved.x >= 0.9f && resolved.x <= 10.2f &&
                            resolved.z >= 14.5f && resolved.z <= 28.8f &&
                            Mathf.Abs(resolved.y - aula22Reference.y) <= floorTolerance;
        bool sufficientlySeparated = Vector3.Distance(resolved, aula22Reference) >= MinimumTrappedSpawnSeparation;
        position = resolved;
        return insideAula22 && sufficientlySeparated;
    }

    private static Vector3 GetDedicatedOrFallbackSpawn(Transform[] dedicated, int idx, List<Vector3> fallback, ref int cursor)
    {
        if (dedicated != null && idx < dedicated.Length && dedicated[idx] != null)
        {
            NavMeshHit hit;
            if (NavMesh.SamplePosition(dedicated[idx].position, out hit, 2.5f, NavMesh.AllAreas))
                return hit.position;
        }
        Vector3 pos = fallback[cursor % fallback.Count];
        cursor++;
        return pos;
    }

    private static List<Vector3> CollectValidNavMeshPoints(Transform root)
    {
        var list = new List<Vector3>();
        if (root == null) return list;

        for (int i = 0; i < root.childCount; i++)
        {
            Transform t = root.GetChild(i);
            NavMeshHit hit;
            if (NavMesh.SamplePosition(t.position, out hit, 2.0f, NavMesh.AllAreas))
                list.Add(hit.position);
        }
        return list;
    }

    private static Transform[] CollectChildTransforms(Transform root)
    {
        if (root == null) return new Transform[0];
        var arr = new Transform[root.childCount];
        for (int i = 0; i < root.childCount; i++)
            arr[i] = root.GetChild(i);
        return arr;
    }
}
