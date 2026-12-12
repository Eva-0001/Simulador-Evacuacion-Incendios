using UnityEngine;
using UnityEngine.AI;
using Unity.AI.Navigation;

/// <summary>
/// Configuración inicial de navegación del edificio FICCT.
/// Este componente prepara una superficie NavMesh.
/// No genera ni modifica la geometría del edificio.
/// </summary>
[DisallowMultipleComponent]
public class FICCTNavMeshSetup : MonoBehaviour
{
    [Header("Superficie de navegación")]
    [SerializeField] private NavMeshSurface navMeshSurface;

    [Header("Configuración")]
    [SerializeField] private bool collectObjectsFromChildren = false;
    [SerializeField] private float voxelSize = 0.08f;
    [SerializeField] private int tileSize = 128;

    private void Reset()
    {
        navMeshSurface = GetComponent<NavMeshSurface>();
    }

    private void OnValidate()
    {
        if (navMeshSurface == null)
            navMeshSurface = GetComponent<NavMeshSurface>();
    }

    public void ConfigureSurface()
    {
        if (navMeshSurface == null)
            navMeshSurface = GetComponent<NavMeshSurface>();
        if (navMeshSurface == null) return;

        navMeshSurface.collectObjects = collectObjectsFromChildren
            ? CollectObjects.Children
            : CollectObjects.All;
        navMeshSurface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        navMeshSurface.overrideVoxelSize = true;
        navMeshSurface.voxelSize = Mathf.Clamp(voxelSize, 0.04f, 0.25f);
        navMeshSurface.overrideTileSize = true;
        navMeshSurface.tileSize = Mathf.Clamp(tileSize, 32, 256);
    }

    public void BuildNavigation()
    {
        if (navMeshSurface == null)
        {
            Debug.LogError(
                "FICCT: No se encontró NavMeshSurface. " +
                "Agrega el componente NavMeshSurface al mismo objeto.",
                this
            );
            return;
        }

        ConfigureSurface();
        navMeshSurface.BuildNavMesh();

        Debug.Log("FICCT: Construcción de NavMesh completada.", this);
    }
}
