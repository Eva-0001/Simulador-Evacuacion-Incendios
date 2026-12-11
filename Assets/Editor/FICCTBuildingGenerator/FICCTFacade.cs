// Assets/Editor/FICCTBuildingGenerator/FICCTFacade.cs
// Fachada frontal (marco exterior, revestimiento, cornisas, franja central y portico)
// y perimetro exterior de los niveles.
using UnityEngine;

public static partial class FICCTBuildingGenerator
{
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

    static void BuildPerimeterAndSides(Transform fl, int n, float y0)
    {
        if (n == 0)
        {
            Wall(fl, "Per_N", 0, NORTH_WALL_AXIS_Z, W, NORTH_WALL_AXIS_Z, y0, WALL_H);
            return;
        }

        if (n == 1)
        {
            Wall(fl, "Baranda_S", 0, 0, W, 0, y0, 1.1f);
            Wall(fl, "Baranda_O", 0, 0, 0, 3, y0, 1.1f);
            Wall(fl, "Baranda_E", W, 0, W, 3, y0, 1.1f);
            Box(fl, "Terraza", new Vector3(W * 0.5f, y0 + 0.011f, 1.5f), new Vector3(W, 0.02f, 3f), FloorMat("terraza"), false);
            BuildLateralWindows(fl, n, y0, 3f);
        }
        else
        {
            Wall(fl, "Per_S", 0, 0, W, 0, y0, WALL_H);
            BuildLateralWindows(fl, n, y0, 0f);
        }

        BuildLateralArchitecturalGrid(fl, n, y0);
        Wall(fl, "Per_N", 0, NORTH_WALL_AXIS_Z, W, NORTH_WALL_AXIS_Z, y0, WALL_H);
    }

    // Reticula arquitectonica lateral (pilastras verticales en Z = 0.90 + k * 5.80 alineadas a las
    // columnas del pasillo este, vigas horizontales por nivel, celosia P1 y paneles ciegos P4).
    static void BuildLateralArchitecturalGrid(Transform fl, int floor, float y0)
    {
        var grp = NewGroup("Reticula_Lateral_P" + floor, fl);
        var white = FacadeWhiteMat();
        const float outD = 0.45f;
        const float pilW = 0.45f;

        if (floor == 1)
        {
            CreateBox(grp, "Viga_Base_O", -outD, 0f, 3.25f, 3.65f, 0f, L, white, false);
            CreateBox(grp, "Viga_Base_E", W, W + outD, 3.25f, 3.65f, 0f, L, white, false);
        }

        float topBeamY1 = (floor == 4) ? 18.10f : y0 + 3.65f;
        CreateBox(grp, "Viga_Sup_O", -outD, 0f, y0 + 3.25f, topBeamY1, 0f, L, white, false);
        CreateBox(grp, "Viga_Sup_E", W, W + outD, y0 + 3.25f, topBeamY1, 0f, L, white, false);

        float pilY0 = y0 + 0.05f;
        float pilY1 = y0 + 3.25f;
        for (int k = 0; k <= 15; k++)
        {
            float zc = 0.90f + k * 5.80f;
            float z0 = zc - pilW * 0.5f;
            float z1 = zc + pilW * 0.5f;
            CreateBox(grp, "Pilastra_O_" + k, -outD, 0f, pilY0, pilY1, z0, z1, white, false);
            CreateBox(grp, "Pilastra_E_" + k, W, W + outD, pilY0, pilY1, z0, z1, white, false);
        }
        CreateBox(grp, "Pilastra_O_Fin", -outD, 0f, pilY0, pilY1, L - pilW, L, white, false);
        CreateBox(grp, "Pilastra_E_Fin", W, W + outD, pilY0, pilY1, L - pilW, L, white, false);

        // Piso 1: celosia horizontal blanca en la primera bahia post-terraza (Z: 3.10..6.475)
        if (floor == 1)
        {
            for (int s = 0; s < 6; s++)
            {
                float sy = y0 + 1.85f + s * 0.22f;
                CreateBox(grp, "Celosia_O_" + s, -0.14f, -0.08f, sy, sy + 0.12f, 3.10f, 6.475f, white, false);
                CreateBox(grp, "Celosia_E_" + s, W + 0.08f, W + 0.14f, sy, sy + 0.12f, 3.10f, 6.475f, white, false);
            }
        }

        // Piso 4: paneles ciegos blancos recedidos en las dos primeras bahias sur (Z: 1.125..12.275)
        if (floor == 4)
        {
            CreateBox(grp, "PanelCiego_O_0", -0.14f, -0.08f, pilY0, pilY1, 1.125f, 6.475f, white, false);
            CreateBox(grp, "PanelCiego_E_0", W + 0.08f, W + 0.14f, pilY0, pilY1, 1.125f, 6.475f, white, false);
            CreateBox(grp, "PanelCiego_O_1", -0.14f, -0.08f, pilY0, pilY1, 6.925f, 12.275f, white, false);
            CreateBox(grp, "PanelCiego_E_1", W + 0.08f, W + 0.14f, pilY0, pilY1, 6.925f, 12.275f, white, false);
        }
    }
}
