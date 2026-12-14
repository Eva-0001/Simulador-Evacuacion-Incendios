#if UNITY_EDITOR
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Herramienta de Editor para asignar TODAS las senales de salida de la escena
/// activa al unico EmergencySignController, garantizar que usen SenalSalida.mat
/// y guardar la escena en disco para que persistan en el Build.
/// </summary>
public static class AsignarSenalesEmergencia
{
    private const string MenuPath = "FICCT/Asignar senales de emergencia";
    private const string SignMaterialPath = "Assets/Materiales/FICCT/SenalSalida.mat";

   [MenuItem(MenuPath)]
     public static void AssignEmergencySigns() 
    {
        if (EditorApplication.isPlaying)
      {
        Debug.LogError("[FICCT-Senales] Sal del Play Mode antes de ejecutar esta herramienta. No se realizaron cambios.");
        return;
       }

    EmergencySignController[] controllers = Object.FindObjectsByType<EmergencySignController>(
        FindObjectsInactive.Include, FindObjectsSortMode.None);
        if (controllers == null || controllers.Length == 0)
        {
            Debug.LogError("[FICCT-Senales] No se encontro ningun EmergencySignController en la escena activa. No se realizaron cambios.");
            return;
        }

        Material signMaterial = AssetDatabase.LoadAssetAtPath<Material>(SignMaterialPath);
        if (signMaterial == null)
        {
            Debug.LogError($"[FICCT-Senales] No se encontro el material '{SignMaterialPath}'. No se realizaron cambios.");
            return;
        }

        Scene activeScene = SceneManager.GetActiveScene();
        Transform[] allTransforms = Object.FindObjectsByType<Transform>(
            FindObjectsInactive.Include, FindObjectsSortMode.None);

        HashSet<MeshRenderer> uniqueRenderers = new HashSet<MeshRenderer>();

        for (int i = 0; i < allTransforms.Length; i++)
          {
            Transform candidate = allTransforms[i];
            if (candidate == null) continue;

            GameObject go = candidate.gameObject;
            if (!go.scene.IsValid() || go.scene != activeScene) continue;

            string lowerName = go.name.ToLowerInvariant();
            if (!lowerName.Contains("senal") || !lowerName.Contains("salida")) continue;

            MeshRenderer[] childRenderers = candidate.GetComponentsInChildren<MeshRenderer>(true);
            for (int j = 0; j < childRenderers.Length; j++)
            {
                if (childRenderers[j] != null)
                    uniqueRenderers.Add(childRenderers[j]);
            }
        }

        List<MeshRenderer> renderers = new List<MeshRenderer>(uniqueRenderers);
        renderers.Sort((a, b) => string.Compare(a.name, b.name, System.StringComparison.OrdinalIgnoreCase));

        if (renderers.Count == 0)
        {
            Debug.LogError(
                "[FICCT-Senales] No se encontro ningun MeshRenderer bajo objetos cuyo nombre contenga 'senal' y 'salida'. " +
                "No se realizaron cambios.");
            return;
        }

        EmergencySignController controller = controllers[0];

        int correctedMaterials = 0;
        for (int i = 0; i < renderers.Count; i++)
        {
            MeshRenderer renderer = renderers[i];
            if (renderer.sharedMaterial == signMaterial) continue;

            Undo.RecordObject(renderer, "Asignar material SenalSalida");
            renderer.sharedMaterial = signMaterial;
            EditorUtility.SetDirty(renderer);
            correctedMaterials++;
        }

        SerializedObject serializedController = new SerializedObject(controller);
        SerializedProperty signRenderersProperty = serializedController.FindProperty("signRenderers");
        if (signRenderersProperty == null)
        {
            Debug.LogError(
                "[FICCT-Senales] No se encontro la propiedad serializada 'signRenderers' en EmergencySignController. " +
                "No se modifico el controlador.");
            return;
        }

        Undo.RecordObject(controller, "Asignar senales de emergencia");
        signRenderersProperty.arraySize = renderers.Count;
        for (int i = 0; i < renderers.Count; i++)
            signRenderersProperty.GetArrayElementAtIndex(i).objectReferenceValue = renderers[i];

        serializedController.ApplyModifiedProperties();
        EditorUtility.SetDirty(controller);

        EditorSceneManager.MarkSceneDirty(activeScene);
        bool saved = EditorSceneManager.SaveScene(activeScene);
        AssetDatabase.SaveAssets();

        SerializedProperty blockedSignNameProperty = serializedController.FindProperty("blockedSignName");
        string blockedSignName = blockedSignNameProperty != null
            ? blockedSignNameProperty.stringValue
            : string.Empty;

        bool anyRendererMatchesBlockedName = false;
        if (!string.IsNullOrEmpty(blockedSignName))
        {
            for (int i = 0; i < renderers.Count; i++)
            {
                if (renderers[i].name.Contains(blockedSignName))
                {
                    anyRendererMatchesBlockedName = true;
                    break;
                }
            }
        }

        if (blockedSignNameProperty == null)
        {
            Debug.LogWarning(
                "[FICCT-Senales] No se encontro la propiedad 'blockedSignName' en EmergencySignController. " +
                "En estado Blocked ninguna senal se pondra roja hasta corregir ese campo en el Inspector.");
        }
        else if (string.IsNullOrEmpty(blockedSignName))
        {
            Debug.LogWarning(
                "[FICCT-Senales] El campo 'blockedSignName' esta vacio: TODAS las senales se pondrian rojas al bloquearse la ruta. " +
                "Define en el Inspector el nombre de la senal junto al derrumbe/escombro.");
        }
        else if (!anyRendererMatchesBlockedName)
        {
            Debug.LogWarning(
                $"[FICCT-Senales] Ninguna de las {renderers.Count} senales asignadas contiene '{blockedSignName}' en su nombre. " +
                "En estado Blocked ninguna senal se pondra roja. Cambia el campo 'blockedSignName' en el Inspector de EmergencySignController.");
        }

        StringBuilder message = new StringBuilder();
        message.AppendLine($"[FICCT-Senales] {renderers.Count} senal(es) de salida asignadas a EmergencySignController '{controller.name}':");
        for (int i = 0; i < renderers.Count; i++)
        {
            MeshRenderer renderer = renderers[i];
            string blockedMark = !string.IsNullOrEmpty(blockedSignName) && renderer.name.Contains(blockedSignName)
                ? " [Blocked]"
                : string.Empty;
            message.AppendLine($"  {i + 1}. {renderer.name} ({GetHierarchyPath(renderer.transform)}){blockedMark}");
        }

        message.AppendLine($"Materiales corregidos: {correctedMaterials} (se conservaron los que ya usaban '{signMaterial.name}').");
        message.AppendLine($"blockedSignName actual: '{(string.IsNullOrEmpty(blockedSignName) ? "<vacio>" : blockedSignName)}'.");
        message.Append(saved
            ? $"Escena guardada en '{activeScene.path}'."
            : "ADVERTENCIA: No se pudo guardar la escena automaticamente; pulsa Ctrl+S.");

        Debug.Log(message.ToString(), controller);
    }

    private static string GetHierarchyPath(Transform transform)
    {
        StringBuilder path = new StringBuilder(transform.name);
        Transform current = transform.parent;
        while (current != null)
        {
            path.Insert(0, current.name + "/");
            current = current.parent;
        }
        return path.ToString();
    }
}
#endif
