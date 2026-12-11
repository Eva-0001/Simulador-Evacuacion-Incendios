// Assets/Editor/FICCTBuildingGenerator/FICCTFloorTiles.cs
// Baldosas ceramicas y pisos de circulacion para aulas y pasillos.
using System.Collections.Generic;
using UnityEngine;

public static partial class FICCTBuildingGenerator
{
    // Baldosas como cajas delgadas sin collider, sobre una base continua de junta. La superficie
    // terminada coincide con la cara superior del antiguo suelo de aula (y0 + 0.021 m).
    static void BuildCeramicRegion(Transform parent, R area, float yTop, string prefix)
    {
        float width = area.x1 - area.x0, depth = area.z1 - area.z0;
        if (width < 0.2f || depth < 0.2f) return;

        Box(parent, prefix + "_JuntaBase",
            new Vector3(area.Cx, yTop - 0.016f, area.Cz),
            new Vector3(width, 0.008f, depth), CeramicGroutMat(), false);

        int row = 0;
        for (float z = area.z0; z < area.z1 - 0.001f; z += CERAMIC_TILE_SIZE, row++)
        {
            int col = 0;
            float stepZ = Mathf.Min(CERAMIC_TILE_SIZE, area.z1 - z);
            for (float x = area.x0; x < area.x1 - 0.001f; x += CERAMIC_TILE_SIZE, col++)
            {
                float stepX = Mathf.Min(CERAMIC_TILE_SIZE, area.x1 - x);
                float tileW = Mathf.Max(0.04f, stepX - CERAMIC_JOINT);
                float tileD = Mathf.Max(0.04f, stepZ - CERAMIC_JOINT);
                Box(parent, prefix + "_Baldosa_" + row + "_" + col,
                    new Vector3(x + stepX * 0.5f, yTop - 0.006f, z + stepZ * 0.5f),
                    new Vector3(tileW, 0.012f, tileD), CeramicTileMat(), false);
                generatedTiles++;
            }
        }
    }

    static void BuildCorridorCeramic(Transform fl, int floor, float y0, List<Room> rooms)
    {
        var excluded = new List<R>();
        foreach (var rm in rooms) excluded.Add(rm.r); // incluye patio, shafts y recintos especiales
        excluded.Add(new R(0f, 6f, 9f, 14f));         // hueco existente de la escalera
        if (floor == 1) excluded.Add(new R(0f, 0f, W, 3f)); // terraza exterior del Piso 1

        var circulation = Sub(new R(0f, 0f, W, L), excluded);
        var group = NewGroup("Pavimento_Ceramica_Circulacion", fl);
        int areaIndex = 0;
        foreach (var area in circulation)
            BuildCeramicRegion(group, area, y0 + CERAMIC_SURFACE_OFFSET,
                "Zona_" + floor + "_" + (areaIndex++));
    }

    static void BuildGroundCirculationCeramic(Transform fl, float y0, List<Room> rooms)
    {
        // Cubre el nucleo central (Z=0..16), el pasillo norte hacia la Plaza (Z=76..90.8)
        // y el corredor lateral este junto a las 31 columnas (X=20.5..24.8, Z=0..90.8).
        var excluded = new List<R>();
        foreach (var rm in rooms) excluded.Add(rm.r);
        excluded.Add(new R(0f, 6f, 9f, 14f));
        var regions = new List<R>();
        regions.AddRange(Sub(new R(9f, 0f, 20.5f, 16f), excluded));
        regions.AddRange(Sub(new R(0f, 76f, 20.5f, 90.8f), excluded));
        regions.AddRange(Sub(new R(20.5f, 0f, 24.8f, 90.8f), excluded));
        var group = NewGroup("Pavimento_Ceramica_Circulacion", fl);
        int areaIndex = 0;
        foreach (var area in regions)
            BuildCeramicRegion(group, area, y0 + CERAMIC_SURFACE_OFFSET,
                "Zona_0_" + (areaIndex++));
    }
}
