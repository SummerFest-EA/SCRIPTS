using UnityEngine;
using UnityEngine.EventSystems;

// Adjunta a cada ItemSlot automáticamente desde Inventario.cs.
// Recibe el ícono arrastrado y le indica a Inventario que haga el swap.
public class InventoryDragDrop : MonoBehaviour, IDropHandler
{
    [HideInInspector] public Inventario inventario;
    [HideInInspector] public int slotIndex;

    public void OnDrop(PointerEventData eventData)
    {
        GameObject dragged = eventData.pointerDrag;
        if (dragged == null) return;

        InventoryIconDraggable draggable = dragged.GetComponent<InventoryIconDraggable>();
        if (draggable == null) return;

        int fromIndex = draggable.itemIndex;
        int toIndex = slotIndex;

        // Hace el swap lógico y visual en Inventario
        inventario.SwapSlots(fromIndex, toIndex);

        // Reparenta el ícono a este slot asegurando escala correcta
        dragged.transform.SetParent(transform, false);

        // Forzar la escala local a 1,1,1 para evitar que se vuelva más pequeño o grande
        dragged.transform.localScale = Vector3.one;

        RectTransform rect = dragged.GetComponent<RectTransform>();
        if (rect != null)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = Vector2.zero; // Esto asegura que encaje perfectamente sin distorsión de escala
        }
    }
}