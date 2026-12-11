// Assets/Editor/FICCTBuildingGenerator/FICCTExterior.cs
// Terreno, plaza, estacionamiento, canal, puente, columnas exteriores y limites.
using UnityEngine;

public static partial class FICCTBuildingGenerator
{
    static void BuildExterior()
    {
        var ex = NewGroup("Exterior");

        // Terreno y limites ampliados para cubrir la huella Z = 0..91 con margen de 3 m.
        Box(ex, "Terreno", new Vector3(9f, -0.25f, 45.5f), new Vector3(50f, 0.5f, 97f), M("Asfalto", new Color(0.55f, 0.55f, 0.55f)));
        // Plaza = punto de encuentro alineado al pasillo norte de Planta Baja (X: -14..0, Z: 70.5..85.5)
        Box(ex, "Plaza", new Vector3(-7f, 0.011f, 78f), new Vector3(14f, 0.02f, 15f), M("Pasto", new Color(0.4f, 0.65f, 0.35f)), false);
        // Estacionamiento
        Box(ex, "Estacionamiento", new Vector3(29.5f, 0.011f, 45.5f), new Vector3(9f, 0.02f, 97f), M("Estac", new Color(0.45f, 0.45f, 0.47f)), false);

        // Canal y pasarela/escaleras de acceso centradas en X = 12.5 (X: 8.7..16.3)
        float openW = EntranceHalfW * 2f;
        Box(ex, "Canal", new Vector3(9f, -1.6f, -5.2f), new Vector3(50f, 0.2f, 4.6f), M("Agua", new Color(0.4f, 0.7f, 0.9f)));
        Box(ex, "Puente", new Vector3(CentralX, -0.1f, -5.2f), new Vector3(openW, 0.2f, 4.6f), M("Puente", new Color(0.78f, 0.68f, 0.55f)));
        Box(ex, "EscalerasEntrada", new Vector3(CentralX, 0.011f, -1.5f), new Vector3(openW, 0.02f, 3f), M("Escalera", new Color(0.85f, 0.85f, 0.85f)), false);

        // Columnas del pasillo este (Z: 0.90..87.90) y columna sur aprobada (altura WALL_H = 3.30 m, material propio)
        var col = M("Columna", new Color(0.75f, 0.75f, 0.75f));
        for (int i = 0; i < 31; i++)
            Box(ex, "Columna_E" + i, new Vector3(24.8f, WALL_H * 0.5f, 0.9f + i * 2.9f), new Vector3(0.5f, WALL_H, 0.5f), col);
        Box(ex, "Columna_S0,8", new Vector3(0.8f, WALL_H * 0.5f, 0.9f), new Vector3(0.5f, WALL_H, 0.5f), col);

        // Limites invisibles del escenario alineados a la entrada centrada (X: 8.7..16.3)
        float h = 8f, t = 0.5f;
        float openX0 = CentralX - EntranceHalfW; // 8.7
        float openX1 = CentralX + EntranceHalfW; // 16.3
        float leftW = openX0 - (-16f);           // 24.7
        float rightW = 34f - openX1;             // 17.7

        Invisible(ex, "Limite_O", new Vector3(-16f, h * 0.5f, 45.5f), new Vector3(t, h, 97f));
        Invisible(ex, "Limite_E", new Vector3(34f, h * 0.5f, 45.5f), new Vector3(t, h, 97f));
        Invisible(ex, "Limite_N", new Vector3(9f, h * 0.5f, 94f), new Vector3(50f, h, t));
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
}
