// Assets/Editor/FICCTBuildingGenerator/FICCTStairs.cs
// Escaleras, descansos, losas y techo del edificio FICCT.
using System.Collections.Generic;
using UnityEngine;

public static partial class FICCTBuildingGenerator
{
    static void BuildFloorSlab(Transform fl, float y0)
    {
        int i = 0;
        foreach (var s in Sub(new R(0, 0, W, L), new List<R> { new R(0, 6, 9, 14) }))
            Box(fl, "Losa_" + (i++), new Vector3(s.Cx, y0 - SLAB * 0.5f, s.Cz),
                new Vector3(s.x1 - s.x0, SLAB, s.z1 - s.z0), M("Losa", new Color(0.7f, 0.7f, 0.7f)));
    }

    static void BuildStairwellCore(Transform fl, int n, float y0, Material wm)
    {
        Wall(fl, "Esc_S", 0, 5.8f, 9, 5.8f, y0, WALL_H, float.NaN, 0f, wm);
        Wall(fl, "Esc_N", 0, 14.2f, 9, 14.2f, y0, WALL_H, float.NaN, 0f, wm);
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
        const int risersPerFlight = 12;
        const float tread = 0.3f;
        const float riser = 0.15f;
        const float flightWidth = 3.85f;
        var sm = M("Escalera", new Color(0.32f, 0.34f, 0.36f));
        Box(fl, "Descanso", new Vector3(1f, y0 + half - 0.1f, 10f), new Vector3(2f, 0.2f, 8f), sm);
        Box(fl, "DivisorEscalera", new Vector3(5.5f, y0 + FH * 0.5f, 10f), new Vector3(7f, FH, 0.3f), WallMat());
        // Vuelo A: huellas y contrahuellas independientes para evitar bloques macizos.
        for (int i = 0; i < risersPerFlight; i++)
        {
            int step = i + 1;
            float edge = 8.6f - i * tread;
            float top = y0 + step * riser;
            Box(fl, "Huella_A_P" + n + "_" + step,
                new Vector3(edge - tread * 0.5f, top - 0.04f, 7.925f), new Vector3(tread, 0.08f, flightWidth), sm);
            Box(fl, "Contrahuella_A_P" + n + "_" + step,
                new Vector3(edge + 0.02f, y0 + (step - 0.5f) * riser, 7.925f), new Vector3(0.04f, riser, flightWidth), sm);
        }
        Box(fl, "Descanso_A_P" + n, new Vector3((2f + 5f) * 0.5f, y0 + half - 0.1f, 7.925f),
            new Vector3(3f, 0.2f, flightWidth), sm);

        // Vuelo B: asciende hacia X creciente y desembarca en la planta superior.
        for (int i = 0; i < risersPerFlight; i++)
        {
            int step = i + 1;
            float edge = 2f + i * tread;
            float top = y0 + half + step * riser;
            Box(fl, "Huella_B_P" + n + "_" + step,
                new Vector3(edge + tread * 0.5f, top - 0.04f, 12.075f), new Vector3(tread, 0.08f, flightWidth), sm);
            Box(fl, "Contrahuella_B_P" + n + "_" + step,
                new Vector3(edge - 0.02f, y0 + half + (step - 0.5f) * riser, 12.075f), new Vector3(0.04f, riser, flightWidth), sm);
        }
        Box(fl, "Desembarco_B_P" + n, new Vector3((5.6f + 9f) * 0.5f, y0 + FH - 0.1f, 12.075f),
            new Vector3(3.4f, 0.2f, flightWidth), sm);
    }

    static void BuildRoof()
    {
        float y = 5 * FH;
        var fl = NewGroup("Techo");
        Box(fl, "LosaTecho", new Vector3(W * 0.5f, y - SLAB * 0.5f, L * 0.5f), new Vector3(W, SLAB, L), M("Losa", new Color(0.7f, 0.7f, 0.7f)));
        Wall(fl, "Parapeto_S", 0, 0, W, 0, y, 1.0f);
        Wall(fl, "Parapeto_N", 0, NORTH_WALL_AXIS_Z, W, NORTH_WALL_AXIS_Z, y, 1.0f);
        Wall(fl, "Parapeto_O", 0, 0, 0, NORTH_WALL_AXIS_Z, y, 1.0f);
        Wall(fl, "Parapeto_E", W, 0, W, NORTH_WALL_AXIS_Z, y, 1.0f);
    }
}
