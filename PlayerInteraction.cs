using System;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Interacción del jugador con diálogo, mejoras, pandilleros, tienda e ítems.
///
/// CAMBIOS de esta versión:
///   · Antes de abrir la interfaz de un NPC muestra sus frases de intro (PresentacionNPC),
///     y al cerrarla muestra las de salida.
///   · Hace que el NPC se gire hacia ti si tiene MiradaNPC activado.
///   · Se desactiva durante los minijuegos y las detenciones.
/// </summary>
public class PlayerInteractionScript : MonoBehaviour
{
    [Header("Interacción")]
    public float interactionDistance = 3f;
    public LayerMask itemLayerMask;

    [Header("Inventario")]
    public Inventario inventario;

    [Header("Tienda")]
    public TiendaUI tiendaUI;

    [Header("Catálogo de mejoras")]
    public CatalogoMejorasUI catalogoMejorasUI;

    private enum EstadoInteraccion { Libre, MostrandoIntro, UIAbierta }
    private EstadoInteraccion estado = EstadoInteraccion.Libre;

    private Item currentItem;
    private VendedorNPC currentVendedor;
    private PandilleroNPC currentPandillero;
    private NPCMejorasCatalogo currentNPCMejoras;
    private DialogueTriggerNPC currentDialogueNPC;

    private bool showItemPrompt, showVendedorPrompt, showPandilleroPrompt;
    private bool showMejorasPrompt, showDialoguePrompt;

    // NPC con el que estoy interactuando ahora mismo
    private MiradaNPC miradaActual;
    private PresentacionNPC presentacionActual;
    private string nombreNPCActual = "";

    private InputAction grabAction;
    private bool grabRequested;

    // ── Unity ─────────────────────────────────────────────────────────────────
    private void Awake()
    {
        if (inventario == null) inventario = FindObjectOfType<Inventario>();
        if (tiendaUI == null) tiendaUI = FindObjectOfType<TiendaUI>();
        if (catalogoMejorasUI == null) catalogoMejorasUI = FindObjectOfType<CatalogoMejorasUI>(true);

        grabAction = new InputAction(binding: "<Keyboard>/f");
        grabAction.performed += OnGrabPerformed;
        grabAction.Enable();
    }

    private void OnDestroy()
    {
        if (grabAction != null)
        {
            grabAction.performed -= OnGrabPerformed;
            grabAction.Dispose();
        }
    }

    private void OnEnable() => grabAction?.Enable();
    private void OnDisable() => grabAction?.Disable();

    private void OnGrabPerformed(InputAction.CallbackContext context) => grabRequested = true;

    private void Update()
    {
        LimpiarPrompts();

        // Durante minijuego o detención no se interactúa con nada
        if (InteraccionBloqueada())
        {
            grabRequested = false;
            if (estado != EstadoInteraccion.Libre) FinalizarInteraccion(false);
            return;
        }

        // Si una interfaz se cerró desde fuera (persecución, arresto...), limpiamos
        if (estado == EstadoInteraccion.UIAbierta && !HayInterfazAbierta())
            FinalizarInteraccion(false);

        // Frases de intro/salida: F solo las avanza
        if (MensajeNPCUI.Instance != null && MensajeNPCUI.Instance.EstaActivo())
        {
            if (ConsumirSolicitudF()) MensajeNPCUI.Instance.Avanzar();
            return;
        }

        // Diálogo largo activo
        if (DialogueSystem.Instance != null && DialogueSystem.Instance.IsActive())
        {
            if (ConsumirSolicitudF()) DialogueSystem.Instance.PressF();
            return;
        }

        // Catálogo de mejoras abierto -> F lo cierra
        if (catalogoMejorasUI != null && catalogoMejorasUI.EstaAbierto())
        {
            showMejorasPrompt = true;

            if (ConsumirSolicitudF())
            {
                catalogoMejorasUI.CerrarCatalogo();
                FinalizarInteraccion(true);
            }

            return;
        }

        // Tienda abierta -> F la cierra (TiendaUI se encarga de la frase de salida)
        if (tiendaUI != null && tiendaUI.EstaAbierta())
        {
            showVendedorPrompt = true;

            if (ConsumirSolicitudF())
            {
                tiendaUI.CerrarTienda();
                FinalizarInteraccion(false);   // la frase la muestra TiendaUI
            }

            return;
        }

        if (estado != EstadoInteraccion.Libre) return;

        // ── Prioridad 1: NPC de diálogo ───────────────────────────────────────
        if (TryGetNearby(out DialogueTriggerNPC dialogueNPC))
        {
            currentDialogueNPC = dialogueNPC;
            showDialoguePrompt = true;

            if (ConsumirSolicitudF())
            {
                PrepararNPC(dialogueNPC.gameObject,
                    dialogueNPC.dialogueData != null ? dialogueNPC.dialogueData.npcName : dialogueNPC.name);

                DialogueSystem.Instance?.StartDialogue(dialogueNPC);
                estado = EstadoInteraccion.Libre;   // DialogueSystem gestiona su propio ciclo
            }

            return;
        }

        // ── Prioridad 2: NPC de mejoras (el bar) ──────────────────────────────
        if (TryGetNearby(out NPCMejorasCatalogo npcMejoras))
        {
            currentNPCMejoras = npcMejoras;
            showMejorasPrompt = true;

            if (ConsumirSolicitudF())
            {
                string nombre = string.IsNullOrWhiteSpace(npcMejoras.nombreNPC)
                    ? npcMejoras.name : npcMejoras.nombreNPC;

                PrepararNPC(npcMejoras.gameObject, nombre);

                AbrirConIntro(() =>
                {
                    if (catalogoMejorasUI != null) catalogoMejorasUI.AbrirCatalogo(npcMejoras);
                    else Debug.LogWarning("PlayerInteraction: no se encontró CatalogoMejorasUI.", this);
                });
            }

            return;
        }

        // ── Prioridad 3: PANDILLERO ───────────────────────────────────────────
        if (TryGetNearby(out PandilleroNPC pandillero))
        {
            currentPandillero = pandillero;
            showPandilleroPrompt = true;

            if (ConsumirSolicitudF() && pandillero.PuedeNegociar())
            {
                PrepararNPC(pandillero.gameObject, pandillero.nombrePandillero);
                AbrirConIntro(() => tiendaUI?.AbrirTiendaDeVenta(pandillero));
            }

            return;
        }

        // ── Prioridad 4: vendedor normal ──────────────────────────────────────
        if (TryGetNearby(out VendedorNPC vendedor))
        {
            currentVendedor = vendedor;
            showVendedorPrompt = true;

            if (ConsumirSolicitudF())
            {
                PrepararNPC(vendedor.gameObject, vendedor.nombreVendedor);
                AbrirConIntro(() => tiendaUI?.AbrirTienda(vendedor));
            }

            return;
        }

        // ── Prioridad 5: ítems ────────────────────────────────────────────────
        if (TryGetNearbyItem(out Item nearbyItem))
        {
            currentItem = nearbyItem;
            showItemPrompt = true;

            if (ConsumirSolicitudF()) PickUpItem(nearbyItem);

            return;
        }

        grabRequested = false;
    }

    // ── Interacción con NPCs ──────────────────────────────────────────────────
    private void PrepararNPC(GameObject npc, string nombre)
    {
        nombreNPCActual = nombre;

        miradaActual = npc.GetComponent<MiradaNPC>();
        presentacionActual = npc.GetComponent<PresentacionNPC>();

        miradaActual?.MirarA(transform);
    }

    /// <summary>Muestra la intro (si la hay) y luego abre la interfaz.</summary>
    private void AbrirConIntro(Action abrir)
    {
        if (presentacionActual != null)
        {
            estado = EstadoInteraccion.MostrandoIntro;

            bool tomoElControl = presentacionActual.MostrarIntro(() =>
            {
                abrir?.Invoke();
                estado = EstadoInteraccion.UIAbierta;
            }, nombreNPCActual);

            if (tomoElControl) return;
        }

        abrir?.Invoke();
        estado = EstadoInteraccion.UIAbierta;
    }

    private void FinalizarInteraccion(bool mostrarSalida)
    {
        if (mostrarSalida && presentacionActual != null)
            presentacionActual.MostrarSalida(nombreNPCActual);

        miradaActual?.Liberar();

        miradaActual = null;
        presentacionActual = null;
        nombreNPCActual = "";
        estado = EstadoInteraccion.Libre;
    }

    private bool HayInterfazAbierta()
    {
        if (tiendaUI != null && tiendaUI.EstaAbierta()) return true;
        if (catalogoMejorasUI != null && catalogoMejorasUI.EstaAbierto()) return true;
        return false;
    }

    private bool InteraccionBloqueada()
    {
        if (QTEManager.Instance != null && QTEManager.Instance.EstaActivo()) return true;
        if (SistemaArresto.Instance != null && SistemaArresto.Instance.EstaActivo()) return true;
        return false;
    }

    private void LimpiarPrompts()
    {
        currentItem = null;
        currentVendedor = null;
        currentPandillero = null;
        currentNPCMejoras = null;
        currentDialogueNPC = null;

        showItemPrompt = false;
        showVendedorPrompt = false;
        showPandilleroPrompt = false;
        showMejorasPrompt = false;
        showDialoguePrompt = false;
    }

    private bool ConsumirSolicitudF()
    {
        if (!grabRequested) return false;
        grabRequested = false;
        return true;
    }

    // ── Búsqueda por proximidad ───────────────────────────────────────────────
    private bool TryGetNearby<T>(out T resultado) where T : MonoBehaviour
    {
        resultado = null;

        Collider[] hits = Physics.OverlapSphere(transform.position, interactionDistance);
        float bestDist = interactionDistance;

        foreach (Collider c in hits)
        {
            T candidate = c.GetComponent<T>() ?? c.GetComponentInParent<T>();
            if (candidate == null || !candidate.enabled) continue;

            float dist = Vector3.Distance(transform.position, candidate.transform.position);
            if (dist < bestDist)
            {
                bestDist = dist;
                resultado = candidate;
            }
        }

        return resultado != null;
    }

    private bool TryGetNearbyItem(out Item item)
    {
        item = null;

        Collider[] hits = Physics.OverlapSphere(transform.position, interactionDistance);
        float bestDist = interactionDistance;

        foreach (Collider c in hits)
        {
            Item candidate = c.GetComponent<Item>() ?? c.GetComponentInParent<Item>();
            if (candidate == null || candidate.pickedUp) continue;

            float dist = Vector3.Distance(transform.position, candidate.transform.position);
            if (dist < bestDist)
            {
                bestDist = dist;
                item = candidate;
            }
        }

        return item != null;
    }

    private void PickUpItem(Item item)
    {
        inventario?.AddItem(item);
        if (item != null) item.gameObject.SetActive(false);
        currentItem = null;
        showItemPrompt = false;
    }

    // ── Prompts ───────────────────────────────────────────────────────────────
    private void OnGUI()
    {
        if (InteraccionBloqueada()) return;
        if (MensajeNPCUI.Instance != null && MensajeNPCUI.Instance.EstaActivo()) return;

        if (showDialoguePrompt && currentDialogueNPC != null)
        {
            string npcName = currentDialogueNPC.dialogueData != null
                ? currentDialogueNPC.dialogueData.npcName
                : currentDialogueNPC.name;

            MostrarPrompt($"[{npcName}]\nPresiona F para hablar");
            return;
        }

        if (showMejorasPrompt)
        {
            if (catalogoMejorasUI != null && catalogoMejorasUI.EstaAbierto())
                MostrarPrompt("Presiona F para cerrar el catálogo");
            else if (currentNPCMejoras != null)
            {
                string nombre = string.IsNullOrWhiteSpace(currentNPCMejoras.nombreNPC)
                    ? currentNPCMejoras.name : currentNPCMejoras.nombreNPC;

                MostrarPrompt($"[{nombre}]\nPresiona F para ver mejoras");
            }

            return;
        }

        if (showPandilleroPrompt && currentPandillero != null)
        {
            if (currentPandillero.AlcanzoSuLimite())
                MostrarPrompt($"[{currentPandillero.nombrePandillero}]\nYa no quiere más armas");
            else if (!currentPandillero.PuedeNegociar())
                MostrarPrompt($"[{currentPandillero.nombrePandillero}]\nDesconfía... " +
                              $"({currentPandillero.SegundosDeEspera():0}s)");
            else
                MostrarPrompt($"[{currentPandillero.nombrePandillero}]\n" +
                              $"Presiona F para ofrecerle un arma");

            return;
        }

        if (showVendedorPrompt)
        {
            if (tiendaUI != null && tiendaUI.EstaAbierta())
                MostrarPrompt("Presiona F para cerrar la tienda");
            else if (currentVendedor != null)
                MostrarPrompt($"[{currentVendedor.nombreVendedor}]\nPresiona F para abrir tienda");

            return;
        }

        if (showItemPrompt && currentItem != null)
        {
            string text = "Presiona F para agarrar";
            if (!string.IsNullOrEmpty(currentItem.description))
                text = currentItem.description + "\nPresiona F para agarrar";

            MostrarPrompt(text);
        }
    }

    private static void MostrarPrompt(string texto)
    {
        GUI.Box(new Rect(Screen.width * 0.5f - 160f, Screen.height - 90f, 320f, 50f), texto);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, interactionDistance);
    }
}
