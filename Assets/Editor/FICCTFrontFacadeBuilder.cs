// Assets/Editor/FICCTFrontFacadeBuilder.cs
// Construye exclusivamente la fachada frontal (lado sur, Z = 0) de FICCT_Edificio
// bajo un hijo independiente llamado "Fachada_Frontal", sin modificar interiores,
// distribucion, fachadas laterales/posterior ni dimensiones del edificio.
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

internal static class FICCTFrontFacadeBuilder
{
    public const string FacadeRootName = "Fachada_Frontal";

    const float FH = 3.6f;
    const float W = 25f;
    const float CentralX = W * 0.5f;   // 12.5 m: eje central exacto del edificio y de la franja de lamas
    const float EntranceHalfW = 3.8f;  // 7.6 m de abertura libre (x: 8.7..16.3)
    const float PorticoPillarW = 0.9f; // pilares en x: 7.8..8.7 y 16.3..17.2
    const float ZWallFront = -0.10f; // cara exterior de los muros (WT = 0.20 en Z = 0)
    const float ZGap = 0.01f;        // separacion minima para evitar Z-fighting

    // Materiales arquitectonicos de la fachada frontal (URP/Lit)
    static Material WhiteMat() => FICCTBuildingGenerator.GetOrCreateMaterial("Fachada_Blanco", new Color(0.94f, 0.94f, 0.93f), false, 0.15f, 0f);
    static Material FrameGrayMat() => FICCTBuildingGenerator.GetOrCreateMaterial("Fachada_MarcoGris", new Color(0.83f, 0.84f, 0.84f), false, 0.12f, 0f);
    static Material DarkGlassMat() => FICCTBuildingGenerator.GetOrCreateMaterial("Fachada_VidrioOscuro", new Color(0.09f, 0.11f, 0.13f), false, 0.75f, 0.15f);
    static Material DarkMetalMat() => FICCTBuildingGenerator.GetOrCreateMaterial("Fachada_BarandaOscura", new Color(0.14f, 0.15f, 0.16f), false, 0.45f, 0.35f);

    public static bool UpdateExistingBuildingFacade(Scene activeScene)
    {
        var building = FICCTBuildingGenerator.FindBuildingInScene(activeScene);
        if (building == null)
        {
            Debug.LogError("[FICCT] No se encontro FICCT_Edificio en la escena activa. Primero ejecuta FICCT > 1. Generar edificio completo.");
            return false;
        }

        BuildOrReplaceFacade(building.transform);
        AlignExistingEntranceAndWalkway(building.transform);
        return true;
    }

    // Completa unicamente el tramo faltante en el borde blanco de la losa del Piso 1
    // (entre Cornisa_P1_0 y Cornisa_P1_1) sin regenerar ni modificar el resto de la escena.
    public static bool CompleteFirstFloorSlabEdge(Scene activeScene)
    {
        var building = FICCTBuildingGenerator.FindBuildingInScene(activeScene);
        if (building == null)
        {
            Debug.LogError("[FICCT] No se encontro FICCT_Edificio en la escena activa.");
            return false;
        }

        var revestimiento = building.transform.Find(FacadeRootName + "/Revestimiento_Y_Cornisas");
        if (revestimiento == null)
        {
            Debug.LogError("[FICCT] No se encontro FICCT_Edificio/Fachada_Frontal/Revestimiento_Y_Cornisas.");
            return false;
        }

        var c0 = revestimiento.Find("Cornisa_P1_0");
        var c1 = revestimiento.Find("Cornisa_P1_1");
        if (c0 == null || c1 == null)
        {
            Debug.LogError("[FICCT] No se encontraron Cornisa_P1_0 y Cornisa_P1_1 para calcular el tramo faltante.");
            return false;
        }

        float xStart = c0.localPosition.x + c0.localScale.x * 0.5f; // 5.45
        float xEnd = c1.localPosition.x - c1.localScale.x * 0.5f;   // 6.15
        float gapW = xEnd - xStart;
        if (gapW <= 0.001f)
        {
            Debug.Log("[FICCT] El borde frontal de la losa P1 ya es continuo (sin hueco entre Cornisa_P1_0 y Cornisa_P1_1).");
            return false;
        }

        var mr0 = c0.GetComponent<MeshRenderer>();
        var mat = (mr0 != null && mr0.sharedMaterial != null) ? mr0.sharedMaterial : WhiteMat();

        var existingFill = revestimiento.Find("Cornisa_P1_Tramo");
        GameObject fillObj;
        if (existingFill != null)
        {
            fillObj = existingFill.gameObject;
        }
        else
        {
            fillObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            fillObj.name = "Cornisa_P1_Tramo";
            fillObj.transform.SetParent(revestimiento, false);
            var bc = fillObj.GetComponent<BoxCollider>();
            if (bc != null) Object.DestroyImmediate(bc);
            fillObj.isStatic = true;
        }

        fillObj.transform.localPosition = new Vector3((xStart + xEnd) * 0.5f, c0.localPosition.y, c0.localPosition.z);
        fillObj.transform.localScale = new Vector3(gapW, c0.localScale.y, c0.localScale.z);
        var mr = fillObj.GetComponent<MeshRenderer>();
        if (mr != null && mat != null) mr.sharedMaterial = mat;

        EditorUtility.SetDirty(fillObj);
        Selection.activeGameObject = fillObj;
        Debug.Log(string.Format("[FICCT] Tramo faltante completado: Cornisa_P1_Tramo en X: {0:0.##}..{1:0.##} (ancho {2:0.##} m).", xStart, xEnd, gapW));
        return true;
    }

    // Completa unicamente el tramo faltante de la baranda negra del Piso 1
    // entre Baranda_Vano_1 (X=5.45) y Baranda_Vano_2 (X=6.15), sin alterar las
    // barandas existentes, Cornisa_P1_Tramo ni los cambios manuales previos.
    public static bool CompleteFirstFloorRailingGap(Scene activeScene)
    {
        var building = FICCTBuildingGenerator.FindBuildingInScene(activeScene);
        if (building == null)
        {
            Debug.LogError("[FICCT] No se encontro FICCT_Edificio en la escena activa.");
            return false;
        }

        var parentGrp = building.transform.Find(FacadeRootName + "/Columnas_Y_Barandillas");
        if (parentGrp == null)
        {
            Debug.LogError("[FICCT] No se encontro FICCT_Edificio/Fachada_Frontal/Columnas_Y_Barandillas.");
            return false;
        }

        var vano1 = parentGrp.Find("Baranda_Vano_1");
        var vano2 = parentGrp.Find("Baranda_Vano_2");
        if (vano1 == null || vano2 == null)
        {
            Debug.LogError("[FICCT] No se encontraron Baranda_Vano_1 y Baranda_Vano_2 para alinear el tramo faltante.");
            return false;
        }

        var refRail1 = vano1.Find("Riel_H_0");
        var refRail2 = vano2.Find("Riel_H_0");
        if (refRail1 == null || refRail2 == null)
        {
            Debug.LogError("[FICCT] No se encontraron los rieles de referencia Riel_H_0 en las barandas vecinas.");
            return false;
        }

        float xStart = refRail1.localPosition.x + refRail1.localScale.x * 0.5f; // 5.45
        float xEnd = refRail2.localPosition.x - refRail2.localScale.x * 0.5f;   // 6.15
        float gapW = xEnd - xStart;
        if (gapW <= 0.001f)
        {
            Debug.Log("[FICCT] No hay hueco entre Baranda_Vano_1 y Baranda_Vano_2.");
            return false;
        }

        const string segmentName = "Baranda_Vano_Tramo";
        var existingToRemove = new List<GameObject>();
        for (int i = 0; i < parentGrp.childCount; i++)
        {
            var child = parentGrp.GetChild(i);
            if (child.name == segmentName) existingToRemove.Add(child.gameObject);
        }
        foreach (var oldGo in existingToRemove)
        {
            if (oldGo != null) Object.DestroyImmediate(oldGo);
        }

        var segment = NewGroup(parentGrp, segmentName);
        float centerX = (xStart + xEnd) * 0.5f;

        for (int i = 0; i < 4; i++)
        {
            string railName = "Riel_H_" + i;
            var templateRail = vano1.Find(railName);
            if (templateRail == null) templateRail = vano2.Find(railName);
            if (templateRail == null) continue;

            var mrRef = templateRail.GetComponent<MeshRenderer>();
            var mat = (mrRef != null && mrRef.sharedMaterial != null) ? mrRef.sharedMaterial : DarkMetalMat();

            var pos = new Vector3(centerX, templateRail.localPosition.y, templateRail.localPosition.z);
            var scale = new Vector3(gapW, templateRail.localScale.y, templateRail.localScale.z);
            FICCTBuildingGenerator.Box(segment, railName, pos, scale, mat, false);
        }

        EditorUtility.SetDirty(segment.gameObject);
        Selection.activeGameObject = segment.gameObject;
        Debug.Log(string.Format("[FICCT] Tramo de baranda completado: {0} en X: {1:0.##}..{2:0.##} (ancho {3:0.##} m).", segmentName, xStart, xEnd, gapW));
        return true;
    }

    // Alinea in-place la pasarela, escaleras de entrada, limites y marcadores de SalidaPrincipal
    // al eje central (X = 12.5) sin destruir ni regenerar el edificio existente.
    static void AlignExistingEntranceAndWalkway(Transform buildingRoot)
    {
        float openX0 = CentralX - EntranceHalfW; // 8.7
        float openX1 = CentralX + EntranceHalfW; // 16.3
        float openW = EntranceHalfW * 2f;        // 7.6

        var exterior = buildingRoot.Find("Exterior");
        if (exterior != null)
        {
            SetLocalBox(exterior, "Puente", new Vector3(CentralX, -0.1f, -5.2f), new Vector3(openW, 0.2f, 4.6f));
            SetLocalBox(exterior, "EscalerasEntrada", new Vector3(CentralX, 0.011f, -1.5f), new Vector3(openW, 0.02f, 3f));

            float leftW = openX0 - (-16f); // 24.7
            SetLocalBox(exterior, "Limite_S_izq", new Vector3(-16f + leftW * 0.5f, 4f, -3f), new Vector3(leftW, 8f, 0.5f));
            float rightW = 34f - openX1;   // 17.7
            SetLocalBox(exterior, "Limite_S_der", new Vector3(openX1 + rightW * 0.5f, 4f, -3f), new Vector3(rightW, 8f, 0.5f));

            SetLocalBox(exterior, "Limite_Puente_Fin", new Vector3(CentralX, 4f, -7.5f), new Vector3(openW, 8f, 0.5f));
            SetLocalBox(exterior, "Limite_Puente_O", new Vector3(openX0, 4f, -5.2f), new Vector3(0.5f, 8f, 4.6f));
            SetLocalBox(exterior, "Limite_Puente_E", new Vector3(openX1, 4f, -5.2f), new Vector3(0.5f, 8f, 4.6f));
        }

        var markers = buildingRoot.Find("Marcadores");
        if (markers != null)
        {
            SetLocalBox(markers, "SalidaPrincipal", new Vector3(CentralX, 1f, -1.5f), null);
            SetLocalBox(markers, "Senal_SalidaPrincipal", new Vector3(CentralX, 2.8f, 3.1f), null);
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

    public static void BuildOrReplaceFacade(Transform buildingRoot)
    {
        if (buildingRoot == null) return;

        DestroyExistingFacades(buildingRoot);
        HideLegacyFrontParapetVisual(buildingRoot);

        var facade = new GameObject(FacadeRootName).transform;
        facade.SetParent(buildingRoot, false);

        BuildOuterArchitecturalFrame(facade);
        BuildUpperCladdingAndCornices(facade);
        BuildUpperWindows(facade);
        BuildCentralLouverStrip(facade);
        BuildEntrancePortico(facade);
        BuildLowerColumnsAndRailings(facade);
    }

    static void DestroyExistingFacades(Transform buildingRoot)
    {
        var toDestroy = new List<GameObject>();
        for (int i = 0; i < buildingRoot.childCount; i++)
        {
            var child = buildingRoot.GetChild(i);
            if (child.name == FacadeRootName)
                toDestroy.Add(child.gameObject);
        }

        foreach (var go in toDestroy)
        {
            if (go != null) Object.DestroyImmediate(go);
        }
    }

    // Oculta unicamente el renderizador de la baranda solida frontal del Piso 1
    // para que se aprecien las barandillas oscuras abiertas sin perder el colisionador.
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

    static Transform NewGroup(Transform parent, string name)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent, false);
        return t;
    }

    static GameObject CreateBox(Transform parent, string name, float x0, float x1, float y0, float y1, float z0, float z1, Material mat, bool collider = true)
    {
        var center = new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, (z0 + z1) * 0.5f);
        var size = new Vector3(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0), Mathf.Abs(z1 - z0));
        return FICCTBuildingGenerator.Box(parent, name, center, size, mat, collider);
    }

    // 1. Marco perimetral grueso y sobresaliente
    static void BuildOuterArchitecturalFrame(Transform facade)
    {
        var grp = NewGroup(facade, "Marco_Exterior");
        var mat = FrameGrayMat();
        float zBack = ZWallFront - ZGap; // -0.11
        float zFront = -1.15f;
        float topBaseY = 17.7f; // al nivel de la losa de techo (5 * FH - SLAB)
        float topMaxY = 19.2f;

        CreateBox(grp, "Marco_Columna_Izq", 0.0f, 1.5f, 0.0f, topBaseY, zFront, zBack, mat);
        CreateBox(grp, "Marco_Columna_Der", W - 1.5f, W, 0.0f, topBaseY, zFront, zBack, mat);
        CreateBox(grp, "Marco_Viga_Superior", 0.0f, W, topBaseY, topMaxY, zFront, zBack, mat);
    }

    // 2. Revestimiento blanco en niveles superiores (2, 3, 4) y cornisas horizontales limpias
    static void BuildUpperCladdingAndCornices(Transform facade)
    {
        var grp = NewGroup(facade, "Revestimiento_Y_Cornisas");
        var white = WhiteMat();
        float zBack = ZWallFront - ZGap; // -0.11
        float zClad = -0.15f;
        float zCornice = -0.28f;

        // Revestimiento limpio para pisos superiores cerrados (Piso 2, 3, 4: Y = 7.2..17.7)
        // Se divide horizontalmente alrededor del elemento central para no solapar con su fondo oscuro.
        CreateBox(grp, "Revestimiento_Izq", 1.5f, 11.1f, 2f * FH, 17.7f, zClad, zBack, white, false);
        CreateBox(grp, "Revestimiento_Der", 13.9f, 23.5f, 2f * FH, 17.7f, zClad, zBack, white, false);

        // Cornisas de entrepiso en Piso 1 (alineadas con los vanos alrededor del portico centrado)
        float openX0 = CentralX - EntranceHalfW;         // 8.7
        float openX1 = CentralX + EntranceHalfW;         // 16.3
        float pillarLeftX0 = openX0 - PorticoPillarW;    // 7.8
        float pillarRightX1 = openX1 + PorticoPillarW;   // 17.2

        float[][] baySpansP1 =
        {
            new[] { 1.5f, pillarLeftX0 },
            new[] { openX0, openX1 },
            new[] { pillarRightX1, 23.5f }
        };
        for (int i = 0; i < baySpansP1.Length; i++)
            CreateBox(grp, "Cornisa_P1_" + i, baySpansP1[i][0], baySpansP1[i][1], 3.32f, 3.60f, zCornice, zBack, white, false);

        // Cornisa sobre Piso 1 (a los lados del portico centrado)
        CreateBox(grp, "Cornisa_P2_Izq", 1.5f, pillarLeftX0, 6.92f, 7.20f, zCornice, zBack, white, false);
        CreateBox(grp, "Cornisa_P2_Der", pillarRightX1, 23.5f, 6.92f, 7.20f, zCornice, zBack, white, false);

        // Cornisas continuas entre pisos superiores
        float[] upperTops = { 10.8f, 14.4f, 17.7f };
        for (int i = 0; i < upperTops.Length; i++)
        {
            float yTop = upperTops[i];
            CreateBox(grp, "Cornisa_Sup_" + (i + 2) + "_Izq", 1.5f, 11.1f, yTop - 0.28f, yTop, zCornice, zClad, white, false);
            CreateBox(grp, "Cornisa_Sup_" + (i + 2) + "_Der", 13.9f, 23.5f, yTop - 0.28f, yTop, zCornice, zClad, white, false);
        }
    }

    // 3. Ventanas rectangulares oscuras con marcos blancos y divisiones interiores (Pisos 2, 3, 4)
    static void BuildUpperWindows(Transform facade)
    {
        var grp = NewGroup(facade, "Ventanas");
        var white = WhiteMat();
        var glass = DarkGlassMat();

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
        var unit = NewGroup(parent, name);
        float zWallFace = -0.15f;
        float zGlassBack = zWallFace - 0.005f;
        float zGlassFront = -0.185f;
        float zFrameFront = -0.255f;
        float zSillFront = -0.295f;
        float zMullionFront = -0.225f;
        float frameT = 0.08f;

        // Vidrio oscuro
        CreateBox(unit, "Vidrio", x0 + frameT, x1 - frameT, y0 + frameT, y1 - frameT, zGlassFront, zGlassBack, glassMat, false);

        // Marco perimetral blanco
        CreateBox(unit, "Marco_Sup", x0, x1, y1 - frameT, y1, zFrameFront, zWallFace, frameMat, false);
        CreateBox(unit, "Alfeizar_Inf", x0 - 0.04f, x1 + 0.04f, y0, y0 + frameT, zSillFront, zWallFace, frameMat, false);
        CreateBox(unit, "Marco_Izq", x0, x0 + frameT, y0 + frameT, y1 - frameT, zFrameFront, zWallFace, frameMat, false);
        CreateBox(unit, "Marco_Der", x1 - frameT, x1, y0 + frameT, y1 - frameT, zFrameFront, zWallFace, frameMat, false);

        // Divisiones verticales (4 panos por ventana -> 3 parteluces)
        int divisions = 4;
        float innerW = (x1 - x0) - frameT * 2f;
        float step = innerW / divisions;
        float mullionHalfW = 0.035f;
        for (int i = 1; i < divisions; i++)
        {
            float mx = (x0 + frameT) + step * i;
            CreateBox(unit, "Parteluz_V_" + i, mx - mullionHalfW, mx + mullionHalfW, y0 + frameT, y1 - frameT, zMullionFront, zGlassFront, frameMat, false);
        }

        // Travesano horizontal superior
        float transomY = Mathf.Lerp(y0, y1, 0.58f);
        CreateBox(unit, "Travesano_H", x0 + frameT, x1 - frameT, transomY - 0.03f, transomY + 0.03f, zMullionFront, zGlassFront, frameMat, false);
    }

    // 4. Franja vertical decorativa central con pequenas divisiones horizontales
    static void BuildCentralLouverStrip(Transform facade)
    {
        var grp = NewGroup(facade, "Elemento_Central");
        var white = WhiteMat();
        var dark = DarkMetalMat();

        float zWallBack = ZWallFront - ZGap; // -0.11
        float zBackingFront = -0.175f;
        float zPilasterFront = -0.28f;
        float zLouverFront = -0.25f;

        // Pilastras laterales de la franja central
        CreateBox(grp, "Pilastra_Central_Izq", 11.1f, 11.4f, 2f * FH, 17.7f, zPilasterFront, zWallBack, white, false);
        CreateBox(grp, "Pilastra_Central_Der", 13.6f, 13.9f, 2f * FH, 17.7f, zPilasterFront, zWallBack, white, false);

        // Fondo oscuro continuo en la zona central superior
        CreateBox(grp, "Fondo_Central", 11.4f, 13.6f, 2f * FH, 17.7f, zBackingFront, zWallBack, dark, false);

        // Bandas horizontales de entrepiso dentro de la franja central + lamas horizontales por nivel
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

    // 5. Portico rectangular prominente y simetrico centrado en el eje del edificio (X = 12.5)
    static void BuildEntrancePortico(Transform facade)
    {
        var grp = NewGroup(facade, "Portico_Entrada");
        var mat = FrameGrayMat();
        float zBack = ZWallFront - ZGap; // -0.11
        float zFront = -1.35f;

        float openX0 = CentralX - EntranceHalfW;       // 8.7
        float openX1 = CentralX + EntranceHalfW;       // 16.3
        float pillarLeftX0 = openX0 - PorticoPillarW;  // 7.8
        float pillarRightX1 = openX1 + PorticoPillarW; // 17.2

        // Pilares simetricos centrados respecto a CentralX (12.5) flanqueando la abertura (8.7..16.3)
        CreateBox(grp, "Portico_Pilar_Izq", pillarLeftX0, openX0, 0.0f, 5.9f, zFront, zBack, mat);
        CreateBox(grp, "Portico_Pilar_Der", openX1, pillarRightX1, 0.0f, 5.9f, zFront, zBack, mat);
        CreateBox(grp, "Portico_Dintel", pillarLeftX0, pillarRightX1, 5.9f, 7.3f, zFront, zBack, mat);
    }

    // 6. Planta baja abierta y balcones con barandillas oscuras en Piso 1
    static void BuildLowerColumnsAndRailings(Transform facade)
    {
        var grp = NewGroup(facade, "Columnas_Y_Barandillas");
        var metal = DarkMetalMat();

        float openX0 = CentralX - EntranceHalfW;       // 8.7
        float openX1 = CentralX + EntranceHalfW;       // 16.3
        float pillarLeftX0 = openX0 - PorticoPillarW;  // 7.8
        float pillarRightX1 = openX1 + PorticoPillarW; // 17.2

        // Barandillas oscuras en los vanos del balcon del Piso 1 (sin recrear Columna_Frontal_Izq)
        BuildRailingBay(grp, "Baranda_Vano_1", 1.50f, pillarLeftX0, FH, -0.18f, metal);
        BuildRailingBay(grp, "Baranda_Vano_Portico", openX0, openX1, FH, -0.18f, metal);
        BuildRailingBay(grp, "Baranda_Vano_3", pillarRightX1, 23.50f, FH, -0.18f, metal);
    }

    static void BuildRailingBay(Transform parent, string name, float x0, float x1, float yFloor, float zCenter, Material metalMat)
    {
        var bay = NewGroup(parent, name);
        float zHalf = 0.03f;
        float topY = yFloor + 1.08f;

        // 4 rieles horizontales oscuros
        float[] railHeights = { 0.24f, 0.50f, 0.76f, 1.03f };
        for (int i = 0; i < railHeights.Length; i++)
        {
            float h = (i == railHeights.Length - 1) ? 0.065f : 0.045f;
            float ry0 = yFloor + railHeights[i];
            CreateBox(bay, "Riel_H_" + i, x0, x1, ry0, ry0 + h, zCenter - zHalf, zCenter + zHalf, metalMat, false);
        }

        // Postes verticales espaciados uniformemente
        float span = x1 - x0;
        int segments = Mathf.Max(2, Mathf.RoundToInt(span / 1.2f));
        float step = span / segments;
        for (int i = 0; i <= segments; i++)
        {
            float px = Mathf.Clamp(x0 + i * step, x0 + 0.03f, x1 - 0.03f);
            CreateBox(bay, "Poste_V_" + i, px - 0.03f, px + 0.03f, yFloor, topY, zCenter - zHalf, zCenter + zHalf, metalMat, false);
        }
    }
}
