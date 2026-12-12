using System;
using System.Collections.Generic;
using UnityEngine;

public enum FireSize
{
    Small,
    Large
}

/// <summary>
/// Zona de fuego individual (pequeno o grande) con intensidad, radio y tiempo de propagacion.
/// Los fuegos pequenos pueden extinguirse; los grandes obligan a evacuar.
/// </summary>
public class FireZone : MonoBehaviour
{
    [Header("Configuracion de incendio")]
    [SerializeField] private FireSize fireSize = FireSize.Small;
    [SerializeField] private float initialIntensity = 100f;
    [SerializeField] private float propagationRadius = 4.0f;
    [SerializeField] private float propagationDelay = 8.0f;
    [SerializeField] private FireZone[] nearbyZones;

    [Header("Componentes visuales y deteccion")]
    [SerializeField] private ParticleSystem[] fireParticles;
    [SerializeField] private Light[] fireLights;
    [SerializeField] private Collider fireCollider;

    public FireSize Size => fireSize;
    public float PropagationRadius => propagationRadius;
    public float PropagationDelay => propagationDelay;
    public FireZone[] NearbyZones => nearbyZones;
    public float CurrentIntensity { get; private set; }
    public float InitialIntensity => initialIntensity;
    public bool IsActive { get; private set; }
    public bool IsExtinguished { get; private set; }
    public bool HasPropagated { get; private set; }

    public event Action<FireZone> OnExtinguished;

    private static readonly List<FireZone> registeredZones = new List<FireZone>();

    public static int CountActive(FireSize size)
    {
        int count = 0;
        for (int i = 0; i < registeredZones.Count; i++)
        {
            FireZone zone = registeredZones[i];
            if (zone != null && zone.IsActive && zone.Size == size)
                count++;
        }
        return count;
    }

    public static int ActiveCount
    {
        get
        {
            int count = 0;
            for (int i = 0; i < registeredZones.Count; i++)
                if (registeredZones[i] != null && registeredZones[i].IsActive)
                    count++;
            return count;
        }
    }

    private void Awake()
    {
        initialIntensity = Mathf.Max(1f, initialIntensity);
        if (fireCollider == null) fireCollider = GetComponent<Collider>();
        ResetZone();
    }

    private void OnEnable()
    {
        if (!registeredZones.Contains(this))
            registeredZones.Add(this);
    }

    private void OnDisable()
    {
        registeredZones.Remove(this);
    }

    public void Ignite()
    {
        if (IsActive || IsExtinguished) return;

        IsActive = true;
        CurrentIntensity = initialIntensity;
        SetVisualsActive(true);
    }

    public void MarkPropagated()
    {
        HasPropagated = true;
    }

    /// <summary>
    /// Aplica agente extintor. Solo apaga incendios pequenos; devuelve false en incendios grandes.
    /// </summary>
    public bool ApplyExtinguisher(float power)
    {
        if (!IsActive || power <= 0f) return false;
        if (fireSize == FireSize.Large) return false;

        CurrentIntensity = Mathf.Max(0f, CurrentIntensity - power);
        if (CurrentIntensity <= 0f)
            Extinguish();

        return true;
    }

    public void Extinguish()
    {
        if (!IsActive) return;

        IsActive = false;
        IsExtinguished = true;
        CurrentIntensity = 0f;
        SetVisualsActive(false);
        OnExtinguished?.Invoke(this);
    }

    public void ResetZone()
    {
        IsActive = false;
        IsExtinguished = false;
        HasPropagated = false;
        CurrentIntensity = initialIntensity;
        SetVisualsActive(false);
    }

    private void SetVisualsActive(bool active)
    {
        if (fireCollider != null) fireCollider.enabled = active;

        if (fireParticles != null)
        {
            for (int i = 0; i < fireParticles.Length; i++)
            {
                var ps = fireParticles[i];
                if (ps == null) continue;
                if (active) ps.Play(true);
                else ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }

        if (fireLights != null)
        {
            for (int i = 0; i < fireLights.Length; i++)
                if (fireLights[i] != null) fireLights[i].enabled = active;
        }
    }
}
