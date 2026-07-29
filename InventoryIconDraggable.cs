using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Adjunta a cada ícono de ítem dentro de un slot.
// Maneja el arrastre visual del ícono.
public class InventoryIconDraggable : MonoBehaviour,
    IBeginDragHandler, IDragHandler, IEndDragHandler
{
    [HideInInspector] public Inventario inventario;
    [HideInInspector] public int itemIndex;

    private Canvas rootCanvas;
    private Transform originalParent;
    private RectTransform rectTransform;
    private CanvasGroup canvasGroup;
    private int originalSiblingIndex;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();

        // CanvasGroup permite que el raycast "atraviese" el ícono mientras se arrastra,
        // para que el slot debajo lo detecte
        canvasGroup = gameObject.AddComponent<CanvasGroup>();
    }

    private void Start()
    {
        // Sube por la jerarquía hasta encontrar el Canvas raíz
        rootCanvas = GetComponentInParent<Canvas>();
        if (rootCanvas != null && rootCanvas.isRootCanvas == false)
            rootCanvas = rootCanvas.rootCanvas;
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        originalParent = transform.parent;
        originalSiblingIndex = transform.GetSiblingIndex();

        // Mueve el ícono al canvas raíz para que se dibuje sobre todo
        transform.SetParent(rootCanvas.transform, true);
        transform.SetAsLastSibling();

        // Desactiva raycast para que el drop llegue al slot
        canvasGroup.blocksRaycasts = false;
    }

    public void OnDrag(PointerEventData eventData)
    {
        // Sigue al cursor
        rectTransform.anchoredPosition += eventData.delta / rootCanvas.scaleFactor;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        // Si el drop no fue recibido por ningún slot válido, regresa al original
        if (transform.parent == rootCanvas.transform)
        {
            transform.SetParent(originalParent, false);
            transform.SetSiblingIndex(originalSiblingIndex);

            RectTransform rect = GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        canvasGroup.blocksRaycasts = true;
    }
}
