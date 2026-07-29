using UnityEngine;

// Adjunta este script al mismo GameObject que tiene Inventario.cs (el jugador)
public class PlayerDinero : MonoBehaviour
{
    [Header("Dinero inicial")]
    public int dinero = 500;

    public int GetDinero() => dinero;

    public bool TryGastar(int cantidad)
    {
        if (cantidad < 0 || dinero < cantidad) return false;
        dinero -= cantidad;
        return true;
    }

    public void AgregarDinero(int cantidad)
    {
        if (cantidad > 0) dinero += cantidad;
    }
}
