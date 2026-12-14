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

    [Header("Crecimiento")]
    [SerializeField] private float maxGrowth = 1.8f;
    [SerializeField] private float secondsToMaxGrowth = 30f;

    private Vector3[] baseScales;
    private float burnTime;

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
        CacheScales();
        ResetZone();
    }

    private void Update()
    {
        if (!IsActive) return;
        burnTime += Time.deltaTime;
        ApplyGrowth(Mathf.Lerp(1f, maxGrowth, burnTime / Mathf.Max(1f, secondsToMaxGrowth)));
    }

    private void CacheScales()
    {
        int count = fireParticles != null ? fireParticles.Length : 0;
        baseScales = new Vector3[count];
        for (int i = 0; i < count; i++)
        {
            if (fireParticles[i] == null) continue;
            baseScales[i] = fireParticles[i].transform.localScale;
            foreach (var child in fireParticles[i].GetComponentsInChildren<ParticleSystem>(true))
            {
                var main = child.main;
                main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            }
        }
    }

    private void ApplyGrowth(float factor)
    {
        if (baseScales == null) return;
        for (int i = 0; i < baseScales.Length; i++)
            if (fireParticles[i] != null) fireParticles[i].transform.localScale = baseScales[i] * factor;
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
        burnTime = 0f;
        ApplyGrowth(1f);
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
