using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Genera los NPCs del simulacro. Las personas normales se reparten por todos los pisos
/// y las tres atrapadas aparecen juntas en el Aula 12.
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

    private const string TrappedRoomName = "Aula 12";

    private static readonly Vector3[] TrappedOffsets =
    {
        Vector3.zero,
        new Vector3(1.2f, 0f, 0f),
        new Vector3(-1.2f, 0f, 0f)
    };

    private readonly List<EvacuationNPC> spawnedNPCs = new List<EvacuationNPC>();
    private bool hasSpawned;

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
            Debug.LogError("[FICCT] NPCSpawner requiere un npcPrefab.", this);
            return;
        }

        if (simulationManager == null)
            simulationManager = SimulationManager.Instance;

        var validSpawns = CollectValidNavMeshPoints(spawnPointsRoot);
        var waypoints = CollectChildTransforms(waypointsRoot);

        if (validSpawns.Count == 0)
            validSpawns = CollectValidNavMeshPoints(waypointsRoot);

        if (validSpawns.Count == 0)
        {
            Debug.LogError("[FICCT] No hay puntos de spawn sobre el NavMesh.", this);
            return;
        }

        hasSpawned = true;

        for (int i = 0; i < normalNpcCount; i++)
        {
            Vector3 pos = validSpawns[(i * validSpawns.Count / normalNpcCount) % validSpawns.Count];
            SpawnSingleNPC("NPC_Normal_" + (i + 1), pos, NPCRole.Normal, waypoints, i);
        }

        for (int i = 0; i < trappedNpcCount; i++)
        {
            Vector3 pos = GetTrappedPosition(i, validSpawns);
            SpawnSingleNPC("NPC_Atrapado_" + (i + 1), pos, NPCRole.Trapped, waypoints, i);
        }

        for (int i = 0; i < disorientedNpcCount; i++)
        {
            Vector3 pos = GetDedicatedOrFallback(disorientedSpawnPoints, i, validSpawns);
            SpawnSingleNPC("NPC_Desorientado_" + (i + 1), pos, NPCRole.Disoriented, waypoints, i);
        }
    }

    public void ResetAllNPCs()
    {
        for (int i = 0; i < spawnedNPCs.Count; i++)
            if (spawnedNPCs[i] != null) spawnedNPCs[i].ResetNPC();
    }

    private Vector3 GetTrappedPosition(int index, List<Vector3> fallback)
    {
        Transform room = FindSpawnByName(TrappedRoomName);
        if (room != null && NavMesh.SamplePosition(room.position, out NavMeshHit center, 2.5f, NavMesh.AllAreas))
        {
            Vector3 candidate = center.position + TrappedOffsets[index % TrappedOffsets.Length];
            if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, 0.8f, NavMesh.AllAreas))
                return hit.position;
            return center.position;
        }

        Debug.LogWarning("[FICCT] No se encontro el punto del " + TrappedRoomName + ".", this);
        return GetDedicatedOrFallback(trappedSpawnPoints, index, fallback);
    }

    private Transform FindSpawnByName(string roomName)
    {
        if (spawnPointsRoot == null) return null;
        for (int i = 0; i < spawnPointsRoot.childCount; i++)
        {
            Transform child = spawnPointsRoot.GetChild(i);
            if (child.name.EndsWith(roomName)) return child;
        }
        return null;
    }

    private void SpawnSingleNPC(string npcName, Vector3 position, NPCRole role, Transform[] waypoints, int index)
    {
        GameObject go = Instantiate(npcPrefab, position, Quaternion.identity, transform);
        go.name = npcName;

        if (go.GetComponent<NavMeshAgent>() == null) go.AddComponent<NavMeshAgent>();

        var patrol = go.GetComponent<NPCWaypointPatrol>();
        if (patrol == null) patrol = go.AddComponent<NPCWaypointPatrol>();
        patrol.SetWaypoints(waypoints);

        var npc = go.GetComponent<EvacuationNPC>();
        if (npc == null) npc = go.AddComponent<EvacuationNPC>();

        float routineSpeed = Random.Range(minRoutineSpeed, maxRoutineSpeed);
        float evacuateSpeed = Random.Range(minEvacuateSpeed, maxEvacuateSpeed);
        npc.Configure(role, simulationManager, exitPoints, meetingPoint, routineSpeed, evacuateSpeed, index);
        spawnedNPCs.Add(npc);
    }

    private static Vector3 GetDedicatedOrFallback(Transform[] dedicated, int index, List<Vector3> fallback)
    {
        if (dedicated != null && index < dedicated.Length && dedicated[index] != null &&
            NavMesh.SamplePosition(dedicated[index].position, out NavMeshHit hit, 2.5f, NavMesh.AllAreas))
            return hit.position;
        return fallback[index % fallback.Count];
    }

    private static List<Vector3> CollectValidNavMeshPoints(Transform root)
    {
        var list = new List<Vector3>();
        if (root == null) return list;

        for (int i = 0; i < root.childCount; i++)
            if (NavMesh.SamplePosition(root.GetChild(i).position, out NavMeshHit hit, 2.0f, NavMesh.AllAreas))
                list.Add(hit.position);
        return list;
    }

    private static Transform[] CollectChildTransforms(Transform root)
    {
        if (root == null) return new Transform[0];
        var array = new Transform[root.childCount];
        for (int i = 0; i < root.childCount; i++)
            array[i] = root.GetChild(i);
        return array;
    }
}