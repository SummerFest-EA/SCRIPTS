using UnityEngine;

public class Item : MonoBehaviour
{
    [Header("Información general")]
    public int id;
    public string itemType;

    [TextArea]
    public string description;

    public Sprite icon;
    public bool pickedUp;

    [Header("Venta")]
    public bool esArma = false;

    [Min(0)]
    public int precioVenta = 100;
}