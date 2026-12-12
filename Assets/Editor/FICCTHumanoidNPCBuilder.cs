using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Genera el modelo humanoide 3D articulado completo (cabeza, torso, brazos, manos, piernas, pies,
/// vestimenta y mochila), sus 5 clips de animacion (Idle, Walk, Run, Trapped, Disoriented),
/// el AnimatorController y el prefab NPC_Evacuacion.prefab.
/// </summary>
public static class FICCTHumanoidNPCBuilder
{
    private const string AnimFolder = "Assets/Animaciones";
    private const string ControllerPath = "Assets/Animaciones/NPC_Humanoid.controller";
    private const string PrefabPath = "Assets/Prefabricados/Personajes/NPC_Evacuacion.prefab";
    private const string BaseMaterialPath = "Assets/Materiales/FICCT/NPC_HumanoidBase.mat";

    [MenuItem("FICCT/Personajes/1. Generar Prefab Humano 3D y Animaciones")]
    public static GameObject BuildHumanoidPrefabAndAnimations()
    {
        EnsureFolder("Assets/Animaciones");
        EnsureFolder("Assets/Prefabricados/Personajes");
        EnsureFolder("Assets/Materiales/FICCT");

        Material baseMat = EnsureBaseMaterial();
        AnimatorController controller = BuildAnimatorController();
        if (controller == null)
        {
            Debug.LogError("[FICCT-NPC] No se pudo crear AnimatorController en " + ControllerPath + ". Se detiene la generacion del prefab.");
            return null;
        }

        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        AssetDatabase.ImportAsset(ControllerPath, ImportAssetOptions.ForceSynchronousImport);

        RuntimeAnimatorController runtimeCtrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ControllerPath);
        if (runtimeCtrl == null)
            runtimeCtrl = controller;

        if (runtimeCtrl == null)
        {
            Debug.LogError("[FICCT-NPC] AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController> devolvio null para " + ControllerPath + ". Se detiene la generacion del prefab.");
            return null;
        }

        GameObject root = new GameObject("NPC_Evacuacion");
        var agent = root.AddComponent<NavMeshAgent>();
        agent.radius = 0.22f;
        agent.height = 1.8f;
        agent.speed = 1.8f;
        agent.angularSpeed = 360f;
        agent.acceleration = 10f;

        var capCol = root.AddComponent<CapsuleCollider>();
        capCol.radius = 0.22f;
        capCol.height = 1.8f;
        capCol.center = new Vector3(0f, 0.9f, 0f);

        root.AddComponent<NPCWaypointPatrol>();
        root.AddComponent<EvacuationNPC>();
        var appearance = root.AddComponent<NPCHumanoidAppearance>();

        // Jerarquia articulada bajo VisualRoot (sin colliders para no interferir con NavMeshAgent)
        Transform visualRoot = new GameObject("VisualRoot").transform;
        visualRoot.SetParent(root.transform, false);

        var animator = visualRoot.gameObject.AddComponent<Animator>();
        animator.runtimeAnimatorController = runtimeCtrl;
        animator.applyRootMotion = false;
        var animSo = new SerializedObject(animator);
        var ctrlProp = animSo.FindProperty("m_Controller");
        if (ctrlProp != null)
        {
            ctrlProp.objectReferenceValue = runtimeCtrl;
            animSo.ApplyModifiedPropertiesWithoutUndo();
        }

        var skinList = new List<Renderer>();
        var hairList = new List<Renderer>();
        var torsoList = new List<Renderer>();
        var pantsList = new List<Renderer>();
        var shoeList = new List<Renderer>();

        Transform hips = CreateJoint("Hips", visualRoot, new Vector3(0f, 0.92f, 0f));
        pantsList.Add(CreatePart("PelvisMesh", hips, PrimitiveType.Cube, new Vector3(0f, 0f, 0f), new Vector3(0.30f, 0.14f, 0.20f), baseMat));

        Transform spine = CreateJoint("Spine", hips, new Vector3(0f, 0.08f, 0f));
        torsoList.Add(CreatePart("TorsoMesh", spine, PrimitiveType.Cube, new Vector3(0f, 0.22f, 0f), new Vector3(0.32f, 0.44f, 0.21f), baseMat));
        torsoList.Add(CreatePart("ChestMesh", spine, PrimitiveType.Cube, new Vector3(0f, 0.36f, 0f), new Vector3(0.36f, 0.20f, 0.23f), baseMat));

        // Mochila universitaria
        GameObject backpack = CreatePart("Backpack", spine, PrimitiveType.Cube, new Vector3(0f, 0.26f, -0.17f), new Vector3(0.26f, 0.34f, 0.14f), baseMat).gameObject;

        // Cuello, cabeza, cabello y ojos
        Transform neck = CreateJoint("Neck", spine, new Vector3(0f, 0.48f, 0f));
        skinList.Add(CreatePart("NeckMesh", neck, PrimitiveType.Cylinder, new Vector3(0f, 0.04f, 0f), new Vector3(0.10f, 0.06f, 0.10f), baseMat));

        Transform head = CreateJoint("Head", neck, new Vector3(0f, 0.09f, 0f));
        skinList.Add(CreatePart("HeadMesh", head, PrimitiveType.Sphere, new Vector3(0f, 0.11f, 0f), new Vector3(0.21f, 0.24f, 0.22f), baseMat));
        hairList.Add(CreatePart("HairCap", head, PrimitiveType.Sphere, new Vector3(0f, 0.15f, -0.015f), new Vector3(0.22f, 0.18f, 0.23f), baseMat));
        hairList.Add(CreatePart("LeftEye", head, PrimitiveType.Sphere, new Vector3(-0.045f, 0.12f, 0.095f), new Vector3(0.025f, 0.025f, 0.02f), baseMat));
        hairList.Add(CreatePart("RightEye", head, PrimitiveType.Sphere, new Vector3(0.045f, 0.12f, 0.095f), new Vector3(0.025f, 0.025f, 0.02f), baseMat));

        // Brazos y manos
        BuildArm("Left", -1f, spine, baseMat, torsoList, skinList);
        BuildArm("Right", 1f, spine, baseMat, torsoList, skinList);

        // Piernas y pies
        BuildLeg("Left", -1f, hips, baseMat, pantsList, shoeList);
        BuildLeg("Right", 1f, hips, baseMat, pantsList, shoeList);

        // Asignar listas a NPCHumanoidAppearance
        var so = new SerializedObject(appearance);
        so.FindProperty("visualRoot").objectReferenceValue = visualRoot;
        SetArray(so.FindProperty("skinRenderers"), skinList);
        SetArray(so.FindProperty("hairRenderers"), hairList);
        SetArray(so.FindProperty("torsoRenderers"), torsoList);
        SetArray(so.FindProperty("pantsRenderers"), pantsList);
        SetArray(so.FindProperty("shoeRenderers"), shoeList);
        so.FindProperty("backpackObject").objectReferenceValue = backpack;
        so.FindProperty("backpackRenderer").objectReferenceValue = backpack.GetComponent<Renderer>();
        so.ApplyModifiedProperties();

        appearance.ApplyVariation(0, NPCRole.Normal);

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        AssetDatabase.ImportAsset(PrefabPath, ImportAssetOptions.ForceSynchronousImport);
        prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);

        var checkAnim = prefab != null ? prefab.GetComponentInChildren<Animator>(true) : null;
        if (checkAnim != null && checkAnim.runtimeAnimatorController == null)
        {
            using (var scope = new PrefabUtility.EditPrefabContentsScope(PrefabPath))
            {
                var scopedAnim = scope.prefabContentsRoot.GetComponentInChildren<Animator>(true);
                if (scopedAnim != null)
                {
                    scopedAnim.runtimeAnimatorController = runtimeCtrl;
                    scopedAnim.applyRootMotion = false;
                    var scopedSo = new SerializedObject(scopedAnim);
                    var scopedProp = scopedSo.FindProperty("m_Controller");
                    if (scopedProp != null)
                    {
                        scopedProp.objectReferenceValue = runtimeCtrl;
                        scopedSo.ApplyModifiedPropertiesWithoutUndo();
                    }
                }
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(PrefabPath, ImportAssetOptions.ForceSynchronousImport);
            prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            checkAnim = prefab != null ? prefab.GetComponentInChildren<Animator>(true) : null;
        }

        if (checkAnim == null || checkAnim.runtimeAnimatorController == null)
        {
            Debug.LogError("[FICCT-NPC] El prefab se guardo sin RuntimeAnimatorController asignado en " + PrefabPath + ". Verifica " + ControllerPath);
            return null;
        }

        Debug.Log("[FICCT-NPC] Prefab humanoide 3D y Animator verificados en " + PrefabPath + " -> " + checkAnim.runtimeAnimatorController.name);
        return prefab;
    }

    [MenuItem("FICCT/Personajes/2. Crear Escena de Prueba Temporal (Solo Personaje)")]
    public static void CreateTemporaryPreviewScene()
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (prefab == null)
            prefab = BuildHumanoidPrefabAndAnimations();

        EnsureFolder("Assets/Scenes/Pruebas");
        var scene = UnityEditor.SceneManagement.EditorSceneManager.NewScene(
            UnityEditor.SceneManagement.NewSceneSetup.DefaultGameObjects,
            UnityEditor.SceneManagement.NewSceneMode.Single);

        var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "SueloPrueba";
        ground.transform.localScale = new Vector3(2f, 1f, 1f);

        string[] labels = { "Idle", "Walk", "Run", "Trapped", "Disoriented" };
        NPCRole[] roles = { NPCRole.Normal, NPCRole.Normal, NPCRole.Normal, NPCRole.Trapped, NPCRole.Disoriented };
        for (int i = 0; i < 5; i++)
        {
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            inst.name = "Preview_" + labels[i];
            inst.transform.position = new Vector3((i - 2) * 1.4f, 0f, 0f);
            inst.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            var app = inst.GetComponent<NPCHumanoidAppearance>();
            if (app != null) app.ApplyVariation(i, roles[i]);

            var anim = inst.GetComponentInChildren<Animator>();
            if (anim != null)
            {
                anim.SetFloat("Speed", i == 1 ? 1.5f : (i == 2 ? 3.2f : 0f));
                anim.SetBool("IsTrapped", i == 3);
                anim.SetBool("IsDisoriented", i == 4);
            }
        }

        if (Camera.main != null)
        {
            Camera.main.transform.position = new Vector3(0f, 1.4f, -4.8f);
            Camera.main.transform.LookAt(new Vector3(0f, 1.0f, 0f));
        }

        string scenePath = "Assets/Scenes/Pruebas/Test_NPC_Humanoide.unity";
        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene, scenePath);
        Debug.Log("[FICCT-NPC] Escena de prueba temporal creada en " + scenePath);
    }

    private static void BuildArm(string side, float sign, Transform spine, Material mat, List<Renderer> torsoList, List<Renderer> skinList)
    {
        Transform upper = CreateJoint(side + "UpperArm", spine, new Vector3(sign * 0.22f, 0.42f, 0f));
        torsoList.Add(CreatePart(side + "UpperArmMesh", upper, PrimitiveType.Capsule, new Vector3(0f, -0.14f, 0f), new Vector3(0.09f, 0.15f, 0.09f), mat));

        Transform fore = CreateJoint(side + "Forearm", upper, new Vector3(0f, -0.28f, 0f));
        skinList.Add(CreatePart(side + "ForearmMesh", fore, PrimitiveType.Capsule, new Vector3(0f, -0.12f, 0f), new Vector3(0.075f, 0.13f, 0.075f), mat));

        Transform hand = CreateJoint(side + "Hand", fore, new Vector3(0f, -0.25f, 0f));
        skinList.Add(CreatePart(side + "HandMesh", hand, PrimitiveType.Sphere, new Vector3(0f, -0.03f, 0f), new Vector3(0.065f, 0.08f, 0.055f), mat));
    }

    private static void BuildLeg(string side, float sign, Transform hips, Material mat, List<Renderer> pantsList, List<Renderer> shoeList)
    {
        Transform thigh = CreateJoint(side + "Thigh", hips, new Vector3(sign * 0.10f, -0.05f, 0f));
        pantsList.Add(CreatePart(side + "ThighMesh", thigh, PrimitiveType.Capsule, new Vector3(0f, -0.21f, 0f), new Vector3(0.12f, 0.22f, 0.12f), mat));

        Transform shin = CreateJoint(side + "Shin", thigh, new Vector3(0f, -0.43f, 0f));
        pantsList.Add(CreatePart(side + "ShinMesh", shin, PrimitiveType.Capsule, new Vector3(0f, -0.20f, 0f), new Vector3(0.10f, 0.21f, 0.10f), mat));

        Transform foot = CreateJoint(side + "Foot", shin, new Vector3(0f, -0.41f, 0f));
        shoeList.Add(CreatePart(side + "FootMesh", foot, PrimitiveType.Cube, new Vector3(0f, -0.02f, 0.05f), new Vector3(0.10f, 0.06f, 0.22f), mat));
    }

    private static AnimatorController BuildAnimatorController()
    {
        if (File.Exists(ControllerPath)) AssetDatabase.DeleteAsset(ControllerPath);
        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
        ctrl.AddParameter("IsTrapped", AnimatorControllerParameterType.Bool);
        ctrl.AddParameter("IsDisoriented", AnimatorControllerParameterType.Bool);

        var sm = ctrl.layers[0].stateMachine;
        var idle = sm.AddState("Idle");
        var walk = sm.AddState("Walk");
        var run = sm.AddState("Run");
        var trapped = sm.AddState("Trapped");
        var disoriented = sm.AddState("Disoriented");

        idle.motion = CreateIdleClip();
        walk.motion = CreateLocomotionClip("NPC_Walk", 0.9f, 28f, 24f, 6f);
        run.motion = CreateLocomotionClip("NPC_Run", 0.55f, 44f, 42f, 14f);
        trapped.motion = CreateTrappedClip();
        disoriented.motion = CreateDisorientedClip();

        sm.defaultState = idle;

        AddTransition(idle, walk, AnimatorConditionMode.Greater, 0.15f, "Speed");
        AddTransition(walk, idle, AnimatorConditionMode.Less, 0.15f, "Speed");
        AddTransition(walk, run, AnimatorConditionMode.Greater, 2.3f, "Speed");
        AddTransition(run, walk, AnimatorConditionMode.Less, 2.3f, "Speed");

        AddBoolAnyTransition(sm, trapped, "IsTrapped", true);
        AddBoolTransition(trapped, idle, "IsTrapped", false);

        AddBoolAnyTransition(sm, disoriented, "IsDisoriented", true);
        AddBoolTransition(disoriented, idle, "IsDisoriented", false);

        return ctrl;
    }

    private static AnimationClip CreateIdleClip()
    {
        var clip = NewLoopClip("NPC_Idle");
        SetEulerCurve(clip, "Hips/Spine", "x", new[] { (0f, 0f), (1f, 2f), (2f, 0f) });
        SetEulerCurve(clip, "Hips/Spine/Neck/Head", "y", new[] { (0f, -4f), (1f, 4f), (2f, -4f) });
        return SaveClip(clip, "NPC_Idle.anim");
    }

    private static AnimationClip CreateLocomotionClip(string name, float period, float legAmp, float armAmp, float lean)
    {
        var clip = NewLoopClip(name);
        float q1 = period * 0.25f, h = period * 0.5f, q3 = period * 0.75f;

        SetEulerCurve(clip, "Hips/Spine", "x", new[] { (0f, lean), (period, lean) });
        SetEulerCurve(clip, "Hips/LeftThigh", "x", new[] { (0f, 0f), (q1, -legAmp), (h, 0f), (q3, legAmp), (period, 0f) });
        SetEulerCurve(clip, "Hips/RightThigh", "x", new[] { (0f, 0f), (q1, legAmp), (h, 0f), (q3, -legAmp), (period, 0f) });
        SetEulerCurve(clip, "Hips/LeftThigh/LeftShin", "x", new[] { (0f, 6f), (q1, 18f), (h, 6f), (q3, 35f), (period, 6f) });
        SetEulerCurve(clip, "Hips/RightThigh/RightShin", "x", new[] { (0f, 6f), (q1, 35f), (h, 6f), (q3, 18f), (period, 6f) });
        SetEulerCurve(clip, "Hips/Spine/LeftUpperArm", "x", new[] { (0f, 0f), (q1, armAmp), (h, 0f), (q3, -armAmp), (period, 0f) });
        SetEulerCurve(clip, "Hips/Spine/RightUpperArm", "x", new[] { (0f, 0f), (q1, -armAmp), (h, 0f), (q3, armAmp), (period, 0f) });
        SetEulerCurve(clip, "Hips/Spine/LeftUpperArm/LeftForearm", "x", new[] { (0f, -20f), (period, -20f) });
        SetEulerCurve(clip, "Hips/Spine/RightUpperArm/RightForearm", "x", new[] { (0f, -20f), (period, -20f) });

        return SaveClip(clip, name + ".anim");
    }

    private static AnimationClip CreateTrappedClip()
    {
        var clip = NewLoopClip("NPC_Trapped");
        SetPosYCurve(clip, "Hips", new[] { (0f, 0.58f), (0.6f, 0.61f), (1.2f, 0.58f) });
        SetEulerCurve(clip, "Hips/LeftThigh", "x", new[] { (0f, -65f), (1.2f, -65f) });
        SetEulerCurve(clip, "Hips/RightThigh", "x", new[] { (0f, -65f), (1.2f, -65f) });
        SetEulerCurve(clip, "Hips/LeftThigh/LeftShin", "x", new[] { (0f, 110f), (1.2f, 110f) });
        SetEulerCurve(clip, "Hips/RightThigh/RightShin", "x", new[] { (0f, 110f), (1.2f, 110f) });
        SetEulerCurve(clip, "Hips/Spine", "x", new[] { (0f, 14f), (1.2f, 14f) });
        SetEulerCurve(clip, "Hips/Spine/RightUpperArm", "x", new[] { (0f, -135f), (0.6f, -155f), (1.2f, -135f) });
        return SaveClip(clip, "NPC_Trapped.anim");
    }

    private static AnimationClip CreateDisorientedClip()
    {
        var clip = NewLoopClip("NPC_Disoriented");
        SetEulerCurve(clip, "Hips/Spine/Neck/Head", "y", new[] { (0f, -35f), (0.8f, 35f), (1.6f, -35f) });
        SetEulerCurve(clip, "Hips/Spine", "y", new[] { (0f, -8f), (0.8f, 8f), (1.6f, -8f) });
        SetEulerCurve(clip, "Hips/Spine/RightUpperArm", "x", new[] { (0f, -65f), (1.6f, -65f) });
        SetEulerCurve(clip, "Hips/Spine/RightUpperArm/RightForearm", "x", new[] { (0f, -75f), (1.6f, -75f) });
        return SaveClip(clip, "NPC_Disoriented.anim");
    }

    private static AnimationClip NewLoopClip(string name)
    {
        var clip = new AnimationClip { name = name };
        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = true;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        return clip;
    }

    private static AnimationClip SaveClip(AnimationClip clip, string fileName)
    {
        string path = Path.Combine(AnimFolder, fileName).Replace("\\", "/");
        if (File.Exists(path)) AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(clip, path);
        return clip;
    }

    private static void SetEulerCurve(AnimationClip clip, string relPath, string axis, (float t, float v)[] keys)
    {
        var kf = new Keyframe[keys.Length];
        for (int i = 0; i < keys.Length; i++) kf[i] = new Keyframe(keys[i].t, keys[i].v);
        clip.SetCurve(relPath, typeof(Transform), "localEulerAnglesRaw." + axis, new AnimationCurve(kf));
    }

    private static void SetPosYCurve(AnimationClip clip, string relPath, (float t, float v)[] keys)
    {
        var kf = new Keyframe[keys.Length];
        for (int i = 0; i < keys.Length; i++) kf[i] = new Keyframe(keys[i].t, keys[i].v);
        clip.SetCurve(relPath, typeof(Transform), "m_LocalPosition.y", new AnimationCurve(kf));
    }

    private static void AddTransition(AnimatorState from, AnimatorState to, AnimatorConditionMode mode, float threshold, string param)
    {
        var tr = from.AddTransition(to);
        tr.hasExitTime = false;
        tr.duration = 0.15f;
        tr.AddCondition(mode, threshold, param);
    }

    private static void AddBoolAnyTransition(AnimatorStateMachine sm, AnimatorState to, string param, bool val)
    {
        var tr = sm.AddAnyStateTransition(to);
        tr.hasExitTime = false;
        tr.canTransitionToSelf = false;
        tr.duration = 0.15f;
        tr.AddCondition(val ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0f, param);
    }

    private static void AddBoolTransition(AnimatorState from, AnimatorState to, string param, bool val)
    {
        var tr = from.AddTransition(to);
        tr.hasExitTime = false;
        tr.duration = 0.15f;
        tr.AddCondition(val ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0f, param);
    }

    private static Material EnsureBaseMaterial()
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(BaseMaterialPath);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            mat.color = Color.white;
            AssetDatabase.CreateAsset(mat, BaseMaterialPath);
        }
        return mat;
    }

    private static Transform CreateJoint(string name, Transform parent, Vector3 localPos)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        return go.transform;
    }

    private static Renderer CreatePart(string name, Transform parent, PrimitiveType type, Vector3 localPos, Vector3 localScale, Material mat)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = localScale;
        var col = go.GetComponent<Collider>();
        if (col != null) Object.DestroyImmediate(col);
        var r = go.GetComponent<Renderer>();
        if (r != null) r.sharedMaterial = mat;
        return r;
    }

    private static void SetArray(SerializedProperty prop, List<Renderer> list)
    {
        prop.arraySize = list.Count;
        for (int i = 0; i < list.Count; i++)
            prop.GetArrayElementAtIndex(i).objectReferenceValue = list[i];
    }

    private static void EnsureFolder(string path)
    {
        if (!Directory.Exists(path)) Directory.CreateDirectory(path);
    }
}
