// Assets/Editor/FICCTGroundFloorFix.cs
// Correccion localizada en Planta Baja (Piso_0):
// 1) Convierte Sala de docentes/Muro_E (X = 11, Z = 3..6) en pared lisa continua.
// 2) Abre un vano de puerta real en Sala de docentes/Muro_N (Z = 6, X = 10, ancho 1.2 m, alto 2.2 m).
// 3) Construye Piso_0/Cerramiento_BajoEscalera (X = 9, Z = 10..14) con vano de puerta real en Z = 12.
// No regenera el edificio ni altera otras plantas, fachadas, escaleras ni cambios manuales.
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

internal static class FICCTGroundFloorFix
{
    const string UnderStairGroupName = "Cerramiento_BajoEscalera";

    public static bool ApplyToExistingScene(Scene activeScene)
    {
        var building = FICCTBuildingGenerator.FindBuildingInScene(activeScene);
        if (building == null)
        {
            Debug.LogError("[FICCT] No se encontro FICCT_Edificio en la escena activa.");
            return false;
        }

        var piso0 = building.transform.Find("Piso_0");
        if (piso0 == null)
        {
            Debug.LogError("[FICCT] No se encontro FICCT_Edificio/Piso_0.");
            return false;
        }

        var muroMat = ResolveWallMaterial(piso0);
        if (muroMat == null)
        {
            Debug.LogError("[FICCT] No se pudo obtener el material Muro.");
            return false;
        }

        FixSalaDeDocentesWalls(piso0, muroMat);
        BuildOrReplaceUnderStairEnclosure(piso0, muroMat);

        Debug.Log("[FICCT] Correccion de Planta Baja aplicada: Sala de docentes (Muro_E liso y puerta real en Muro_N X=10) + Cerramiento_BajoEscalera (X=9, Z=10..14, puerta real en Z=12).");
        return true;
    }

    // Correccion independiente: cierra unicamente el vano de puerta de Recojo de llaves (X = 9, Z = 14..15.5)
    // dejando intacto Cerramiento_BajoEscalera (incluido Esc_E_1 y su puerta en Z = 12) y el resto de la escena.
    public static bool CloseRecojoDeLlavesDoor(Scene activeScene)
    {
        var building = FICCTBuildingGenerator.FindBuildingInScene(activeScene);
        if (building == null)
        {
            Debug.LogError("[FICCT] No se encontro FICCT_Edificio en la escena activa.");
            return false;
        }

        var piso0 = building.transform.Find("Piso_0");
        if (piso0 == null)
        {
            Debug.LogError("[FICCT] No se encontro FICCT_Edificio/Piso_0.");
            return false;
        }

        var recojo = piso0.Find("Recojo de llaves");
        if (recojo == null)
        {
            Debug.LogError("[FICCT] No se encontro Piso_0/Recojo de llaves.");
            return false;
        }

        var muroMat = ResolveWallMaterial(piso0);
        if (muroMat == null)
        {
            Debug.LogError("[FICCT] No se pudo obtener el material Muro.");
            return false;
        }

        DestroyChildrenWithPrefix(recojo, "Muro_E_");
        FICCTBuildingGenerator.Wall(recojo, "Muro_E", 9f, 14f, 9f, 15.5f, 0f, FICCTBuildingGenerator.WallHeight, float.NaN, 0f, muroMat);

        EditorUtility.SetDirty(recojo.gameObject);
        var closedWall = recojo.Find("Muro_E_0");
        if (closedWall != null) Selection.activeGameObject = closedWall.gameObject;

        Debug.Log("[FICCT] Abertura en Piso_0/Recojo de llaves/Muro_E cerrada (X=9, Z=13.9..15.6, con BoxCollider). Esc_E_1 y su puerta contigua permanecen intactos.");
        return true;
    }

    static Material ResolveWallMaterial(Transform piso0)
    {
        var refWall = piso0.Find("Esc_S_0");
        if (refWall != null)
        {
            var mr = refWall.GetComponent<MeshRenderer>();
            if (mr != null && mr.sharedMaterial != null) return mr.sharedMaterial;
        }
        return FICCTBuildingGenerator.GetOrCreateMaterial("Muro", new Color(0.92f, 0.92f, 0.9f));
    }

    static void FixSalaDeDocentesWalls(Transform piso0, Material muroMat)
    {
        var sala = piso0.Find("Sala de docentes");
        if (sala == null)
        {
            Debug.LogWarning("[FICCT] No se encontro Piso_0/Sala de docentes.");
            return;
        }

        // Zona marcada en blanco: pared lisa y continua en cara este (X = 11, Z = 3..6)
        DestroyChildrenWithPrefix(sala, "Muro_E_");
        FICCTBuildingGenerator.Wall(sala, "Muro_E", 11f, 3f, 11f, 6f, 0f, FICCTBuildingGenerator.WallHeight, float.NaN, 0f, muroMat);

        // Puerta real en cara norte (Z = 6, centro X = 10.0) junto a la escalera
        DestroyChildrenWithPrefix(sala, "Muro_N_");
        FICCTBuildingGenerator.Wall(sala, "Muro_N", 0f, 6f, 11f, 6f, 0f, FICCTBuildingGenerator.WallHeight, 10.0f, FICCTBuildingGenerator.DoorWidth, muroMat);

        EditorUtility.SetDirty(sala.gameObject);
    }

    public static void BuildOrReplaceUnderStairEnclosure(Transform piso0, Material muroMat)
    {
        var toDestroy = new List<GameObject>();
        for (int i = 0; i < piso0.childCount; i++)
        {
            var child = piso0.GetChild(i);
            if (child.name == UnderStairGroupName)
                toDestroy.Add(child.gameObject);
        }
        foreach (var go in toDestroy)
        {
            if (go != null) Object.DestroyImmediate(go);
        }

        var grp = new GameObject(UnderStairGroupName).transform;
        grp.SetParent(piso0, false);

        // Cerramiento amarillo: X = 9, Z = 10..14 (conecta DivisorEscalera con Esc_N_0), puerta real en Z = 12.0
        FICCTBuildingGenerator.Wall(grp, "Esc_E", 9f, 10f, 9f, 14f, 0f, FICCTBuildingGenerator.WallHeight, 12.0f, FICCTBuildingGenerator.DoorWidth, muroMat);

        EditorUtility.SetDirty(grp.gameObject);
    }

    static void DestroyChildrenWithPrefix(Transform parent, string prefix)
    {
        var toDestroy = new List<GameObject>();
        for (int i = 0; i < parent.childCount; i++)
        {
            var child = parent.GetChild(i);
            if (child.name.StartsWith(prefix))
                toDestroy.Add(child.gameObject);
        }
        foreach (var go in toDestroy)
        {
            if (go != null) Object.DestroyImmediate(go);
        }
    }
}
