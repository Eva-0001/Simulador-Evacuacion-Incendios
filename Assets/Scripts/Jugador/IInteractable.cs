using UnityEngine;

/// <summary>
/// Interfaz comun para objetos interactuables con la tecla E
/// (personas atrapadas, pulsador de alarma, extintores, puertas, etc.).
/// </summary>
public interface IInteractable
{
    string InteractionPrompt { get; }
    bool CanInteract { get; }
    void Interact(GameObject interactor);
}
