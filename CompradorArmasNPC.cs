using UnityEngine;

public class CompradorArmasNPC : MonoBehaviour
{
    [Header("Identificación")]
    public string nombreComprador = "Comprador de armas";

    [Header("Configuración")]
    [Tooltip("Porcentaje del precio de venta que pagará el NPC.")]
    [Range(0.1f, 1f)]
    public float porcentajePago = 1f;

    public bool ComprarArma(
        int indiceInventario,
        Inventario inventario,
        PlayerDinero playerDinero
    )
    {
        if (inventario == null)
        {
            Debug.LogWarning(
                nombreComprador + ": no se asignó el inventario."
            );

            return false;
        }

        if (playerDinero == null)
        {
            Debug.LogWarning(
                nombreComprador + ": no se asignó PlayerDinero."
            );

            return false;
        }

        Item item = inventario.GetItemAt(indiceInventario);

        if (item == null)
        {
            Debug.LogWarning(
                nombreComprador + ": el slot está vacío."
            );

            return false;
        }

        if (!item.esArma)
        {
            Debug.Log(
                nombreComprador + ": este objeto no es un arma."
            );

            return false;
        }

        int dineroEntregado = Mathf.RoundToInt(
            item.precioVenta * porcentajePago
        );

        dineroEntregado = Mathf.Max(0, dineroEntregado);

        string nombreArma = item.name;

        bool eliminado =
            inventario.EliminarItemDelInventario(
                indiceInventario
            );

        if (!eliminado)
        {
            Debug.LogWarning(
                nombreComprador +
                ": no se pudo retirar el arma."
            );

            return false;
        }

        playerDinero.AgregarDinero(dineroEntregado);

        Debug.Log(
            nombreComprador +
            " compró " +
            nombreArma +
            " por $" +
            dineroEntregado
        );

        return true;
    }
}