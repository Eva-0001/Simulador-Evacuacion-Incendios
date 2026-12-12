using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

/// <summary>
/// Distribuye dos extintores recogibles por piso reutilizando el pickup existente.
/// La ejecucion es idempotente por nombre y no depende de FICCTSceneIntegrator.
/// </summary>
public static class FICCTExtinguisherDistributor
{
    private const string ScenePath = "Assets/Scenes/EscenaPrincipal_FICCT.unity";
    private const string MarkerRelativePath = "Temp/FICCT_DistribuirExtintores.flag";
    private const float PickupHeightOffset = 0.35f;
    private const float DefaultFloorHeight = 3.6f;
    private const float ClearanceRadius = 0.28f;

    private static readonly string[] SlotNames =
    {
        "ExtinguisherPickup_P0",
        "ExtinguisherPickup_P0_B",
        "ExtinguisherPickup_P1",
        "ExtinguisherPickup_P1_B",
        "ExtinguisherPickup_P2_A",
        "ExtinguisherPickup_P2_B",
        "ExtinguisherPickup_P3_A",
        "ExtinguisherPickup_P3_B",
        "ExtinguisherPickup_P4_A",
        "ExtinguisherPickup_P4_B"
    };

    private static readonly List<string> RunLog = new List<string>();
    private static string activeLogPath;

    [MenuItem("FICCT/Herramientas/Distribuir Extintores por Pisos")]
    public static void DistributeFromMenu()
    {
        RunSafely(false, true);
    }

    [InitializeOnLoadMethod]
    private static void AutoRunFromMarker()
    {
        if (!File.Exists(GetMarkerPath()))
            return;

        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorApplication.playModeStateChanged -= HandleAutoRunPlayModeChanged;
            EditorApplication.playModeStateChanged += HandleAutoRunPlayModeChanged;
            return;
        }

        EditorApplication.delayCall += RunFromMarkerAfterDelay;
    }

    public static void DistributeBatch()
    {
        bool success = RunSafely(true, true);
        EditorApplication.Exit(success ? 0 : 1);
    }

    private static void HandleAutoRunPlayModeChanged(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.EnteredEditMode)
            return;

        EditorApplication.playModeStateChanged -= HandleAutoRunPlayModeChanged;
        EditorApplication.delayCall += RunFromMarkerAfterDelay;
    }

    private static void RunFromMarkerAfterDelay()
    {
        if (!File.Exists(GetMarkerPath()))
            return;

        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorApplication.playModeStateChanged -= HandleAutoRunPlayModeChanged;
            EditorApplication.playModeStateChanged += HandleAutoRunPlayModeChanged;
            return;
        }

        RunSafely(true, false);
    }

    private static bool RunSafely(bool automatic, bool allowOpenScene)
    {
        try
        {
            return Run(automatic, allowOpenScene);
        }
        catch (Exception exception)
        {
            Log("ERROR EXCEPCION: " + exception);
            FlushLog();
            DeleteMarker();
            return false;
        }
    }

    private static bool Run(bool automatic, bool allowOpenScene)
    {
        RunLog.Clear();
        string stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
        activeLogPath = Path.Combine(GetProjectPath(), "Logs", "Extintores_Distribucion_" + stamp + ".log");
        Directory.CreateDirectory(Path.GetDirectoryName(activeLogPath));

        Log("Inicio. automatico=" + automatic);
        Log("Escena esperada: " + ScenePath);

        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Log("ERROR: Unity esta en Play Mode o cambiando a Play Mode. Se cancela.");
            FlushLog();
            return false;
        }

        Scene scene = SceneManager.GetActiveScene();
        if (!string.Equals(scene.path, ScenePath, StringComparison.OrdinalIgnoreCase))
        {
            if (!allowOpenScene)
            {
                Log("ERROR: la escena activa no es la esperada: " + scene.path);
                FlushLog();
                DeleteMarker();
                return false;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                Log("Cancelado por el usuario antes de abrir la escena.");
                FlushLog();
                return false;
            }

            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }

        if (!scene.IsValid() || !scene.isLoaded)
        {
            Log("ERROR: la escena no es valida o no esta cargada.");
            FlushLog();
            DeleteMarker();
            return false;
        }

        if (scene.isDirty)
        {
            if (automatic)
            {
                Log("ERROR: la escena tiene cambios sin guardar. Se cancela la ejecucion automatica.");
                FlushLog();
                DeleteMarker();
                return false;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                Log("Cancelado por el usuario: la escena sigue con cambios sin guardar.");
                FlushLog();
                return false;
            }
        }

        if (!BackupScene(stamp))
        {
            Log("ERROR: no se pudo crear el respaldo de la escena. Se cancela.");
            FlushLog();
            DeleteMarker();
            return false;
        }

        var pickups = UnityEngine.Object
            .FindObjectsByType<ExtinguisherPickup>(FindObjectsInactive.Include)
            .Where(p => p != null && p.gameObject.scene == scene)
            .ToList();

        var transforms = UnityEngine.Object
            .FindObjectsByType<Transform>(FindObjectsInactive.Include)
            .Where(t => t != null && t.gameObject.scene == scene)
            .ToList();

        var transformsByName = new Dictionary<string, Transform>();
        foreach (Transform t in transforms)
        {
            if (!transformsByName.ContainsKey(t.gameObject.name))
                transformsByName[t.gameObject.name] = t;
        }

        var pickupsByName = new Dictionary<string, ExtinguisherPickup>();
        foreach (ExtinguisherPickup pickup in pickups)
        {
            string objectName = pickup.gameObject.name;
            if (!pickupsByName.ContainsKey(objectName))
                pickupsByName[objectName] = pickup;
            else
                Log("ADVERTENCIA: pickup duplicado con nombre " + objectName + ". Se usa el primero.");
        }

        ExtinguisherPickup template = ResolveTemplate(pickupsByName);
        ExtinguisherTool tool = ResolveTool(pickups, transformsByName);
        SimulationManager manager = ResolveManager(pickups, transformsByName);

        if (template == null)
            Log("ADVERTENCIA: no hay pickup plantilla. Se crearan desde cero.");
        else
            Log("Plantilla: " + template.gameObject.name);

        if (tool == null)
            Log("ADVERTENCIA: no se encontro ExtinguisherTool.");
        if (manager == null)
            Log("ADVERTENCIA: no se encontro SimulationManager.");

        float floorHeight = ResolveFloorHeight(transformsByName);
        Log("Altura de piso usada: " + floorHeight.ToString("0.###"));

        Vector2 stairPoint = ResolveStairPoint(transformsByName);
        Vector2 libraryDoorPoint = ResolveLibraryDoorPoint(transforms);
        bool navMeshAvailable = DetectNavMesh(transformsByName);

        Transform parent = template != null ? template.transform.parent : ResolveParent(transformsByName);
        int created = 0;
        int updated = 0;

        foreach (string slotName in SlotNames)
        {
            int floor = ResolveFloorFromName(slotName);
            float floorBaseY = ResolveFloorBaseY(floor, transformsByName, floorHeight);
            Vector3 desired = ResolveDesiredPosition(slotName, floor, floorBaseY, stairPoint, libraryDoorPoint, transformsByName);
            Vector3[] fallbacks = BuildFallbacks(slotName, floor, floorBaseY);

            pickupsByName.TryGetValue(slotName, out ExtinguisherPickup pickup);
            Vector3 chosen = ChoosePosition(slotName, desired, fallbacks, pickup, navMeshAvailable, floorBaseY, out string routeNote);

            if (pickup == null)
            {
                pickup = CreatePickup(slotName, parent, template, tool, manager);
                if (pickup == null)
                {
                    Log("ERROR: no se pudo crear " + slotName);
                    continue;
                }
                created++;
            }
            else
            {
                updated++;
            }

            Undo.RecordObject(pickup.transform, "Ubicar " + slotName);
            pickup.transform.position = chosen;
            if (template != null)
                pickup.transform.rotation = template.transform.rotation;
            else
                pickup.transform.rotation = Quaternion.identity;

            ConfigurePickup(pickup, tool, manager);
            EditorUtility.SetDirty(pickup);
            Log(string.Format("{0}: ok -> ({1:0.###}, {2:0.###}, {3:0.###}) | {4}",
                slotName, chosen.x, chosen.y, chosen.z, routeNote));
        }

        EditorSceneManager.MarkSceneDirty(scene);
        bool saved = EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();

        int finalCount = UnityEngine.Object
            .FindObjectsByType<ExtinguisherPickup>(FindObjectsInactive.Include)
            .Count(p => p != null && p.gameObject.scene == scene);

        Log(string.Format("Creados: {0}. Actualizados: {1}. Total pickups en escena: {2}.", created, updated, finalCount));
        Log("Escena guardada: " + saved);

        bool success = saved && finalCount == SlotNames.Length && created + updated == SlotNames.Length;
        if (!success)
            Log("ERROR: la distribucion no quedo completa.");

        FlushLog();
        DeleteMarker();
        return success;
    }

    private static ExtinguisherPickup ResolveTemplate(Dictionary<string, ExtinguisherPickup> pickupsByName)
    {
        if (pickupsByName.TryGetValue("ExtinguisherPickup_P0", out ExtinguisherPickup p0))
            return p0;
        if (pickupsByName.TryGetValue("ExtinguisherPickup_P1", out ExtinguisherPickup p1))
            return p1;
        return pickupsByName.Values.FirstOrDefault();
    }

    private static ExtinguisherTool ResolveTool(List<ExtinguisherPickup> pickups, Dictionary<string, Transform> transformsByName)
    {
        foreach (ExtinguisherPickup pickup in pickups)
        {
            var serialized = new SerializedObject(pickup);
            SerializedProperty prop = serialized.FindProperty("extinguisherTool");
            if (prop != null && prop.objectReferenceValue is ExtinguisherTool tool)
                return tool;
        }

        if (transformsByName.TryGetValue("Jugador", out Transform player) ||
            transformsByName.TryGetValue("Player", out player))
        {
            ExtinguisherTool found = player.GetComponentInChildren<ExtinguisherTool>(true);
            if (found != null) return found;
        }

        return UnityEngine.Object.FindAnyObjectByType<ExtinguisherTool>(FindObjectsInactive.Include);
    }

    private static SimulationManager ResolveManager(List<ExtinguisherPickup> pickups, Dictionary<string, Transform> transformsByName)
    {
        foreach (ExtinguisherPickup pickup in pickups)
        {
            var serialized = new SerializedObject(pickup);
            SerializedProperty prop = serialized.FindProperty("simulationManager");
            if (prop != null && prop.objectReferenceValue is SimulationManager manager)
                return manager;
        }

        SimulationManager instance = SimulationManager.Instance;
        if (instance != null) return instance;

        if (transformsByName.TryGetValue("SimulationManager", out Transform managerTransform))
            return managerTransform.GetComponent<SimulationManager>();

        return UnityEngine.Object.FindAnyObjectByType<SimulationManager>(FindObjectsInactive.Include);
    }

    private static float ResolveFloorHeight(Dictionary<string, Transform> transformsByName)
    {
        if (transformsByName.TryGetValue("Extintor_P0", out Transform p0) &&
            transformsByName.TryGetValue("Extintor_P1", out Transform p1))
        {
            float height = p1.position.y - p0.position.y;
            if (height > 0.5f) return height;
        }
        return DefaultFloorHeight;
    }

    private static float ResolveFloorBaseY(int floor, Dictionary<string, Transform> transformsByName, float floorHeight)
    {
        string anchorName = "Extintor_P" + floor;
        if (transformsByName.TryGetValue(anchorName, out Transform anchor))
            return anchor.position.y - PickupHeightOffset;
        return floorHeight * floor;
    }

    private static Vector2 ResolveStairPoint(Dictionary<string, Transform> transformsByName)
    {
        if (transformsByName.TryGetValue("ExtinguisherPickup_P1", out Transform p1))
            return new Vector2(p1.position.x, p1.position.z);
        return new Vector2(16.5f, 12.0f);
    }

    private static Vector2 ResolveLibraryDoorPoint(List<Transform> transforms)
    {
        Transform door = transforms.FirstOrDefault(t =>
            t.gameObject.name == "Muro_E_dintel" &&
            Mathf.Abs(t.position.x - 20.5f) < 0.5f &&
            Mathf.Abs(t.position.z - 45.0f) < 0.5f);

        if (door != null)
            return new Vector2(door.position.x + 1.4f, door.position.z);

        return new Vector2(21.9f, 45.0f);
    }

    private static Transform ResolveParent(Dictionary<string, Transform> transformsByName)
    {
        if (transformsByName.TryGetValue("FICCT_Incendios", out Transform parent))
            return parent;
        return null;
    }

    private static Vector3 ResolveDesiredPosition(
        string slotName,
        int floor,
        float floorBaseY,
        Vector2 stairPoint,
        Vector2 libraryDoorPoint,
        Dictionary<string, Transform> transformsByName)
    {
        float y = floorBaseY + PickupHeightOffset;
        bool isB = slotName.EndsWith("_B", StringComparison.Ordinal);

        if (floor == 0)
        {
            if (!isB && transformsByName.TryGetValue("ExtinguisherPickup_P0", out Transform p0))
                return new Vector3(p0.position.x, y, p0.position.z);
            if (!isB && transformsByName.TryGetValue("Extintor_P0", out Transform anchor0))
                return new Vector3(anchor0.position.x + 0.5f, y, anchor0.position.z);
            if (!isB)
                return new Vector3(12.8f, y, 8.0f);
            return new Vector3(libraryDoorPoint.x, y, libraryDoorPoint.y);
        }

        if (!isB)
            return new Vector3(stairPoint.x, y, stairPoint.y);

        string anchorName = "Extintor_P" + floor;
        if (transformsByName.TryGetValue(anchorName, out Transform anchor))
            return new Vector3(anchor.position.x - 0.5f, y, anchor.position.z + 4.0f);
        return new Vector3(16.8f, y, 48.5f);
    }

    private static Vector3[] BuildFallbacks(string slotName, int floor, float floorBaseY)
    {
        float y = floorBaseY + PickupHeightOffset;
        bool isB = slotName.EndsWith("_B", StringComparison.Ordinal);

        if (floor == 0 && isB)
        {
            return new[]
            {
                new Vector3(13.5f, y, 45.0f),
                new Vector3(13.5f, y, 60.0f),
                new Vector3(13.5f, y, 30.0f)
            };
        }

        if (isB)
        {
            return new[]
            {
                new Vector3(13.5f, y, 36.895f),
                new Vector3(13.5f, y, 50.0f),
                new Vector3(16.5f, y, 12.0f)
            };
        }

        return new[]
        {
            new Vector3(16.5f, y, 12.0f),
            new Vector3(13.5f, y, 10.0f)
        };
    }

    private static Vector3 ChoosePosition(
        string slotName,
        Vector3 desired,
        Vector3[] fallbacks,
        ExtinguisherPickup ownPickup,
        bool navMeshAvailable,
        float floorBaseY,
        out string note)
    {
        var candidates = new List<Vector3> { desired };
        candidates.AddRange(fallbacks);

        bool cleared = false;
        string blocker = string.Empty;

        foreach (Vector3 candidate in candidates)
        {
            if (!IsSpotClear(candidate, ownPickup, out blocker))
            {
                Log(string.Format("  {0}: descartada ({1:0.###}, {2:0.###}, {3:0.###}) por {4}",
                    slotName, candidate.x, candidate.y, candidate.z, blocker));
                continue;
            }

            cleared = true;
            if (!navMeshAvailable || IsOnNavMesh(candidate, floorBaseY))
            {
                note = candidate == desired ? "candidata validada" : "respaldo validado";
                return candidate;
            }

            Log(string.Format("  {0}: ({1:0.###}, {2:0.###}, {3:0.###}) sin NavMesh cercano",
                slotName, candidate.x, candidate.y, candidate.z));
        }

        if (!cleared)
        {
            string fallbackBlocker = blocker;
            note = "sin posicion libre; se usa la candidata principal (" + fallbackBlocker + ")";
            Log("ERROR: " + slotName + " sin posicion libre. " + note);
            return desired;
        }

        note = "colocada sin NavMesh verificado";
        Log("ADVERTENCIA: " + slotName + " no tiene NavMesh cercano; se coloca en la primera posicion libre.");
        foreach (Vector3 candidate in candidates)
        {
            if (IsSpotClear(candidate, ownPickup, out blocker))
                return candidate;
        }
        return desired;
    }

    private static bool IsSpotClear(Vector3 position, ExtinguisherPickup ownPickup, out string blocker)
    {
        blocker = string.Empty;
        Collider[] hits = Physics.OverlapSphere(position, ClearanceRadius, ~0, QueryTriggerInteraction.Ignore);
        foreach (Collider hit in hits)
        {
            if (hit == null || hit.isTrigger) continue;
            if (ownPickup != null && hit.transform.IsChildOf(ownPickup.transform)) continue;
            blocker = hit.gameObject.name;
            return false;
        }
        return true;
    }

    private static bool DetectNavMesh(Dictionary<string, Transform> transformsByName)
    {
        if (transformsByName.TryGetValue("ExtinguisherPickup_P0", out Transform p0))
        {
            if (NavMesh.SamplePosition(p0.position, out _, 1.0f, NavMesh.AllAreas))
                return true;
        }
        if (transformsByName.TryGetValue("ExtinguisherPickup_P1", out Transform p1))
        {
            if (NavMesh.SamplePosition(p1.position, out _, 1.0f, NavMesh.AllAreas))
                return true;
        }
        return false;
    }

    private static bool IsOnNavMesh(Vector3 position, float floorBaseY)
    {
        Vector3 sample = new Vector3(position.x, floorBaseY + 0.1f, position.z);
        return NavMesh.SamplePosition(sample, out _, 1.0f, NavMesh.AllAreas);
    }

    private static ExtinguisherPickup CreatePickup(
        string objectName,
        Transform parent,
        ExtinguisherPickup template,
        ExtinguisherTool tool,
        SimulationManager manager)
    {
        GameObject root;
        Transform visualTransform;
        Collider collider;

        if (template != null)
        {
            root = UnityEngine.Object.Instantiate(template.gameObject, parent) as GameObject;
            if (root == null)
                return null;
            root.name = objectName;

            visualTransform = root.transform.Find("Visual");
            if (visualTransform == null)
                visualTransform = root.GetComponentsInChildren<Transform>(true)
                    .FirstOrDefault(t => t.gameObject.name == "Visual");
            if (visualTransform == null)
                visualTransform = root.transform;

            collider = visualTransform.GetComponent<Collider>();
            if (collider == null)
                collider = visualTransform.GetComponentInChildren<Collider>(true);
        }
        else
        {
            root = new GameObject(objectName);
            root.transform.SetParent(parent, false);

            var visual = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            visual.name = "Visual";
            visual.transform.SetParent(root.transform, false);
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.identity;
            visual.transform.localScale = new Vector3(0.22f, 0.4f, 0.22f);

            Renderer renderer = visual.GetComponent<Renderer>();
            Renderer sourceRenderer = template != null
                ? template.GetComponentsInChildren<Renderer>(true).FirstOrDefault()
                : null;
            if (renderer != null && sourceRenderer != null)
                renderer.sharedMaterial = sourceRenderer.sharedMaterial;

            collider = visual.GetComponent<Collider>();
            if (collider == null)
                collider = visual.AddComponent<CapsuleCollider>();
            visualTransform = visual.transform;
        }

        ExtinguisherPickup pickup = root.GetComponent<ExtinguisherPickup>();
        if (pickup == null)
            pickup = root.AddComponent<ExtinguisherPickup>();

        Undo.RegisterCreatedObjectUndo(root, "Crear " + objectName);

        var serialized = new SerializedObject(pickup);
        SetObject(serialized, "extinguisherTool", tool);
        SetObject(serialized, "pickupVisual", visualTransform.gameObject);
        SetObject(serialized, "pickupCollider", collider);
        SetObject(serialized, "simulationManager", manager);
        SetInt(serialized, "pickupKey", (int)KeyCode.F);
        SetString(serialized, "promptMessage", "Presiona F para recoger el extintor");
        serialized.ApplyModifiedPropertiesWithoutUndo();

        return pickup;
    }

    private static void ConfigurePickup(ExtinguisherPickup pickup, ExtinguisherTool tool, SimulationManager manager)
    {
        var serialized = new SerializedObject(pickup);
        SerializedProperty toolProp = serialized.FindProperty("extinguisherTool");
        if (toolProp != null && toolProp.objectReferenceValue == null)
            SetObject(serialized, "extinguisherTool", tool);

        SerializedProperty managerProp = serialized.FindProperty("simulationManager");
        if (managerProp != null && managerProp.objectReferenceValue == null)
            SetObject(serialized, "simulationManager", manager);

        SerializedProperty visualProp = serialized.FindProperty("pickupVisual");
        if (visualProp != null && visualProp.objectReferenceValue == null)
        {
            Transform visual = pickup.transform.Find("Visual");
            if (visual != null)
            {
                SetObject(serialized, "pickupVisual", visual.gameObject);
                SetObject(serialized, "pickupCollider", visual.GetComponent<Collider>());
            }
        }

        SetInt(serialized, "pickupKey", (int)KeyCode.F);
        SetString(serialized, "promptMessage", "Presiona F para recoger el extintor");
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetObject(SerializedObject serialized, string propertyName, UnityEngine.Object value)
    {
        SerializedProperty prop = serialized.FindProperty(propertyName);
        if (prop != null) prop.objectReferenceValue = value;
    }

    private static void SetInt(SerializedObject serialized, string propertyName, int value)
    {
        SerializedProperty prop = serialized.FindProperty(propertyName);
        if (prop != null) prop.intValue = value;
    }

    private static void SetString(SerializedObject serialized, string propertyName, string value)
    {
        SerializedProperty prop = serialized.FindProperty(propertyName);
        if (prop != null) prop.stringValue = value;
    }

    private static int ResolveFloorFromName(string objectName)
    {
        int index = objectName.IndexOf("_P", StringComparison.Ordinal);
        if (index < 0 || index + 2 >= objectName.Length) return 0;
        char floorChar = objectName[index + 2];
        return floorChar >= '0' && floorChar <= '9' ? floorChar - '0' : 0;
    }

    private static bool BackupScene(string stamp)
    {
        string projectPath = GetProjectPath();
        string sourceScene = Path.Combine(projectPath, ScenePath.Replace('/', Path.DirectorySeparatorChar));
        if (!File.Exists(sourceScene))
        {
            Log("ERROR: no existe la escena " + sourceScene);
            return false;
        }

        string backupDir = Path.Combine(projectPath, "Backups", "ExtintoresPorPiso_" + stamp);
        Directory.CreateDirectory(backupDir);
        File.Copy(sourceScene, Path.Combine(backupDir, "EscenaPrincipal_FICCT.unity"), true);

        string sourceMeta = sourceScene + ".meta";
        if (File.Exists(sourceMeta))
            File.Copy(sourceMeta, Path.Combine(backupDir, "EscenaPrincipal_FICCT.unity.meta"), true);

        Log("Respaldo de escena: " + backupDir);
        return true;
    }

    private static string GetProjectPath()
    {
        return Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
    }

    private static string GetMarkerPath()
    {
        return Path.Combine(GetProjectPath(), MarkerRelativePath.Replace('/', Path.DirectorySeparatorChar));
    }

    private static void DeleteMarker()
    {
        string marker = GetMarkerPath();
        if (File.Exists(marker))
            File.Delete(marker);
    }

    private static void Log(string message)
    {
        RunLog.Add(message);
        Debug.Log("[FICCT-Extintores] " + message);
    }

    private static void FlushLog()
    {
        if (string.IsNullOrEmpty(activeLogPath)) return;
        try
        {
            File.WriteAllLines(activeLogPath, RunLog);
        }
        catch (Exception exception)
        {
            Debug.LogError("[FICCT-Extintores] No se pudo escribir el log: " + exception.Message);
        }
    }
}
