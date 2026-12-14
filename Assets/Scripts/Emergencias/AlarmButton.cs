using System;
using UnityEngine;

/// <summary>
/// Pulsador de alarma interactivo (tecla E) que inicia el estado de emergencia
/// en SimulationManager una sola vez hasta que se reinicie la simulacion.
/// </summary>
public class AlarmButton : MonoBehaviour, IInteractable
{
    [Header("Referencias")]
    [SerializeField] private SimulationManager simulationManager;

    [Header("Interaccion")]
    [SerializeField] private string promptMessage = "Presiona E para activar la alarma";
    [SerializeField] private string activatedMessage = "Alarma activada";
    [SerializeField] private bool countsAsMission = true;

    private bool isActivated;
    private bool hasRegisteredMission;
    private AudioSource siren;

    public bool IsActivated => isActivated;
    public string InteractionPrompt => isActivated ? activatedMessage : promptMessage;
    public bool CanInteract => !isActivated && ResolveManager() != null && ResolveManager().CurrentState == SimulationState.Ready;

    public event Action OnAlarmActivated;

    private void Awake()
    {
        ResolveManager();
        CreateSiren();
    }

    private void Update()
    {
        // La sirena se apaga al terminar o reiniciar el simulacro.
        if (siren != null && siren.isPlaying && !ResolveManager().IsEmergencyActive)
            siren.Stop();
    }

    // Genera la sirena por codigo: no necesita archivos de audio.
    private void CreateSiren()
    {
        const int sampleRate = 44100;
        var samples = new float[sampleRate * 2];
        double phase = 0;
        for (int i = 0; i < samples.Length; i++)
        {
            double frequency = 900 - 300 * System.Math.Cos(2 * System.Math.PI * i / samples.Length);
            phase += 2 * System.Math.PI * frequency / sampleRate;
            samples[i] = (float)System.Math.Sin(phase);
        }

        var clip = AudioClip.Create("Sirena", samples.Length, 1, sampleRate, false);
        clip.SetData(samples, 0);

        siren = gameObject.AddComponent<AudioSource>();
        siren.clip = clip;
        siren.loop = true;
        siren.playOnAwake = false;
        siren.spatialBlend = 0f;
        siren.volume = 0.25f;
    }

    private void OnEnable()
    {
        var manager = ResolveManager();
        if (manager != null)
        {
            manager.OnSimulationReset -= HandleSimulationReset;
            manager.OnSimulationReset += HandleSimulationReset;
        }
    }

    private void OnDisable()
    {
        if (simulationManager != null)
            simulationManager.OnSimulationReset -= HandleSimulationReset;
    }

    public void Interact(GameObject interactor)
    {
        if (!CanInteract) return;

        isActivated = true;
        simulationManager.StartEmergency();
        if (siren != null) siren.Play();
        if (countsAsMission && !hasRegisteredMission)
        {
            hasRegisteredMission = true;
            simulationManager.RegisterAlarmMissionCompleted();
        }
        OnAlarmActivated?.Invoke();
    }

    private void HandleSimulationReset()
    {
        isActivated = false;
        hasRegisteredMission = false;
    }

    private SimulationManager ResolveManager()
    {
        if (simulationManager == null)
            simulationManager = SimulationManager.Instance;
        return simulationManager;
    }
}
