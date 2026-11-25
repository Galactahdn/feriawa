using UnityEngine;

/// <summary>Base comun para todo lo que el jugador puede mirar y usar con E.</summary>
public abstract class Interactuable : MonoBehaviour
{
    public abstract string Prompto();
    public abstract void AlInteractuar();
}
