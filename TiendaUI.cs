using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using StarterAssets;

/// <summary>
/// CAMBIOS respecto a la versión anterior:
///   · YA NO pausa el tiempo (Time.timeScale). El mundo sigue vivo mientras negocias,
///     así que la policía puede acercarse mientras vendes. Sigue bloqueando el
///     movimiento del jugador porque estás dentro de un menú.
///   · Abre el inventario SIN pausar: inventario.AbrirInventario(false).
///   · La venta ya no es automática: pasa por SistemaVentaArmas (probabilidad + QTE).
///   · Nuevo método AbrirTiendaDeVenta(PandilleroNPC) para abrir el modo VENDER
///     directamente desde un pandillero, sin necesidad de un VendedorNPC.
/// </summary>
public class TiendaUI : MonoBehaviour
{
    [Header("Panel raíz de la tienda (se activa/desactiva)")]
    public GameObject tiendaPanel;

    [Header("Contenedor de las filas del catálogo del NPC")]
    public Transform catalogoContainer;

    [Header("Prefab de fila de ítem en la tienda")]
    public GameObject filaItemPrefab;

    [Header("Texto de dinero del jugador")]
    public Text textoDinero;

    [Header("Texto de aviso de límite / error en tienda (Opcional)")]
    public Text textoMensajeTienda;

    [Header("Referencias del jugador")]
    public Inventario inventario;
    public PlayerDinero playerDinero;

    [Header("Mostrar la probabilidad de venta en cada fila")]
    public bool mostrarProbabilidad = true;

    private ThirdPersonController thirdPersonController;
    private StarterAssetsInputs starterAssetsInputs;

    private VendedorNPC vendedorActual;
    private CompradorArmasNPC compradorActual;
    private PandilleroNPC pandilleroActual;

    private bool tiendaAbierta = false;
    private readonly List<GameObject> filasInstanciadas = new List<GameObject>();

    private void Awake()
    {
        if (inventario == null) inventario = FindObjectOfType<Inventario>();
        if (playerDinero == null) playerDinero = FindObjectOfType<PlayerDinero>();
        thirdPersonController = FindObjectOfType<ThirdPersonController>();
        starterAssetsInputs = FindObjectOfType<StarterAssetsInputs>();
    }

    private void Start()
    {
        if (tiendaPanel != null) tiendaPanel.SetActive(false);
        if (textoMensajeTienda != null) textoMensajeTienda.gameObject.SetActive(false);
    }

    public bool EstaAbierta() => tiendaAbierta;

    // ── Apertura / cierre ─────────────────────────────────────────────────────

    /// <summary>Tienda clásica: le compras ítems a un VendedorNPC.</summary>
    public void AbrirTienda(VendedorNPC vendedor)
    {
        if (tiendaAbierta) return;

        vendedorActual = vendedor;

        compradorActual = vendedorActual != null
            ? vendedorActual.GetComponent<CompradorArmasNPC>()
            : null;

        if (compradorActual == null && vendedorActual != null)
            compradorActual = vendedorActual.GetComponentInChildren<CompradorArmasNPC>();

        pandilleroActual = vendedorActual != null
            ? vendedorActual.GetComponent<PandilleroNPC>()
            : null;

        AbrirPanel();
    }

    /// <summary>Modo VENDER: le vendes tus armas a un pandillero.</summary>
    public void AbrirTiendaDeVenta(PandilleroNPC pandillero)
    {
        if (tiendaAbierta || pandillero == null) return;

        pandilleroActual = pandillero;
        vendedorActual = null;

        compradorActual = pandillero.Comprador != null
            ? pandillero.Comprador
            : pandillero.GetComponent<CompradorArmasNPC>();

        if (compradorActual == null)
        {
            Debug.LogWarning("TiendaUI: el pandillero no tiene CompradorArmasNPC.", this);
            return;
        }

        // Que no se vaya caminando mientras negocias
        pandilleroActual.PausarMovimiento(true);

        AbrirPanel();
    }

    private void AbrirPanel()
    {
        tiendaAbierta = true;

        if (tiendaPanel != null)
            tiendaPanel.SetActive(true);

        // Abre el inventario SIN pausar el juego (el mundo debe seguir vivo)
        if (inventario != null)
            inventario.AbrirInventario(false);

        // <- Aquí antes estaba Time.timeScale = 0f. Eliminado a propósito.

        SetPlayerControlsEnabled(false);

        RefrescarInterfaz();
        ActualizarDineroUI();
    }

    /// <param name="mostrarFraseDeSalida">
    /// true  -> si el NPC tiene PresentacionNPC, dice su frase de despedida.
    /// false -> cierre "de emergencia" (te detuvo la policía, empezó la persecución...).
    /// </param>
    public void CerrarTienda(bool mostrarFraseDeSalida = true)
    {
        if (!tiendaAbierta) return;

        tiendaAbierta = false;

        // Frase de despedida del NPC, si la tiene configurada
        if (mostrarFraseDeSalida)
        {
            GameObject npc = pandilleroActual != null ? pandilleroActual.gameObject
                           : vendedorActual != null ? vendedorActual.gameObject
                           : null;

            if (npc != null)
            {
                PresentacionNPC pres = npc.GetComponent<PresentacionNPC>();
                if (pres != null)
                    pres.MostrarSalida(pandilleroActual != null
                        ? pandilleroActual.nombrePandillero
                        : vendedorActual != null ? vendedorActual.nombreVendedor : "");
            }
        }

        if (pandilleroActual != null)
            pandilleroActual.PausarMovimiento(false);

        vendedorActual = null;
        compradorActual = null;
        pandilleroActual = null;

        if (tiendaPanel != null) tiendaPanel.SetActive(false);

        if (inventario != null)
            inventario.CerrarInventario();

        // <- Aquí antes estaba Time.timeScale = 1f. Ya no hace falta.

        LimpiarFilas();
        SetPlayerControlsEnabled(true);

        if (textoMensajeTienda != null) textoMensajeTienda.gameObject.SetActive(false);
    }

    // ── Refresco ──────────────────────────────────────────────────────────────
    private void RefrescarInterfaz()
    {
        LimpiarFilas();

        if (compradorActual != null)
            RefrescarArmasDelJugador();
        else
            RefrescarCatalogo();
    }

    private void RefrescarArmasDelJugador()
    {
        LimpiarFilas();

        if (inventario == null || catalogoContainer == null || filaItemPrefab == null)
        {
            Debug.LogWarning("TiendaUI: faltan referencias para mostrar las armas.", this);
            return;
        }

        var items = inventario.GetItemsInInventory();
        bool encontroArmas = false;

        float porcentajePago = compradorActual != null ? compradorActual.porcentajePago : 1f;

        for (int i = 0; i < items.Count; i++)
        {
            Item item = items[i];
            if (item == null || !item.esArma) continue;

            encontroArmas = true;

            GameObject fila = Instantiate(filaItemPrefab, catalogoContainer);
            fila.SetActive(true);
            filasInstanciadas.Add(fila);

            Text nombreText = BuscarTexto(fila, "NombreText");
            Text precioText = BuscarTexto(fila, "PrecioText");
            Text stockText = BuscarTexto(fila, "StockText");
            Button boton = BuscarBoton(fila, "ComprarBtn");
            Image iconImage = BuscarImagen(fila, "IconImage");

            string nombreArma = string.IsNullOrEmpty(item.itemType) ? item.name : item.itemType;
            int precioFinal = Mathf.RoundToInt(item.precioVenta * porcentajePago);

            if (nombreText != null) nombreText.text = nombreArma;
            if (precioText != null) precioText.text = "$" + precioFinal;

            if (stockText != null)
            {
                if (mostrarProbabilidad && SistemaVentaArmas.Instance != null)
                {
                    float prob = SistemaVentaArmas.Instance.CalcularProbabilidad(item, pandilleroActual);
                    float bonus = SistemaVentaArmas.Instance.GetBonusQTE();
                    stockText.text = $"{Mathf.RoundToInt(prob * 100f)}%\n+{Mathf.RoundToInt(bonus * 100f)}%";
                }
                else
                {
                    stockText.text = "1";
                }
            }

            if (iconImage != null && item.icon != null)
                iconImage.sprite = item.icon;

            if (boton != null)
            {
                Text textoBoton = boton.GetComponentInChildren<Text>();
                if (textoBoton != null) textoBoton.text = "Vender";

                int indiceCapturado = i;
                boton.onClick.RemoveAllListeners();
                boton.onClick.AddListener(() => OnClickVender(indiceCapturado));
            }
        }

        if (!encontroArmas)
            MostrarMensaje("No tienes armas para vender.");
        else if (pandilleroActual != null && !pandilleroActual.PuedeNegociar())
            MostrarMensaje(pandilleroActual.AlcanzoSuLimite()
                ? "Este pandillero ya no quiere más armas."
                : $"Desconfía de ti. Espera {pandilleroActual.SegundosDeEspera():0}s.");
    }

    private void RefrescarCatalogo()
    {
        LimpiarFilas();

        if (vendedorActual == null || catalogoContainer == null || filaItemPrefab == null)
            return;

        for (int i = 0; i < vendedorActual.catalogo.Count; i++)
        {
            var entrada = vendedorActual.catalogo[i];
            if (entrada == null || entrada.itemPrefab == null) continue;

            GameObject fila = Instantiate(filaItemPrefab, catalogoContainer);
            fila.SetActive(true);
            filasInstanciadas.Add(fila);

            Text nombreText = BuscarTexto(fila, "NombreText");
            Text precioText = BuscarTexto(fila, "PrecioText");
            Text stockText = BuscarTexto(fila, "StockText");
            Button comprarBtn = BuscarBoton(fila, "ComprarBtn");
            Image iconImage = BuscarImagen(fila, "IconImage");

            if (nombreText != null) nombreText.text = entrada.itemPrefab.name;
            if (precioText != null) precioText.text = "$" + entrada.precio;
            if (stockText != null) stockText.text = entrada.stock < 0 ? "∞" : entrada.stock.ToString();
            if (iconImage != null && entrada.itemPrefab.icon != null)
                iconImage.sprite = entrada.itemPrefab.icon;

            int capturedIndex = i;
            if (comprarBtn != null)
            {
                Text textoBoton = comprarBtn.GetComponentInChildren<Text>();
                if (textoBoton != null) textoBoton.text = "Comprar";

                comprarBtn.onClick.RemoveAllListeners();
                comprarBtn.onClick.AddListener(() => OnClickComprar(capturedIndex));
            }
        }
    }

    // ── Acciones ──────────────────────────────────────────────────────────────
    private void OnClickComprar(int indice)
    {
        if (vendedorActual == null || inventario == null || playerDinero == null) return;

        if (inventario.EstaLleno())
        {
            MostrarMensaje("¡Límite alcanzado! Tu inventario está lleno.");
            inventario.MostrarMensajeLimite("¡Inventario lleno! No puedes comprar más.");
            return;
        }

        bool exito = vendedorActual.VenderAlJugador(indice, inventario, playerDinero);

        if (exito)
        {
            ActualizarDineroUI();
            RefrescarCatalogo();
            OcultarMensaje();
        }
        else
        {
            MostrarMensaje("No se pudo comprar (dinero o stock insuficiente).");
        }
    }

    private void OnClickVender(int indiceInventario)
    {
        if (compradorActual == null || inventario == null || playerDinero == null)
        {
            MostrarMensaje("Faltan referencias para realizar la venta.");
            return;
        }

        if (SistemaVentaArmas.Instance == null)
        {
            // Plan B: comportamiento antiguo, venta directa sin probabilidad
            Debug.LogWarning("TiendaUI: no hay SistemaVentaArmas en la escena. Venta directa.", this);

            if (compradorActual.ComprarArma(indiceInventario, inventario, playerDinero))
            {
                ActualizarDineroUI();
                RefrescarArmasDelJugador();
            }
            return;
        }

        if (SistemaVentaArmas.Instance.VentaEnCurso) return;

        if (pandilleroActual != null && !pandilleroActual.PuedeNegociar())
        {
            MostrarMensaje(pandilleroActual.AlcanzoSuLimite()
                ? "Ya no quiere comprarte más armas."
                : "Ahora no quiere negociar contigo.");
            return;
        }

        Item arma = inventario.GetItemAt(indiceInventario);
        if (arma == null)
        {
            MostrarMensaje("El arma ya no está disponible.");
            RefrescarArmasDelJugador();
            return;
        }

        MostrarMensaje("Negociando...");

        SistemaVentaArmas.Instance.IntentarVenta(
            indiceInventario,
            pandilleroActual,
            compradorActual,
            inventario,
            playerDinero,
            resultado =>
            {
                // Puede que la tienda ya esté cerrada (por ejemplo si te detuvieron)
                switch (resultado)
                {
                    case SistemaVentaArmas.Resultado.Exito:
                        MostrarMensaje("¡Arma vendida!");
                        break;
                    case SistemaVentaArmas.Resultado.Rechazada:
                        MostrarMensaje("No se fía de ti. Rechazó el trato.");
                        break;
                    default:
                        MostrarMensaje("La venta no se pudo completar.");
                        break;
                }

                if (!tiendaAbierta) return;

                ActualizarDineroUI();
                RefrescarArmasDelJugador();
            });
    }

    // ── UI helpers ────────────────────────────────────────────────────────────
    private void MostrarMensaje(string mensaje)
    {
        if (textoMensajeTienda != null)
        {
            textoMensajeTienda.text = mensaje;
            textoMensajeTienda.gameObject.SetActive(true);
            CancelInvoke(nameof(OcultarMensaje));
            Invoke(nameof(OcultarMensaje), 2.5f);
        }
        else
        {
            Debug.Log("TiendaUI: " + mensaje, this);
        }
    }

    private void OcultarMensaje()
    {
        if (textoMensajeTienda != null)
            textoMensajeTienda.gameObject.SetActive(false);
    }

    public void ActualizarDineroUI()
    {
        if (textoDinero != null && playerDinero != null)
            textoDinero.text = "💰 " + playerDinero.GetDinero();
    }

    private void LimpiarFilas()
    {
        foreach (var fila in filasInstanciadas)
            if (fila != null) Destroy(fila);
        filasInstanciadas.Clear();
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

    private Text BuscarTexto(GameObject raiz, string nombreHijo)
    {
        Transform t = raiz.transform.Find(nombreHijo);
        if (t != null) return t.GetComponent<Text>();

        foreach (Text tx in raiz.GetComponentsInChildren<Text>(true))
            if (tx.gameObject.name == nombreHijo) return tx;

        return null;
    }

    private Button BuscarBoton(GameObject raiz, string nombreHijo)
    {
        Transform t = raiz.transform.Find(nombreHijo);
        if (t != null) return t.GetComponent<Button>();

        foreach (Button b in raiz.GetComponentsInChildren<Button>(true))
            if (b.gameObject.name == nombreHijo) return b;

        return null;
    }

    private Image BuscarImagen(GameObject raiz, string nombreHijo)
    {
        Transform t = raiz.transform.Find(nombreHijo);
        if (t != null) return t.GetComponent<Image>();

        foreach (Image img in raiz.GetComponentsInChildren<Image>(true))
            if (img.gameObject.name == nombreHijo) return img;

        return null;
    }
}
