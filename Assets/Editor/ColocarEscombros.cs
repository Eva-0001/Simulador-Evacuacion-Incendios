using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Herramientas de Editor para posicionar DynamicRouteBlocker y EscombrosVisual
/// midiendo los bounds reales de paredes/piso y guardando la escena en disco.
/// </summary>
public static class ColocarEscombros
{
    private const string Clave = "FICCT.Escombros";
    private const string DebrisMaterialPath = "Assets/Materiales/FICCT/Escombros_Material.mat";

    [System.Serializable]
    private class Datos
    {
        public Vector3 posicion;
        public float giro;
        public float ancho;
        public float alto;
        public float grosor;
    }

    [MenuItem("FICCT/Colocar escombro en pasillo Docentes-CI Informatica")]
    private static void ColocarEnPasilloNorte()
    {
        if (Application.isPlaying)
        {
            Debug.LogError("[FICCT-Escombros] Sal de Play Mode para colocar y guardar el escombro en Edit Mode.");
            return;
        }

        GameObject edificio = GameObject.Find("FICCT_Edificio");
        if (edificio == null)
        {
            Debug.LogError("[FICCT-Escombros] No se encontro 'FICCT_Edificio' en la escena.");
            return;
        }

        Transform piso0 = edificio.transform.Find("Piso_0");
        if (piso0 == null)
        {
            Debug.LogError("[FICCT-Escombros] No se encontro 'Piso_0' dentro de FICCT_Edificio.");
            return;
        }

        Transform ciInfo = piso0.Find("Centro interno Info y Robotica");
        Transform banoDoc = piso0.Find("Bano docentes");
        if (ciInfo == null || banoDoc == null)
        {
            Debug.LogError("[FICCT-Escombros] No se encontraron 'Centro interno Info y Robotica' y/o 'Bano docentes' en Piso_0.");
            return;
        }

        if (!TryGetWallBounds(ciInfo, "Muro_N", out Bounds muroSurPasillo))
        {
            Debug.LogError("[FICCT-Escombros] No se pudieron medir los bounds de 'Centro interno Info y Robotica/Muro_N'.");
            return;
        }
        if (!TryGetWallBounds(banoDoc, "Muro_S", out Bounds muroNortePasillo))
        {
            Debug.LogError("[FICCT-Escombros] No se pudieron medir los bounds de 'Bano docentes/Muro_S'.");
            return;
        }

        // Tramo donde ambas paredes se enfrentan en X (evitando la puerta del bano y dejando paso libre en los extremos si aplica)
        float overlapMinX = Mathf.Max(muroSurPasillo.min.x, muroNortePasillo.min.x);
        float overlapMaxX = Mathf.Min(muroSurPasillo.max.x, muroNortePasillo.max.x);
        if (overlapMaxX <= overlapMinX)
        {
            Debug.LogError("[FICCT-Escombros] Las paredes Muro_N (CI Info) y Muro_S (Bano docentes) no se superponen en X.");
            return;
        }

        float grosor = 1.25f;
        float posX = Mathf.Lerp(overlapMinX, overlapMaxX, 0.30f);

        float zSur = muroSurPasillo.max.z;
        float zNorte = muroNortePasillo.min.z;
        if (zNorte <= zSur)
        {
            Debug.LogError("[FICCT-Escombros] No hay separacion valida en Z entre Muro_N y Muro_S.");
            return;
        }

        float solapePared = 0.08f; // 0.08 m dentro de cada pared para evitar huecos laterales
        float anchoReal = (zNorte - zSur) + solapePared * 2f;
        float centerZ = (zSur + zNorte) * 0.5f;

        float floorY = Mathf.Min(muroSurPasillo.min.y, muroNortePasillo.min.y);
        float ceilY = Mathf.Max(muroSurPasillo.max.y, muroNortePasillo.max.y);
        float altoReal = Mathf.Max(2.5f, ceilY - floorY);

        var datos = new Datos
        {
            posicion = new Vector3(posX, floorY, centerZ),
            giro = 90f, // Local +X queda alineado con Z (ancho de pared a pared) y Local +Z con X (grosor)
            ancho = anchoReal,
            alto = altoReal,
            grosor = grosor
        };

        Aplicar(datos, false);
        Debug.Log($"[FICCT-Escombros] Escombro colocado y guardado en pasillo Bano docentes - CI Informatica. " +
                  $"Pos={datos.posicion}, Ancho(Z)={datos.ancho:0.00} m, Alto(Y)={datos.alto:0.00} m, Grosor(X)={datos.grosor:0.00} m.");
    }

    [MenuItem("FICCT/Poner escombros delante del jugador")]
    private static void Poner()
    {
        Transform referencia = ResolverReferenciaInicio(out string origenNombre);
        if (referencia == null)
        {
            Debug.LogError("[FICCT-Escombros] No se encontro 'PlayerStartPoint' ni 'FICCTFirstPersonController' en la escena.");
            return;
        }

        float giro = Mathf.Round(referencia.eulerAngles.y / 90f) * 90f;
        Quaternion rotacion = Quaternion.Euler(0f, giro, 0f);
        Vector3 punto = referencia.position + rotacion * Vector3.forward * 1.5f;
        Vector3 derecha = rotacion * Vector3.right;

        float der = DistanciaPared(punto, derecha, referencia);
        float izq = DistanciaPared(punto, -derecha, referencia);
        if (der < 0f || izq < 0f)
        {
            Debug.LogWarning($"[FICCT-Escombros] No se encontro pared a ambos lados respecto a '{origenNombre}'. Usando ancho por defecto (3.0 m).");
            der = 1.5f;
            izq = 1.5f;
        }

        var datos = new Datos
        {
            posicion = punto + derecha * ((der - izq) / 2f),
            giro = giro,
            ancho = Mathf.Max(1.0f, der + izq) + 0.16f,
            alto = 2.8f,
            grosor = 1.2f
        };

        if (Application.isPlaying)
        {
            SessionState.SetString(Clave, JsonUtility.ToJson(datos));
            Aplicar(datos, true);
            Debug.Log($"[FICCT-Escombros] Escombros colocados en Play Mode ({origenNombre}). Ancho: {datos.ancho:0.0} m. Al detener Play Mode se guardaran en la escena.");
        }
        else
        {
            Aplicar(datos, false);
            Debug.Log($"[FICCT-Escombros] Escombros guardados en la escena respecto a '{origenNombre}'. Ancho: {datos.ancho:0.0} m.");
        }
    }

    private static bool TryGetWallBounds(Transform room, string wallName, out Bounds combined)
    {
        combined = new Bounds();
        bool hasAny = false;
        foreach (Transform t in room.GetComponentsInChildren<Transform>(true))
        {
            if (t == room) continue;
            if (!t.name.StartsWith(wallName)) continue;

            var r = t.GetComponent<Renderer>();
            if (r != null)
            {
                if (!hasAny) { combined = r.bounds; hasAny = true; }
                else combined.Encapsulate(r.bounds);
                continue;
            }
            var c = t.GetComponent<Collider>();
            if (c != null)
            {
                if (!hasAny) { combined = c.bounds; hasAny = true; }
                else combined.Encapsulate(c.bounds);
            }
        }
        return hasAny;
    }

    private static Transform ResolverReferenciaInicio(out string origenNombre)
    {
        if (Application.isPlaying)
        {
            var jugadorPlay = Object.FindAnyObjectByType<FICCTFirstPersonController>();
            if (jugadorPlay != null)
            {
                origenNombre = jugadorPlay.name;
                return jugadorPlay.transform;
            }
        }

        GameObject startPoint = GameObject.Find("PlayerStartPoint");
        if (startPoint != null)
        {
            origenNombre = "PlayerStartPoint";
            return startPoint.transform;
        }

        var jugadorEdit = Object.FindAnyObjectByType<FICCTFirstPersonController>();
        if (jugadorEdit != null)
        {
            origenNombre = jugadorEdit.name;
            return jugadorEdit.transform;
        }

        origenNombre = string.Empty;
        return null;
    }

    private static float DistanciaPared(Vector3 punto, Vector3 direccion, Transform ignorarRoot)
    {
        float menor = -1f;
        foreach (var hit in Physics.RaycastAll(punto + Vector3.up * 1.6f, direccion, 20f, ~0, QueryTriggerInteraction.Ignore))
        {
            Transform t = hit.collider.transform;
            if (t.IsChildOf(ignorarRoot) || t.GetComponentInParent<NavMeshAgent>() != null ||
                t.GetComponentInParent<DynamicRouteBlocker>() != null) continue;
            if (menor < 0f || hit.distance < menor) menor = hit.distance;
        }
        return menor;
    }

    private static void Aplicar(Datos datos, bool enPlay)
    {
        var bloqueo = Object.FindAnyObjectByType<DynamicRouteBlocker>();
        if (bloqueo == null)
        {
            Debug.LogError("[FICCT-Escombros] No se encontro DynamicRouteBlocker en la escena.");
            return;
        }

        var obstaculo = bloqueo.GetComponent<NavMeshObstacle>();
        var so = new SerializedObject(bloqueo);
        var visualProp = so.FindProperty("visualObstacle");
        GameObject visual = visualProp != null ? visualProp.objectReferenceValue as GameObject : null;
        if (visual == null)
        {
            Transform child = bloqueo.transform.Find("EscombrosVisual");
            if (child != null) visual = child.gameObject;
        }

        if (!enPlay)
        {
            Undo.RecordObject(bloqueo, "Colocar escombros");
            Undo.RecordObject(bloqueo.transform, "Colocar escombros");
            if (obstaculo != null) Undo.RecordObject(obstaculo, "Colocar escombros");
            if (visual != null)
            {
                Undo.RecordObject(visual, "Colocar escombros");
                Undo.RecordObject(visual.transform, "Colocar escombros");
            }
        }

        var tamano = new Vector3(datos.ancho, datos.alto, datos.grosor);
        var sizeProp = so.FindProperty("obstacleSize");
        if (sizeProp != null) sizeProp.vector3Value = tamano;
        if (visualProp != null && visual != null) visualProp.objectReferenceValue = visual;
        so.ApplyModifiedProperties();

        bloqueo.transform.SetPositionAndRotation(datos.posicion, Quaternion.Euler(0f, datos.giro, 0f));
        bloqueo.gameObject.layer = 0; // Default

        if (obstaculo != null)
        {
            obstaculo.shape = NavMeshObstacleShape.Box;
            obstaculo.center = new Vector3(0f, datos.alto * 0.5f, 0f);
            obstaculo.size = tamano;
            obstaculo.carving = true;
            obstaculo.carveOnlyStationary = true;
        }

        if (visual != null)
        {
            visual.layer = 0;
            visual.transform.localPosition = new Vector3(0f, datos.alto * 0.5f, 0f);
            visual.transform.localRotation = Quaternion.identity;
            visual.transform.localScale = tamano;

            var r = visual.GetComponent<Renderer>();
            if (r != null)
            {
                r.enabled = true;
                Material debrisMat = EnsureDebrisMaterial();
                if (debrisMat != null) r.sharedMaterial = debrisMat;
            }

            var c = visual.GetComponent<BoxCollider>();
            if (c == null) c = visual.AddComponent<BoxCollider>();
            c.isTrigger = false;
            c.center = Vector3.zero;
            c.size = Vector3.one;
            c.enabled = true;
        }

        if (enPlay)
        {
            if (obstaculo != null) obstaculo.enabled = true;
            if (visual != null) visual.SetActive(true);
        }
        else
        {
            EditorUtility.SetDirty(bloqueo);
            EditorUtility.SetDirty(bloqueo.transform);
            if (obstaculo != null) EditorUtility.SetDirty(obstaculo);
            if (visual != null)
            {
                EditorUtility.SetDirty(visual);
                EditorUtility.SetDirty(visual.transform);
            }

            var scene = bloqueo.gameObject.scene;
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
        }
    }

    private static Material EnsureDebrisMaterial()
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(DebrisMaterialPath);
        if (mat == null)
        {
            string dir = Path.GetDirectoryName(DebrisMaterialPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            mat.color = new Color(0.36f, 0.27f, 0.20f, 1f);
            AssetDatabase.CreateAsset(mat, DebrisMaterialPath);
        }
        return mat;
    }

    [InitializeOnLoadMethod]
    private static void Registrar()
    {
        EditorApplication.playModeStateChanged += estado =>
        {
            if (estado != PlayModeStateChange.EnteredEditMode) return;
            string json = SessionState.GetString(Clave, "");
            if (string.IsNullOrEmpty(json)) return;
            SessionState.EraseString(Clave);
            Aplicar(JsonUtility.FromJson<Datos>(json), false);
            Debug.Log("[FICCT-Escombros] Escombros aplicados y guardados en la escena tras salir de Play Mode.");
        };
    }
}
