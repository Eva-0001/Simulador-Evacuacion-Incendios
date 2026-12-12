// Assets/Editor/FICCTNavMeshBakeAndValidate.cs
// Configura FICCT_Navigation, aplica exclusiones/modificadores NavMesh, hornea NavMeshData
// exclusivamente en EscenaPrincipal_FICCT.unity y valida rutas entre Piso_0..Piso_4 y salidas.
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

public static class FICCTNavMeshBakeAndValidate
{
    const string AuthorizedScenePath = "Assets/Scenes/EscenaPrincipal_FICCT.unity";

    [MenuItem("FICCT/Navegacion/1. Configurar, Hornear y Validar NavMesh")]
    public static void ConfigureBakeAndValidate()
    {
        var scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || !string.Equals(scene.path, AuthorizedScenePath, StringComparison.OrdinalIgnoreCase))
        {
            Debug.LogError("[FICCT-Nav] Operacion bloqueada. Abre primero la escena autorizada: " + AuthorizedScenePath + " (actual: " + scene.path + ").");
            return;
        }

        var navObj = GameObject.Find("FICCT_Navigation");
        if (navObj == null)
        {
            Debug.LogError("[FICCT-Nav] No se encontro el objeto FICCT_Navigation en la escena.");
            return;
        }

        var surface = navObj.GetComponent<NavMeshSurface>();
        if (surface == null) surface = navObj.AddComponent<NavMeshSurface>();

        var setup = navObj.GetComponent<FICCTNavMeshSetup>();
        if (setup == null) setup = navObj.AddComponent<FICCTNavMeshSetup>();

        // 1. Configurar NavMeshSurface para PhysicsColliders y voxelizacion fina para escaleras/puertas
        setup.ConfigureSurface();

        // 2. Aplicar NavMeshModifier a objetos que deben excluirse o marcarse Not Walkable
        int ignoredCount = 0, notWalkableCount = 0;
        ApplyNavMeshModifiers(ref ignoredCount, ref notWalkableCount);

        // 3. Primer horneo para disponer de las superficies reales antes de ajustar extremos de NavMeshLink
        surface.BuildNavMesh();

        // 4. Crear/actualizar exactamente 3 NavMeshLinks bidireccionales en Piso_1, Piso_2 y Piso_3
        var linkLogs = new List<string>();
        EnsureStairNavMeshLinks(navObj.transform, surface, linkLogs);

        // 5. Re-hornear y guardar la escena autorizada
        surface.BuildNavMesh();
        EditorUtility.SetDirty(surface);
        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();
        EditorSceneManager.SaveScene(scene);

        // 6. Validar NavMeshData, enlaces, pisos 0..4, jugador y salidas
        var sb = new StringBuilder();
        sb.AppendLine("======================================================================");
        sb.AppendLine("VALIDACION POST-BAKE NAVMESH - FICCT (CON 3 NAVMESHLINKS)");
        sb.AppendLine("Escena: " + scene.path);
        sb.AppendLine("Fecha: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        sb.AppendLine("======================================================================\n");

        var settings = NavMesh.GetSettingsByID(surface.agentTypeID);
        sb.AppendLine("1. CONFIGURACION NAVMESHSURFACE");
        sb.AppendLine(" - UseGeometry: " + surface.useGeometry + " | CollectObjects: " + surface.collectObjects);
        sb.AppendLine(string.Format(" - VoxelSize={0:F3}m | TileSize={1} | AgentRadius={2:F2}m | AgentHeight={3:F2}m | MaxSlope={4:F1}° | StepHeight={5:F2}m",
            surface.voxelSize, surface.tileSize, settings.agentRadius, settings.agentHeight, settings.agentSlope, settings.agentClimb));
        sb.AppendLine(" - NavMeshData horneado: " + (surface.navMeshData != null ? surface.navMeshData.name : "NINGUNO"));
        sb.AppendLine(" - Modifiers aplicados: IgnoreFromBuild=" + ignoredCount + " | NotWalkable(mobiliario)=" + notWalkableCount);
        sb.AppendLine();

        sb.AppendLine("1B. ENLACES VERTICALES (NavMeshLink en Piso_1, Piso_2, Piso_3)");
        foreach (string line in linkLogs) sb.AppendLine(" - " + line);
        sb.AppendLine();

        // Muestra por piso
        sb.AppendLine("2. SUPERFICIE NAVEGABLE POR PISO");
        var floorSamplePoints = new Dictionary<int, Vector3>();
        for (int n = 0; n <= 4; n++)
        {
            Vector3 probe = new Vector3(13.5f, n * 3.6f + 0.05f, n == 0 ? 9.0f : 20.0f);
            NavMeshHit hit;
            bool ok = NavMesh.SamplePosition(probe, out hit, 2.0f, NavMesh.AllAreas);
            if (ok) floorSamplePoints[n] = hit.position;
            sb.AppendLine(string.Format(" - Piso_{0}: SamplePosition en {1} -> {2}",
                n, Fmt(probe), ok ? "OK en " + Fmt(hit.position) : "SIN NAVMESH CERCANO"));
        }
        sb.AppendLine();

        // Rutas entre pisos consecutivos y diagnostico de tramo de escalera
        sb.AppendLine("3. CONEXION ENTRE PLANTAS (NavMesh.CalculatePath)");
        for (int n = 0; n < 4; n++)
        {
            if (!floorSamplePoints.ContainsKey(n) || !floorSamplePoints.ContainsKey(n + 1))
            {
                sb.AppendLine(string.Format(" - Piso_{0} -> Piso_{1}: NO COMPROBABLE (falta superficie en uno de los pisos)", n, n + 1));
                continue;
            }
            var path = new NavMeshPath();
            bool calc = NavMesh.CalculatePath(floorSamplePoints[n], floorSamplePoints[n + 1], NavMesh.AllAreas, path);
            sb.AppendLine(string.Format(" - Piso_{0} -> Piso_{1}: CalculatePath={2} | Status={3} | Corners={4}",
                n, n + 1, calc, path.status, path.corners.Length));

            InspectStairBreak(sb, n, floorSamplePoints[n], floorSamplePoints[n + 1]);
        }
        if (floorSamplePoints.ContainsKey(0) && floorSamplePoints.ContainsKey(4))
        {
            var fullPath = new NavMeshPath();
            bool fullOk = NavMesh.CalculatePath(floorSamplePoints[0], floorSamplePoints[4], NavMesh.AllAreas, fullPath);
            sb.AppendLine(string.Format(" - RUTA COMPLETA Piso_0 -> Piso_4: CalculatePath={0} | Status={1} | Corners={2}",
                fullOk, fullPath.status, fullPath.corners.Length));
        }
        sb.AppendLine();

        // Jugador y salidas
        sb.AppendLine("4. JUGADOR Y RUTAS A SALIDAS");
        var player = UnityEngine.Object.FindAnyObjectByType<FICCTFirstPersonController>();
        if (player != null)
        {
            NavMeshHit pHit;
            bool pOk = NavMesh.SamplePosition(player.transform.position, out pHit, 2.0f, NavMesh.AllAreas);
            sb.AppendLine(string.Format(" - Jugador ({0}) en {1}: {2}",
                player.name, Fmt(player.transform.position), pOk ? "Sobre NavMesh en " + Fmt(pHit.position) : "FUERA DE NAVMESH"));
        }
        else
            sb.AppendLine(" - Jugador (FICCTFirstPersonController): no encontrado en escena.");

        CheckExitRoute(sb, floorSamplePoints.ContainsKey(0) ? floorSamplePoints[0] : new Vector3(13.5f, 0.05f, 9f), "SalidaPrincipal");
        CheckExitRoute(sb, floorSamplePoints.ContainsKey(0) ? floorSamplePoints[0] : new Vector3(13.5f, 0.05f, 9f), "SalidaEmergencia");
        CheckExitRoute(sb, floorSamplePoints.ContainsKey(0) ? floorSamplePoints[0] : new Vector3(13.5f, 0.05f, 9f), "PuntoDeEncuentro");

        string projectRoot = Directory.GetParent(Application.dataPath).FullName;
        string outPath = Path.Combine(projectRoot, "Validacion_NavMesh_EscenaPrincipal_FICCT_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".txt");
        File.WriteAllText(outPath, sb.ToString(), Encoding.UTF8);

        Debug.Log("[FICCT-Nav] Horneo y validacion completados. Informe guardado en: " + outPath);
        EditorUtility.RevealInFinder(outPath);
    }

    static void ApplyNavMeshModifiers(ref int ignoredCount, ref int notWalkableCount)
    {
        var player = UnityEngine.Object.FindAnyObjectByType<FICCTFirstPersonController>();
        if (player != null)
        {
            SetIgnoreModifier(player.gameObject, true);
            ignoredCount++;
        }

        var building = GameObject.Find("FICCT_Edificio");
        if (building == null) return;

        string[] ignoreGroups = { "Fachada_Frontal", "Techo", "LucesNormales", "LucesEmergencia", "Marcadores" };
        foreach (string gName in ignoreGroups)
        {
            var t = building.transform.Find(gName);
            if (t != null) { SetIgnoreModifier(t.gameObject, true); ignoredCount++; }
        }

        int notWalkableArea = NavMesh.GetAreaFromName("Not Walkable");
        if (notWalkableArea < 0) notWalkableArea = 1;

        foreach (var t in building.GetComponentsInChildren<Transform>(true))
        {
            string n = t.name;
            if (n.StartsWith("Reticula_Lateral_"))
            {
                SetIgnoreModifier(t.gameObject, true);
                ignoredCount++;
            }
            else if (n == "Mobiliario" || n == "Mobiliario_Biblioteca" || n == "Area_Estudio" ||
                     n.StartsWith("Bancas_") || n.StartsWith("Sala_Estudio_"))
            {
                SetAreaModifier(t.gameObject, notWalkableArea, true);
                notWalkableCount++;
            }
        }
    }

    static void SetIgnoreModifier(GameObject go, bool affectChildren)
    {
        var mod = go.GetComponent<NavMeshModifier>();
        if (mod == null) mod = go.AddComponent<NavMeshModifier>();
        mod.ignoreFromBuild = true;
        mod.applyToChildren = affectChildren;
        EditorUtility.SetDirty(mod);
    }

    static void SetAreaModifier(GameObject go, int area, bool affectChildren)
    {
        var mod = go.GetComponent<NavMeshModifier>();
        if (mod == null) mod = go.AddComponent<NavMeshModifier>();
        mod.ignoreFromBuild = false;
        mod.overrideArea = true;
        mod.area = area;
        mod.applyToChildren = affectChildren;
        EditorUtility.SetDirty(mod);
    }

    static void CheckExitRoute(StringBuilder sb, Vector3 fromPos, string targetName)
    {
        var go = GameObject.Find(targetName);
        if (go == null) { sb.AppendLine(" - Ruta hacia " + targetName + ": objeto no encontrado."); return; }

        NavMeshHit hit;
        if (!NavMesh.SamplePosition(go.transform.position, out hit, 3.0f, NavMesh.AllAreas))
        {
            sb.AppendLine(" - Ruta hacia " + targetName + ": sin NavMesh cerca de " + Fmt(go.transform.position));
            return;
        }

        var path = new NavMeshPath();
        bool calc = NavMesh.CalculatePath(fromPos, hit.position, NavMesh.AllAreas, path);
        sb.AppendLine(string.Format(" - Ruta hacia {0}: CalculatePath={1} | Status={2} | Corners={3}",
            targetName, calc, path.status, path.corners.Length));
    }

    static void InspectStairBreak(StringBuilder sb, int n, Vector3 lowFloorPt, Vector3 highFloorPt)
    {
        var stepGo = GameObject.Find("Huella_A_P" + n + "_1");
        if (stepGo == null) return;
        var col = stepGo.GetComponent<Collider>();
        if (col == null) return;

        NavMeshHit stepHit;
        if (!NavMesh.SamplePosition(new Vector3(col.bounds.center.x, col.bounds.max.y, col.bounds.center.z), out stepHit, 1.5f, NavMesh.AllAreas))
        {
            sb.AppendLine(string.Format("   [Diagnostico P{0}] Huella_A_P{0}_1 sin NavMesh encima (Bounds X=[{1:F2}..{2:F2}] Z=[{3:F2}..{4:F2}] Y={5:F2}).",
                n, col.bounds.min.x, col.bounds.max.x, col.bounds.min.z, col.bounds.max.z, col.bounds.max.y));
            return;
        }

        var pToStep = new NavMeshPath();
        var pStepToHigh = new NavMeshPath();
        NavMesh.CalculatePath(lowFloorPt, stepHit.position, NavMesh.AllAreas, pToStep);
        NavMesh.CalculatePath(stepHit.position, highFloorPt, NavMesh.AllAreas, pStepToHigh);
        sb.AppendLine(string.Format("   [Diagnostico P{0}] Huella_A_P{0}_1 X=[{1:F2}..{2:F2}] Z=[{3:F2}..{4:F2}] | Piso_{0}->Escalon={5} | Escalon->Piso_{6}={7}",
            n, col.bounds.min.x, col.bounds.max.x, col.bounds.min.z, col.bounds.max.z, pToStep.status, n + 1, pStepToHigh.status));
    }

    static void EnsureStairNavMeshLinks(Transform navRoot, NavMeshSurface surface, List<string> logs)
    {
        const string containerName = "Stair_NavMeshLinks";
        var existing = navRoot.Find(containerName);
        if (existing != null) UnityEngine.Object.DestroyImmediate(existing.gameObject);

        var container = new GameObject(containerName).transform;
        container.SetParent(navRoot, false);
        container.position = Vector3.zero;

        for (int n = 1; n <= 3; n++)
        {
            var stepGo = GameObject.Find("Huella_A_P" + n + "_1");
            if (stepGo == null)
            {
                logs.Add("Piso_" + n + ": [ERROR] No se encontro Huella_A_P" + n + "_1.");
                continue;
            }
            var stepCol = stepGo.GetComponent<Collider>();
            if (stepCol == null)
            {
                logs.Add("Piso_" + n + ": [ERROR] Huella_A_P" + n + "_1 no tiene Collider.");
                continue;
            }

            Vector3 slabProbe = new Vector3(9.35f, n * 3.60f, stepCol.bounds.center.z);
            Vector3 stepProbe = new Vector3(stepCol.bounds.center.x, stepCol.bounds.max.y, stepCol.bounds.center.z);

            NavMeshHit startHit, endHit;
            bool okStart = NavMesh.SamplePosition(slabProbe, out startHit, 1.5f, NavMesh.AllAreas);
            bool okEnd = NavMesh.SamplePosition(stepProbe, out endHit, 1.5f, NavMesh.AllAreas);
            if (!okStart || !okEnd)
            {
                logs.Add(string.Format("Piso_{0}: [ERROR] SamplePosition fallo (Losa={1}, Escalon={2}).", n, okStart, okEnd));
                continue;
            }

            RaycastHit wallHit;
            bool blockedByWall = Physics.Linecast(startHit.position + Vector3.up * 0.6f, endHit.position + Vector3.up * 0.6f, out wallHit);

            var linkObj = new GameObject("NavMeshLink_Piso_" + n);
            linkObj.transform.SetParent(container, false);
            linkObj.transform.position = startHit.position;

            var link = linkObj.AddComponent<NavMeshLink>();
            link.agentTypeID = surface.agentTypeID;
            link.bidirectional = true;
            link.width = 3.20f;
            link.autoUpdate = false;
            link.startPoint = Vector3.zero;
            link.endPoint = endHit.position - startHit.position;
            link.UpdateLink();
            EditorUtility.SetDirty(link);

            logs.Add(string.Format("NavMeshLink_Piso_{0}: Start={1} -> End={2} | Width={3:F2}m | Bidir=True | Obstruido={4}",
                n, Fmt(startHit.position), Fmt(endHit.position), link.width, blockedByWall ? "SI (" + wallHit.collider.name + ")" : "NO"));
        }
    }

    static string Fmt(Vector3 v) { return string.Format("({0:F2}, {1:F2}, {2:F2})", v.x, v.y, v.z); }
}
