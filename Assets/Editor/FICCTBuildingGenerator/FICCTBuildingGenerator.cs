// Assets/Editor/FICCTBuildingGenerator/FICCTBuildingGenerator.cs
// Coordinacion general y menus de Unity del generador maestro FICCT.
using System.Collections.Generic;
using Unity.AI.Navigation;
using Unity.AI.Navigation.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

public static partial class FICCTBuildingGenerator
{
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
        generatedTables = generatedChairs = generatedBoards = generatedFans = generatedTiles = 0;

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
        Debug.Log(string.Format("[FICCT] Interior generado: {0} mesas, {1} sillas, {2} pizarras, {3} ventiladores y {4} baldosas. Sin mobiliario de aula en laboratorios, auditorio, banos o pasillos.",
            generatedTables, generatedChairs, generatedBoards, generatedFans, generatedTiles));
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
}
