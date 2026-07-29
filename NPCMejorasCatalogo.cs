using System.Collections.Generic;
using UnityEngine;

// Adjunta este script a cada NPC que ofrezca mejoras (bebidas, personal, vehiculos, armas, etc).
// El catalogo se arma arrastrando assets MejoraData en el Inspector.
public class NPCMejorasCatalogo : MonoBehaviour
{
    [Header("Identificación")]
    public string nombreNPC = "NPC";

    [Header("Catálogo de mejoras")]
    public List<MejoraData> catalogo = new List<MejoraData>();

    // Intenta comprar una mejora del catálogo. Descuenta dinero e invoca la señal de la mejora.
    public bool ComprarMejora(int indice, PlayerDinero dinero)
    {
        if (indice < 0 || indice >= catalogo.Count) return false;

        MejoraData mejora = catalogo[indice];
        if (mejora == null) return false;
        if (dinero == null || !dinero.TryGastar(mejora.precio)) return false;

        mejora.OnMejoraActivada?.Invoke();

        return true;
    }
}
