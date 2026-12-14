using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

public static class ColocarEscombros
{
    private const string Clave = "FICCT.Escombros";

    [System.Serializable]
    private class Datos { public Vector3 posicion; public float giro; public float ancho; }

    [MenuItem("FICCT/Poner escombros delante del jugador")]
    private static void Poner()
    {
        var jugador = Object.FindAnyObjectByType<FICCTFirstPersonController>();
        if (!Application.isPlaying || jugador == null)
        {
            Debug.LogWarning("Primero dale Play y camina hasta la entrada.");
            return;
        }

        float giro = Mathf.Round(jugador.transform.eulerAngles.y / 90f) * 90f;
        Quaternion rotacion = Quaternion.Euler(0f, giro, 0f);
        Vector3 punto = jugador.transform.position + rotacion * Vector3.forward * 1.5f;
        Vector3 derecha = rotacion * Vector3.right;

        float der = DistanciaPared(punto, derecha, jugador.transform);
        float izq = DistanciaPared(punto, -derecha, jugador.transform);
        if (der < 0f || izq < 0f)
        {
            Debug.LogWarning("No encontre pared a ambos lados. Acercate mas a la entrada.");
            return;
        }

        var datos = new Datos
        {
            posicion = punto + derecha * ((der - izq) / 2f),
            giro = giro,
            ancho = der + izq
        };
        SessionState.SetString(Clave, JsonUtility.ToJson(datos));
        Aplicar(datos);
        Debug.Log("Escombros colocados. Ancho: " + datos.ancho.ToString("0.0") + " m. Deten el juego para guardarlos.");
    }

    private static float DistanciaPared(Vector3 punto, Vector3 direccion, Transform jugador)
    {
        float menor = -1f;
        foreach (var hit in Physics.RaycastAll(punto + Vector3.up * 1.6f, direccion, 20f, ~0, QueryTriggerInteraction.Ignore))
        {
            Transform t = hit.collider.transform;
            if (t.IsChildOf(jugador) || t.GetComponentInParent<NavMeshAgent>() != null ||
                t.GetComponentInParent<DynamicRouteBlocker>() != null) continue;
            if (menor < 0f || hit.distance < menor) menor = hit.distance;
        }
        return menor;
    }

    private static void Aplicar(Datos datos)
    {
        var bloqueo = Object.FindAnyObjectByType<DynamicRouteBlocker>();
        if (bloqueo == null) return;

        var so = new SerializedObject(bloqueo);
        var tamano = new Vector3(datos.ancho, 2.5f, 1f);
        so.FindProperty("obstacleSize").vector3Value = tamano;
        var automatico = so.FindProperty("placeInPassage");
        if (automatico != null) automatico.boolValue = false;
        so.ApplyModifiedProperties();

        bloqueo.transform.SetPositionAndRotation(datos.posicion, Quaternion.Euler(0f, datos.giro, 0f));
        var obstaculo = bloqueo.GetComponent<NavMeshObstacle>();
        obstaculo.size = tamano;

        var visual = so.FindProperty("visualObstacle").objectReferenceValue as GameObject;
        if (visual != null)
        {
            Vector3 escala = visual.transform.localScale;
            escala.x = datos.ancho;
            visual.transform.localScale = escala;
        }

        if (Application.isPlaying)
        {
            obstaculo.enabled = true;
            if (visual != null) visual.SetActive(true);
        }
        else
        {
            EditorUtility.SetDirty(bloqueo.transform);
            EditorSceneManager.MarkSceneDirty(bloqueo.gameObject.scene);
        }
    }

    [InitializeOnLoadMethod]
    private static void Registrar()
    {
        EditorApplication.playModeStateChanged += estado =>
        {
            if (estado != PlayModeStateChange.EnteredEditMode) return;
            string json = SessionState.GetString(Clave, "");
            if (json == "") return;
            SessionState.EraseString(Clave);
            Aplicar(JsonUtility.FromJson<Datos>(json));
            Debug.Log("Escombros guardados en la escena. Pulsa Ctrl+S.");
        };
    }
}