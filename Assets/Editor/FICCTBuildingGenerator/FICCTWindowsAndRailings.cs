// Assets/Editor/FICCTBuildingGenerator/FICCTWindowsAndRailings.cs
// Ventanas laterales, ventanas de fachada frontal y barandillas del Piso 1.
using System.Collections.Generic;
using UnityEngine;

public static partial class FICCTBuildingGenerator
{
    static void BuildLateralWindows(Transform fl, int floor, float y0, float wallStartZ)
    {
        var westSpans = ComputeModularWindowSpans(floor, false, wallStartZ, NORTH_WALL_AXIS_Z);
        var eastSpans = ComputeModularWindowSpans(floor, true, wallStartZ, NORTH_WALL_AXIS_Z);

        BuildWindowedSideWall(fl, "Per_O", 0f, false, wallStartZ, NORTH_WALL_AXIS_Z, y0, westSpans, floor);
        BuildWindowedSideWall(fl, "Per_E", W, true, wallStartZ, NORTH_WALL_AXIS_Z, y0, eastSpans, floor);
    }

    static List<Vector2> ComputeModularWindowSpans(int floor, bool east, float wallStartZ, float wallEndZ)
    {
        var rooms = UpperRooms(floor);
        var partitions = new List<float> { 3.0f, wallEndZ };
        foreach (var rm in rooms)
        {
            bool sideMatch = east ? Mathf.Approximately(rm.r.x1, W) : rm.r.x0 <= WT * 0.5f;
            if (!sideMatch) continue;
            partitions.Add(rm.r.z0);
            partitions.Add(rm.r.z1);
        }

        var result = new List<Vector2>();
        const float pilHalf = 0.225f;

        for (int k = 0; k <= 15; k++)
        {
            float bay0 = (k < 15) ? (0.90f + k * 5.80f + pilHalf + 0.03f) : (87.90f + pilHalf + 0.03f);
            float bay1 = (k < 15) ? (0.90f + (k + 1) * 5.80f - pilHalf - 0.03f) : (L - 0.48f);

            bay0 = Mathf.Max(bay0, wallStartZ + 0.10f);
            bay1 = Mathf.Min(bay1, wallEndZ - 0.10f);
            if (bay1 - bay0 < 0.90f) continue;

            if (floor == 1 && bay1 <= 6.70f) continue; // Terraza y celosia P1
            if (floor == 4 && bay1 <= 12.50f) continue; // Paneles ciegos esquina P4
            if (east && bay1 > 8.0f && bay0 < 12.0f) continue; // Cubo de ascensores

            if (!east && bay1 > 5.8f && bay0 < 14.4f) // Escalera Esc_O en X = 0
            {
                if (bay0 < 5.6f) bay1 = 5.6f;
                else if (bay1 > 14.6f) bay0 = 14.6f;
                else continue;
            }

            var segs = new List<Vector2> { new Vector2(bay0, bay1) };
            for (int pIdx = 0; pIdx < partitions.Count; pIdx++)
            {
                float p = partitions[pIdx];
                var next = new List<Vector2>();
                for (int sIdx = 0; sIdx < segs.Count; sIdx++)
                {
                    Vector2 s = segs[sIdx];
                    if (p > s.x + 0.15f && p < s.y - 0.15f)
                    {
                        if (p - 0.22f - s.x >= 0.90f) next.Add(new Vector2(s.x, p - 0.22f));
                        if (s.y - (p + 0.22f) >= 0.90f) next.Add(new Vector2(p + 0.22f, s.y));
                    }
                    else
                        next.Add(s);
                }
                segs = next;
            }

            for (int sIdx = 0; sIdx < segs.Count; sIdx++)
                if (segs[sIdx].y - segs[sIdx].x >= 0.90f)
                    result.Add(segs[sIdx]);
        }

        result.Sort((a, b) => a.x.CompareTo(b.x));
        return result;
    }

    static void BuildWindowedSideWall(Transform fl, string name, float x, bool east, float z0, float z1, float y0, List<Vector2> spans, int floor)
    {
        const float sill = 0.95f;
        const float winHeight = 1.90f;
        float cursor = z0;
        var wallMat = WallMat();
        var glassMat = TransparentGlassMat();
        var frameMat = LateralWindowFrameMat();

        for (int i = 0; i < spans.Count; i++)
        {
            float a = spans[i].x;
            float b = spans[i].y;
            if (a < cursor + 0.05f || b > z1 - 0.05f) continue;

            float winWidth = b - a;
            float center = (a + b) * 0.5f;

            AddSideWallSegment(fl, name + "_Muro_" + i, x, cursor, a, y0, WALL_H, wallMat);
            AddSideWallSegment(fl, name + "_Antepecho_" + i, x, a, b, y0, sill, wallMat);
            AddSideWallSegment(fl, name + "_Dintel_" + i, x, a, b, y0 + sill + winHeight, WALL_H - sill - winHeight, wallMat);

            float frameX = x + (east ? 0.05f : -0.05f);
            Box(fl, name + "_Vidrio_" + i, new Vector3(x, y0 + sill + winHeight * 0.5f, center), new Vector3(0.03f, winHeight, winWidth), glassMat);
            Box(fl, name + "_MarcoSup_" + i, new Vector3(frameX, y0 + sill + winHeight - 0.03f, center), new Vector3(0.10f, 0.06f, winWidth + 0.04f), frameMat, false);
            Box(fl, name + "_MarcoInf_" + i, new Vector3(frameX, y0 + sill + 0.03f, center), new Vector3(0.10f, 0.06f, winWidth + 0.04f), frameMat, false);
            Box(fl, name + "_MarcoA_" + i, new Vector3(frameX, y0 + sill + winHeight * 0.5f, a + 0.03f), new Vector3(0.10f, winHeight, 0.06f), frameMat, false);
            Box(fl, name + "_MarcoB_" + i, new Vector3(frameX, y0 + sill + winHeight * 0.5f, b - 0.03f), new Vector3(0.10f, winHeight, 0.06f), frameMat, false);

            // Travesano horizontal superior (70% de altura) y parteluces verticales multipano
            float transomY = y0 + sill + winHeight * 0.70f;
            Box(fl, name + "_TravesanoH_" + i, new Vector3(frameX, transomY, center), new Vector3(0.08f, 0.045f, winWidth - 0.06f), frameMat, false);

            int panes = Mathf.Max(1, Mathf.RoundToInt(winWidth / 1.35f));
            for (int m = 1; m < panes; m++)
            {
                float mz = Mathf.Lerp(a, b, (float)m / panes);
                Box(fl, name + "_ParteluzV_" + i + "_" + m, new Vector3(frameX, y0 + sill + winHeight * 0.5f, mz),
                    new Vector3(0.08f, winHeight - 0.06f, 0.045f), frameMat, false);
            }

            // Unidades exteriores de aire acondicionado distribuidas bajo antepechos seleccionados
            if (winWidth >= 2.20f && (i + floor) % 2 == 0)
                BuildACUnit(fl, name + "_AC_" + i, x, east, y0 + 0.45f, a + 0.70f);

            cursor = b;
        }

        AddSideWallSegment(fl, name + "_Muro_Final", x, cursor, z1, y0, WALL_H, wallMat);
    }

    static void BuildACUnit(Transform fl, string name, float wallX, bool east, float cy, float cz)
    {
        float sign = east ? 1f : -1f;
        var grp = NewGroup(name, fl);
        var bodyMat = ACUnitBodyMat();
        var grilleMat = ACUnitGrilleMat();
        var metalMat = FurnitureMetalMat();

        Box(grp, "Cuerpo", new Vector3(wallX + sign * 0.24f, cy, cz), new Vector3(0.28f, 0.54f, 0.78f), bodyMat, false);
        Box(grp, "Ventilador", new Vector3(wallX + sign * 0.385f, cy, cz - 0.14f), new Vector3(0.02f, 0.38f, 0.38f), grilleMat, false);
        Box(grp, "Soporte_A", new Vector3(wallX + sign * 0.22f, cy - 0.29f, cz - 0.28f), new Vector3(0.32f, 0.04f, 0.04f), metalMat, false);
        Box(grp, "Soporte_B", new Vector3(wallX + sign * 0.22f, cy - 0.29f, cz + 0.28f), new Vector3(0.32f, 0.04f, 0.04f), metalMat, false);
    }

    static void AddSideWallSegment(Transform parent, string name, float x, float z0, float z1, float y0, float height, Material mat)
    {
        if (z1 - z0 <= 0.01f || height <= 0.01f) return;
        Box(parent, name, new Vector3(x, y0 + height * 0.5f, (z0 + z1) * 0.5f), new Vector3(WT, height, z1 - z0), mat);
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

    // Puerta de madera cafe para aulas (marco + hoja batiente abierta 85 grados hacia el interior,
    // con mirilla de vidrio y manija metalica; mantiene el vano libre para evacuacion y NavMesh).
    static void BuildClassroomDoor(Transform room, Room rm, float y0, float doorCenter, float doorW, float doorH)
    {
        if (rm.door != 'W' && rm.door != 'E') return;

        var doorGrp = NewGroup("Puerta_Madera", room);
        var woodMat = WoodenDoorMat();
        var glassMat = TransparentGlassMat();
        var metalMat = FurnitureMetalMat();

        float wallX = rm.door == 'W' ? rm.r.x0 : rm.r.x1;
        float inwardSign = rm.door == 'W' ? 1f : -1f;
        float frameDepth = WT + 0.04f;
        float frameThick = 0.06f;

        Box(doorGrp, "Marco_Sur", new Vector3(wallX, y0 + doorH * 0.5f, doorCenter - doorW * 0.5f + frameThick * 0.5f),
            new Vector3(frameDepth, doorH, frameThick), woodMat, false);
        Box(doorGrp, "Marco_Norte", new Vector3(wallX, y0 + doorH * 0.5f, doorCenter + doorW * 0.5f - frameThick * 0.5f),
            new Vector3(frameDepth, doorH, frameThick), woodMat, false);
        Box(doorGrp, "Marco_Superior", new Vector3(wallX, y0 + doorH - frameThick * 0.5f, doorCenter),
            new Vector3(frameDepth, frameThick, doorW), woodMat, false);

        float leafW = doorW - frameThick * 2f;
        float leafH = doorH - frameThick;
        float leafT = 0.045f;

        var leafPivot = NewGroup("Hoja", doorGrp);
        leafPivot.localPosition = new Vector3(wallX + inwardSign * (WT * 0.5f), y0, doorCenter - doorW * 0.5f + frameThick);
        leafPivot.localRotation = Quaternion.Euler(0f, rm.door == 'W' ? 85f : -85f, 0f);

        Box(leafPivot, "Panel", new Vector3(0f, leafH * 0.5f, leafW * 0.5f), new Vector3(leafT, leafH, leafW), woodMat, false);
        Box(leafPivot, "Mirilla", new Vector3(0f, leafH * 0.62f, leafW * 0.72f), new Vector3(leafT + 0.008f, 0.70f, 0.14f), glassMat, false);
        Box(leafPivot, "Manija", new Vector3(0f, 1.02f, leafW * 0.86f), new Vector3(leafT + 0.07f, 0.04f, 0.12f), metalMat, false);
    }

    // Entrada principal de doble hoja de vidrio transparente en muro este de la Biblioteca (X = 20.5, Z = 24.25).
    static void BuildLibraryGlassDoorEast(Transform room, float xWall, float centerZ, float y0, float totalW, float doorH)
    {
        var grp = NewGroup("Puerta_Doble_Vidrio", room);
        var frameMat = ElevatorFrameMat();
        var glassMat = TransparentGlassMat();
        var metalMat = FurnitureMetalMat();

        float frameDepth = WT + 0.04f;
        float frameThick = 0.05f;
        Box(grp, "Marco_Sur", new Vector3(xWall, y0 + doorH * 0.5f, centerZ - totalW * 0.5f + frameThick * 0.5f),
            new Vector3(frameDepth, doorH, frameThick), frameMat, false);
        Box(grp, "Marco_Norte", new Vector3(xWall, y0 + doorH * 0.5f, centerZ + totalW * 0.5f - frameThick * 0.5f),
            new Vector3(frameDepth, doorH, frameThick), frameMat, false);
        Box(grp, "Marco_Sup", new Vector3(xWall, y0 + doorH - frameThick * 0.5f, centerZ),
            new Vector3(frameDepth, frameThick, totalW), frameMat, false);

        float leafW = (totalW - frameThick * 2f) * 0.5f;
        float leafH = doorH - frameThick;
        float leafT = 0.03f;

        // Hoja sur abierta 85 grados hacia el interior (-X)
        var southPivot = NewGroup("Hoja_Sur", grp);
        southPivot.localPosition = new Vector3(xWall - WT * 0.5f, y0, centerZ - totalW * 0.5f + frameThick);
        southPivot.localRotation = Quaternion.Euler(0f, -85f, 0f);
        Box(southPivot, "Vidrio", new Vector3(0f, leafH * 0.5f, leafW * 0.5f), new Vector3(leafT, leafH, leafW), glassMat, false);
        Box(southPivot, "Manija", new Vector3(0f, 1.05f, leafW * 0.88f), new Vector3(leafT + 0.06f, 0.35f, 0.04f), metalMat, false);

        // Hoja norte abierta 85 grados hacia el interior (-X)
        var northPivot = NewGroup("Hoja_Norte", grp);
        northPivot.localPosition = new Vector3(xWall - WT * 0.5f, y0, centerZ + totalW * 0.5f - frameThick);
        northPivot.localRotation = Quaternion.Euler(0f, 85f, 0f);
        Box(northPivot, "Vidrio", new Vector3(0f, leafH * 0.5f, -leafW * 0.5f), new Vector3(leafT, leafH, leafW), glassMat, false);
        Box(northPivot, "Manija", new Vector3(0f, 1.05f, -leafW * 0.88f), new Vector3(leafT + 0.06f, 0.35f, 0.04f), metalMat, false);
    }

    // Modulo de dos ascensores contiguos mirando hacia el oeste (-X, hacia la escalera y el pasillo central).
    static void BuildElevatorModule(Transform room, Room rm, float y0, int floor)
    {
        var mod = NewGroup("Modulo_Ascensores_P" + floor, room);
        var wallMat = ElevatorWallMat();
        var doorMat = ElevatorDoorMat();
        var frameMat = ElevatorFrameMat();
        var cabinMat = ElevatorCabinMat();
        var indMat = ElevatorIndicatorMat();
        var metalMat = FurnitureMetalMat();

        const float modH = 3.20f;
        const float doorW = 1.10f;
        const float doorH = 2.10f;
        const float centerPier = 0.60f;

        float xFront = rm.r.x0;
        float xBack = rm.r.x0 + 2.60f;
        float z0 = (floor == 0) ? rm.r.z0 : 8.0f;
        float z1 = (floor == 0) ? rm.r.z1 : 12.0f;
        float sideW = (z1 - z0 - 2f * doorW - centerPier) * 0.5f; // 0.60 m
        float cz = (z0 + z1) * 0.5f;
        float d1z = z0 + sideW + doorW * 0.5f;
        float d2z = z1 - sideW - doorW * 0.5f;

        Box(mod, "Muro_Fondo", new Vector3(xBack - 0.10f, y0 + modH * 0.5f, cz), new Vector3(WT, modH, z1 - z0), wallMat);
        Box(mod, "Muro_Sur", new Vector3((xFront + xBack) * 0.5f, y0 + modH * 0.5f, z0 + 0.10f), new Vector3(xBack - xFront, modH, WT), wallMat);
        Box(mod, "Muro_Norte", new Vector3((xFront + xBack) * 0.5f, y0 + modH * 0.5f, z1 - 0.10f), new Vector3(xBack - xFront, modH, WT), wallMat);
        Box(mod, "Techo_Modulo", new Vector3((xFront + xBack) * 0.5f, y0 + modH - 0.05f, cz), new Vector3(xBack - xFront, 0.10f, z1 - z0), wallMat);

        Box(mod, "Frente_Sur", new Vector3(xFront + 0.10f, y0 + modH * 0.5f, z0 + sideW * 0.5f), new Vector3(WT, modH, sideW), wallMat);
        Box(mod, "Frente_Centro", new Vector3(xFront + 0.10f, y0 + modH * 0.5f, cz), new Vector3(WT, modH, centerPier), wallMat);
        Box(mod, "Frente_Norte", new Vector3(xFront + 0.10f, y0 + modH * 0.5f, z1 - sideW * 0.5f), new Vector3(WT, modH, sideW), wallMat);
        Box(mod, "Dintel_1", new Vector3(xFront + 0.10f, y0 + doorH + (modH - doorH) * 0.5f, d1z), new Vector3(WT, modH - doorH, doorW), wallMat);
        Box(mod, "Dintel_2", new Vector3(xFront + 0.10f, y0 + doorH + (modH - doorH) * 0.5f, d2z), new Vector3(WT, modH - doorH, doorW), wallMat);

        Box(mod, "Panel_Botones", new Vector3(xFront - 0.01f, y0 + 1.25f, cz), new Vector3(0.03f, 0.34f, 0.16f), frameMat, false);
        Box(mod, "Boton_Llamada", new Vector3(xFront - 0.03f, y0 + 1.25f, cz), new Vector3(0.02f, 0.05f, 0.05f), indMat, false);
        Box(mod, "Tablero_Seguridad", new Vector3(xFront - 0.01f, y0 + 1.78f, cz), new Vector3(0.02f, 0.46f, 0.36f), metalMat, false);

        float[] doorZs = { d1z, d2z };
        for (int i = 0; i < 2; i++)
            BuildElevatorUnitX(mod, "Ascensor_" + (i + 1), xFront, xBack, y0, doorZs[i], doorW, doorH, frameMat, doorMat, cabinMat, indMat);
    }

    static void BuildElevatorUnitX(Transform parent, string name, float xFront, float xBack, float y0, float cz,
        float doorW, float doorH, Material frameMat, Material doorMat, Material cabinMat, Material indMat)
    {
        var unit = NewGroup(name, parent);
        unit.localPosition = new Vector3(xFront + 0.10f, y0, cz);

        Box(unit, "Marco_Sur", new Vector3(-0.02f, doorH * 0.5f, -doorW * 0.5f + 0.03f), new Vector3(0.24f, doorH, 0.06f), frameMat, false);
        Box(unit, "Marco_Norte", new Vector3(-0.02f, doorH * 0.5f, doorW * 0.5f - 0.03f), new Vector3(0.24f, doorH, 0.06f), frameMat, false);
        Box(unit, "Marco_Sup", new Vector3(-0.02f, doorH - 0.03f, 0f), new Vector3(0.24f, 0.06f, doorW), frameMat, false);
        Box(unit, "Indicador_Piso", new Vector3(-0.11f, doorH + 0.16f, 0f), new Vector3(0.02f, 0.12f, 0.24f), indMat, false);

        float cabinD = (xBack - xFront) - 0.45f;
        float cabinCx = cabinD * 0.5f + 0.15f;
        Box(unit, "Cabina_Piso", new Vector3(cabinCx, 0.02f, 0f), new Vector3(cabinD, 0.03f, doorW + 0.16f), cabinMat, false);
        Box(unit, "Cabina_Fondo", new Vector3(cabinCx + cabinD * 0.5f, doorH * 0.5f, 0f), new Vector3(0.04f, doorH, doorW + 0.16f), cabinMat);
        AddLight(unit, "Luz_Cabina", new Vector3(cabinCx, doorH + 0.1f, 0f), 4f, 1.5f, Color.white);

        float leafW = doorW * 0.5f;
        var leftLeaf = Box(unit, "Hoja_Sur", new Vector3(0.02f, doorH * 0.5f, -leafW * 0.5f), new Vector3(0.04f, doorH - 0.04f, leafW), doorMat, false).transform;
        var rightLeaf = Box(unit, "Hoja_Norte", new Vector3(0.02f, doorH * 0.5f, leafW * 0.5f), new Vector3(0.04f, doorH - 0.04f, leafW), doorMat, false).transform;
        var ctrl = unit.gameObject.AddComponent<FICCT.Edificio.FICCTElevatorDoorController>();
        ctrl.Configure(leftLeaf, rightLeaf, Vector3.forward, leafW * 0.90f);
    }
}
