// Assets/Editor/FICCTBuildingGenerator.cs
// Generador maestro consolidado del edificio FICCT (Unity 6.4 + URP 17.4.0 + AI Navigation).
// Construye la version arquitectonica definitiva completa (planta baja + 4 pisos, fachada frontal,
// cerramiento bajo escalera, acceso centrado en X = 12.5, exteriores y marcadores de evacuacion).
// Unidades: metros. X = este, Z = norte, Y = arriba. Origen = esquina SO del edificio.
using System.Collections.Generic;
using Unity.AI.Navigation;
using Unity.AI.Navigation.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

public static class FICCTBuildingGenerator
{
    #region 1. Configuración y dimensiones

    const string BuildingRootName = "FICCT_Edificio";
    const string FacadeRootName = "Fachada_Frontal";
    const string UnderStairGroupName = "Cerramiento_BajoEscalera";
    const string MaterialsRootFolder = "Assets/Materiales";
    const string MaterialsFolder = "Assets/Materiales/FICCT";

    // Dimensiones generales y arquitectonicas del edificio
    const float FH = 3.6f;           // altura entre pisos
    const float SLAB = 0.3f;         // grosor de losa
    internal const float WallHeight = 3.3f;
    const float WALL_H = WallHeight; // altura de muros
    const float WT = 0.2f;           // grosor de muros
    internal const float DoorWidth = 1.2f;
    const float DOOR_W = DoorWidth;  // ancho de puerta estandar
    const float DOOR_H = 2.2f;       // alto de puerta estandar
    const float W = 25f;             // ancho total del edificio (X: 0..25)
    const float L = 37.5f;           // largo total del edificio (Z: 0..37.5)
    const bool ROOM_LIGHTS = true;   // luz puntual por ambiente
    const int LAB_FLOOR = 2;         // piso donde "Aula extra D" es Laboratorio de Computacion

    // Parametros de fachada frontal y acceso principal centrado
    const float CentralX = W * 0.5f;   // 12.5 m: eje central exacto del edificio
    const float EntranceHalfW = 3.8f;  // 7.6 m de abertura libre (X: 8.7..16.3)
    const float PorticoPillarW = 0.9f; // pilares del portico en X: 7.8..8.7 y 16.3..17.2
    const float ZWallFront = -0.10f;   // cara exterior del plano de muros en Z = 0
    const float ZGap = 0.01f;          // separacion minima para evitar Z-fighting

    struct R
    {
        public float x0, z0, x1, z1;
        public R(float a, float b, float c, float d) { x0 = a; z0 = b; x1 = c; z1 = d; }
        public float Cx { get { return (x0 + x1) * 0.5f; } }
        public float Cz { get { return (z0 + z1) * 0.5f; } }
    }

    class Room
    {
        public string name, type;
        public R r;
        public char door;
        public float dc, dw;
    }

    static Room Rm(string n, R r, string type, char door = ' ', float dc = float.NaN, float dw = DOOR_W)
    {
        return new Room { name = n, r = r, type = type, door = door, dc = dc, dw = dw };
    }

    // Conversion plano en pixeles -> metros (0.02 m/px, ajustado a cuadricula de 0.5 m)
    static float Sn(float v) { return Mathf.Round(v * 2f) / 2f; }
    static R P(float x1, float y1, float x2, float y2)
    {
        return new R(Sn((x1 - 40f) * 0.02f), Sn((2005f - y2) * 0.02f), Sn((x2 - 40f) * 0.02f), Sn((2005f - y1) * 0.02f));
    }

    static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();
    static Transform root, markers, spawns, waypoints, lightsN, lightsE;

    #endregion

    #region 2. Materiales

    static Material M(string name, Color c, bool emissive = false)
    {
        return GetOrCreateMaterial(name, c, emissive, 0.1f, 0f);
    }

    internal static Material GetOrCreateMaterial(string name, Color c, bool emissive = false, float smoothness = 0.1f, float metallic = 0f)
    {
        Material cached;
        if (mats.TryGetValue(name, out cached) && cached != null) return cached;

        if (!AssetDatabase.IsValidFolder(MaterialsRootFolder))
            AssetDatabase.CreateFolder("Assets", "Materiales");
        if (!AssetDatabase.IsValidFolder(MaterialsFolder))
            AssetDatabase.CreateFolder(MaterialsRootFolder, "FICCT");

        var urpLit = Shader.Find("Universal Render Pipeline/Lit");
        var sh = urpLit != null ? urpLit : Shader.Find("Standard");
        if (sh == null)
        {
            Debug.LogError("[FICCT] No se encontro el shader 'Universal Render Pipeline/Lit' ni 'Standard'.");
            return null;
        }

        string path = MaterialsFolder + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(sh);
            AssetDatabase.CreateAsset(m, path);
        }
        else if (urpLit != null && m.shader != urpLit)
        {
            m.shader = urpLit;
        }

        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Color")) m.SetColor("_Color", c);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
        if (emissive)
        {
            m.EnableKeyword("_EMISSION");
            if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", c * 1.5f);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }

        EditorUtility.SetDirty(m);
        mats[name] = m;
        return m;
    }

    static Material FloorMat(string type)
    {
        switch (type)
        {
            case "aula": return M("Piso_Aula", new Color(1f, 0.95f, 0.78f));
            case "lab": return M("Piso_Lab", new Color(0.75f, 0.95f, 0.85f));
            case "servicio": return M("Piso_Servicio", new Color(0.9f, 0.96f, 0.88f));
            case "bano": return M("Piso_Bano", new Color(0.85f, 0.92f, 0.98f));
            case "especial": return M("Piso_Especial", new Color(0.94f, 0.88f, 0.94f));
            case "terraza": return M("Piso_Terraza", new Color(0.9f, 0.85f, 0.75f));
            default: return M("Piso_Otro", new Color(0.8f, 0.8f, 0.8f));
        }
    }

    static Material WallMat() => M("Muro", new Color(0.92f, 0.92f, 0.9f));
    static Material FacadeWhiteMat() => GetOrCreateMaterial("Fachada_Blanco", new Color(0.94f, 0.94f, 0.93f), false, 0.15f, 0f);
    static Material FacadeFrameGrayMat() => GetOrCreateMaterial("Fachada_MarcoGris", new Color(0.83f, 0.84f, 0.84f), false, 0.12f, 0f);
    static Material FacadeDarkGlassMat() => GetOrCreateMaterial("Fachada_VidrioOscuro", new Color(0.09f, 0.11f, 0.13f), false, 0.75f, 0.15f);
    static Material FacadeDarkMetalMat() => GetOrCreateMaterial("Fachada_BarandaOscura", new Color(0.14f, 0.15f, 0.16f), false, 0.45f, 0.35f);

    #endregion

    #region 3. Geometría auxiliar

    static Transform NewGroup(string n, Transform parent = null)
    {
        var t = new GameObject(n).transform;
        t.SetParent(parent != null ? parent : root, false);
        return t;
    }

    internal static GameObject Box(Transform p, string n, Vector3 c, Vector3 s, Material m, bool collider = true)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name = n;
        g.transform.SetParent(p, false);
        g.transform.localPosition = c;
        g.transform.localScale = s;
        if (m != null) g.GetComponent<MeshRenderer>().sharedMaterial = m;
        if (!collider) Object.DestroyImmediate(g.GetComponent<BoxCollider>());
        g.isStatic = true;
        return g;
    }

    static GameObject CreateBox(Transform parent, string name, float x0, float x1, float y0, float y1, float z0, float z1, Material mat, bool collider = true)
    {
        var center = new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, (z0 + z1) * 0.5f);
        var size = new Vector3(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0), Mathf.Abs(z1 - z0));
        return Box(parent, name, center, size, mat, collider);
    }

    // Muro recto alineado a un eje, con vano de puerta real opcional (gc = centro absoluto del hueco)
    internal static void Wall(Transform p, string n, float ax, float az, float bx, float bz, float y0, float h,
                              float gc = float.NaN, float gw = 0f, Material m = null)
    {
        if (m == null) m = WallMat();
        bool alongX = Mathf.Approximately(az, bz);
        float s0 = alongX ? Mathf.Min(ax, bx) : Mathf.Min(az, bz);
        float s1 = alongX ? Mathf.Max(ax, bx) : Mathf.Max(az, bz);
        float fx = alongX ? az : ax;
        float e = WT * 0.5f;
        var segs = new List<Vector2>();

        if (float.IsNaN(gc))
        {
            segs.Add(new Vector2(s0 - e, s1 + e));
        }
        else
        {
            float g0 = gc - gw * 0.5f, g1 = gc + gw * 0.5f;
            if (g0 - s0 > 0.05f) segs.Add(new Vector2(s0 - e, g0));
            if (s1 - g1 > 0.05f) segs.Add(new Vector2(g1, s1 + e));
            if (h > DOOR_H + 0.05f)
            {
                float len = g1 - g0, mid = (g0 + g1) * 0.5f, lh = h - DOOR_H;
                Vector3 c = alongX ? new Vector3(mid, y0 + DOOR_H + lh * 0.5f, fx) : new Vector3(fx, y0 + DOOR_H + lh * 0.5f, mid);
                Vector3 s = alongX ? new Vector3(len, lh, WT) : new Vector3(WT, lh, len);
                Box(p, n + "_dintel", c, s, m);
            }
        }

        int i = 0;
        foreach (var sg in segs)
        {
            float len = sg.y - sg.x, mid = (sg.x + sg.y) * 0.5f;
            Vector3 c = alongX ? new Vector3(mid, y0 + h * 0.5f, fx) : new Vector3(fx, y0 + h * 0.5f, mid);
            Vector3 s = alongX ? new Vector3(len, h, WT) : new Vector3(WT, h, len);
            Box(p, n + "_" + (i++), c, s, m);
        }
    }

    static float Gap(Room rm, char side)
    {
        if (rm.door != side) return float.NaN;
        if (!float.IsNaN(rm.dc)) return rm.dc;
        return (side == 'N' || side == 'S') ? rm.r.Cx : rm.r.Cz;
    }

    static List<R> Sub(R b, List<R> holes)
    {
        var cur = new List<R> { b };
        foreach (var h in holes)
        {
            var next = new List<R>();
            foreach (var r in cur)
            {
                if (h.x1 <= r.x0 || h.x0 >= r.x1 || h.z1 <= r.z0 || h.z0 >= r.z1) { next.Add(r); continue; }
                if (h.x0 > r.x0) next.Add(new R(r.x0, r.z0, h.x0, r.z1));
                if (h.x1 < r.x1) next.Add(new R(h.x1, r.z0, r.x1, r.z1));
                float ix0 = Mathf.Max(r.x0, h.x0), ix1 = Mathf.Min(r.x1, h.x1);
                if (h.z0 > r.z0) next.Add(new R(ix0, r.z0, ix1, h.z0));
                if (h.z1 < r.z1) next.Add(new R(ix0, h.z1, ix1, r.z1));
            }
            cur = next;
        }
        return cur;
    }

    static void Invisible(Transform p, string n, Vector3 c, Vector3 s)
    {
        var g = Box(p, n, c, s, M("Muro", Color.white));
        Object.DestroyImmediate(g.GetComponent<MeshRenderer>());
        Object.DestroyImmediate(g.GetComponent<MeshFilter>());
    }

    static void DestroyChildrenNamed(Transform parent, string childName)
    {
        var toDestroy = new List<GameObject>();
        for (int i = 0; i < parent.childCount; i++)
        {
            var child = parent.GetChild(i);
            if (child.name == childName) toDestroy.Add(child.gameObject);
        }
        foreach (var go in toDestroy)
        {
            if (go != null) Object.DestroyImmediate(go);
        }
    }

    static void SetLocalBox(Transform parent, string childName, Vector3 localPos, Vector3? localScale)
    {
        var child = parent.Find(childName);
        if (child == null) return;

        child.localPosition = localPos;
        if (localScale.HasValue) child.localScale = localScale.Value;
        EditorUtility.SetDirty(child.gameObject);
    }

    #endregion

    #region 4. Construcción de planta baja

    // Distribucion definitiva de Planta Baja (Piso_0):
    // - Sala de docentes: pared este lisa continua (X = 11), puerta real en muro norte (Z = 6, X = 10).
    // - Recojo de llaves: pared este completamente cerrada (X = 9, Z = 14..15.5).
    static List<Room> GroundRooms()
    {
        var l = new List<Room>();
        l.Add(Rm("Sala de docentes", new R(0, 3, 11, 6), "servicio", 'N', 10f));
        l.Add(Rm("Recojo de llaves", new R(0, 14, 9, 15.5f), "servicio"));
        l.Add(Rm("Centro interno Sistemas", new R(0, 15.5f, 12, 19), "especial", 'S', 10.5f));
        l.Add(Rm("Atiende biblioteca", new R(12, 16, 20.5f, 19), "servicio", 'E', 17.5f));
        l.Add(Rm("Recepcion Caja", new R(12, 12, 20.5f, 16), "servicio", 'S', 16f));
        l.Add(Rm("Biblioteca", new R(0, 19, 20.5f, 29.5f), "especial", 'E', 24.25f, 2f));
        l.Add(Rm("Centro interno Info y Robotica", new R(0, 29.5f, 16, 33.5f), "especial", 'N', 8f));
        l.Add(Rm("Tienda", new R(16, 29.5f, 20.5f, 33.5f), "servicio", 'N', 18.2f));
        l.Add(Rm("Bano docentes", new R(9.5f, 35, 18.5f, 37.5f), "bano", 'S', 14f));
        l.Add(Rm("Ascensores", new R(18, 8.5f, 21.5f, 11), "ascensor"));
        return l;
    }

    static void BuildGroundFloor()
    {
        const int n = 0;
        const float y0 = 0f;
        var fl = NewGroup("Piso_0");
        var wm = WallMat();

        foreach (var rm in GroundRooms())
            BuildRoom(fl, rm, y0, n);

        BuildStairwellCore(fl, n, y0, wm);
        BuildPerimeterAndSides(fl, n, y0);
        BuildLevelInfrastructure(fl, n, y0);
    }

    static void BuildRoom(Transform fl, Room rm, float y0, int n)
    {
        R r = rm.r;
        var g = NewGroup(rm.name, fl);
        Box(g, "Suelo", new Vector3(r.Cx, y0 + 0.011f, r.Cz), new Vector3(r.x1 - r.x0, 0.02f, r.z1 - r.z0), FloorMat(rm.type), false);
        Wall(g, "Muro_S", r.x0, r.z0, r.x1, r.z0, y0, WALL_H, Gap(rm, 'S'), rm.dw);
        Wall(g, "Muro_N", r.x0, r.z1, r.x1, r.z1, y0, WALL_H, Gap(rm, 'N'), rm.dw);
        Wall(g, "Muro_W", r.x0, r.z0, r.x0, r.z1, y0, WALL_H, Gap(rm, 'W'), rm.dw);
        Wall(g, "Muro_E", r.x1, r.z0, r.x1, r.z1, y0, WALL_H, Gap(rm, 'E'), rm.dw);

        if (rm.type == "vacio" || rm.type == "ascensor") return;

        var sp = NewGroup("Spawn_P" + n + "_" + rm.name, spawns);
        sp.localPosition = new Vector3(r.Cx, y0 + 0.05f, r.Cz);

        if (ROOM_LIGHTS)
            AddLight(lightsN, "Luz_P" + n + "_" + rm.name, new Vector3(r.Cx, y0 + 3.0f, r.Cz), 7f, 2f, new Color(1f, 0.97f, 0.9f));
    }

    #endregion

    #region 5. Construcción de pisos superiores

    static List<Room> UpperRooms(int f)
    {
        var l = new List<Room>();
        l.Add(Rm("Bano hombres", P(40, 120, 487, 355), "bano", 'E', 35.5f));
        l.Add(Rm("Bano mujeres", P(878, 120, 1300, 403), "bano", 'W', 35f));
        l.Add(Rm("Patio de luz", new R(11, 33, 15, 37.5f), "vacio"));

        float[,] left = { { 1138, 1310 }, { 985, 1135 }, { 806, 982 }, { 657, 803 } };
        float[,] right = { { 1121, 1290 }, { 986, 1118 }, { 808, 983 }, { 658, 805 } };
        int b = (f == 4) ? 38 : 10 * f;
        for (int i = 0; i < 4; i++)
        {
            l.Add(Rm("Aula " + (b + 2 + 2 * i), P(43, left[i, 0], 512, left[i, 1]), "aula", 'E', float.NaN));
            l.Add(Rm("Aula " + (b + 1 + 2 * i), P(905, right[i, 0], 1297, right[i, 1]), "aula", 'W', float.NaN));
        }

        bool lab = (f == LAB_FLOOR);
        l.Add(Rm(lab ? "Laboratorio de Computacion" : "Aula extra D", P(905, 405, 1297, 655), lab ? "lab" : "aula", 'W'));
        if (f >= 3)
        {
            l.Add(Rm("Aula extra I1", P(43, 357, 512, 503), "aula", 'E'));
            l.Add(Rm("Aula extra I2", P(43, 507, 512, 655), "aula", 'E'));
        }
        l.Add(Rm("Soporte del lab", P(982, 1292, 1297, 1410), "servicio", 'W'));
        l.Add(Rm("Ascensores", P(905, 1412, 1297, 1603), "ascensor"));
        l.Add(Rm("Secretaria docente", P(982, 1605, 1297, 1712), "servicio", 'W', 7f));

        if (f == 1)
        {
            l.Add(Rm("Secretaria I", P(43, 1717, 487, 1845), "servicio", 'E', 4.5f));
            l.Add(Rm("Secretaria D", P(905, 1717, 1297, 1845), "servicio", 'W', 4.5f));
        }
        else if (f == 2)
        {
            l.Add(Rm("Direccion Informatica", new R(0, 0, 10.5f, 6), "servicio", 'N', 9.75f));
            l.Add(Rm("Direccion Sistemas", new R(10.5f, 0, 17.5f, 6), "servicio", 'N', 14f));
            l.Add(Rm("Direccion Redes y Telecom", new R(17.5f, 0, 25, 6), "servicio", 'N', 18.25f));
        }
        else if (f == 3)
        {
            l.Add(Rm("Aula de defensa de grado", new R(0, 0, 13, 6), "especial", 'N', 11f, 2f));
            l.Add(Rm("Sala de reuniones ICU", new R(13, 0, 25, 6), "especial", 'N', 15f));
        }
        else if (f == 4)
        {
            l.Add(Rm("Auditorio", new R(0, 0, 25, 6), "especial", 'N', 13f, 3f));
        }
        return l;
    }

    static void BuildUpperFloor(int n)
    {
        float y0 = n * FH;
        var fl = NewGroup("Piso_" + n);
        var wm = WallMat();

        BuildFloorSlab(fl, y0);
        foreach (var rm in UpperRooms(n))
            BuildRoom(fl, rm, y0, n);

        BuildStairwellCore(fl, n, y0, wm);
        BuildPerimeterAndSides(fl, n, y0);
        BuildLevelInfrastructure(fl, n, y0);
    }

    #endregion

    #region 6. Fachada frontal

    // Construye exclusivamente la fachada frontal definitiva bajo FICCT_Edificio/Fachada_Frontal:
    // - Marco exterior perimetral sobresaliente.
    // - Revestimiento y cornisas continuas en Piso 1 (sin columnas frontales retiradas).
    // - Franja central de lamas alineada a X = 12.5.
    // - Portico de entrada simetrico centrado en X = 12.5.
    // - Ventanas superiores y barandillas continuas (delegadas a region 9).
    static void BuildFrontFacade(Transform buildingRoot)
    {
        if (buildingRoot == null) return;

        DestroyChildrenNamed(buildingRoot, FacadeRootName);
        HideLegacyFrontParapetVisual(buildingRoot);

        var facade = NewGroup(FacadeRootName, buildingRoot);
        BuildOuterArchitecturalFrame(facade);
        BuildUpperCladdingAndCornices(facade);
        BuildFrontFacadeWindows(facade);
        BuildCentralLouverStrip(facade);
        BuildEntrancePortico(facade);
        BuildFrontBalconyRailings(facade);
    }

    static void HideLegacyFrontParapetVisual(Transform buildingRoot)
    {
        var piso1 = buildingRoot.Find("Piso_1");
        if (piso1 == null) return;

        for (int i = 0; i < piso1.childCount; i++)
        {
            var child = piso1.GetChild(i);
            if (!child.name.StartsWith("Baranda_S_")) continue;

            var mr = child.GetComponent<MeshRenderer>();
            if (mr != null) mr.enabled = false;
        }
    }

    static void BuildOuterArchitecturalFrame(Transform facade)
    {
        var grp = NewGroup("Marco_Exterior", facade);
        var mat = FacadeFrameGrayMat();
        float zBack = ZWallFront - ZGap; // -0.11
        float zFront = -1.15f;
        float topBaseY = 17.7f;
        float topMaxY = 19.2f;

        CreateBox(grp, "Marco_Columna_Izq", 0.0f, 1.5f, 0.0f, topBaseY, zFront, zBack, mat);
        CreateBox(grp, "Marco_Columna_Der", W - 1.5f, W, 0.0f, topBaseY, zFront, zBack, mat);
        CreateBox(grp, "Marco_Viga_Superior", 0.0f, W, topBaseY, topMaxY, zFront, zBack, mat);
    }

    static void BuildUpperCladdingAndCornices(Transform facade)
    {
        var grp = NewGroup("Revestimiento_Y_Cornisas", facade);
        var white = FacadeWhiteMat();
        float zBack = ZWallFront - ZGap; // -0.11
        float zClad = -0.15f;
        float zCornice = -0.28f;

        CreateBox(grp, "Revestimiento_Izq", 1.5f, 11.1f, 2f * FH, 17.7f, zClad, zBack, white, false);
        CreateBox(grp, "Revestimiento_Der", 13.9f, 23.5f, 2f * FH, 17.7f, zClad, zBack, white, false);

        float openX0 = CentralX - EntranceHalfW;         // 8.7
        float openX1 = CentralX + EntranceHalfW;         // 16.3
        float pillarLeftX0 = openX0 - PorticoPillarW;    // 7.8
        float pillarRightX1 = openX1 + PorticoPillarW;   // 17.2

        // Cornisas continuas del borde frontal de la losa de Piso 1 (sin interrupcion)
        float[][] baySpansP1 =
        {
            new[] { 1.5f, pillarLeftX0 },
            new[] { openX0, openX1 },
            new[] { pillarRightX1, 23.5f }
        };
        for (int i = 0; i < baySpansP1.Length; i++)
            CreateBox(grp, "Cornisa_P1_" + i, baySpansP1[i][0], baySpansP1[i][1], 3.32f, 3.60f, zCornice, zBack, white, false);

        // Cornisa sobre Piso 1 a ambos lados del portico
        CreateBox(grp, "Cornisa_P2_Izq", 1.5f, pillarLeftX0, 6.92f, 7.20f, zCornice, zBack, white, false);
        CreateBox(grp, "Cornisa_P2_Der", pillarRightX1, 23.5f, 6.92f, 7.20f, zCornice, zBack, white, false);

        // Cornisas entre pisos superiores (Pisos 2, 3, 4)
        float[] upperTops = { 10.8f, 14.4f, 17.7f };
        for (int i = 0; i < upperTops.Length; i++)
        {
            float yTop = upperTops[i];
            CreateBox(grp, "Cornisa_Sup_" + (i + 2) + "_Izq", 1.5f, 11.1f, yTop - 0.28f, yTop, zCornice, zClad, white, false);
            CreateBox(grp, "Cornisa_Sup_" + (i + 2) + "_Der", 13.9f, 23.5f, yTop - 0.28f, yTop, zCornice, zClad, white, false);
        }
    }

    static void BuildCentralLouverStrip(Transform facade)
    {
        var grp = NewGroup("Elemento_Central", facade);
        var white = FacadeWhiteMat();
        var dark = FacadeDarkMetalMat();

        float zWallBack = ZWallFront - ZGap; // -0.11
        float zBackingFront = -0.175f;
        float zPilasterFront = -0.28f;
        float zLouverFront = -0.25f;

        CreateBox(grp, "Pilastra_Central_Izq", 11.1f, 11.4f, 2f * FH, 17.7f, zPilasterFront, zWallBack, white, false);
        CreateBox(grp, "Pilastra_Central_Der", 13.6f, 13.9f, 2f * FH, 17.7f, zPilasterFront, zWallBack, white, false);
        CreateBox(grp, "Fondo_Central", 11.4f, 13.6f, 2f * FH, 17.7f, zBackingFront, zWallBack, dark, false);

        for (int floor = 2; floor <= 4; floor++)
        {
            float y0 = floor * FH;
            float yTop = (floor == 4) ? 17.7f : (floor + 1) * FH;

            CreateBox(grp, "Banda_Central_P" + floor, 11.4f, 13.6f, yTop - 0.28f, yTop, zPilasterFront, zBackingFront, white, false);

            int slats = 7;
            float zoneStart = y0 + 0.20f;
            float zoneEnd = yTop - 0.42f;
            float slatH = 0.17f;
            float spacing = (zoneEnd - zoneStart - slatH) / (slats - 1);

            for (int s = 0; s < slats; s++)
            {
                float sy0 = zoneStart + s * spacing;
                CreateBox(grp, "Lama_P" + floor + "_" + s, 11.4f, 13.6f, sy0, sy0 + slatH, zLouverFront, zBackingFront, white, false);
            }
        }
    }

    static void BuildEntrancePortico(Transform facade)
    {
        var grp = NewGroup("Portico_Entrada", facade);
        var mat = FacadeFrameGrayMat();
        float zBack = ZWallFront - ZGap; // -0.11
        float zFront = -1.35f;

        float openX0 = CentralX - EntranceHalfW;       // 8.7
        float openX1 = CentralX + EntranceHalfW;       // 16.3
        float pillarLeftX0 = openX0 - PorticoPillarW;  // 7.8
        float pillarRightX1 = openX1 + PorticoPillarW; // 17.2

        CreateBox(grp, "Portico_Pilar_Izq", pillarLeftX0, openX0, 0.0f, 5.9f, zFront, zBack, mat);
        CreateBox(grp, "Portico_Pilar_Der", openX1, pillarRightX1, 0.0f, 5.9f, zFront, zBack, mat);
        CreateBox(grp, "Portico_Dintel", pillarLeftX0, pillarRightX1, 5.9f, 7.3f, zFront, zBack, mat);
    }

    #endregion

    #region 7. Fachadas laterales y posterior

    static void BuildPerimeterAndSides(Transform fl, int n, float y0)
    {
        if (n == 0)
        {
            Wall(fl, "Per_N", 0, L, W, L, y0, WALL_H);
            return;
        }

        if (n == 1)
        {
            Wall(fl, "Per_O", 0, 3, 0, L, y0, WALL_H);
            Wall(fl, "Per_E", W, 3, W, L, y0, WALL_H);
            Wall(fl, "Baranda_S", 0, 0, W, 0, y0, 1.1f);
            Wall(fl, "Baranda_O", 0, 0, 0, 3, y0, 1.1f);
            Wall(fl, "Baranda_E", W, 0, W, 3, y0, 1.1f);
            Box(fl, "Terraza", new Vector3(W * 0.5f, y0 + 0.011f, 1.5f), new Vector3(W, 0.02f, 3f), FloorMat("terraza"), false);
        }
        else
        {
            Wall(fl, "Per_O", 0, 0, 0, L, y0, WALL_H);
            Wall(fl, "Per_E", W, 0, W, L, y0, WALL_H);
            Wall(fl, "Per_S", 0, 0, W, 0, y0, WALL_H);
        }

        Wall(fl, "Per_N", 0, L, W, L, y0, WALL_H);
        BuildLateralWindows(fl, y0);
    }

    #endregion

    #region 8. Escaleras y losas

    static void BuildFloorSlab(Transform fl, float y0)
    {
        int i = 0;
        foreach (var s in Sub(new R(0, 0, W, L), new List<R> { new R(0, 6, 9, 14) }))
            Box(fl, "Losa_" + (i++), new Vector3(s.Cx, y0 - SLAB * 0.5f, s.Cz),
                new Vector3(s.x1 - s.x0, SLAB, s.z1 - s.z0), M("Losa", new Color(0.7f, 0.7f, 0.7f)));
    }

    static void BuildStairwellCore(Transform fl, int n, float y0, Material wm)
    {
        Wall(fl, "Esc_S", 0, 6, 9, 6, y0, FH, float.NaN, 0f, wm);
        Wall(fl, "Esc_N", 0, 14, 9, 14, y0, FH, float.NaN, 0f, wm);
        Wall(fl, "Esc_O", 0, 6, 0, 14, y0, FH, float.NaN, 0f, wm);

        // Cerramiento aprobado bajo la rampa superior en Planta Baja (X = 9, Z = 10..14, puerta en Z = 12)
        if (n == 0)
        {
            DestroyChildrenNamed(fl, UnderStairGroupName);
            var underStair = NewGroup(UnderStairGroupName, fl);
            Wall(underStair, "Esc_E", 9f, 10f, 9f, 14f, 0f, WALL_H, 12.0f, DOOR_W, wm);
        }

        if (n <= 3) BuildStairs(fl, n);
    }

    static void BuildStairs(Transform fl, int n)
    {
        float y0 = n * FH, half = FH * 0.5f;
        var sm = M("Escalera", new Color(0.55f, 0.35f, 0.3f));
        Box(fl, "Descanso", new Vector3(1f, y0 + half - 0.1f, 10f), new Vector3(2f, 0.2f, 8f), sm);
        Box(fl, "DivisorEscalera", new Vector3(5.5f, y0 + FH * 0.5f, 10f), new Vector3(7f, FH, 0.3f), WallMat());
        Ramp(fl, "Rampa_A_P" + n, new Vector3(9f, y0, 7.925f), new Vector3(2f, y0 + half, 7.925f), 3.85f, sm);
        Ramp(fl, "Rampa_B_P" + n, new Vector3(2f, y0 + half, 12.075f), new Vector3(9f, y0 + FH, 12.075f), 3.85f, sm);
    }

    static void Ramp(Transform p, string n, Vector3 low, Vector3 high, float width, Material m)
    {
        Vector3 dir = high - low;
        float len = dir.magnitude + 0.2f;
        Quaternion rot = Quaternion.FromToRotation(dir.x < 0 ? Vector3.left : Vector3.right, dir.normalized);
        Vector3 normal = rot * Vector3.up;
        Vector3 mid = (low + high) * 0.5f - normal * 0.1f;
        var g = Box(p, n, mid, new Vector3(len, 0.2f, width), m);
        g.transform.localRotation = rot;
    }

    static void BuildRoof()
    {
        float y = 5 * FH;
        var fl = NewGroup("Techo");
        Box(fl, "LosaTecho", new Vector3(W * 0.5f, y - SLAB * 0.5f, L * 0.5f), new Vector3(W, SLAB, L), M("Losa", new Color(0.7f, 0.7f, 0.7f)));
        Wall(fl, "Parapeto_S", 0, 0, W, 0, y, 1.0f);
        Wall(fl, "Parapeto_N", 0, L, W, L, y, 1.0f);
        Wall(fl, "Parapeto_O", 0, 0, 0, L, y, 1.0f);
        Wall(fl, "Parapeto_E", W, 0, W, L, y, 1.0f);
    }

    #endregion

    #region 9. Ventanas, puertas y barandillas

    static void BuildLateralWindows(Transform fl, float y0)
    {
        var glass = M("Vidrio", new Color(0.18f, 0.3f, 0.42f));
        for (float z = 4.5f; z <= 36f; z += 2.5f)
        {
            Box(fl, "Vent_O", new Vector3(-0.07f, y0 + 1.7f, z), new Vector3(0.12f, 1.2f, 1.6f), glass, false);
            Box(fl, "Vent_E", new Vector3(W + 0.07f, y0 + 1.7f, z), new Vector3(0.12f, 1.2f, 1.6f), glass, false);
        }
    }

    static void BuildFrontFacadeWindows(Transform facade)
    {
        var grp = NewGroup("Ventanas", facade);
        var white = FacadeWhiteMat();
        var glass = FacadeDarkGlassMat();

        for (int floor = 2; floor <= 4; floor++)
        {
            float y0 = floor * FH;
            float wy0 = y0 + 1.00f;
            float wy1 = y0 + 2.65f;

            BuildWindowUnit(grp, "Ventana_P" + floor + "_Izq", 2.3f, 10.4f, wy0, wy1, white, glass);
            BuildWindowUnit(grp, "Ventana_P" + floor + "_Der", 14.6f, 22.7f, wy0, wy1, white, glass);
        }
    }

    static void BuildWindowUnit(Transform parent, string name, float x0, float x1, float y0, float y1, Material frameMat, Material glassMat)
    {
        var unit = NewGroup(name, parent);
        float zWallFace = -0.15f;
        float zGlassBack = zWallFace - 0.005f;
        float zGlassFront = -0.185f;
        float zFrameFront = -0.255f;
        float zSillFront = -0.295f;
        float zMullionFront = -0.225f;
        float frameT = 0.08f;

        CreateBox(unit, "Vidrio", x0 + frameT, x1 - frameT, y0 + frameT, y1 - frameT, zGlassFront, zGlassBack, glassMat, false);
        CreateBox(unit, "Marco_Sup", x0, x1, y1 - frameT, y1, zFrameFront, zWallFace, frameMat, false);
        CreateBox(unit, "Alfeizar_Inf", x0 - 0.04f, x1 + 0.04f, y0, y0 + frameT, zSillFront, zWallFace, frameMat, false);
        CreateBox(unit, "Marco_Izq", x0, x0 + frameT, y0 + frameT, y1 - frameT, zFrameFront, zWallFace, frameMat, false);
        CreateBox(unit, "Marco_Der", x1 - frameT, x1, y0 + frameT, y1 - frameT, zFrameFront, zWallFace, frameMat, false);

        int divisions = 4;
        float innerW = (x1 - x0) - frameT * 2f;
        float step = innerW / divisions;
        float mullionHalfW = 0.035f;
        for (int i = 1; i < divisions; i++)
        {
            float mx = (x0 + frameT) + step * i;
            CreateBox(unit, "Parteluz_V_" + i, mx - mullionHalfW, mx + mullionHalfW, y0 + frameT, y1 - frameT, zMullionFront, zGlassFront, frameMat, false);
        }

        float transomY = Mathf.Lerp(y0, y1, 0.58f);
        CreateBox(unit, "Travesano_H", x0 + frameT, x1 - frameT, transomY - 0.03f, transomY + 0.03f, zMullionFront, zGlassFront, frameMat, false);
    }

    // Barandillas continuas de la fachada frontal en Piso 1 (sin recrear Columna_Frontal_Izq)
    static void BuildFrontBalconyRailings(Transform facade)
    {
        var grp = NewGroup("Columnas_Y_Barandillas", facade);
        var metal = FacadeDarkMetalMat();

        float openX0 = CentralX - EntranceHalfW;       // 8.7
        float openX1 = CentralX + EntranceHalfW;       // 16.3
        float pillarLeftX0 = openX0 - PorticoPillarW;  // 7.8
        float pillarRightX1 = openX1 + PorticoPillarW; // 17.2

        BuildRailingBay(grp, "Baranda_Vano_1", 1.50f, pillarLeftX0, FH, -0.18f, metal);
        BuildRailingBay(grp, "Baranda_Vano_Portico", openX0, openX1, FH, -0.18f, metal);
        BuildRailingBay(grp, "Baranda_Vano_3", pillarRightX1, 23.50f, FH, -0.18f, metal);
    }

    static void BuildRailingBay(Transform parent, string name, float x0, float x1, float yFloor, float zCenter, Material metalMat)
    {
        var bay = NewGroup(name, parent);
        float zHalf = 0.03f;
        float topY = yFloor + 1.08f;

        float[] railHeights = { 0.24f, 0.50f, 0.76f, 1.03f };
        for (int i = 0; i < railHeights.Length; i++)
        {
            float h = (i == railHeights.Length - 1) ? 0.065f : 0.045f;
            float ry0 = yFloor + railHeights[i];
            CreateBox(bay, "Riel_H_" + i, x0, x1, ry0, ry0 + h, zCenter - zHalf, zCenter + zHalf, metalMat, false);
        }

        float span = x1 - x0;
        int segments = Mathf.Max(2, Mathf.RoundToInt(span / 1.2f));
        float step = span / segments;
        for (int i = 0; i <= segments; i++)
        {
            float px = Mathf.Clamp(x0 + i * step, x0 + 0.03f, x1 - 0.03f);
            CreateBox(bay, "Poste_V_" + i, px - 0.03f, px + 0.03f, yFloor, topY, zCenter - zHalf, zCenter + zHalf, metalMat, false);
        }
    }

    #endregion

    #region 10. Exterior del edificio

    static void BuildExterior()
    {
        var ex = NewGroup("Exterior");

        // Terreno general (X: -16..34, Z: -3..44)
        Box(ex, "Terreno", new Vector3(9f, -0.25f, 20.5f), new Vector3(50f, 0.5f, 47f), M("Asfalto", new Color(0.55f, 0.55f, 0.55f)));
        // Plaza = punto de encuentro (X: -14..0, Z: 28.5..43.5)
        Box(ex, "Plaza", new Vector3(-7f, 0.011f, 36f), new Vector3(14f, 0.02f, 15f), M("Pasto", new Color(0.4f, 0.65f, 0.35f)), false);
        // Estacionamiento
        Box(ex, "Estacionamiento", new Vector3(29.5f, 0.011f, 20.5f), new Vector3(9f, 0.02f, 47f), M("Estac", new Color(0.45f, 0.45f, 0.47f)), false);

        // Canal y pasarela/escaleras de acceso centradas en X = 12.5 (X: 8.7..16.3)
        float openW = EntranceHalfW * 2f;
        Box(ex, "Canal", new Vector3(9f, -1.6f, -5.2f), new Vector3(50f, 0.2f, 4.6f), M("Agua", new Color(0.4f, 0.7f, 0.9f)));
        Box(ex, "Puente", new Vector3(CentralX, -0.1f, -5.2f), new Vector3(openW, 0.2f, 4.6f), M("Puente", new Color(0.78f, 0.68f, 0.55f)));
        Box(ex, "EscalerasEntrada", new Vector3(CentralX, 0.011f, -1.5f), new Vector3(openW, 0.02f, 3f), M("Escalera", new Color(0.85f, 0.85f, 0.85f)), false);

        // Columnas del pasillo este y columna sur aprobada (X = 0.8; sin Columna_S11.1 ni S20.6)
        var col = M("Columna", new Color(0.75f, 0.75f, 0.75f));
        for (int i = 0; i < 13; i++)
            Box(ex, "Columna_E" + i, new Vector3(24.8f, FH * 0.5f, 0.9f + i * 2.9f), new Vector3(0.5f, FH, 0.5f), col);
        Box(ex, "Columna_S0,8", new Vector3(0.8f, FH * 0.5f, 0.9f), new Vector3(0.5f, FH, 0.5f), col);

        // Limites invisibles del escenario alineados a la entrada centrada (X: 8.7..16.3)
        float h = 8f, t = 0.5f;
        float openX0 = CentralX - EntranceHalfW; // 8.7
        float openX1 = CentralX + EntranceHalfW; // 16.3
        float leftW = openX0 - (-16f);           // 24.7
        float rightW = 34f - openX1;             // 17.7

        Invisible(ex, "Limite_O", new Vector3(-16f, h * 0.5f, 20.5f), new Vector3(t, h, 47f));
        Invisible(ex, "Limite_E", new Vector3(34f, h * 0.5f, 20.5f), new Vector3(t, h, 47f));
        Invisible(ex, "Limite_N", new Vector3(9f, h * 0.5f, 44f), new Vector3(50f, h, t));
        Invisible(ex, "Limite_S_izq", new Vector3(-16f + leftW * 0.5f, h * 0.5f, -3f), new Vector3(leftW, h, t));
        Invisible(ex, "Limite_S_der", new Vector3(openX1 + rightW * 0.5f, h * 0.5f, -3f), new Vector3(rightW, h, t));
        Invisible(ex, "Limite_Puente_Fin", new Vector3(CentralX, h * 0.5f, -7.5f), new Vector3(openW, h, t));
        Invisible(ex, "Limite_Puente_O", new Vector3(openX0, h * 0.5f, -5.2f), new Vector3(t, h, 4.6f));
        Invisible(ex, "Limite_Puente_E", new Vector3(openX1, h * 0.5f, -5.2f), new Vector3(t, h, 4.6f));
    }

    static void AlignExistingEntranceAndWalkway(Transform buildingRoot)
    {
        float openX0 = CentralX - EntranceHalfW;
        float openX1 = CentralX + EntranceHalfW;
        float openW = EntranceHalfW * 2f;

        var exterior = buildingRoot.Find("Exterior");
        if (exterior != null)
        {
            SetLocalBox(exterior, "Puente", new Vector3(CentralX, -0.1f, -5.2f), new Vector3(openW, 0.2f, 4.6f));
            SetLocalBox(exterior, "EscalerasEntrada", new Vector3(CentralX, 0.011f, -1.5f), new Vector3(openW, 0.02f, 3f));

            float leftW = openX0 - (-16f);
            SetLocalBox(exterior, "Limite_S_izq", new Vector3(-16f + leftW * 0.5f, 4f, -3f), new Vector3(leftW, 8f, 0.5f));
            float rightW = 34f - openX1;
            SetLocalBox(exterior, "Limite_S_der", new Vector3(openX1 + rightW * 0.5f, 4f, -3f), new Vector3(rightW, 8f, 0.5f));

            SetLocalBox(exterior, "Limite_Puente_Fin", new Vector3(CentralX, 4f, -7.5f), new Vector3(openW, 8f, 0.5f));
            SetLocalBox(exterior, "Limite_Puente_O", new Vector3(openX0, 4f, -5.2f), new Vector3(0.5f, 8f, 4.6f));
            SetLocalBox(exterior, "Limite_Puente_E", new Vector3(openX1, 4f, -5.2f), new Vector3(0.5f, 8f, 4.6f));
        }

        var markersGrp = buildingRoot.Find("Marcadores");
        if (markersGrp != null)
        {
            SetLocalBox(markersGrp, "SalidaPrincipal", new Vector3(CentralX, 1f, -1.5f), null);
            SetLocalBox(markersGrp, "Senal_SalidaPrincipal", new Vector3(CentralX, 2.8f, 3.1f), null);
        }
    }

    #endregion

    #region 11. Marcadores y elementos de infraestructura

    static void AddLight(Transform p, string n, Vector3 pos, float range, float intensity, Color c, bool on = true)
    {
        var g = new GameObject(n);
        g.transform.SetParent(p, false);
        g.transform.localPosition = pos;
        var l = g.AddComponent<Light>();
        l.type = LightType.Point;
        l.range = range;
        l.intensity = intensity;
        l.color = c;
        l.shadows = LightShadows.None;
        l.enabled = on;
    }

    static void Trigger(Transform p, string n, Vector3 pos, Vector3 size)
    {
        var g = new GameObject(n);
        g.transform.SetParent(p, false);
        g.transform.localPosition = pos;
        var bc = g.AddComponent<BoxCollider>();
        bc.isTrigger = true;
        bc.size = size;
    }

    static void NewWp(string n, Vector3 pos)
    {
        var t = new GameObject(n).transform;
        t.SetParent(waypoints, false);
        t.localPosition = pos;
    }

    static void BuildLevelInfrastructure(Transform fl, int n, float y0)
    {
        float[] hz = { 10f, 20f, 30f };
        foreach (var z in hz)
            AddLight(lightsN, "LuzPasillo_P" + n + "_" + z, new Vector3(n == 0 ? 15f : 13.5f, y0 + 3.0f, n == 0 ? z * 0.6f + 4f : z), 12f, 3f, Color.white);

        AddLight(lightsE, "Emerg_P" + n + "_A", new Vector3(10.5f, y0 + 3.0f, 8f), 9f, 1.5f, new Color(1f, 0.35f, 0.25f), false);
        AddLight(lightsE, "Emerg_P" + n + "_B", new Vector3(16.5f, y0 + 3.0f, 30f), 9f, 1.5f, new Color(1f, 0.35f, 0.25f), false);

        var red = M("Extintor", new Color(0.8f, 0.05f, 0.05f));
        var ext = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        ext.name = "Extintor_P" + n;
        ext.transform.SetParent(fl, false);
        ext.transform.localPosition = new Vector3(n == 0 ? 12.3f : 17.3f, y0 + 0.35f, n == 0 ? 8f : 22f);
        ext.transform.localScale = new Vector3(0.25f, 0.35f, 0.25f);
        if (red != null) ext.GetComponent<MeshRenderer>().sharedMaterial = red;
        ext.isStatic = true;

        var sgn = M("SenalSalida", new Color(0.1f, 0.85f, 0.3f), true);
        Box(fl, "Senal_Salida_Escalera_P" + n, new Vector3(9.15f, y0 + 2.6f, 10f), new Vector3(0.1f, 0.3f, 1f), sgn, false);
    }

    static void BuildMarkers()
    {
        var ps = NewGroup("PlayerStart", markers);
        ps.localPosition = new Vector3(13.5f, 3 * FH + 0.1f, 20f);

        Trigger(markers, "SalidaPrincipal", new Vector3(CentralX, 1f, -1.5f), new Vector3(7.6f, 2f, 1.5f));
        Trigger(markers, "SalidaEmergencia", new Vector3(-1.5f, 1f, 35.5f), new Vector3(3f, 2f, 4f));
        Trigger(markers, "PuntoDeEncuentro", new Vector3(-7f, 1f, 36f), new Vector3(8f, 2f, 8f));

        var sgn = M("SenalSalida", new Color(0.1f, 0.85f, 0.3f), true);
        Box(markers, "Senal_SalidaPrincipal", new Vector3(CentralX, 2.8f, 3.1f), new Vector3(1.2f, 0.3f, 0.1f), sgn, false);
        Box(markers, "Senal_SalidaEmergencia", new Vector3(0.3f, 2.8f, 35.5f), new Vector3(0.1f, 0.3f, 1.2f), sgn, false);

        for (int n = 1; n <= 4; n++)
        {
            foreach (float z in new float[] { 8f, 14f, 20f, 26f, 31f })
                NewWp("WP_P" + n + "_z" + z, new Vector3(13.5f, n * FH + 0.05f, z));
        }

        NewWp("WP_P0_Hall", new Vector3(14f, 0.05f, 9f));
        NewWp("WP_P0_Este1", new Vector3(23f, 0.05f, 14f));
        NewWp("WP_P0_Este2", new Vector3(23f, 0.05f, 26f));
        NewWp("WP_P0_Norte", new Vector3(22f, 0.05f, 35.5f));
        NewWp("WP_P0_NorteO", new Vector3(5f, 0.05f, 35.5f));
        NewWp("WP_Plaza", new Vector3(-7f, 0.05f, 36f));
    }

    #endregion

    #region 12. Generación y herramientas de editor

    [MenuItem("FICCT/1. Generar edificio completo")]
    public static void Generate()
    {
        var activeScene = SceneManager.GetActiveScene();
        if (!activeScene.IsValid())
        {
            Debug.LogError("[FICCT] No hay una escena activa valida.");
            return;
        }

        DestroyExistingBuildings(activeScene);
        mats.Clear();

        root = new GameObject(BuildingRootName).transform;
        markers = NewGroup("Marcadores");
        spawns = NewGroup("NPC_Spawns", markers);
        waypoints = NewGroup("Waypoints", markers);
        lightsN = NewGroup("LucesNormales");
        lightsE = NewGroup("LucesEmergencia");

        BuildGroundFloor();
        for (int n = 1; n <= 4; n++) BuildUpperFloor(n);
        BuildRoof();
        BuildExterior();
        BuildMarkers();
        BuildFrontFacade(root);

        EditorSceneManager.MarkSceneDirty(activeScene);
        AssetDatabase.SaveAssets();
        Selection.activeGameObject = root.gameObject;
        Debug.Log("[FICCT] Edificio definitivo generado. Siguiente paso: menu FICCT > 2. Hornear NavMesh");
    }

    [MenuItem("FICCT/2. Hornear NavMesh")]
    public static void BakeNav()
    {
        var activeScene = SceneManager.GetActiveScene();
        var go = FindBuildingInScene(activeScene);
        if (go == null)
        {
            Debug.LogError("[FICCT] Primero genera el edificio.");
            return;
        }

        var surface = go.GetComponent<NavMeshSurface>();
        if (surface == null) surface = go.AddComponent<NavMeshSurface>();

        surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        EditorUtility.SetDirty(surface);
        NavMeshAssetManager.instance.StartBakingSurfaces(new Object[] { surface });
        EditorSceneManager.MarkSceneDirty(activeScene);
        Debug.Log("[FICCT] Horneado de NavMesh iniciado (revisalo con Window > AI > Navigation).");
    }

    [MenuItem("FICCT/3. Actualizar fachada frontal")]
    public static void UpdateFrontFacade()
    {
        var activeScene = SceneManager.GetActiveScene();
        if (!activeScene.IsValid())
        {
            Debug.LogError("[FICCT] No hay una escena activa valida.");
            return;
        }

        var building = FindBuildingInScene(activeScene);
        if (building == null)
        {
            Debug.LogError("[FICCT] No se encontro FICCT_Edificio en la escena activa. Primero ejecuta FICCT > 1. Generar edificio completo.");
            return;
        }

        mats.Clear();
        BuildFrontFacade(building.transform);
        AlignExistingEntranceAndWalkway(building.transform);

        EditorSceneManager.MarkSceneDirty(activeScene);
        AssetDatabase.SaveAssets();
        Debug.Log("[FICCT] Fachada frontal actualizada bajo FICCT_Edificio/" + FacadeRootName + " sin regenerar el edificio.");
    }

    static void DestroyExistingBuildings(Scene scene)
    {
        var toDestroy = new List<GameObject>();
        foreach (var go in Resources.FindObjectsOfTypeAll<GameObject>())
        {
            if (EditorUtility.IsPersistent(go)) continue;
            if (go.scene != scene) continue;
            if (go.name == BuildingRootName) toDestroy.Add(go);
        }

        foreach (var go in toDestroy)
        {
            if (go != null) Object.DestroyImmediate(go);
        }
    }

    internal static GameObject FindBuildingInScene(Scene scene)
    {
        if (!scene.IsValid()) return null;
        foreach (var rootGo in scene.GetRootGameObjects())
        {
            if (rootGo.name == BuildingRootName) return rootGo;
        }
        return GameObject.Find(BuildingRootName);
    }

    #endregion
}
