// Assets/Editor/FICCTSceneNavigationAudit.cs
// Auditoria estrictamente de solo lectura para preparar el sistema NavMesh de la escena activa FICCT.
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

public static class FICCTSceneNavigationAudit
{
    struct Stats
    {
        public int objects, active, inactive, renderers, filters, colliders, activePhysColliders, triggers, statics;
    }

    struct ColliderSample
    {
        public string path;
        public Bounds bounds;
        public string typeName;
    }

    [MenuItem("FICCT/Auditoria/Inspeccionar Escena para NavMesh")]
    public static void RunAudit()
    {
        var scene = SceneManager.GetActiveScene();
        if (!scene.IsValid())
        {
            Debug.LogError("[FICCT-Audit] No hay una escena activa valida.");
            return;
        }

        var sb = new StringBuilder();
        sb.AppendLine("======================================================================");
        sb.AppendLine("AUDITORIA DE NAVEGACION NAVMESH - FICCT (SOLO LECTURA)");
        sb.AppendLine("Escena activa: " + scene.name + " (" + scene.path + ")");
        sb.AppendLine("Fecha: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        sb.AppendLine("======================================================================\n");

        // ------------------------------------------------------------------
        // SECCION A: RESULTADOS COMPROBADOS DIRECTAMENTE EN ESCENA
        // ------------------------------------------------------------------
        sb.AppendLine("[A. RESULTADOS COMPROBADOS EN ESCENA]\n");

        var roots = scene.GetRootGameObjects();
        var total = new Stats();
        sb.AppendLine("1. OBJETOS RAIZ EN ESCENA (" + roots.Length + ")");
        foreach (var r in roots)
        {
            var st = CollectStats(r.transform);
            Add(ref total, st);
            sb.AppendLine(string.Format(" - {0} | activo={1} | obj={2} | MR={3} | MF={4} | Col={5} (activos={6}) | Trig={7} | Static={8}",
                r.name, r.activeInHierarchy, st.objects, st.renderers, st.filters, st.colliders, st.activePhysColliders, st.triggers, st.statics));
        }
        sb.AppendLine(string.Format("TOTAL ESCENA -> Objetos={0} (Act={1}/Inact={2}) | MR={3} | MF={4} | Col={5} (Act={6}) | Trig={7} | Static={8}\n",
            total.objects, total.active, total.inactive, total.renderers, total.filters, total.colliders, total.activePhysColliders, total.triggers, total.statics));

        // 2. Configuracion actual de NavMeshSurface
        sb.AppendLine("2. CONFIGURACION ACTUAL DE NAVMESHSURFACE");
        var navSurfaces = UnityEngine.Object.FindObjectsByType<NavMeshSurface>(FindObjectsInactive.Include);
        float refStepClimb = 0.4f;
        bool hasSurface = navSurfaces.Length > 0;

        if (!hasSurface)
        {
            sb.AppendLine(" - [!] No se encontro ningun NavMeshSurface en la escena.");
        }
        foreach (var s in navSurfaces)
        {
            var settings = NavMesh.GetSettingsByID(s.agentTypeID);
            string agentName = NavMesh.GetSettingsNameFromID(s.agentTypeID);
            refStepClimb = settings.agentClimb;

            sb.AppendLine(" - Objeto: " + GetPath(s.transform) + " | activo=" + s.gameObject.activeInHierarchy + " | enabled=" + s.enabled);
            sb.AppendLine("   AgentType: " + agentName + " (ID=" + s.agentTypeID + ")");
            sb.AppendLine(string.Format("   Agent -> Radius={0:F2}m | Height={1:F2}m | MaxSlope={2:F1}° | StepHeight={3:F2}m",
                settings.agentRadius, settings.agentHeight, settings.agentSlope, settings.agentClimb));
            sb.AppendLine("   CollectObjects=" + s.collectObjects + " | UseGeometry=" + s.useGeometry +
                          " | LayerMask=" + s.layerMask.value + " | DefaultArea=" + s.defaultArea);
            sb.AppendLine("   NavMeshData horneado: " + (s.navMeshData != null ? s.navMeshData.name : "NINGUNO"));
            sb.AppendLine("   FICCTNavMeshSetup en el mismo objeto: " + (s.GetComponent<FICCTNavMeshSetup>() != null));
        }
        sb.AppendLine();

        // 3. Inspeccion recursiva de FICCT_Edificio
        var building = GameObject.Find("FICCT_Edificio");
        if (building == null)
        {
            sb.AppendLine("3. [!] No se encontro el objeto raiz FICCT_Edificio en la escena activa.\n");
        }
        else
        {
            sb.AppendLine("3. ESTRUCTURA DE FICCT_Edificio (INSPECCION RECURSIVA)");
            var floors = new List<Transform>();

            for (int i = 0; i < building.transform.childCount; i++)
            {
                var child = building.transform.GetChild(i);
                var st = CollectStats(child);
                sb.AppendLine(string.Format(" - {0} | Obj={1} (Act={2}/Inact={3}) | MR={4} | MF={5} | Col={6} (Act={7}) | Trig={8} | Static={9}",
                    child.name, st.objects, st.active, st.inactive, st.renderers, st.filters, st.colliders, st.activePhysColliders, st.triggers, st.statics));

                if (child.name.StartsWith("Piso_"))
                    floors.Add(child);
            }

            // Ordenar plantas numericamente por el sufijo de Piso_0 a Piso_4 antes de analizarlas
            floors.Sort((a, b) => ParseFloorIndex(a.name).CompareTo(ParseFloorIndex(b.name)));
            foreach (var fl in floors)
            {
                sb.AppendLine("   > Detalle " + fl.name + ":");
                AppendFloorRecursiveSummary(sb, fl);
            }
            sb.AppendLine();

            // 4. Comprobacion de escaleras e indicios geometricos preliminares
            sb.AppendLine("4. AUDITORIA DE ESCALERAS E INDICIOS GEOMETRICOS PRELIMINARES (Piso_0..Piso_4)");
            var estimates = new List<string>();
            InspectFloorsVerticalGeometry(sb, floors, hasSurface, refStepClimb, estimates);
            sb.AppendLine();

            // 5. Marcadores y salidas
            sb.AppendLine("5. MARCADORES, SALIDAS Y PUNTOS DE REFERENCIA");
            var markers = building.transform.Find("Marcadores");
            if (markers == null)
            {
                sb.AppendLine(" - No se encontro grupo Marcadores.");
            }
            else
            {
                for (int i = 0; i < markers.childCount; i++)
                {
                    var m = markers.GetChild(i);
                    if (m.name == "NPC_Spawns" || m.name == "Waypoints")
                        sb.AppendLine(" - " + m.name + ": " + m.childCount + " nodos hijos");
                    else
                    {
                        var stM = CollectStats(m);
                        sb.AppendLine(string.Format(" - {0} | pos={1} | ColAct={2} | Trig={3}",
                            m.name, FmtV(m.position), stM.activePhysColliders, stM.triggers));
                    }
                }
            }
            sb.AppendLine();

            // ------------------------------------------------------------------
            // SECCION B: INDICIOS GEOMETRICOS Y ESTIMACIONES PRELIMINARES
            // ------------------------------------------------------------------
            sb.AppendLine("[B. INDICIOS GEOMETRICOS Y ESTIMACIONES PRELIMINARES (NO SON CONEXION COMPROBADA)]\n");
            if (estimates.Count == 0)
                sb.AppendLine(" - Sin observaciones preliminares adicionales.");
            else
                foreach (var e in estimates) sb.AppendLine(" - " + e);

            sb.AppendLine("\n - Criterio preliminar de inclusion/exclusion segun colliders observados:");
            sb.AppendLine("   * Candidatos a incluir: objetos con Colliders activos (losas, muros, peldanos/descansos, muebles con collider, terreno).");
            sb.AppendLine("   * Candidatos a excluir: objetos con Col=0 (baldosas visuales, molduras decorativas, luces, hojas de puertas abiertas sin collider).");
        }

        string projectRoot = Directory.GetParent(Application.dataPath).FullName;
        string baseName = "Auditoria_NavMesh_" + SanitizeFileName(scene.name) + "_" + DateTime.Now.ToString("yyyyMMdd_HHmmss");
        string outPath = Path.Combine(projectRoot, baseName + ".txt");
        int suffix = 1;
        while (File.Exists(outPath))
            outPath = Path.Combine(projectRoot, baseName + "_" + (suffix++) + ".txt");

        File.WriteAllText(outPath, sb.ToString(), Encoding.UTF8);
        Debug.Log("[FICCT-Audit] Auditoria de solo lectura completada. Informe unico guardado en: " + outPath);
        EditorUtility.RevealInFinder(outPath);
    }

    static int ParseFloorIndex(string name)
    {
        int idx;
        if (name.StartsWith("Piso_") && int.TryParse(name.Substring(5), out idx))
            return idx;
        return int.MaxValue;
    }

    static void AppendFloorRecursiveSummary(StringBuilder sb, Transform floor)
    {
        var allTransforms = floor.GetComponentsInChildren<Transform>(true);
        int furnitureWithCol = 0, furnitureWithoutCol = 0;
        int stairObjs = 0, stairActiveCols = 0, slabCols = 0;
        var elevatorNames = new List<string>();
        var directRooms = new List<string>();

        for (int i = 0; i < floor.childCount; i++)
        {
            var c = floor.GetChild(i);
            if (c.name.IndexOf("Ascensor", StringComparison.OrdinalIgnoreCase) >= 0)
                elevatorNames.Add(c.name + "@" + FmtV(c.position));
            else if (c.childCount > 0 && !c.name.StartsWith("Pavimento_") && !c.name.StartsWith("Reticula_") &&
                     !c.name.StartsWith("Bancas_") && !c.name.StartsWith("Sala_Estudio_") && !c.name.StartsWith("Cerramiento_"))
                directRooms.Add(c.name);
        }

        foreach (var t in allTransforms)
        {
            if (t == floor) continue;
            string n = t.name;
            bool hasActiveCol = HasActiveNonTriggerCollider(t.gameObject);

            if (IsStairName(n))
            {
                stairObjs++;
                if (hasActiveCol) stairActiveCols++;
            }
            if (n.StartsWith("Losa_") && hasActiveCol) slabCols++;

            if (IsFurnitureLeaf(n))
            {
                if (hasActiveCol) furnitureWithCol++;
                else furnitureWithoutCol++;
            }
        }

        sb.AppendLine(string.Format("     [Comprobado] Nodos={0} | AmbientesDir={1} | LosasConCol={2} | ElemEscalera={3} (ColActivos={4})",
            allTransforms.Length - 1, directRooms.Count, slabCols, stairObjs, stairActiveCols));
        sb.AppendLine(string.Format("     [Comprobado] Mobiliario inspeccionado -> ConColliderActivo={0} | SinCollider={1}",
            furnitureWithCol, furnitureWithoutCol));
        if (directRooms.Count > 0)
            sb.AppendLine("     Ambientes directos: " + string.Join(", ", directRooms));
        if (elevatorNames.Count > 0)
            sb.AppendLine("     Ascensores detectados: " + string.Join("; ", elevatorNames));
    }

    static void InspectFloorsVerticalGeometry(StringBuilder sb, List<Transform> floors, bool hasSurface,
        float refStepClimb, List<string> estimates)
    {
        var floorSlabs = new Dictionary<string, List<ColliderSample>>();
        var floorStairs = new Dictionary<string, List<ColliderSample>>();

        foreach (var fl in floors)
        {
            var slabs = new List<ColliderSample>();
            var stairs = new List<ColliderSample>();
            var cols = fl.GetComponentsInChildren<Collider>(true);

            foreach (var col in cols)
            {
                if (!col.enabled || col.isTrigger || !col.gameObject.activeInHierarchy) continue;
                string n = col.gameObject.name;
                var sample = new ColliderSample { path = GetPath(col.transform), bounds = col.bounds, typeName = col.GetType().Name };

                if (n.StartsWith("Losa_") || n == "Terreno")
                    slabs.Add(sample);
                else if (IsStairName(n))
                    stairs.Add(sample);
            }

            floorSlabs[fl.name] = slabs;
            floorStairs[fl.name] = stairs;

            if (stairs.Count == 0)
            {
                sb.AppendLine(" - " + fl.name + ": 0 colliders de escalera/rampa activos encontrados.");
                continue;
            }

            float minY = float.MaxValue, maxY = float.MinValue;
            float minX = float.MaxValue, maxX = float.MinValue;
            float minZ = float.MaxValue, maxZ = float.MinValue;
            var stepTops = new List<float>();
            Vector3 sampleSize = Vector3.zero;
            bool hasStepSample = false;

            foreach (var s in stairs)
            {
                minY = Mathf.Min(minY, s.bounds.min.y);
                maxY = Mathf.Max(maxY, s.bounds.max.y);
                minX = Mathf.Min(minX, s.bounds.min.x);
                maxX = Mathf.Max(maxX, s.bounds.max.x);
                minZ = Mathf.Min(minZ, s.bounds.min.z);
                maxZ = Mathf.Max(maxZ, s.bounds.max.z);
                if (s.path.IndexOf("Huella", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    stepTops.Add(s.bounds.max.y);
                    if (!hasStepSample) { sampleSize = s.bounds.size; hasStepSample = true; }
                }
            }

            sb.AppendLine(string.Format(" - {0}: {1} colliders de escalera activos | Bounds X=[{2:F2}..{3:F2}] Y=[{4:F2}..{5:F2}] Z=[{6:F2}..{7:F2}]",
                fl.name, stairs.Count, minX, maxX, minY, maxY, minZ, maxZ));

            if (stepTops.Count >= 2)
            {
                stepTops.Sort();
                float riseSum = 0f;
                int riseCount = 0;
                for (int i = 1; i < stepTops.Count; i++)
                {
                    float diff = stepTops[i] - stepTops[i - 1];
                    if (diff > 0.02f && diff < 0.50f) { riseSum += diff; riseCount++; }
                }
                if (riseCount > 0)
                {
                    float avgRise = riseSum / riseCount;
                    sb.AppendLine(string.Format("   [Comprobado] Peldanos={0} | DeltaY prom={1:F3}m | Tamano bounds muestra=({2:F2} x {3:F2} x {4:F2})m | Pendiente: no determinada (requiere comprobar orientacion del tramo)",
                        stepTops.Count, avgRise, sampleSize.x, sampleSize.y, sampleSize.z));
                    if (hasSurface)
                        estimates.Add(string.Format("{0}: [Indicio preliminar] DeltaY medio entre peldanos ({1:F2}m) vs StepHeight NavMesh ({2:F2}m); transitabilidad real depende de horneado.",
                            fl.name, avgRise, refStepClimb));
                }
            }
        }

        // Indicios geometricos preliminares por cercania de Bounds (no constituye conexion fisica comprobada)
        for (int i = 0; i < floors.Count - 1; i++)
        {
            string fLow = floors[i].name;
            string fHigh = floors[i + 1].name;
            var stairsLow = floorStairs[fLow];
            var slabsHigh = floorSlabs[fHigh];

            int boundsProximities = 0;
            bool slabIntersectsStairVolume = false;
            Bounds stairTotal = new Bounds();
            bool hasStairTotal = false;

            foreach (var st in stairsLow)
            {
                if (!hasStairTotal) { stairTotal = st.bounds; hasStairTotal = true; }
                else stairTotal.Encapsulate(st.bounds);

                foreach (var sl in slabsHigh)
                {
                    bool xzOverlap = st.bounds.max.x >= sl.bounds.min.x - 0.15f && st.bounds.min.x <= sl.bounds.max.x + 0.15f &&
                                     st.bounds.max.z >= sl.bounds.min.z - 0.15f && st.bounds.min.z <= sl.bounds.max.z + 0.15f;
                    bool yNear = Mathf.Abs(st.bounds.max.y - sl.bounds.max.y) <= 0.25f;
                    if (xzOverlap && yNear) boundsProximities++;
                }
            }

            if (hasStairTotal)
            {
                Bounds innerStair = stairTotal;
                innerStair.Expand(new Vector3(-0.30f, -0.30f, -0.30f));
                foreach (var sl in slabsHigh)
                    if (sl.bounds.Intersects(innerStair)) slabIntersectsStairVolume = true;
            }

            estimates.Add(string.Format("{0} -> {1}: [Indicio geometrico preliminar] Proximidades Bounds escalera-losa={2} | Interseccion losa en volumen escalera={3} (no garantiza conexion NavMesh).",
                fLow, fHigh, boundsProximities, slabIntersectsStairVolume ? "SI" : "NO"));
        }
    }

    static bool IsStairName(string n)
    {
        return n.IndexOf("Huella", StringComparison.OrdinalIgnoreCase) >= 0 ||
               n.IndexOf("Contrahuella", StringComparison.OrdinalIgnoreCase) >= 0 ||
               n.IndexOf("Descanso", StringComparison.OrdinalIgnoreCase) >= 0 ||
               n.IndexOf("Desembarco", StringComparison.OrdinalIgnoreCase) >= 0 ||
               n.IndexOf("Rampa", StringComparison.OrdinalIgnoreCase) >= 0 ||
               n.IndexOf("Escalera", StringComparison.OrdinalIgnoreCase) >= 0;
    }

    static bool IsFurnitureLeaf(string n)
    {
        return n.StartsWith("Mesa_") || n.StartsWith("Silla_") || n.StartsWith("Banca_") ||
               n.StartsWith("Mostrador_") || n.StartsWith("PivotMesa") || n.StartsWith("PivotSilla");
    }

    static bool HasActiveNonTriggerCollider(GameObject go)
    {
        var cols = go.GetComponents<Collider>();
        for (int i = 0; i < cols.Length; i++)
            if (cols[i].enabled && !cols[i].isTrigger && go.activeInHierarchy) return true;
        return false;
    }

    static Stats CollectStats(Transform t)
    {
        var s = new Stats();
        s.objects = 1;
        if (t.gameObject.activeInHierarchy) s.active = 1; else s.inactive = 1;
        if (t.GetComponent<MeshRenderer>() != null) s.renderers = 1;
        if (t.GetComponent<MeshFilter>() != null) s.filters = 1;
        var cols = t.GetComponents<Collider>();
        foreach (var c in cols)
        {
            if (c.isTrigger) s.triggers++;
            else
            {
                s.colliders++;
                if (c.enabled && t.gameObject.activeInHierarchy) s.activePhysColliders++;
            }
        }
        if (t.gameObject.isStatic) s.statics = 1;

        for (int i = 0; i < t.childCount; i++) Add(ref s, CollectStats(t.GetChild(i)));
        return s;
    }

    static void Add(ref Stats a, Stats b)
    {
        a.objects += b.objects; a.active += b.active; a.inactive += b.inactive;
        a.renderers += b.renderers; a.filters += b.filters;
        a.colliders += b.colliders; a.activePhysColliders += b.activePhysColliders;
        a.triggers += b.triggers; a.statics += b.statics;
    }

    static string SanitizeFileName(string name)
    {
        foreach (char c in Path.GetInvalidFileNameChars()) name = name.Replace(c, '_');
        return name;
    }

    static string FmtV(Vector3 v) { return string.Format("({0:F2}, {1:F2}, {2:F2})", v.x, v.y, v.z); }
    static string GetPath(Transform t) { return t.parent == null ? t.name : GetPath(t.parent) + "/" + t.name; }
}