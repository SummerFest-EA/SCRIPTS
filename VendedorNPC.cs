using System.Collections.Generic;
using UnityEngine;

// Adjunta este script a cada NPC vendedor.
// Configura su catálogo de ítems desde el Inspector.
public class VendedorNPC : MonoBehaviour
{
    [System.Serializable]
    public class EntradaTienda
    {
        public Item itemPrefab;   // Prefab del ítem que vende
        public int precio;        // Precio en monedas
        public int stock = -1;    // -1 = infinito
    }

    [Header("Catálogo")]
    public List<EntradaTienda> catalogo = new List<EntradaTienda>();

    [Header("Identificación")]
    public string nombreVendedor = "Vendedor";

    // Intenta vender un ítem al jugador. Retorna true si la compra fue exitosa.
    public bool VenderAlJugador(int indice, Inventario inventario, PlayerDinero dinero)
    {
        if (indice < 0 || indice >= catalogo.Count) return false;

        EntradaTienda entrada = catalogo[indice];

        if (entrada.itemPrefab == null) return false;
        if (entrada.stock == 0) return false;
        if (!dinero.TryGastar(entrada.precio)) return false;

        // Instancia el ítem y lo agrega al inventario sin que caiga al mundo
        Item nuevoItem = Instantiate(entrada.itemPrefab);
        nuevoItem.gameObject.SetActive(false); // No visible en escena
        nuevoItem.pickedUp = false;            // AddItem lo marcará como recogido
        inventario.AddItem(nuevoItem);

        if (entrada.stock > 0) entrada.stock--;

        return true;
    }
}
