using UnityEngine;

/// <summary>
/// Aplica variaciones de vestimenta universitaria, tono de piel, cabello, estatura y mochila
/// sobre el modelo humanoide 3D articulado mediante MaterialPropertyBlock sin duplicar materiales.
/// </summary>
public class NPCHumanoidAppearance : MonoBehaviour
{
    [Header("Grupos de Renderers")]
    [SerializeField] private Transform visualRoot;
    [SerializeField] private Renderer[] skinRenderers;
    [SerializeField] private Renderer[] hairRenderers;
    [SerializeField] private Renderer[] torsoRenderers;
    [SerializeField] private Renderer[] pantsRenderers;
    [SerializeField] private Renderer[] shoeRenderers;
    [SerializeField] private GameObject backpackObject;
    [SerializeField] private Renderer backpackRenderer;

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    private static readonly Color[] SkinPalette =
    {
        new Color(0.92f, 0.76f, 0.64f),
        new Color(0.84f, 0.65f, 0.50f),
        new Color(0.70f, 0.49f, 0.36f),
        new Color(0.52f, 0.35f, 0.24f),
        new Color(0.95f, 0.82f, 0.72f)
    };

    private static readonly Color[] HairPalette =
    {
        new Color(0.08f, 0.07f, 0.07f),
        new Color(0.22f, 0.14f, 0.09f),
        new Color(0.38f, 0.24f, 0.12f),
        new Color(0.65f, 0.50f, 0.28f),
        new Color(0.35f, 0.35f, 0.37f)
    };

    private static readonly Color[] TopPalette =
    {
        new Color(0.14f, 0.28f, 0.52f), // azul universitario
        new Color(0.58f, 0.14f, 0.18f), // guindo
        new Color(0.18f, 0.42f, 0.28f), // verde oliva
        new Color(0.22f, 0.24f, 0.28f), // gris oscuro
        new Color(0.76f, 0.54f, 0.16f), // mostaza
        new Color(0.86f, 0.86f, 0.88f), // camisa clara
        new Color(0.15f, 0.45f, 0.55f), // petroleo
        new Color(0.42f, 0.22f, 0.48f)  // morado
    };

    private static readonly Color[] PantsPalette =
    {
        new Color(0.13f, 0.20f, 0.34f), // jean azul
        new Color(0.14f, 0.14f, 0.16f), // negro
        new Color(0.46f, 0.40f, 0.30f), // beige/caqui
        new Color(0.24f, 0.25f, 0.28f)  // gris
    };

    private static readonly Color[] ShoePalette =
    {
        new Color(0.12f, 0.12f, 0.13f),
        new Color(0.28f, 0.18f, 0.12f),
        new Color(0.82f, 0.82f, 0.84f)
    };

    private MaterialPropertyBlock propBlock;

    public void ApplyVariation(int index, NPCRole role)
    {
        if (propBlock == null) propBlock = new MaterialPropertyBlock();

        int seed = Mathf.Abs(index * 73856093 ^ (int)role * 19349663);
        Color skin = SkinPalette[seed % SkinPalette.Length];
        Color hair = HairPalette[(seed / 3) % HairPalette.Length];
        Color top = TopPalette[(seed / 7) % TopPalette.Length];
        Color pants = PantsPalette[(seed / 11) % PantsPalette.Length];
        Color shoes = ShoePalette[(seed / 13) % ShoePalette.Length];

        if (role == NPCRole.Trapped)
            top = new Color(0.85f, 0.32f, 0.12f); // ropa llamativa pero cotidiana para facilitar localizacion
        else if (role == NPCRole.Disoriented)
            top = new Color(0.82f, 0.68f, 0.18f);

        ApplyColor(skinRenderers, skin);
        ApplyColor(hairRenderers, hair);
        ApplyColor(torsoRenderers, top);
        ApplyColor(pantsRenderers, pants);
        ApplyColor(shoeRenderers, shoes);

        bool hasBackpack = role != NPCRole.Trapped && (seed % 3 != 0);
        if (backpackObject != null) backpackObject.SetActive(hasBackpack);
        if (hasBackpack && backpackRenderer != null)
            ApplyColor(new[] { backpackRenderer }, PantsPalette[(seed + 1) % PantsPalette.Length] * 0.85f);

        if (visualRoot != null)
        {
            float scale = Mathf.Lerp(0.95f, 1.05f, (seed % 11) / 10f);
            visualRoot.localScale = new Vector3(scale, scale, scale);
        }
    }

    private void ApplyColor(Renderer[] renderers, Color color)
    {
        if (renderers == null) return;
        for (int i = 0; i < renderers.Length; i++)
        {
            var r = renderers[i];
            if (r == null) continue;
            r.GetPropertyBlock(propBlock);
            propBlock.SetColor(BaseColorId, color);
            r.SetPropertyBlock(propBlock);
        }
    }
}
