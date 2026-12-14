using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;

// Place in Assets/Scripts (NOT in Editor). Runs automatically, no need to add it to the scene.
// Assigns all exit signs and lets the player drop debris with the G key.
public class RuntimeEmergencySetup : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Register()
    {
        SceneManager.sceneLoaded += (scene, mode) =>
        {
            if (FindAnyObjectByType<SimulationManager>() != null)
                new GameObject("RuntimeEmergencySetup").AddComponent<RuntimeEmergencySetup>();
        };
    }

    private void Start()
    {
        AssignExitSigns();
    }

    private void AssignExitSigns()
    {
        var controller = FindAnyObjectByType<EmergencySignController>();
        if (controller == null) return;

        var signs = new List<Renderer>();
        foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
        {
            string signName = r.name.ToLowerInvariant();
            if (signName.Contains("senal") && signName.Contains("salida")) signs.Add(r);
        }

        var type = typeof(EmergencySignController);
        var flags = BindingFlags.Instance | BindingFlags.NonPublic;
        type.GetField("signRenderers", flags).SetValue(controller, signs.ToArray());
        type.GetMethod("CacheRenderers", flags).Invoke(controller, null);
        Debug.Log("[FICCT] Exit signs assigned: " + signs.Count);
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.G)) DropDebris();
    }

    private void DropDebris()
    {
        var player = FindAnyObjectByType<FICCTFirstPersonController>();
        var blocker = FindAnyObjectByType<DynamicRouteBlocker>();
        if (player == null || blocker == null) return;

        float yaw = Mathf.Round(player.transform.eulerAngles.y / 90f) * 90f;
        Quaternion rotation = Quaternion.Euler(0f, yaw, 0f);
        Vector3 point = player.transform.position + rotation * Vector3.forward * 2f;

        // Find the floor below the target point
        if (Physics.Raycast(point + Vector3.up, Vector3.down, out RaycastHit floor, 5f, ~0, QueryTriggerInteraction.Ignore))
            point.y = floor.point.y;

        blocker.ClearBlock();
        blocker.transform.SetPositionAndRotation(point, rotation);
        blocker.ActivateBlockNow();
    }
}