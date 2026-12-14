using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Crea el prefab 3D de computadora Apple Mac (Mac_Computer.prefab) y lo coloca
/// sobre las mesas de Aula 11 en una copia segura de EscenaPrincipal_FICCT.unity.
/// </summary>
public static class FICCTAula11MacBuilder
{
    private const string MainScenePath = "Assets/Scenes/EscenaPrincipal_FICCT.unity";
    private const string SafeCopyScenePath = "Assets/Scenes/Pruebas/EscenaPrincipal_FICCT_Mac.unity";
    private const string PrefabPath = "Assets/Prefabricados/Entorno/Mac_Computer.prefab";
    private const string AluminumMatPath = "Assets/Materiales/FICCT/Mac_Aluminum.mat";
    private const string ScreenMatPath = "Assets/Materiales/FICCT/Mac_Screen.mat";
    private const string DarkMatPath = "Assets/Materiales/FICCT/Mac_Dark.mat";

    [MenuItem("FICCT/Aula 11/1. Crear Copia Segura y Colocar Computadoras Mac")]
    public static void CreateSafeCopyAndPlaceMacs()
    {
        EnsureFolder("Assets/Scenes/Pruebas");
        if (!AssetDatabase.CopyAsset(MainScenePath, SafeCopyScenePath))
        {
            Debug.LogError("[FICCT-Mac] No se pudo copiar la escena principal a " + SafeCopyScenePath);
            return;
        }
        AssetDatabase.Refresh();
        Scene scene = EditorSceneManager.OpenScene(SafeCopyScenePath, OpenSceneMode.Single);
        PlaceMacsInActiveScene(scene);
    }

    [MenuItem("FICCT/Aula 11/2. Aplicar Computadoras Mac a EscenaPrincipal_FICCT")]
    public static void ApplyMacsToMainScene()
    {
        Scene scene = EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);
        PlaceMacsInActiveScene(scene);
    }

    private static void PlaceMacsInActiveScene(Scene scene)
    {
        GameObject prefab = BuildOrLoadMacPrefab();
        if (prefab == null) return;

        Transform aula11 = FindAula11();
        if (aula11 == null)
        {
            Debug.LogError("[FICCT-Mac] No se encontro 'Aula 11' dentro de FICCT_Edificio/Piso_1.");
            return;
        }

        Transform existingGroup = aula11.Find("Computadoras_Mac");
        if (existingGroup != null)
            Object.DestroyImmediate(existingGroup.gameObject);

        GameObject macGroup = new GameObject("Computadoras_Mac");
        macGroup.transform.SetParent(aula11, false);

        FireZone aula11Fire = EnsureAula11FireZone(aula11);

        int count = 0;
        foreach (Transform t in aula11.GetComponentsInChildren<Transform>(true))
        {
            if (!t.name.StartsWith("Mesa_Blanca_Metal_")) continue;
            Transform top = t.Find("Tablero_Blanco");
            if (top == null) continue;

            var r = top.GetComponent<Renderer>();
            float topY = r != null ? r.bounds.max.y : (top.position.y + 0.035f);
            Vector3 center = r != null ? new Vector3(r.bounds.center.x, topY, r.bounds.center.z - 0.06f) : new Vector3(top.position.x, topY, top.position.z - 0.06f);

            GameObject mac = (GameObject)PrefabUtility.InstantiatePrefab(prefab, macGroup.transform);
            mac.name = "Mac_Aula11_" + (++count).ToString("D2");
            mac.transform.position = center;
            mac.transform.rotation = Quaternion.identity;

            var trigger = mac.GetComponent<MacComputerInteractable>();
            if (trigger != null && aula11Fire != null)
            {
                var macSo = new SerializedObject(trigger);
                macSo.FindProperty("targetFireZone").objectReferenceValue = aula11Fire;
                macSo.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("[FICCT-Mac] Se colocaron " + count + " computadoras Mac en Aula 11 conectadas a Fire_Aula11 (" + scene.path + ").");
    }

    private static FireZone EnsureAula11FireZone(Transform aula11)
    {
        Transform existing = aula11.Find("Fire_Aula11");
        if (existing != null)
            Object.DestroyImmediate(existing.gameObject);

        // Centro aproximado de Aula 11 (Piso_1: X ~ 21.1, Y = 3.65, Z ~ 21.6)
        Vector3 firePos = new Vector3(21.1f, 3.65f, 21.6f);
        GameObject fireObj = new GameObject("Fire_Aula11");
        fireObj.transform.SetParent(aula11, true);
        fireObj.transform.position = firePos;

        var col = fireObj.AddComponent<SphereCollider>();
        col.isTrigger = true;
        col.radius = 1.8f;

        const string firePrefabPath = "Assets/UnityTechnologies/ParticlePack/EffectExamples/Fire & Explosion Effects/Prefabs/MediumFlames.prefab";
        GameObject firePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(firePrefabPath);
        GameObject vfxObj;
        if (firePrefab != null)
        {
            vfxObj = (GameObject)PrefabUtility.InstantiatePrefab(firePrefab, fireObj.transform);
            vfxObj.name = "FireParticles";
        }
        else
        {
            vfxObj = new GameObject("FireParticles");
            vfxObj.transform.SetParent(fireObj.transform, false);
            vfxObj.AddComponent<ParticleSystem>();
        }
        vfxObj.transform.position = firePos;

        var systems = vfxObj.GetComponentsInChildren<ParticleSystem>(true);
        for (int i = 0; i < systems.Length; i++)
        {
            var main = systems[i].main;
            main.playOnAwake = false;
            main.maxParticles = Mathf.Min(main.maxParticles, 140);
            systems[i].Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        GameObject lightObj = new GameObject("FireLight");
        lightObj.transform.SetParent(fireObj.transform, false);
        lightObj.transform.position = firePos + Vector3.up * 0.8f;
        var l = lightObj.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = new Color(1f, 0.45f, 0.08f);
        l.intensity = 4.0f;
        l.range = 6.5f;

        var fz = fireObj.AddComponent<FireZone>();
        var so = new SerializedObject(fz);
        so.FindProperty("fireSize").enumValueIndex = (int)FireSize.Small;
        var psProp = so.FindProperty("fireParticles");
        psProp.arraySize = systems.Length;
        for (int i = 0; i < systems.Length; i++)
            psProp.GetArrayElementAtIndex(i).objectReferenceValue = systems[i];
        var lightProp = so.FindProperty("fireLights");
        lightProp.arraySize = 1;
        lightProp.GetArrayElementAtIndex(0).objectReferenceValue = l;
        so.FindProperty("fireCollider").objectReferenceValue = col;
        so.ApplyModifiedPropertiesWithoutUndo();

        return fz;
    }

    private static GameObject BuildOrLoadMacPrefab()
    {
        EnsureFolder("Assets/Prefabricados/Entorno");
        EnsureFolder("Assets/Materiales/FICCT");

        Material aluminum = EnsureMat(AluminumMatPath, new Color(0.80f, 0.82f, 0.85f, 1f), false);
        Material dark = EnsureMat(DarkMatPath, new Color(0.08f, 0.09f, 0.11f, 1f), false);
        Material screenMat = EnsureMat(ScreenMatPath, new Color(0.04f, 0.045f, 0.055f, 1f), true);

        GameObject root = new GameObject("Mac_Computer");
        var col = root.AddComponent<BoxCollider>();
        col.center = new Vector3(0f, 0.23f, 0.02f);
        col.size = new Vector3(0.54f, 0.46f, 0.36f);

        var interactable = root.AddComponent<MacComputerInteractable>();

        // Base y soporte de aluminio
        CreateBox("StandBase", root.transform, new Vector3(0f, 0.008f, -0.02f), new Vector3(0.18f, 0.014f, 0.15f), aluminum);
        Transform neck = CreateBox("StandNeck", root.transform, new Vector3(0f, 0.11f, -0.05f), new Vector3(0.08f, 0.20f, 0.02f), aluminum).transform;
        neck.localRotation = Quaternion.Euler(-12f, 0f, 0f);

        // Marco y pantalla tipo iMac (orientada hacia +Z donde estan las sillas)
        CreateBox("ChassisBack", root.transform, new Vector3(0f, 0.26f, -0.02f), new Vector3(0.52f, 0.34f, 0.022f), aluminum);
        CreateBox("Bezel", root.transform, new Vector3(0f, 0.26f, -0.005f), new Vector3(0.51f, 0.33f, 0.012f), dark);
        CreateBox("ChinBar", root.transform, new Vector3(0f, 0.118f, 0.002f), new Vector3(0.51f, 0.046f, 0.012f), aluminum);

        Renderer screenRen = CreateBox("Screen", root.transform, new Vector3(0f, 0.28f, 0.003f), new Vector3(0.47f, 0.27f, 0.006f), screenMat).GetComponent<Renderer>();
        Renderer ledRen = CreateBox("PowerLED", root.transform, new Vector3(0.21f, 0.118f, 0.009f), new Vector3(0.012f, 0.012f, 0.006f), screenMat).GetComponent<Renderer>();

        // Overlay sencillo de escritorio encendido (dock + ventana + icono central)
        GameObject overlay = new GameObject("DesktopOverlay");
        overlay.transform.SetParent(root.transform, false);
        CreateBox("DockBar", overlay.transform, new Vector3(0f, 0.165f, 0.008f), new Vector3(0.22f, 0.024f, 0.004f), aluminum);
        CreateBox("StartWindow", overlay.transform, new Vector3(0f, 0.295f, 0.008f), new Vector3(0.18f, 0.12f, 0.004f), aluminum);
        overlay.SetActive(false);

        // Teclado y mouse inalambricos sobre la mesa
        CreateBox("Keyboard", root.transform, new Vector3(-0.04f, 0.008f, 0.16f), new Vector3(0.28f, 0.012f, 0.10f), aluminum);
        CreateBox("Mouse", root.transform, new Vector3(0.18f, 0.010f, 0.16f), new Vector3(0.055f, 0.018f, 0.095f), aluminum);

        var so = new SerializedObject(interactable);
        so.FindProperty("screenRenderer").objectReferenceValue = screenRen;
        so.FindProperty("powerLedRenderer").objectReferenceValue = ledRen;
        so.FindProperty("desktopScreenOverlay").objectReferenceValue = overlay;
        so.ApplyModifiedPropertiesWithoutUndo();

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        return prefab;
    }

    private static Transform FindAula11()
    {
        GameObject bldg = GameObject.Find("FICCT_Edificio");
        if (bldg == null) return null;
        Transform piso1 = bldg.transform.Find("Piso_1");
        if (piso1 == null) return null;
        return piso1.Find("Aula 11");
    }

    private static GameObject CreateBox(string name, Transform parent, Vector3 localPos, Vector3 localScale, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = localScale;
        var col = go.GetComponent<Collider>();
        if (col != null) Object.DestroyImmediate(col);
        var r = go.GetComponent<Renderer>();
        if (r != null && mat != null) r.sharedMaterial = mat;
        return go;
    }

    private static Material EnsureMat(string path, Color color, bool emission)
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            mat.color = color;
            if (emission) mat.EnableKeyword("_EMISSION");
            AssetDatabase.CreateAsset(mat, path);
        }
        return mat;
    }

    private static void EnsureFolder(string path)
    {
        if (!Directory.Exists(path)) Directory.CreateDirectory(path);
    }
}
