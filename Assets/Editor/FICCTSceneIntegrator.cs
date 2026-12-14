using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Integrador automatico de todas las etapas (1 a 8) en Assets/Scenes/EscenaPrincipal_FICCT.unity.
/// Conecta Jugador, SimulationManager, NPCs, NavMesh (radio <= 0.25m), Incendios, Extintor,
/// Alarma, Luces, Shader Graph de senalizacion, Punto de Encuentro, UI TMP y Build Settings.
/// </summary>
public static class FICCTSceneIntegrator
{
    private const string AuthorizedScenePath = "Assets/Scenes/EscenaPrincipal_FICCT.unity";
    private const string ShaderGraphPath = "Assets/Shaders/SG_SenalSalida.shadergraph";
    private const string SignMaterialPath = "Assets/Materiales/FICCT/SenalSalida.mat";
    private const string NpcPrefabPath = "Assets/Prefabricados/Personajes/NPC_Evacuacion.prefab";
    private const string SmallFirePrefabPath = "Assets/UnityTechnologies/ParticlePack/EffectExamples/Fire & Explosion Effects/Prefabs/MediumFlames.prefab";
    private const string LargeFirePrefabPath = "Assets/UnityTechnologies/ParticlePack/EffectExamples/Fire & Explosion Effects/Prefabs/LargeFlames.prefab";
    private const string SmokePrefabPath = "Assets/UnityTechnologies/ParticlePack/EffectExamples/Smoke & Steam Effects/Prefabs/SmokeEffect.prefab";
    private const string ExtinguisherSprayPrefabPath = "Assets/UnityTechnologies/ParticlePack/EffectExamples/Smoke & Steam Effects/Prefabs/PressurisedSteam.prefab";

    [MenuItem("FICCT/Integracion/1. Integrar Simulador Completo en EscenaPrincipal_FICCT")]
    public static void IntegrateAll()
    {
        if (!EnsureAuthorizedScene(out Scene scene)) return;

        // 1. Jugador
        GameObject player = GameObject.Find("Player");
        if (player == null)
        {
            Debug.LogError("[FICCT-Int] No se encontro el objeto Player en la escena.");
            return;
        }

        var fps = EnsureComponent<FICCTFirstPersonController>(player);
        var health = EnsureComponent<PlayerHealth>(player);
        var interaction = EnsureComponent<PlayerInteraction>(player);
        var extTool = EnsureComponent<ExtinguisherTool>(player);
        Camera playerCam = player.GetComponentInChildren<Camera>(true);

        Transform startPoint = EnsureEmpty("PlayerStartPoint", null, player.transform.position, player.transform.rotation);

        SetRef(fps, "playerCamera", playerCam);
        SetRef(interaction, "playerCamera", playerCam);

        SetupExtinguisherVisuals(playerCam, extTool);

        // 2. SimulationManager
        GameObject simObj = EnsureObject("SimulationManager", null, Vector3.zero);
        var simMgr = EnsureComponent<SimulationManager>(simObj);
        SetInt(simMgr, "totalEvacuees", 24);
        SetInt(simMgr, "totalPeopleToSave", 3);
        SetInt(simMgr, "totalMissions", 2);
        SetBool(simMgr, "autoCompleteRescueMission", true);
        SetRef(extTool, "playerCamera", playerCam);
        SetRef(extTool, "simulationManager", simMgr);

        // 3. NavMesh (radio 0.22m para puertas de 0.90m) + Prefab NPC + Waypoints + Spawner + Bloqueo
        if (!AdjustHumanoidAgentRadius(0.22f))
        {
            Debug.LogError("[FICCT-Int] No se pudo ajustar AgentRadius a 0.22m en ProjectSettings/NavMeshAreas.asset. Se detiene el rebake.");
            return;
        }
        FICCTNavMeshBakeAndValidate.ConfigureBakeAndValidate();

        GameObject npcPrefab = EnsureNPCPrefab();
        Transform spawnsRoot = FindTransformInBuilding("NPC_Spawns");
        Transform salidaPrincipal = FindTransformInBuilding("SalidaPrincipal");
        Transform salidaEmergencia = FindTransformInBuilding("SalidaEmergencia");
        Transform puntoEncuentro = FindTransformInBuilding("PuntoDeEncuentro");

        if (spawnsRoot == null) Debug.LogError("[FICCT-Int] No se encontro 'NPC_Spawns' en la escena.");
        if (salidaPrincipal == null) Debug.LogError("[FICCT-Int] No se encontro 'SalidaPrincipal' en la escena.");
        if (salidaEmergencia == null) Debug.LogError("[FICCT-Int] No se encontro 'SalidaEmergencia' en la escena.");
        if (puntoEncuentro == null) Debug.LogError("[FICCT-Int] No se encontro 'PuntoDeEncuentro' en la escena.");

        var validExits = new List<Transform>();
        if (salidaPrincipal != null) validExits.Add(salidaPrincipal);
        if (salidaEmergencia != null) validExits.Add(salidaEmergencia);

        NPCSpawner spawner = null;
        if (spawnsRoot != null && puntoEncuentro != null && validExits.Count > 0)
        {
            Transform waypointsRoot = BuildWaypoints("FICCT_Waypoints");
            Transform[] trappedSpawns = BuildFixedPoints("FICCT_TrappedSpawns", new[]
            {
                new Vector3(21.0f, 3.65f, 21.5f), // Piso 1 - Aula 11
                new Vector3(5.0f, 7.25f, 21.5f),  // Piso 2 - Aula 22
                new Vector3(6.8f, 7.25f, 21.5f)   // Piso 2 - Aula 22, segundo punto
            });
            Transform[] disorientedSpawns = BuildFixedPoints("FICCT_DisorientedSpawns", new[]
            {
                new Vector3(13.5f, 3.65f, 16.0f)  // Piso 1 - Pasillo central
            });

            GameObject spawnerObj = EnsureObject("NPCSpawner", null, Vector3.zero);
            spawner = EnsureComponent<NPCSpawner>(spawnerObj);
            SetRef(spawner, "npcPrefab", npcPrefab);
            SetInt(spawner, "normalNpcCount", 20);
            SetInt(spawner, "trappedNpcCount", 3);
            SetInt(spawner, "disorientedNpcCount", 1);
            SetBool(spawner, "spawnOnStart", true);
            SetRef(spawner, "simulationManager", simMgr);
            SetRef(spawner, "spawnPointsRoot", spawnsRoot);
            SetRef(spawner, "waypointsRoot", waypointsRoot);
            SetRefArray(spawner, "trappedSpawnPoints", trappedSpawns);
            SetRefArray(spawner, "disorientedSpawnPoints", disorientedSpawns);
            SetRefArray(spawner, "exitPoints", validExits.ToArray());
            SetRef(spawner, "meetingPoint", puntoEncuentro);
        }
        else
        {
            Debug.LogError("[FICCT-Int] Se omitio la configuracion de NPCSpawner por referencias faltantes en escena.");
        }

        SetupRouteBlocker(simMgr, salidaEmergencia);

        // 4. Incendios, Humo y Extintores
        SetupFiresSmokeAndPickups(simMgr, health, fps, extTool);

        // 5. Alarma, Luces y Shader Graph de Senalizacion
        SetupEmergencySystems(simMgr);

        // 6. Punto de Encuentro
        SetupMeetingPoint(simMgr, puntoEncuentro);

        // 7. Interfaz HUD, Mensajes y Resultados
        SetupUI(simMgr, health, fps, interaction, extTool, spawner, startPoint);

        // 8. Build Settings
        ConfigureBuildSettings();

        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[FICCT-Int] Integracion completa finalizada y guardada en " + AuthorizedScenePath);
    }

    [MenuItem("FICCT/Integracion/2. Configurar Build Settings y Generar Build Windows")]
    public static void ConfigureBuildSettingsAndBuild()
    {
        Scene active = SceneManager.GetActiveScene();
        if (active.IsValid() && active.isDirty)
        {
            EditorSceneManager.SaveScene(active);
            AssetDatabase.SaveAssets();
        }

        ConfigureBuildSettings();
        string outDir = Path.Combine(Directory.GetCurrentDirectory(), "Builds");
        Directory.CreateDirectory(outDir);
        string exePath = Path.Combine(outDir, "SimuladorFICCT.exe");

        var options = new BuildPlayerOptions
        {
            scenes = new[] { AuthorizedScenePath },
            locationPathName = exePath,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        };

        var report = BuildPipeline.BuildPlayer(options);
        Debug.Log("[FICCT-Build] Resultado: " + report.summary.result + " | Errores: " + report.summary.totalErrors + " | Ruta: " + exePath);
    }

    public static void ConfigureBuildSettings()
    {
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(AuthorizedScenePath, true)
        };
    }

    private static bool EnsureAuthorizedScene(out Scene scene)
    {
        scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || !string.Equals(scene.path, AuthorizedScenePath, StringComparison.OrdinalIgnoreCase))
            scene = EditorSceneManager.OpenScene(AuthorizedScenePath, OpenSceneMode.Single);

        if (!scene.IsValid() || !string.Equals(scene.path, AuthorizedScenePath, StringComparison.OrdinalIgnoreCase))
        {
            Debug.LogError("[FICCT-Int] No se pudo abrir " + AuthorizedScenePath);
            return false;
        }
        return true;
    }

    private static bool AdjustHumanoidAgentRadius(float newRadius)
    {
        var asset = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/NavMeshAreas.asset");
        if (asset == null || asset.Length == 0) return false;

        var so = new SerializedObject(asset[0]);
        var settingsProp = so.FindProperty("m_Settings");
        if (settingsProp == null || settingsProp.arraySize == 0) return false;

        var radiusProp = settingsProp.GetArrayElementAtIndex(0).FindPropertyRelative("agentRadius");
        if (radiusProp == null) return false;

        radiusProp.floatValue = newRadius;
        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(asset[0]);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        return true;
    }

    private static GameObject EnsureNPCPrefab()
    {
        return FICCTHumanoidNPCBuilder.BuildHumanoidPrefabAndAnimations();
    }

    private static Transform BuildWaypoints(string rootName)
    {
        Transform root = EnsureEmpty(rootName, null, Vector3.zero, Quaternion.identity);

        Vector3[] candidates =
        {
            // Planta Baja (pasillos y plaza)
            new Vector3(14.0f, 0.1f, 9.0f), new Vector3(22.5f, 0.1f, 20.0f), new Vector3(22.5f, 0.1f, 45.0f),
            new Vector3(22.5f, 0.1f, 78.0f), new Vector3(5.0f, 0.1f, 78.0f),
            // Piso 1 (pasillo + aulas)
            new Vector3(13.5f, 3.65f, 14.0f), new Vector3(13.5f, 3.65f, 37.0f), new Vector3(13.5f, 3.65f, 60.0f),
            new Vector3(5.0f, 3.65f, 21.5f), new Vector3(21.0f, 3.65f, 21.5f), new Vector3(5.0f, 3.65f, 36.0f),
            // Piso 2 (pasillo + aulas)
            new Vector3(13.5f, 7.25f, 14.0f), new Vector3(13.5f, 7.25f, 37.0f), new Vector3(13.5f, 7.25f, 60.0f),
            new Vector3(5.0f, 7.25f, 21.5f), new Vector3(21.0f, 7.25f, 21.5f),
            // Piso 3 (pasillo + aulas)
            new Vector3(13.5f, 10.85f, 14.0f), new Vector3(13.5f, 10.85f, 37.0f), new Vector3(13.5f, 10.85f, 60.0f),
            new Vector3(5.0f, 10.85f, 21.5f), new Vector3(21.0f, 10.85f, 21.5f),
            // Piso 4 (pasillo + aulas)
            new Vector3(13.5f, 14.45f, 14.0f), new Vector3(13.5f, 14.45f, 37.0f),
            new Vector3(5.0f, 14.45f, 21.5f), new Vector3(21.0f, 14.45f, 21.5f)
        };

        for (int i = 0; i < candidates.Length; i++)
        {
            Vector3 p = SampleOnNavMesh(candidates[i], 3.0f);
            EnsureEmpty("WP_" + (i + 1), root, p, Quaternion.identity);
        }
        return root;
    }

    private static Transform[] BuildFixedPoints(string rootName, Vector3[] coords)
    {
        Transform root = EnsureEmpty(rootName, null, Vector3.zero, Quaternion.identity);
        var arr = new Transform[coords.Length];
        for (int i = 0; i < coords.Length; i++)
            arr[i] = EnsureEmpty(rootName + "_" + (i + 1), root, SampleOnNavMesh(coords[i], 3.5f), Quaternion.identity);
        return arr;
    }

    private static void SetupRouteBlocker(SimulationManager simMgr, Transform salidaEmergencia)
    {
        if (salidaEmergencia == null)
        {
            Debug.LogError("[FICCT-Int] No se encontro 'SalidaEmergencia'. Se omite DynamicRouteBlocker para evitar coordenadas ficticias.");
            return;
        }

        Vector3 pos = SampleOnNavMesh(salidaEmergencia.position + new Vector3(1.5f, 0f, -2.5f), 4.0f);

        GameObject obj = EnsureObject("DynamicRouteBlocker", null, pos);
        EnsureComponent<NavMeshObstacle>(obj);
        var blocker = EnsureComponent<DynamicRouteBlocker>(obj);

        GameObject visual = EnsurePrimitiveChild(obj.transform, "EscombrosVisual", PrimitiveType.Cube, Vector3.zero, new Vector3(3.0f, 1.8f, 0.9f), new Color(0.35f, 0.22f, 0.14f));
        SetRef(blocker, "simulationManager", simMgr);
        SetRef(blocker, "visualObstacle", visual);
        SetFloat(blocker, "activationDelay", 8.0f);
    }

    private static void SetupExtinguisherVisuals(Camera cam, ExtinguisherTool extTool)
    {
        if (cam == null)
        {
            Debug.LogError("[FICCT-Int] El objeto Player no tiene Camera hija. Se omite la configuracion visual de ExtinguisherTool.");
            return;
        }
        GameObject held = EnsurePrimitiveChild(cam.transform, "ExtinguisherHeld", PrimitiveType.Cylinder, new Vector3(0.35f, -0.28f, 0.55f), new Vector3(0.12f, 0.25f, 0.12f), new Color(0.82f, 0.12f, 0.12f));
        var col = held.GetComponent<Collider>();
        if (col != null) UnityEngine.Object.DestroyImmediate(col);

        Transform psT = held.transform.Find("SprayParticles");
        GameObject sprayPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ExtinguisherSprayPrefabPath);
        if (psT != null && sprayPrefab != null && PrefabUtility.GetCorrespondingObjectFromSource(psT.gameObject) != sprayPrefab)
        {
            UnityEngine.Object.DestroyImmediate(psT.gameObject);
            psT = null;
        }
        GameObject psObj = psT != null ? psT.gameObject : null;
        if (psObj == null)
        {
            if (sprayPrefab != null)
            {
                psObj = (GameObject)PrefabUtility.InstantiatePrefab(sprayPrefab, held.transform);
                psObj.name = "SprayParticles";
                psObj.transform.localScale = Vector3.one * 0.28f;
            }
            else
            {
                Debug.LogWarning("[FICCT-Int] No se encontro PressurisedSteam.prefab; usando ParticleSystem basico.");
                psObj = new GameObject("SprayParticles");
                psObj.transform.SetParent(held.transform, false);
                psObj.AddComponent<ParticleSystem>();
            }
        }
        psObj.transform.localPosition = new Vector3(0f, 0.2f, 0.35f);
        psObj.transform.localRotation = Quaternion.identity;
        var systems = ConfigureParticleSystems(psObj, 120);
        var ps = systems.Length > 0 ? systems[0] : EnsureComponent<ParticleSystem>(psObj);

        SetRef(extTool, "heldExtinguisherVisual", held);
        SetRef(extTool, "sprayParticles", ps);
    }

    private static void SetupFiresSmokeAndPickups(SimulationManager simMgr, PlayerHealth health, FICCTFirstPersonController fps, ExtinguisherTool extTool)
    {
        Transform root = EnsureEmpty("FICCT_Incendios", null, Vector3.zero, Quaternion.identity);
        var mgrObj = EnsureObject("FirePropagationManager", root, Vector3.zero);
        var propMgr = EnsureComponent<FirePropagationManager>(mgrObj);

        var f1 = CreateFireZone("Fire_Small_Lobby", root, new Vector3(14.5f, 0.1f, 12.0f), FireSize.Small, new Color(1f, 0.45f, 0.05f));
        var f2 = CreateFireZone("Fire_Small_Piso1", root, new Vector3(13.5f, 3.65f, 28.0f), FireSize.Small, new Color(1f, 0.45f, 0.05f));
        var f3 = CreateFireZone("Fire_Large_Piso1", root, new Vector3(13.5f, 3.65f, 52.0f), FireSize.Large, new Color(0.95f, 0.15f, 0.02f));
        var f4 = CreateFireZone("Fire_Small_Piso2", root, new Vector3(12.5f, 7.25f, 20.0f), FireSize.Small, new Color(1f, 0.45f, 0.05f));

        SetRefArray(f3, "nearbyZones", new[] { f2 });
        SetRefArray(f2, "nearbyZones", new[] { f1 });

        SetRef(propMgr, "simulationManager", simMgr);
        SetRefArray(propMgr, "fireZones", new[] { f1, f2, f3, f4 });
        SetRefArray(propMgr, "initialEmergencyFires", new[] { f1, f3 });

        CreateSmokeZone("Smoke_Piso0", root, new Vector3(14.5f, 1.0f, 14.0f), simMgr, health, fps);
        CreateSmokeZone("Smoke_Piso1", root, new Vector3(13.5f, 4.6f, 24.0f), simMgr, health, fps);

        CreateExtinguisherPickup("ExtinguisherPickup_P0", root, new Vector3(12.8f, 0.35f, 8.0f), simMgr, extTool);
        CreateExtinguisherPickup("ExtinguisherPickup_P1", root, new Vector3(16.5f, 3.95f, 12.0f), simMgr, extTool);
    }

    private static FireZone CreateFireZone(string name, Transform parent, Vector3 pos, FireSize size, Color color)
    {
        GameObject obj = EnsureObject(name, parent, pos);
        var col = EnsureComponent<SphereCollider>(obj);
        col.isTrigger = true;
        col.radius = size == FireSize.Large ? 2.4f : 1.3f;

        string prefabPath = size == FireSize.Large ? LargeFirePrefabPath : SmallFirePrefabPath;
        int maxParticles = size == FireSize.Large ? 220 : 120;
        GameObject vfxObj = EnsureVfxChild(obj.transform, "FireParticles", prefabPath, pos, size == FireSize.Large ? 1.35f : 1.0f);
        ParticleSystem[] fireSystems = ConfigureParticleSystems(vfxObj, maxParticles);

        GameObject lightObj = EnsureObject("FireLight", obj.transform, pos + Vector3.up * 0.8f);
        var l = EnsureComponent<Light>(lightObj);
        l.type = LightType.Point;
        l.color = color;
        l.intensity = size == FireSize.Large ? 6f : 3f;
        l.range = size == FireSize.Large ? 9f : 5f;

        var fz = EnsureComponent<FireZone>(obj);
        SetEnum(fz, "fireSize", (int)size);
        SetRefArray(fz, "fireParticles", fireSystems);
        SetRefArray(fz, "fireLights", new[] { l });
        SetRef(fz, "fireCollider", col);
        return fz;
    }

    private static void CreateSmokeZone(string name, Transform parent, Vector3 pos, SimulationManager simMgr, PlayerHealth health, FICCTFirstPersonController fps)
    {
        GameObject obj = EnsureObject(name, parent, pos);
        var col = EnsureComponent<SphereCollider>(obj);
        col.isTrigger = true;
        col.radius = 4.5f;

        GameObject vfxObj = EnsureVfxChild(obj.transform, "SmokeParticles", SmokePrefabPath, pos, 1.15f);
        ParticleSystem[] smokeSystems = ConfigureParticleSystems(vfxObj, 90);

        var sz = EnsureComponent<SmokeZone>(obj);
        SetRef(sz, "simulationManager", simMgr);
        SetRef(sz, "playerHealth", health);
        SetRef(sz, "playerController", fps);
        SetRefArray(sz, "smokeParticles", smokeSystems);
    }

    private static GameObject EnsureVfxChild(Transform parent, string childName, string prefabPath, Vector3 worldPos, float scale)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        Transform existing = parent.Find(childName);
        if (existing != null)
        {
            if (prefab != null && PrefabUtility.GetCorrespondingObjectFromSource(existing.gameObject) != prefab)
            {
                UnityEngine.Object.DestroyImmediate(existing.gameObject);
            }
            else
            {
                existing.position = worldPos;
                existing.localScale = Vector3.one * scale;
                return existing.gameObject;
            }
        }

        GameObject instance;
        if (prefab != null)
        {
            instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            instance.name = childName;
        }
        else
        {
            Debug.LogWarning("[FICCT-Int] No se encontro prefab VFX: " + prefabPath + ". Se usa ParticleSystem basico.");
            instance = new GameObject(childName);
            instance.transform.SetParent(parent, false);
            instance.AddComponent<ParticleSystem>();
        }
        instance.transform.position = worldPos;
        instance.transform.localScale = Vector3.one * scale;
        return instance;
    }

    private static ParticleSystem[] ConfigureParticleSystems(GameObject root, int maxParticles)
    {
        var systems = root.GetComponentsInChildren<ParticleSystem>(true);
        for (int i = 0; i < systems.Length; i++)
        {
            var main = systems[i].main;
            main.playOnAwake = false;
            main.maxParticles = Mathf.Min(main.maxParticles, maxParticles);
            systems[i].Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
        return systems;
    }

    private static void CreateExtinguisherPickup(string name, Transform parent, Vector3 pos, SimulationManager simMgr, ExtinguisherTool extTool)
    {
        GameObject obj = EnsureObject(name, parent, pos);
        var visual = EnsurePrimitiveChild(obj.transform, "Visual", PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.22f, 0.4f, 0.22f), new Color(0.85f, 0.12f, 0.12f));
        var col = visual.GetComponent<Collider>();
        if (col == null) col = visual.AddComponent<CapsuleCollider>();

        var pickup = EnsureComponent<ExtinguisherPickup>(obj);
        SetRef(pickup, "extinguisherTool", extTool);
        SetRef(pickup, "pickupVisual", visual);
        SetRef(pickup, "pickupCollider", col);
        SetRef(pickup, "simulationManager", simMgr);
    }

    private static void SetupEmergencySystems(SimulationManager simMgr)
    {
        // Alarma (muro este de escalera Piso 0 en X=9.0, lado pasillo)
        GameObject alarmObj = EnsureObject("AlarmButton", null, new Vector3(9.25f, 1.35f, 7.5f));
        EnsurePrimitiveChild(alarmObj.transform, "AlarmVisual", PrimitiveType.Cube, Vector3.zero, new Vector3(0.28f, 0.28f, 0.14f), new Color(0.9f, 0.1f, 0.1f));
        var alarm = EnsureComponent<AlarmButton>(alarmObj);
        SetRef(alarm, "simulationManager", simMgr);
        SetBool(alarm, "countsAsMission", true);

        // Iluminacion
        Transform lucesNormales = FindTransformInBuilding("LucesNormales");
        Transform lucesEmergencia = FindTransformInBuilding("LucesEmergencia");
        if (lucesNormales == null) Debug.LogError("[FICCT-Int] No se encontro 'LucesNormales' en FICCT_Edificio.");
        if (lucesEmergencia == null) Debug.LogError("[FICCT-Int] No se encontro 'LucesEmergencia' en FICCT_Edificio.");

        if (lucesNormales != null || lucesEmergencia != null)
        {
            GameObject lightCtrlObj = EnsureObject("EmergencyLightingController", null, Vector3.zero);
            var lightCtrl = EnsureComponent<EmergencyLightingController>(lightCtrlObj);
            SetRef(lightCtrl, "simulationManager", simMgr);
            SetRef(lightCtrl, "normalLightsRoot", lucesNormales);
            SetRef(lightCtrl, "emergencyLightsRoot", lucesEmergencia);
        }

        // Shader Graph en SenalSalida.mat + EmergencySignController
        Shader sg = AssetDatabase.LoadAssetAtPath<Shader>(ShaderGraphPath);
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(SignMaterialPath);
        if (sg == null) Debug.LogError("[FICCT-Int] No se encontro el Shader Graph: " + ShaderGraphPath);
        if (mat == null) Debug.LogError("[FICCT-Int] No se encontro el material: " + SignMaterialPath);

        if (sg != null && mat != null)
        {
            mat.shader = sg;
            mat.EnableKeyword("_EMISSION");
            EditorUtility.SetDirty(mat);
        }

        var signRenderers = new List<Renderer>();
        Transform s1 = FindTransformInBuilding("Senal_SalidaPrincipal");
        Transform s2 = FindTransformInBuilding("Senal_SalidaEmergencia");
        if (s1 == null) Debug.LogError("[FICCT-Int] No se encontro 'Senal_SalidaPrincipal' en FICCT_Edificio.");
        else if (s1.GetComponent<Renderer>() != null) signRenderers.Add(s1.GetComponent<Renderer>());

        if (s2 == null) Debug.LogError("[FICCT-Int] No se encontro 'Senal_SalidaEmergencia' en FICCT_Edificio.");
        else if (s2.GetComponent<Renderer>() != null) signRenderers.Add(s2.GetComponent<Renderer>());

        if (signRenderers.Count > 0)
        {
            GameObject signCtrlObj = EnsureObject("EmergencySignController", null, Vector3.zero);
            var signCtrl = EnsureComponent<EmergencySignController>(signCtrlObj);
            SetRef(signCtrl, "simulationManager", simMgr);
            SetRefArray(signCtrl, "signRenderers", signRenderers.ToArray());
        }
        else
        {
            Debug.LogError("[FICCT-Int] No se encontraron Renderers para las senales de salida; se omite EmergencySignController.");
        }
    }

    private static void SetupMeetingPoint(SimulationManager simMgr, Transform puntoEncuentro)
    {
        if (puntoEncuentro == null)
        {
            Debug.LogError("[FICCT-Int] No se encontro 'PuntoDeEncuentro'. Se omite MeetingPointTrigger.");
            return;
        }
        var col = EnsureComponent<BoxCollider>(puntoEncuentro.gameObject);
        col.isTrigger = true;
        col.size = new Vector3(6f, 3f, 6f);
        var trigger = EnsureComponent<MeetingPointTrigger>(puntoEncuentro.gameObject);
        SetRef(trigger, "simulationManager", simMgr);
        SetRef(trigger, "triggerCollider", col);
    }

    private static void SetupUI(SimulationManager simMgr, PlayerHealth health, FICCTFirstPersonController fps, PlayerInteraction interaction, ExtinguisherTool extTool, NPCSpawner spawner, Transform startPoint)
    {
        var es = UnityEngine.Object.FindAnyObjectByType<EventSystem>();
        if (es == null)
        {
            var esObj = new GameObject("EventSystem");
            es = esObj.AddComponent<EventSystem>();
        }
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        if (es.GetComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>() == null)
            es.gameObject.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
        if (es.GetComponent<StandaloneInputModule>() == null)
            es.gameObject.AddComponent<StandaloneInputModule>();
#endif

        GameObject canvasObj = EnsureObject("FICCT_Canvas", null, Vector3.zero);
        var canvas = EnsureComponent<Canvas>(canvasObj);
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        EnsureComponent<CanvasScaler>(canvasObj);
        EnsureComponent<GraphicRaycaster>(canvasObj);

        GameObject hudRoot = CreateUIPanel(canvasObj.transform, "HUD_Panel", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(18f, -18f), new Vector2(360f, 220f), new Color(0.08f, 0.1f, 0.14f, 0.78f));
        TMP_Text timerTxt = CreateTMP(hudRoot.transform, "TimerText", new Vector2(12, -12), new Vector2(330, 28), "Tiempo: 00:00", 20);
        TMP_Text stateTxt = CreateTMP(hudRoot.transform, "StateText", new Vector2(12, -42), new Vector2(330, 26), "ESTADO: NORMAL", 18);
        TMP_Text evacTxt = CreateTMP(hudRoot.transform, "EvacuatedText", new Vector2(12, -70), new Vector2(330, 24), "Evacuados: 0 / 24", 16);
        TMP_Text pendTxt = CreateTMP(hudRoot.transform, "PendingText", new Vector2(12, -96), new Vector2(330, 24), "Pendientes: 24", 16);
        TMP_Text trapTxt = CreateTMP(hudRoot.transform, "TrappedText", new Vector2(12, -122), new Vector2(330, 24), "Atrapados: 3", 16);
        TMP_Text healthTxt = CreateTMP(hudRoot.transform, "HealthText", new Vector2(12, -150), new Vector2(330, 24), "Salud: 100%", 16);
        TMP_Text extTxt = CreateTMP(hudRoot.transform, "ExtText", new Vector2(12, -176), new Vector2(330, 24), "Extintor: No equipado", 16);

        GameObject promptRoot = CreateUIPanel(canvasObj.transform, "InteractionPrompt", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-210f, 40f), new Vector2(420f, 44f), new Color(0f, 0f, 0f, 0.75f));
        TMP_Text promptTxt = CreateTMP(promptRoot.transform, "PromptText", new Vector2(10, -8), new Vector2(400, 28), "", 18);

        var hud = EnsureComponent<SimulationHUD>(canvasObj);
        SetRef(hud, "simulationManager", simMgr);
        SetRef(hud, "playerHealth", health);
        SetRef(hud, "playerInteraction", interaction);
        SetRef(hud, "extinguisherTool", extTool);
        SetRef(hud, "npcSpawner", spawner);
        SetRef(hud, "hudRoot", hudRoot);
        SetRef(hud, "timerText", timerTxt);
        SetRef(hud, "stateText", stateTxt);
        SetRef(hud, "evacuatedText", evacTxt);
        SetRef(hud, "pendingText", pendTxt);
        SetRef(hud, "trappedText", trapTxt);
        SetRef(hud, "healthText", healthTxt);
        SetRef(hud, "extinguisherText", extTxt);
        SetRef(hud, "interactionPromptRoot", promptRoot);
        SetRef(hud, "interactionPromptText", promptTxt);

        GameObject msgRoot = CreateUIPanel(canvasObj.transform, "MessagePanel", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-260f, -20f), new Vector2(520f, 52f), new Color(0.1f, 0.14f, 0.2f, 0.9f));
        TMP_Text msgTxt = CreateTMP(msgRoot.transform, "MessageText", new Vector2(12, -10), new Vector2(496, 32), "", 18);
        var msgUI = EnsureComponent<SimulationMessageUI>(canvasObj);
        SetRef(msgUI, "simulationManager", simMgr);
        SetRef(msgUI, "extinguisherTool", extTool);
        SetRef(msgUI, "panelRoot", msgRoot);
        SetRef(msgUI, "messageText", msgTxt);
        SetRef(msgUI, "backgroundImage", msgRoot.GetComponent<Image>());

        GameObject resRoot = CreateUIPanel(canvasObj.transform, "ResultsPanel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-230f, -190f), new Vector2(460f, 380f), new Color(0.07f, 0.09f, 0.13f, 0.94f));
        TMP_Text titleTxt = CreateTMP(resRoot.transform, "TitleText", new Vector2(20, -20), new Vector2(420, 36), "SIMULACRO COMPLETADO", 24);
        TMP_Text badgeTxt = CreateTMP(resRoot.transform, "BadgeText", new Vector2(20, -60), new Vector2(420, 28), "EXITO", 20);
        TMP_Text resTime = CreateTMP(resRoot.transform, "ResTime", new Vector2(20, -100), new Vector2(420, 26), "Tiempo total: 00:00", 18);
        TMP_Text resEvac = CreateTMP(resRoot.transform, "ResEvac", new Vector2(20, -132), new Vector2(420, 26), "Evacuados: 0 / 24", 18);
        TMP_Text resPend = CreateTMP(resRoot.transform, "ResPend", new Vector2(20, -164), new Vector2(420, 26), "Pendientes: 24", 18);
        TMP_Text resSaved = CreateTMP(resRoot.transform, "ResSaved", new Vector2(20, -196), new Vector2(420, 26), "Personas salvadas: 0 / 3", 18);
        TMP_Text resMiss = CreateTMP(resRoot.transform, "ResMiss", new Vector2(20, -228), new Vector2(420, 26), "Misiones cumplidas: 0 / 2", 18);

        GameObject btnObj = CreateUIPanel(resRoot.transform, "RetryButton", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-100f, 24f), new Vector2(200f, 48f), new Color(0.18f, 0.55f, 0.85f, 1f));
        var retryBtn = EnsureComponent<Button>(btnObj);
        CreateTMP(btnObj.transform, "Label", new Vector2(20, -10), new Vector2(160, 28), "Reintentar", 20);

        var resUI = EnsureComponent<SimulationResultsUI>(canvasObj);
        SetRef(resUI, "simulationManager", simMgr);
        SetRef(resUI, "playerHealth", health);
        SetRef(resUI, "playerController", fps);
        SetRef(resUI, "playerStartPoint", startPoint);
        SetRef(resUI, "npcSpawner", spawner);
        SetRef(resUI, "resultsPanelRoot", resRoot);
        SetRef(resUI, "titleText", titleTxt);
        SetRef(resUI, "statusBadgeText", badgeTxt);
        SetRef(resUI, "timeText", resTime);
        SetRef(resUI, "evacuatedText", resEvac);
        SetRef(resUI, "pendingText", resPend);
        SetRef(resUI, "rescuedText", resSaved);
        SetRef(resUI, "missionsText", resMiss);
        SetRef(resUI, "panelAccentImage", resRoot.GetComponent<Image>());
        SetRef(resUI, "retryButton", retryBtn);
    }

    private static GameObject CreateUIPanel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 size, Color color)
    {
        Transform existing = parent.Find(name);
        GameObject obj = existing != null ? existing.gameObject : new GameObject(name);
        obj.transform.SetParent(parent, false);
        var rt = EnsureComponent<RectTransform>(obj);
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = new Vector2(0f, 1f);
        if (anchorMin.x == 0.5f && anchorMax.x == 0.5f && anchorMin.y == 0f) rt.pivot = new Vector2(0f, 0f);
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = size;
        var img = EnsureComponent<Image>(obj);
        img.color = color;
        return obj;
    }

    private static TMP_Text CreateTMP(Transform parent, string name, Vector2 pos, Vector2 size, string text, float fontSize)
    {
        Transform existing = parent.Find(name);
        GameObject obj = existing != null ? existing.gameObject : new GameObject(name);
        obj.transform.SetParent(parent, false);
        var rt = EnsureComponent<RectTransform>(obj);
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        var tmp = EnsureComponent<TextMeshProUGUI>(obj);
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.color = Color.white;
        return tmp;
    }

    private static GameObject EnsurePrimitiveChild(Transform parent, string name, PrimitiveType type, Vector3 localPos, Vector3 localScale, Color color)
    {
        Transform t = parent.Find(name);
        GameObject obj = t != null ? t.gameObject : GameObject.CreatePrimitive(type);
        obj.name = name;
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = localPos;
        obj.transform.localScale = localScale;
        var r = obj.GetComponent<Renderer>();
        if (r != null)
        {
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            mat.color = color;
            r.sharedMaterial = mat;
        }
        return obj;
    }

    private static Transform FindTransformInBuilding(string childName)
    {
        var bldg = GameObject.Find("FICCT_Edificio");
        if (bldg == null) return GameObject.Find(childName)?.transform;
        foreach (var t in bldg.GetComponentsInChildren<Transform>(true))
            if (t.name == childName) return t;
        return GameObject.Find(childName)?.transform;
    }

    private static Vector3 SampleOnNavMesh(Vector3 pos, float radius)
    {
        NavMeshHit hit;
        return NavMesh.SamplePosition(pos, out hit, radius, NavMesh.AllAreas) ? hit.position : pos;
    }

    private static Transform EnsureEmpty(string name, Transform parent, Vector3 pos, Quaternion rot)
    {
        GameObject obj = EnsureObject(name, parent, pos);
        obj.transform.rotation = rot;
        return obj.transform;
    }

    private static GameObject EnsureObject(string name, Transform parent, Vector3 pos)
    {
        Transform existing = parent != null ? parent.Find(name) : GameObject.Find(name)?.transform;
        GameObject obj = existing != null ? existing.gameObject : new GameObject(name);
        if (parent != null) obj.transform.SetParent(parent, true);
        obj.transform.position = pos;
        return obj;
    }

    private static T EnsureComponent<T>(GameObject obj) where T : Component
    {
        T c = obj.GetComponent<T>();
        return c != null ? c : obj.AddComponent<T>();
    }

    private static void SetRef(UnityEngine.Object target, string propName, UnityEngine.Object value)
    {
        var so = new SerializedObject(target);
        var p = so.FindProperty(propName);
        if (p != null) { p.objectReferenceValue = value; so.ApplyModifiedProperties(); }
    }

    private static void SetRefArray(UnityEngine.Object target, string propName, UnityEngine.Object[] values)
    {
        var so = new SerializedObject(target);
        var p = so.FindProperty(propName);
        if (p != null && values != null)
        {
            p.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
                p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            so.ApplyModifiedProperties();
        }
    }

    private static void SetInt(UnityEngine.Object target, string propName, int val)
    {
        var so = new SerializedObject(target);
        var p = so.FindProperty(propName);
        if (p != null) { p.intValue = val; so.ApplyModifiedProperties(); }
    }

    private static void SetFloat(UnityEngine.Object target, string propName, float val)
    {
        var so = new SerializedObject(target);
        var p = so.FindProperty(propName);
        if (p != null) { p.floatValue = val; so.ApplyModifiedProperties(); }
    }

    private static void SetBool(UnityEngine.Object target, string propName, bool val)
    {
        var so = new SerializedObject(target);
        var p = so.FindProperty(propName);
        if (p != null) { p.boolValue = val; so.ApplyModifiedProperties(); }
    }

    private static void SetEnum(UnityEngine.Object target, string propName, int val)
    {
        var so = new SerializedObject(target);
        var p = so.FindProperty(propName);
        if (p != null) { p.enumValueIndex = val; so.ApplyModifiedProperties(); }
    }
}
