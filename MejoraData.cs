using UnityEngine;
using UnityEngine.Events;

// Crea mejoras desde: Assets > Create > Mejoras > Mejora
// Cada mejora es un asset independiente y reutilizable entre NPCs.
[CreateAssetMenu(fileName = "NuevaMejora", menuName = "Mejoras/Mejora")]
public class MejoraData : ScriptableObject
{
    [Header("Info de catálogo")]
    public string nombreMejora = "Nueva Mejora";

    [TextArea]
    public string descripcion = "Descripción de la mejora.";

    [Min(0)]
    public int precio = 100;

    [Header("Icono (opcional)")]
    public Sprite icono;

    [Header("Señal")]
    [Tooltip("Se invoca al comprar la mejora. Cada compañero engancha aquí su propia mecánica (velocidad, stat, vehículo, arma, personal, etc).")]
    public UnityEvent OnMejoraActivada;
}
