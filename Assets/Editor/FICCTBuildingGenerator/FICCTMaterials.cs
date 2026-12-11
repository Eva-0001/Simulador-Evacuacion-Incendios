// Assets/Editor/FICCTBuildingGenerator/FICCTMaterials.cs
// Creacion y configuracion de materiales URP del generador FICCT.
using UnityEditor;
using UnityEngine;

public static partial class FICCTBuildingGenerator
{
    static Material M(string name, Color c, bool emissive = false)
    {
        return GetOrCreateMaterial(name, c, emissive, 0.1f, 0f);
    }

    internal static Material GetOrCreateMaterial(string name, Color c, bool emissive = false, float smoothness = 0.1f, float metallic = 0f)
    {
        Material cached;
        if (mats.TryGetValue(name, out cached) && cached != null) return cached;

        if (!AssetDatabase.IsValidFolder(MaterialsRootFolder))
            AssetDatabase.CreateFolder("Assets", "Materiales");
        if (!AssetDatabase.IsValidFolder(MaterialsFolder))
            AssetDatabase.CreateFolder(MaterialsRootFolder, "FICCT");

        var urpLit = Shader.Find("Universal Render Pipeline/Lit");
        var sh = urpLit != null ? urpLit : Shader.Find("Standard");
        if (sh == null)
        {
            Debug.LogError("[FICCT] No se encontro el shader 'Universal Render Pipeline/Lit' ni 'Standard'.");
            return null;
        }

        string path = MaterialsFolder + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(sh);
            AssetDatabase.CreateAsset(m, path);
        }
        else if (urpLit != null && m.shader != urpLit)
        {
            m.shader = urpLit;
        }

        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Color")) m.SetColor("_Color", c);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
        if (emissive)
        {
            m.EnableKeyword("_EMISSION");
            if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", c * 1.5f);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }

        EditorUtility.SetDirty(m);
        mats[name] = m;
        return m;
    }

    static Material FloorMat(string type)
    {
        switch (type)
        {
            case "aula": return M("Piso_Aula", new Color(1f, 0.95f, 0.78f));
            case "lab": return M("Piso_Lab", new Color(0.75f, 0.95f, 0.85f));
            case "servicio": return M("Piso_Servicio", new Color(0.9f, 0.96f, 0.88f));
            case "bano": return M("Piso_Bano", new Color(0.85f, 0.92f, 0.98f));
            case "especial": return M("Piso_Especial", new Color(0.94f, 0.88f, 0.94f));
            case "terraza": return M("Piso_Terraza", new Color(0.9f, 0.85f, 0.75f));
            default: return M("Piso_Otro", new Color(0.8f, 0.8f, 0.8f));
        }
    }

    static Material WallMat() => M("Muro", new Color(0.92f, 0.92f, 0.9f));
    static Material FacadeWhiteMat() => GetOrCreateMaterial("Fachada_Blanco", new Color(0.94f, 0.94f, 0.93f), false, 0.15f, 0f);
    static Material FacadeFrameGrayMat() => GetOrCreateMaterial("Fachada_MarcoGris", new Color(0.83f, 0.84f, 0.84f), false, 0.12f, 0f);
    static Material FacadeDarkGlassMat() => GetOrCreateMaterial("Fachada_VidrioOscuro", new Color(0.09f, 0.11f, 0.13f), false, 0.75f, 0.15f);
    static Material FacadeDarkMetalMat() => GetOrCreateMaterial("Fachada_BarandaOscura", new Color(0.14f, 0.15f, 0.16f), false, 0.45f, 0.35f);

    static Material CeramicTileMat() => GetOrCreateMaterial("Ceramica_Baldosa", new Color(0.96f, 0.95f, 0.91f), false, 0.34f, 0.02f);
    static Material CeramicGroutMat() => GetOrCreateMaterial("Ceramica_Junta", new Color(0.88f, 0.88f, 0.85f), false, 0.16f, 0f);
    static Material FurnitureMetalMat() => GetOrCreateMaterial("Aula_Metal", new Color(0.32f, 0.35f, 0.38f), false, 0.42f, 0.62f);
    static Material TableTopMat() => GetOrCreateMaterial("Aula_MesaBlanca", new Color(0.96f, 0.96f, 0.93f), false, 0.28f, 0.02f);
    static Material ChairBlueMat() => GetOrCreateMaterial("Aula_SillaAzul", new Color(0.035f, 0.18f, 0.68f), false, 0.3f, 0.02f);
    static Material BoardMat() => GetOrCreateMaterial("Aula_PizarraBlanca", new Color(0.97f, 0.97f, 0.94f), false, 0.18f, 0f);
    static Material WoodenDoorMat() => GetOrCreateMaterial("Puerta_Madera", new Color(0.45f, 0.24f, 0.11f), false, 0.22f, 0.02f);
    static Material TransparentGlassMat()
    {
        var m = GetOrCreateMaterial("Vidrio_Transparente", new Color(0.68f, 0.82f, 0.92f, 0.30f), false, 0.82f, 0.05f);
        if (m == null) return null;

        if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);
        if (m.HasProperty("_Blend")) m.SetFloat("_Blend", 0f);
        if (m.HasProperty("_ZWrite")) m.SetFloat("_ZWrite", 0f);
        if (m.HasProperty("_SrcBlend")) m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        if (m.HasProperty("_DstBlend")) m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.SetOverrideTag("RenderType", "Transparent");
        m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material BenchWoodMat() => GetOrCreateMaterial("Banca_MaderaOscura", new Color(0.28f, 0.16f, 0.09f), false, 0.24f, 0.02f);
    static Material BenchMetalMat() => GetOrCreateMaterial("Banca_MetalGris", new Color(0.55f, 0.57f, 0.60f), false, 0.45f, 0.55f);
    static Material ElevatorWallMat() => GetOrCreateMaterial("Ascensor_MuroGrisOscuro", new Color(0.243f, 0.243f, 0.243f), false, 0.18f, 0.05f);
    static Material ElevatorDoorMat() => GetOrCreateMaterial("Ascensor_PuertaMetal", new Color(0.784f, 0.784f, 0.784f), false, 0.55f, 0.65f);
    static Material ElevatorFrameMat() => GetOrCreateMaterial("Ascensor_MarcoGris", new Color(0.65f, 0.67f, 0.69f), false, 0.45f, 0.50f);
    static Material ElevatorCabinMat() => GetOrCreateMaterial("Ascensor_CabinaInterior", new Color(0.86f, 0.86f, 0.84f), false, 0.22f, 0.05f);
    static Material ElevatorIndicatorMat() => GetOrCreateMaterial("Ascensor_Indicador", new Color(0.08f, 0.78f, 0.35f), true, 0.3f, 0f);
    static Material LibraryDeskMat() => GetOrCreateMaterial("Biblioteca_MostradorGris", new Color(0.82f, 0.84f, 0.86f), false, 0.22f, 0.05f);
    static Material LateralWindowFrameMat() => GetOrCreateMaterial("Ventana_MarcoClaro", new Color(0.72f, 0.75f, 0.78f), false, 0.45f, 0.55f);
    static Material ACUnitBodyMat() => GetOrCreateMaterial("AC_Cuerpo", new Color(0.90f, 0.90f, 0.88f), false, 0.25f, 0.05f);
    static Material ACUnitGrilleMat() => GetOrCreateMaterial("AC_Rejilla", new Color(0.18f, 0.20f, 0.22f), false, 0.30f, 0.20f);
}
