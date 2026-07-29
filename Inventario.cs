using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using StarterAssets;

/// <summary>
/// CAMBIOS respecto a la versión anterior:
///   · AbrirInventario(bool pausarTiempo = true): la tienda lo abre con 'false' para
///     que el mundo siga vivo (y la policía pueda acercarse) mientras negocias.
///     Abrirlo con E sigue pausando el juego, que es el comportamiento que querías.
///   · CerrarInventario() solo restaura Time.timeScale si fue ESTE script el que pausó.
///   · La tecla E se ignora mientras hay un QTE o una detención en curso.
/// </summary>
public class Inventario : MonoBehaviour
{
    private bool inventoryOpen = false;
    private readonly List<Item> itemsInInventory = new List<Item>();

    public GameObject inventarioUI;

    private int allslots;
    private GameObject[] slots;
    public GameObject slotHolder;
    private InputAction toggleInventoryAction;
    private bool toggleRequested;
    private readonly List<GameObject> inventoryIcons = new List<GameObject>();

    // Referencias para bloquear movimiento y cámara
    private ThirdPersonController thirdPersonController;
    private StarterAssetsInputs starterAssetsInputs;

    // Referencia a la tienda para consultar su estado y bloquear cierre manual
    private TiendaUI tiendaUI;

    // NUEVO: recuerda si fuimos nosotros los que pausamos el juego
    private bool pausamosElTiempo = false;

    [Header("UI de Mensajes")]
    [Tooltip("Texto UI que mostrará el mensaje de límite o inventario lleno.")]
    public Text textoMensajeLimite;

    public bool IsInventoryOpen() => inventoryOpen;

    public IReadOnlyList<Item> GetItemsInInventory() => itemsInInventory;

    public Item GetItemAt(int index)
    {
        if (index < 0 || index >= itemsInInventory.Count)
            return null;

        return itemsInInventory[index];
    }

    // ── Apertura / cierre ─────────────────────────────────────────────────────
    public void ToggleInventory()
    {
        if (inventoryOpen) CerrarInventario();
        else AbrirInventario(true);   // con E siempre pausa
    }

    /// <param name="pausarTiempo">
    /// true  -> congela el juego (uso normal con la tecla E).
    /// false -> el mundo sigue corriendo (lo usa la tienda para que la policía pueda actuar).
    /// </param>
    public void AbrirInventario(bool pausarTiempo = true)
    {
        if (inventoryOpen) return;

        inventoryOpen = true;
        SetInventoryVisible(true);
        SetPlayerControlsEnabled(false);

        if (pausarTiempo)
        {
            Time.timeScale = 0f;
            pausamosElTiempo = true;
        }
    }

    public void CerrarInventario()
    {
        if (!inventoryOpen) return;

        inventoryOpen = false;
        SetInventoryVisible(false);
        SetPlayerControlsEnabled(true);

        if (pausamosElTiempo)
        {
            Time.timeScale = 1f;
            pausamosElTiempo = false;
        }
    }

    // ── Gestión de ítems ──────────────────────────────────────────────────────
    public bool EliminarItemDelInventario(int index)
    {
        if (index < 0 || index >= itemsInInventory.Count)
        {
            Debug.LogWarning("Inventario: índice inválido.");
            return false;
        }

        Item item = itemsInInventory[index];

        if (item == null)
        {
            Debug.LogWarning("Inventario: no hay ningún objeto en ese slot.");
            return false;
        }

        if (index < inventoryIcons.Count && inventoryIcons[index] != null)
            Destroy(inventoryIcons[index]);

        itemsInInventory.RemoveAt(index);

        if (index < inventoryIcons.Count)
            inventoryIcons.RemoveAt(index);

        Destroy(item.gameObject);

        ReorganizarInventario();

        return true;
    }

    private void ReorganizarInventario()
    {
        for (int i = 0; i < inventoryIcons.Count; i++)
        {
            GameObject icono = inventoryIcons[i];

            if (icono == null) continue;
            if (slots == null || i >= slots.Length) continue;

            icono.transform.SetParent(slots[i].transform, false);
            StretchToSlot(icono);

            InventoryIconDraggable draggable = icono.GetComponent<InventoryIconDraggable>();
            if (draggable != null) draggable.itemIndex = i;
        }
    }

    public bool EstaLleno()
    {
        if (slots == null) return true;
        return inventoryIcons.Count >= slots.Length;
    }

    public void MostrarMensajeLimite(string mensaje = "¡Inventario lleno!")
    {
        if (textoMensajeLimite != null)
        {
            textoMensajeLimite.text = mensaje;
            textoMensajeLimite.gameObject.SetActive(true);
            CancelInvoke(nameof(OcultarMensajeLimite));
            Invoke(nameof(OcultarMensajeLimite), 2.5f);
        }
        else
        {
            Debug.LogWarning("Inventario: " + mensaje);
        }
    }

    private void OcultarMensajeLimite()
    {
        if (textoMensajeLimite != null)
            textoMensajeLimite.gameObject.SetActive(false);
    }

    public void AddItem(Item item)
    {
        if (item == null || item.pickedUp) return;

        if (EstaLleno())
        {
            MostrarMensajeLimite("¡Inventario lleno! No puedes recoger más ítems.");
            return;
        }

        item.pickedUp = true;
        itemsInInventory.Add(item);
        CreateInventoryIcon(item);
    }

    public GameObject GetSlot(int index)
    {
        if (slots == null || index < 0 || index >= slots.Length) return null;
        return slots[index];
    }

    public int SlotCount => slots != null ? slots.Length : 0;

    /// <summary>Cuántas armas hay ahora mismo en el inventario (útil para la policía / HUD).</summary>
    public int ContarArmas()
    {
        int total = 0;
        foreach (Item item in itemsInInventory)
            if (item != null && item.esArma) total++;
        return total;
    }

    // ── Visibilidad y controles ───────────────────────────────────────────────
    private void SetInventoryVisible(bool visible)
    {
        if (inventarioUI == null)
            inventarioUI = FindInventoryPanel();

        if (inventarioUI != null)
            inventarioUI.SetActive(visible);
    }

    private void SetPlayerControlsEnabled(bool enabled)
    {
        if (thirdPersonController != null)
            thirdPersonController.enabled = enabled;

        if (starterAssetsInputs != null)
        {
            starterAssetsInputs.move = Vector2.zero;
            starterAssetsInputs.look = Vector2.zero;
            starterAssetsInputs.jump = false;
            starterAssetsInputs.sprint = false;
            starterAssetsInputs.cursorLocked = enabled;
            starterAssetsInputs.cursorInputForLook = enabled;
        }

        Cursor.lockState = enabled ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !enabled;
    }

    private GameObject FindInventoryPanel()
    {
        GameObject panel = GameObject.Find("InventarioUI");
        if (panel == null) panel = GameObject.Find("InventoryUI");
        if (panel == null) panel = GameObject.Find("PanelInventario");
        if (panel == null) panel = GameObject.Find("InventoryPanel");
        return panel;
    }

    // ── Unity ─────────────────────────────────────────────────────────────────
    private void Awake()
    {
        if (inventarioUI == null)
            inventarioUI = FindInventoryPanel();

        thirdPersonController = FindObjectOfType<ThirdPersonController>();
        starterAssetsInputs = FindObjectOfType<StarterAssetsInputs>();
        tiendaUI = FindObjectOfType<TiendaUI>();

        toggleInventoryAction = new InputAction(binding: "<Keyboard>/e");
        toggleInventoryAction.performed += ctx => toggleRequested = true;
        toggleInventoryAction.Enable();
    }

    private void OnDisable()
    {
        if (toggleInventoryAction != null)
            toggleInventoryAction.Disable();
    }

    void Start()
    {
        inventoryOpen = false;
        SetInventoryVisible(false);
        if (textoMensajeLimite != null) textoMensajeLimite.gameObject.SetActive(false);

        if (slotHolder == null) return;

        allslots = slotHolder.transform.childCount;
        slots = new GameObject[allslots];

        for (int i = 0; i < allslots; i++)
        {
            slots[i] = slotHolder.transform.GetChild(i).gameObject;

            var dragDrop = slots[i].AddComponent<InventoryDragDrop>();
            dragDrop.inventario = this;
            dragDrop.slotIndex = i;
        }
    }

    void Update()
    {
        if (!toggleRequested) return;

        toggleRequested = false;

        // NUEVO: durante un minijuego o una detención, E no hace nada
        if (QTEManager.Instance != null && QTEManager.Instance.EstaActivo()) return;
        if (SistemaArresto.Instance != null && SistemaArresto.Instance.EstaActivo()) return;

        if (tiendaUI == null)
            tiendaUI = FindObjectOfType<TiendaUI>();

        // Si la tienda está abierta, ella manda sobre el inventario
        if (tiendaUI != null && tiendaUI.EstaAbierta()) return;

        ToggleInventory();
    }

    // ── Iconos ────────────────────────────────────────────────────────────────
    private void CreateInventoryIcon(Item item)
    {
        if (item == null) return;

        int index = inventoryIcons.Count;
        if (slots == null || index >= slots.Length)
        {
            Debug.LogWarning("Inventario: no hay slots disponibles para el ítem " + item.name);
            return;
        }

        GameObject targetSlot = slots[index];

        GameObject icon = new GameObject(item.name + "_Icon");
        icon.transform.SetParent(targetSlot.transform, false);

        RectTransform rect = icon.AddComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        var image = icon.AddComponent<UnityEngine.UI.Image>();
        if (item.icon != null) image.sprite = item.icon;
        else image.color = Color.white;

        var draggable = icon.AddComponent<InventoryIconDraggable>();
        draggable.inventario = this;
        draggable.itemIndex = index;

        inventoryIcons.Add(icon);
    }

    public void SwapSlots(int fromIndex, int toIndex)
    {
        if (fromIndex == toIndex) return;
        if (slots == null || fromIndex >= slots.Length || toIndex >= slots.Length) return;
        if (fromIndex >= inventoryIcons.Count) return;

        GameObject fromSlot = slots[fromIndex];
        GameObject toSlot = slots[toIndex];

        GameObject fromIcon = inventoryIcons[fromIndex];
        GameObject toIcon = toIndex < inventoryIcons.Count ? inventoryIcons[toIndex] : null;

        if (fromIcon != null)
        {
            fromIcon.transform.SetParent(toSlot.transform, false);
            StretchToSlot(fromIcon);
            var d = fromIcon.GetComponent<InventoryIconDraggable>();
            if (d != null) d.itemIndex = toIndex;
        }

        if (toIcon != null)
        {
            toIcon.transform.SetParent(fromSlot.transform, false);
            StretchToSlot(toIcon);
            var d = toIcon.GetComponent<InventoryIconDraggable>();
            if (d != null) d.itemIndex = fromIndex;
        }

        while (inventoryIcons.Count <= Mathf.Max(fromIndex, toIndex))
            inventoryIcons.Add(null);

        inventoryIcons[toIndex] = fromIcon;
        inventoryIcons[fromIndex] = toIcon;

        while (itemsInInventory.Count <= Mathf.Max(fromIndex, toIndex))
            itemsInInventory.Add(null);

        Item tmp = itemsInInventory[fromIndex];
        itemsInInventory[fromIndex] = itemsInInventory[toIndex];
        itemsInInventory[toIndex] = tmp;
    }

    private void StretchToSlot(GameObject icon)
    {
        RectTransform rect = icon.GetComponent<RectTransform>();
        if (rect == null) return;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
