// Assets/Editor/FICCTBuildingGenerator/FICCTFurniture.cs
// Mobiliario interior de aulas: mesas, sillas, pizarras y ventiladores de techo.
using UnityEngine;

public static partial class FICCTBuildingGenerator
{
    static void BuildChair(Transform parent, float x, float y0, float z, int id)
    {
        var chair = NewGroup("Silla_Azul_" + id.ToString("D2"), parent);
        var metal = FurnitureMetalMat();
        var blue = ChairBlueMat();
        float seatY = y0 + 0.46f;
        float legH = 0.43f;
        float legY = y0 + legH * 0.5f;
        float legX = 0.19f, legZ = 0.18f;
        Box(chair, "Asiento", new Vector3(x, seatY, z), new Vector3(0.44f, 0.07f, 0.43f), blue, false);
        Box(chair, "Respaldo", new Vector3(x, y0 + 0.76f, z + 0.17f), new Vector3(0.44f, 0.42f, 0.065f), blue, false);
        Box(chair, "Pata_DI", new Vector3(x - legX, legY, z - legZ), new Vector3(0.035f, legH, 0.035f), metal, false);
        Box(chair, "Pata_DD", new Vector3(x + legX, legY, z - legZ), new Vector3(0.035f, legH, 0.035f), metal, false);
        Box(chair, "Pata_TI", new Vector3(x - legX, legY, z + legZ), new Vector3(0.035f, legH, 0.035f), metal, false);
        Box(chair, "Pata_TD", new Vector3(x + legX, legY, z + legZ), new Vector3(0.035f, legH, 0.035f), metal, false);
        Box(chair, "Soporte_Respaldo_I", new Vector3(x - 0.18f, y0 + 0.62f, z + 0.15f), new Vector3(0.03f, 0.28f, 0.03f), metal, false);
        Box(chair, "Soporte_Respaldo_D", new Vector3(x + 0.18f, y0 + 0.62f, z + 0.15f), new Vector3(0.03f, 0.28f, 0.03f), metal, false);
        var collider = chair.gameObject.AddComponent<BoxCollider>();
        collider.center = new Vector3(x, y0 + 0.47f, z + 0.02f);
        collider.size = new Vector3(0.48f, 0.94f, 0.48f);
        generatedChairs++;
    }

    static int AddTable(Transform parent, float x, float y0, float z, int id)
    {
        return AddTable(parent, x, y0, z, id, TABLE_W, TABLE_D);
    }

    static int AddTable(Transform parent, float x, float y0, float z, int id, float tableW, float tableD)
    {
        var table = NewGroup("Mesa_Blanca_Metal_" + id.ToString("D2"), parent);
        var metal = FurnitureMetalMat();
        Box(table, "Tablero_Blanco", new Vector3(x, y0 + TABLE_H - 0.035f, z),
            new Vector3(tableW, 0.07f, tableD), TableTopMat(), false);
        float legH = TABLE_H - 0.07f;
        float legY = y0 + legH * 0.5f;
        float lx = tableW * 0.5f - 0.055f, lz = tableD * 0.5f - 0.055f;
        Box(table, "Pata_DI", new Vector3(x - lx, legY, z - lz), new Vector3(0.045f, legH, 0.045f), metal, false);
        Box(table, "Pata_DD", new Vector3(x + lx, legY, z - lz), new Vector3(0.045f, legH, 0.045f), metal, false);
        Box(table, "Pata_TI", new Vector3(x - lx, legY, z + lz), new Vector3(0.045f, legH, 0.045f), metal, false);
        Box(table, "Pata_TD", new Vector3(x + lx, legY, z + lz), new Vector3(0.045f, legH, 0.045f), metal, false);
        Box(table, "Travesano_Frontal", new Vector3(x, y0 + 0.65f, z - lz), new Vector3(tableW - 0.12f, 0.035f, 0.035f), metal, false);
        Box(table, "Travesano_Posterior", new Vector3(x, y0 + 0.65f, z + lz), new Vector3(tableW - 0.12f, 0.035f, 0.035f), metal, false);
        Box(table, "Travesano_Izquierdo", new Vector3(x - lx, y0 + 0.65f, z), new Vector3(0.035f, 0.035f, tableD - 0.12f), metal, false);
        Box(table, "Travesano_Derecho", new Vector3(x + lx, y0 + 0.65f, z), new Vector3(0.035f, 0.035f, tableD - 0.12f), metal, false);
        var collider = table.gameObject.AddComponent<BoxCollider>();
        collider.center = new Vector3(x, y0 + TABLE_H * 0.5f, z);
        collider.size = new Vector3(tableW, TABLE_H, tableD);
        generatedTables++;
        return id;
    }

    static void BuildClassroomBoardAndFan(Transform room, R r, float y0)
    {
        float boardW = Mathf.Min(4.2f, (r.x1 - r.x0) * 0.58f);
        float boardH = 1.15f;
        float boardY = y0 + 1.95f;
        float boardZ = r.z0 + 0.125f;
        var board = NewGroup("Pizarra", room);
        var frame = FurnitureMetalMat();
        var white = BoardMat();
        Box(board, "Panel", new Vector3(r.Cx, boardY, boardZ), new Vector3(boardW, boardH, 0.045f), white, false);
        Box(board, "Marco_S", new Vector3(r.Cx, boardY - boardH * 0.5f, boardZ - 0.005f), new Vector3(boardW + 0.08f, 0.045f, 0.06f), frame, false);
        Box(board, "Marco_N", new Vector3(r.Cx, boardY + boardH * 0.5f, boardZ - 0.005f), new Vector3(boardW + 0.08f, 0.045f, 0.06f), frame, false);
        Box(board, "Marco_O", new Vector3(r.Cx - boardW * 0.5f, boardY, boardZ - 0.005f), new Vector3(0.045f, boardH, 0.06f), frame, false);
        Box(board, "Marco_E", new Vector3(r.Cx + boardW * 0.5f, boardY, boardZ - 0.005f), new Vector3(0.045f, boardH, 0.06f), frame, false);
        generatedBoards++;

        var fan = NewGroup("Ventilador_Techo", room);
        float fanY = y0 + 3.08f;
        Box(fan, "Motor", new Vector3(r.Cx, fanY, r.Cz), new Vector3(0.22f, 0.16f, 0.22f), frame, false);
        Box(fan, "Tubo", new Vector3(r.Cx, y0 + 3.20f, r.Cz), new Vector3(0.07f, 0.16f, 0.07f), frame, false);
        for (int i = 0; i < 4; i++)
        {
            float angle = i * 90f;
            float rad = angle * Mathf.Deg2Rad;
            var blade = Box(fan, "Aspa_" + (i + 1), new Vector3(r.Cx + Mathf.Sin(rad) * 0.52f, fanY + 0.035f, r.Cz - Mathf.Cos(rad) * 0.52f),
                new Vector3(0.16f, 0.035f, 0.88f), frame, false);
            blade.transform.localRotation = Quaternion.Euler(0f, angle, 0f);
        }
        generatedFans++;
    }

    static void BuildClassroomFurnishings(Transform room, Room rm, float y0)
    {
        R r = rm.r;
        var group = NewGroup("Mobiliario", room);
        BuildClassroomBoardAndFan(room, r, y0);

        // Distribucion definitiva: 2 bloques x 3 columnas x 7 filas = 42 puestos por aula.
        // Cada fila tiene 2 mesas rectangulares compartidas (LONG_TABLE_W x LONG_TABLE_D) con 3 sillas azules c/u.
        const int rows = 7;
        const float firstRowZOffset = 1.90f;
        const float rowPitch = 1.30f;
        const float chairOffsetZ = 0.56f;
        const float chairSpacingX = 0.62f;

        float wallHalf = WT * 0.5f;
        float innerMinX = r.x0 + wallHalf;
        float innerMaxX = r.x1 - wallHalf;

        float leftClearance = rm.door == 'W' ? 1.40f : 1.20f;
        float rightClearance = rm.door == 'E' ? 2.30f : 0.70f;
        float leftBlockX = innerMinX + leftClearance + LONG_TABLE_W * 0.5f;
        float rightBlockX = innerMaxX - rightClearance - LONG_TABLE_W * 0.5f;

        float firstRowZ = r.z0 + firstRowZOffset;
        int tableId = 0, chairId = 0;

        for (int row = 0; row < rows; row++)
        {
            float z = firstRowZ + row * rowPitch;
            float chairZ = z + chairOffsetZ;

            AddTable(group, leftBlockX, y0, z, ++tableId, LONG_TABLE_W, LONG_TABLE_D);
            BuildChair(group, leftBlockX - chairSpacingX, y0, chairZ, ++chairId);
            BuildChair(group, leftBlockX, y0, chairZ, ++chairId);
            BuildChair(group, leftBlockX + chairSpacingX, y0, chairZ, ++chairId);

            AddTable(group, rightBlockX, y0, z, ++tableId, LONG_TABLE_W, LONG_TABLE_D);
            BuildChair(group, rightBlockX - chairSpacingX, y0, chairZ, ++chairId);
            BuildChair(group, rightBlockX, y0, chairZ, ++chairId);
            BuildChair(group, rightBlockX + chairSpacingX, y0, chairZ, ++chairId);
        }
    }

    // Banca rectangular de tablones de madera oscura y estructura metalica gris.
    static void BuildBench(Transform parent, string name, float cx, float y0, float cz, float length, float depth = 0.55f, bool alongX = true)
    {
        var bench = NewGroup(name, parent);
        bench.localPosition = new Vector3(cx, y0, cz);
        if (!alongX) bench.localRotation = Quaternion.Euler(0f, 90f, 0f);

        var col = bench.gameObject.AddComponent<BoxCollider>();
        col.center = new Vector3(0f, 0.225f, 0f);
        col.size = new Vector3(length, 0.45f, depth);

        var wood = BenchWoodMat();
        var metal = BenchMetalMat();

        const int planks = 4;
        const float plankGap = 0.015f;
        float plankD = (depth - plankGap * (planks - 1)) / planks;
        for (int i = 0; i < planks; i++)
        {
            float pz = -depth * 0.5f + plankD * 0.5f + i * (plankD + plankGap);
            Box(bench, "Tablon_" + (i + 1), new Vector3(0f, 0.427f, pz), new Vector3(length, 0.045f, plankD), wood, false);
        }

        // Soportes metalicos grises (extremos y centro) + largueros inferiores
        float legSpan = length - 0.36f;
        float[] legXs = { -legSpan * 0.5f, 0f, legSpan * 0.5f };
        for (int i = 0; i < legXs.Length; i++)
        {
            float lx = legXs[i];
            Box(bench, "Pata_Frente_" + i, new Vector3(lx, 0.20f, -depth * 0.5f + 0.04f), new Vector3(0.05f, 0.40f, 0.05f), metal, false);
            Box(bench, "Pata_Fondo_" + i, new Vector3(lx, 0.20f, depth * 0.5f - 0.04f), new Vector3(0.05f, 0.40f, 0.05f), metal, false);
            Box(bench, "Travesano_" + i, new Vector3(lx, 0.38f, 0f), new Vector3(0.05f, 0.045f, depth - 0.04f), metal, false);
            Box(bench, "Base_" + i, new Vector3(lx, 0.022f, 0f), new Vector3(0.05f, 0.044f, depth - 0.04f), metal, false);
        }
        Box(bench, "Larguero_Frente", new Vector3(0f, 0.37f, -depth * 0.5f + 0.06f), new Vector3(legSpan, 0.04f, 0.04f), metal, false);
        Box(bench, "Larguero_Fondo", new Vector3(0f, 0.37f, depth * 0.5f - 0.06f), new Vector3(legSpan, 0.04f, 0.04f), metal, false);
    }

    static void BuildGroundFloorBenches(Transform fl, float y0)
    {
        var grp = NewGroup("Bancas_PlantaBaja", fl);

        // 1. Hall interior sur-este (2 bancas paralelas sin bloquear entrada ni ascensores)
        float[] hallZs = { 2.475f, 4.375f };
        for (int i = 0; i < hallZs.Length; i++)
            BuildBench(grp, "Banca_PB_Hall_" + (i + 1), 19.60f, y0, hallZs[i], 4.00f);

        // 2. Bajo losa terraza sur-oeste, frente a Sala de docentes (2 bancas paralelas)
        float[] swZs = { 1.075f, 2.275f };
        for (int i = 0; i < swZs.Length; i++)
            BuildBench(grp, "Banca_PB_TerrazaSO_" + (i + 1), 3.50f, y0, swZs[i], 4.00f);

        // 3. Exterior oeste al sur de la Plaza de la facultad (5 bancas orientadas N-S)
        float[] extZs = { 24.0f, 33.0f, 42.0f, 51.0f, 60.0f };
        for (int i = 0; i < extZs.Length; i++)
            BuildBench(grp, "Banca_PB_ExtO_" + (i + 1), -3.725f, y0, extZs[i], 3.20f, 0.55f, false);
    }

    // Sala de estudio abierta en Piso 1 y Piso 2 (X: 0..9.5, Z: 72.0..86.5), junto a Bano hombres.
    // Mesas/mostradores laterales y bancas paralelas segun el plano de planta del Piso 2, sin muros que cierren el pasillo.
    static void BuildStudyAreaP1P2(Transform fl, int floor, float y0)
    {
        if (floor != 1 && floor != 2) return;
        var grp = NewGroup("Sala_Estudio_P" + floor, fl);
        var counterMat = LibraryDeskMat();
        var metalMat = BenchMetalMat();

        // Mesa/mostrador largo junto al muro sur (Z = 72.0) y banca frente a el
        Box(grp, "Mesa_Sur", new Vector3(4.40f, y0 + 0.74f, 72.45f), new Vector3(7.60f, 0.05f, 0.55f), counterMat, true);
        Box(grp, "Soporte_Sur_O", new Vector3(0.80f, y0 + 0.36f, 72.45f), new Vector3(0.06f, 0.72f, 0.50f), metalMat, false);
        Box(grp, "Soporte_Sur_E", new Vector3(8.00f, y0 + 0.36f, 72.45f), new Vector3(0.06f, 0.72f, 0.50f), metalMat, false);
        BuildBench(grp, "Banca_Sur", 4.40f, y0, 73.25f, 7.60f, 0.50f);

        // Isla central abierta de dos bancas largas paralelas (Z = 78.90 y Z = 79.60)
        BuildBench(grp, "Banca_Centro_S", 4.20f, y0, 78.90f, 6.40f, 0.55f);
        BuildBench(grp, "Banca_Centro_N", 4.20f, y0, 79.60f, 6.40f, 0.55f);

        // Mesa/mostrador largo junto al muro norte de Bano hombres (Z = 86.5) y banca frente a el
        Box(grp, "Mesa_Norte", new Vector3(4.40f, y0 + 0.74f, 86.05f), new Vector3(7.60f, 0.05f, 0.55f), counterMat, true);
        Box(grp, "Soporte_Norte_O", new Vector3(0.80f, y0 + 0.36f, 86.05f), new Vector3(0.06f, 0.72f, 0.50f), metalMat, false);
        Box(grp, "Soporte_Norte_E", new Vector3(8.00f, y0 + 0.36f, 86.05f), new Vector3(0.06f, 0.72f, 0.50f), metalMat, false);
        BuildBench(grp, "Banca_Norte", 4.40f, y0, 85.25f, 7.60f, 0.50f);
    }

    static void BuildTerraceBenches(Transform fl, float y0)
    {
        var grp = NewGroup("Bancas_Terraza", fl);
        float[] xs = { 3.50f, 7.60f, 17.40f, 21.50f };
        for (int i = 0; i < xs.Length; i++)
            BuildBench(grp, "Banca_Terraza_" + (i + 1), xs[i], y0, 0.725f, 3.60f);
    }

    // Biblioteca ampliada en Planta Baja (X: 0..20.5, Z: 24..66 = 20.50 x 42.00 m):
    // 20 conjuntos compactos (4 columnas x 5 filas = 120 mesas y 120 sillas azules), mostrador blanco/gris
    // y cero estanterias o elementos cafe.
    static void BuildLibraryFurnishings(Transform room, Room rm, float y0)
    {
        var grp = NewGroup("Mobiliario_Biblioteca", room);

        // Mostrador de atencion (blanco y gris claro, esquina SE sin bloquear puerta de Atiende ni entrada este)
        var desk = NewGroup("Mostrador_Atencion", grp);
        Box(desk, "Mostrador_Cuerpo", new Vector3(18.80f, y0 + 0.50f, 25.60f), new Vector3(2.40f, 1.00f, 0.76f), TableTopMat(), true);
        Box(desk, "Mostrador_Franja", new Vector3(18.80f, y0 + 0.55f, 25.99f), new Vector3(2.40f, 0.22f, 0.03f), LibraryDeskMat(), false);
        Box(desk, "Mostrador_Cubierta", new Vector3(18.80f, y0 + 1.03f, 25.60f), new Vector3(2.48f, 0.06f, 0.84f), TableTopMat(), false);

        float[] colX = { 2.50f, 6.70f, 12.70f, 16.90f };
        float[] rowZ = { 30.00f, 37.50f, 45.00f, 52.50f, 60.00f };
        int setId = 0, tableId = 0, chairId = 0;

        for (int r = 0; r < rowZ.Length; r++)
        {
            for (int c = 0; c < colX.Length; c++)
            {
                float cx = colX[c], cz = rowZ[r];
                var setGrp = NewGroup("Conjunto_" + (++setId).ToString("D2"), grp);

                // 6 mesas compactas de aula (2 en X x 3 en Z = 1.20 x 6.00 m)
                for (int tz = -1; tz <= 1; tz++)
                {
                    for (int tx = 0; tx < 2; tx++)
                    {
                        float px = cx + (tx == 0 ? -LONG_TABLE_D * 0.5f : LONG_TABLE_D * 0.5f);
                        float pz = cz + tz * LONG_TABLE_W;
                        var pivot = NewGroup("PivotMesa_" + (++tableId), setGrp);
                        pivot.localPosition = new Vector3(px, y0, pz);
                        pivot.localRotation = Quaternion.Euler(0f, 90f, 0f);
                        AddTable(pivot, 0f, 0f, 0f, tableId, LONG_TABLE_W, LONG_TABLE_D);
                    }
                }

                // 6 sillas azules (3 por cada lado largo, orientadas hacia las mesas)
                for (int czIdx = -1; czIdx <= 1; czIdx++)
                {
                    float zChair = cz + czIdx * LONG_TABLE_W;

                    var leftPivot = NewGroup("PivotSilla_" + (++chairId), setGrp);
                    leftPivot.localPosition = new Vector3(cx - 0.86f, y0, zChair);
                    leftPivot.localRotation = Quaternion.Euler(0f, -90f, 0f);
                    BuildChair(leftPivot, 0f, 0f, 0f, chairId);

                    var rightPivot = NewGroup("PivotSilla_" + (++chairId), setGrp);
                    rightPivot.localPosition = new Vector3(cx + 0.86f, y0, zChair);
                    rightPivot.localRotation = Quaternion.Euler(0f, 90f, 0f);
                    BuildChair(rightPivot, 0f, 0f, 0f, chairId);
                }
            }
        }

        // Iluminacion interior LED (3 x 5)
        float[] lightXs = { 4.0f, 10.25f, 16.5f };
        for (int i = 0; i < lightXs.Length; i++)
        {
            for (int r = 0; r < rowZ.Length; r++)
                AddLight(lightsN, "Luz_Bib_" + i + "_" + r, new Vector3(lightXs[i], y0 + 3.05f, rowZ[r]), 14f, 2.2f, Color.white);
        }
    }

    // Area de estudio dentro de Centro interno Info y Robotica (4 mesas con 4 sillas cada una = 16 sillas).
    static void BuildInfoRoboticaStudyArea(Transform room, float y0)
    {
        var grp = NewGroup("Area_Estudio", room);
        float[] tableXs = { 10.20f, 13.40f };
        float[] tableZs = { 69.00f, 72.50f };
        int tableId = 0, chairId = 0;

        for (int r = 0; r < tableZs.Length; r++)
        {
            float centerZ = tableZs[r];
            for (int i = 0; i < tableXs.Length; i++)
            {
                float tx = tableXs[i];
                var pivot = NewGroup("PivotMesaEstudio_" + (++tableId), grp);
                pivot.localPosition = new Vector3(tx, y0, centerZ);
                pivot.localRotation = Quaternion.Euler(0f, 90f, 0f);
                AddTable(pivot, 0f, 0f, 0f, tableId, LONG_TABLE_W, LONG_TABLE_D);

                foreach (float dz in new[] { -0.50f, 0.50f })
                {
                    var leftPivot = NewGroup("PivotSillaEstudio_" + (++chairId), grp);
                    leftPivot.localPosition = new Vector3(tx - 0.62f, y0, centerZ + dz);
                    leftPivot.localRotation = Quaternion.Euler(0f, -90f, 0f);
                    BuildChair(leftPivot, 0f, 0f, 0f, chairId);

                    var rightPivot = NewGroup("PivotSillaEstudio_" + (++chairId), grp);
                    rightPivot.localPosition = new Vector3(tx + 0.62f, y0, centerZ + dz);
                    rightPivot.localRotation = Quaternion.Euler(0f, 90f, 0f);
                    BuildChair(rightPivot, 0f, 0f, 0f, chairId);
                }
            }
        }
    }
}
