// Assets/Editor/FICCTBuildingGenerator/FICCTInfrastructure.cs
// Luces, extintores, marcadores, triggers y puntos de referencia (waypoints).
using UnityEngine;

public static partial class FICCTBuildingGenerator
{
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
            AddLight(lightsN, "LuzPasillo_P" + n + "_" + z, new Vector3(n == 0 ? 15f : 13.5f, y0 + 3.0f, n == 0 ? z * 0.6f + 4f : MapUpperCirculationZ(z)), 12f, 3f, Color.white);

        AddLight(lightsE, "Emerg_P" + n + "_A", new Vector3(10.5f, y0 + 3.0f, 8f), 9f, 1.5f, new Color(1f, 0.35f, 0.25f), false);
        AddLight(lightsE, "Emerg_P" + n + "_B", new Vector3(16.5f, y0 + 3.0f, n == 0 ? 80f : MapUpperCirculationZ(30f)), 9f, 1.5f, new Color(1f, 0.35f, 0.25f), false);

        var red = M("Extintor", new Color(0.8f, 0.05f, 0.05f));
        var ext = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        ext.name = "Extintor_P" + n;
        ext.transform.SetParent(fl, false);
        ext.transform.localPosition = new Vector3(n == 0 ? 12.3f : 17.3f, y0 + 0.35f, n == 0 ? 8f : MapUpperCirculationZ(22f));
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
        Trigger(markers, "SalidaEmergencia", new Vector3(-1.5f, 1f, 80f), new Vector3(3f, 2f, 6f));
        Trigger(markers, "PuntoDeEncuentro", new Vector3(-7f, 1f, 78f), new Vector3(8f, 2f, 8f));

        var sgn = M("SenalSalida", new Color(0.1f, 0.85f, 0.3f), true);
        Box(markers, "Senal_SalidaPrincipal", new Vector3(CentralX, 2.8f, 3.1f), new Vector3(1.2f, 0.3f, 0.1f), sgn, false);
        Box(markers, "Senal_SalidaEmergencia", new Vector3(0.3f, 2.8f, 80f), new Vector3(0.1f, 0.3f, 1.2f), sgn, false);

        for (int n = 1; n <= 4; n++)
        {
            foreach (float z in new float[] { 8f, 14f, 20f, 26f, 31f })
                NewWp("WP_P" + n + "_z" + z, new Vector3(13.5f, n * FH + 0.05f, MapUpperCirculationZ(z)));
        }

        NewWp("WP_P0_Hall", new Vector3(14f, 0.05f, 9f));
        NewWp("WP_P0_Este1", new Vector3(22.5f, 0.05f, 20f));
        NewWp("WP_P0_Este2", new Vector3(22.5f, 0.05f, 45f));
        NewWp("WP_P0_Norte", new Vector3(22.5f, 0.05f, 80f));
        NewWp("WP_P0_NorteO", new Vector3(5f, 0.05f, 80f));
        NewWp("WP_Plaza", new Vector3(-7f, 0.05f, 78f));
    }
}
