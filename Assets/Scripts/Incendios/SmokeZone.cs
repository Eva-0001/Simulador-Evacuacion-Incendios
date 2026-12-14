using UnityEngine;

/// <summary>
/// Zona de humo que aplica dano progresivo mediante PlayerHealth.TakeDamage().
/// El dano es mayor de pie que agachado (FICCTFirstPersonController.IsCrouching).
/// </summary>
public class SmokeZone : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private SimulationManager simulationManager;
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private FICCTFirstPersonController playerController;
    [SerializeField] private ParticleSystem[] smokeParticles;

    [Header("Configuracion de dano y alcance")]
    [SerializeField] private float smokeRadius = 4.5f;
    [SerializeField] private float intensity = 1.0f;
    [SerializeField] private float damagePerSecondStanding = 12.0f;
    [SerializeField] private float damagePerSecondCrouching = 4.0f;
    [SerializeField] private bool onlyActiveDuringEmergency = true;
    [SerializeField] private bool startActive = false;

    // Reduce el dano del humo. 1 = dano original; menor = quita menos vida.
    private const float DamageScale = 0.35f;

    private bool isZoneActive;
    private bool playerInsideTrigger;

    public bool IsZoneActive => isZoneActive;
    public bool IsPlayerInside { get; private set; }

    private void Awake()
    {
        SetZoneActive(startActive);
    }

    private void OnEnable()
    {
        var manager = ResolveManager();
        if (manager != null)
        {
            manager.OnEmergencyStarted -= HandleEmergencyStarted;
            manager.OnEmergencyStarted += HandleEmergencyStarted;
            manager.OnSimulationCompleted -= HandleSimulationEnded;
            manager.OnSimulationCompleted += HandleSimulationEnded;
            manager.OnSimulationFailed -= HandleSimulationEnded;
            manager.OnSimulationFailed += HandleSimulationEnded;
            manager.OnSimulationReset -= ResetZone;
            manager.OnSimulationReset += ResetZone;
        }
    }

    private void OnDisable()
    {
        if (simulationManager != null)
        {
            simulationManager.OnEmergencyStarted -= HandleEmergencyStarted;
            simulationManager.OnSimulationCompleted -= HandleSimulationEnded;
            simulationManager.OnSimulationFailed -= HandleSimulationEnded;
            simulationManager.OnSimulationReset -= ResetZone;
        }
    }

    public void SetZoneActive(bool active)
    {
        isZoneActive = active;
        if (!active) IsPlayerInside = false;

        if (smokeParticles != null)
        {
            for (int i = 0; i < smokeParticles.Length; i++)
            {
                var ps = smokeParticles[i];
                if (ps == null) continue;
                if (active) ps.Play(true);
                else ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }
    }

    public void ResetZone()
    {
        playerInsideTrigger = false;
        IsPlayerInside = false;
        SetZoneActive(startActive);
    }

    private void Update()
    {
        if (!isZoneActive || playerHealth == null || playerHealth.IsDead)
        {
            IsPlayerInside = false;
            return;
        }

        if (onlyActiveDuringEmergency && simulationManager != null && !simulationManager.IsEmergencyActive)
        {
            IsPlayerInside = false;
            return;
        }

        bool insideByDistance = false;
        if (playerController != null && smokeRadius > 0f)
        {
            Vector3 delta = playerController.transform.position - transform.position;
            insideByDistance = delta.sqrMagnitude <= smokeRadius * smokeRadius;
        }

        IsPlayerInside = playerInsideTrigger || insideByDistance;
        if (!IsPlayerInside) return;

        bool crouching = playerController != null && playerController.IsCrouching;
        float dps = crouching ? damagePerSecondCrouching : damagePerSecondStanding;
        float dmg = Mathf.Max(0f, dps * intensity * DamageScale) * Time.deltaTime;
        if (dmg > 0f)
            playerHealth.TakeDamage(dmg);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (playerController != null && other.transform.IsChildOf(playerController.transform))
            playerInsideTrigger = true;
    }

    private void OnTriggerExit(Collider other)
    {
        if (playerController != null && other.transform.IsChildOf(playerController.transform))
            playerInsideTrigger = false;
    }

    private void HandleEmergencyStarted()
    {
        SetZoneActive(true);
    }

    private void HandleSimulationEnded()
    {
        SetZoneActive(false);
    }

    private SimulationManager ResolveManager()
    {
        if (simulationManager == null)
            simulationManager = SimulationManager.Instance;
        return simulationManager;
    }
}