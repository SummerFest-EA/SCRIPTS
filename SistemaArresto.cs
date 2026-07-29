using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using StarterAssets;

/// <summary>
/// Qué pasa cuando un policía te alcanza.
///
/// CAMBIOS de esta versión:
///   · La interfaz es Canvas (ArrestoUI), ya no OnGUI.
///   · El soborno tiene PROBABILIDAD de funcionar (mejorable con mejoras).
///   · Si no sobornas (o el soborno falla): te confiscan armas, sale la pantalla de
///     "se acabó la noche" y se carga la escena que elijas (el bar) con el difuminado
///     de TransicionEscena.
/// </summary>
public class SistemaArresto : MonoBehaviour
{
    public static SistemaArresto Instance { get; private set; }

    [Header("Referencias (se autodetectan)")]
    public Inventario inventario;
    public PlayerDinero playerDinero;
    public TiendaUI tiendaUI;
    public ArrestoUI ui;

    [Header("Fin de la noche")]
    [Tooltip("Escena a la que se vuelve al perder la noche (normalmente el bar).")]
    public string escenaFinDeNoche = "Bar";

    [Tooltip("Segundos que se ve la pantalla de fin de noche antes de cambiar de escena.")]
    [Min(0.5f)] public float segundosAntesDeCambiarEscena = 3.5f;

    public string tituloFinDeNoche = "Se acabó la noche";

    [TextArea(2, 4)]
    public string cuerpoFinDeNoche =
        "La policía te llevó a comisaría y te quitó la mercancía.\n" +
        "Vuelves al bar a curarte las heridas... y a gastar lo que te quede.";

    [Header("Soborno")]
    [Tooltip("Si falla el soborno, ¿te quedas sin el dinero de todas formas?")]
    public bool perderDineroSiFallaSoborno = true;

    [Header("Audio (opcional)")]
    public AudioClip clipDetencion;
    public AudioClip clipSoborno;
    public AudioClip clipConfiscacion;

    // ── Estado ────────────────────────────────────────────────────────────────
    private bool activo = false;
    private bool terminandoNoche = false;
    private PoliciaNPC policiaActual;

    private ThirdPersonController thirdPersonController;
    private StarterAssetsInputs starterAssetsInputs;

    public bool EstaActivo() => activo || terminandoNoche;

    // ── Unity ─────────────────────────────────────────────────────────────────
    private void Awake()
    {
        Instance = this;

        if (inventario == null) inventario = FindObjectOfType<Inventario>();
        if (playerDinero == null) playerDinero = FindObjectOfType<PlayerDinero>();
        if (tiendaUI == null) tiendaUI = FindObjectOfType<TiendaUI>();

        if (ui == null) ui = FindObjectOfType<ArrestoUI>();
        if (ui == null)
        {
            GameObject go = new GameObject("Arresto_UI");
            go.transform.SetParent(transform, false);
            ui = go.AddComponent<ArrestoUI>();
        }

        thirdPersonController = FindObjectOfType<ThirdPersonController>();
        starterAssetsInputs = FindObjectOfType<StarterAssetsInputs>();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // ── Detención ─────────────────────────────────────────────────────────────
    public void IniciarDetencion(PoliciaNPC policia)
    {
        if (activo || terminandoNoche) return;

        activo = true;
        policiaActual = policia;

        if (tiendaUI != null && tiendaUI.EstaAbierta()) tiendaUI.CerrarTienda(false);
        if (inventario != null && inventario.IsInventoryOpen()) inventario.CerrarInventario();

        if (QTEManager.Instance != null && QTEManager.Instance.EstaActivo())
            QTEManager.Instance.Cancelar();

        if (MensajeNPCUI.Instance != null && MensajeNPCUI.Instance.EstaActivo())
            MensajeNPCUI.Instance.Cerrar(false);

        BloquearJugador(true);
        Reproducir(clipDetencion);

        RefrescarUI();

        Debug.Log("[Arresto] La policía te detuvo.", this);
    }

    private void RefrescarUI()
    {
        if (ui == null) return;

        ui.MostrarDetencion(
            CostoSoborno(),
            ProbabilidadSoborno(),
            ArmasEnRiesgo(),
            playerDinero != null ? playerDinero.GetDinero() : 0,
            JugadorTieneArmas());
    }

    // ── Opciones del jugador ──────────────────────────────────────────────────
    public void Sobornar()
    {
        if (!activo) return;

        int costo = CostoSoborno();

        if (playerDinero == null || playerDinero.GetDinero() < costo)
        {
            ui?.MostrarMensaje("No tienes suficiente dinero.");
            return;
        }

        if (!playerDinero.TryGastar(costo))
        {
            ui?.MostrarMensaje("No se pudo pagar el soborno.");
            return;
        }

        bool funciona = Random.value <= ProbabilidadSoborno();

        if (funciona)
        {
            Reproducir(clipSoborno);
            ui?.MostrarMensaje($"Pagaste ${costo}. El policía mira a otro lado.");
            Liberar();
            return;
        }

        // El soborno falló
        if (!perderDineroSiFallaSoborno)
            playerDinero.AgregarDinero(costo);

        string extra = perderDineroSiFallaSoborno
            ? $"Se quedó tus ${costo} y aun así te detuvo."
            : "No aceptó tu dinero y te detuvo.";

        ConfiscarArmas(ArmasEnRiesgo());
        TerminarLaNoche(extra);
    }

    public void DejarQueTeRegistren()
    {
        if (!activo) return;

        int perdidas = ConfiscarArmas(ArmasEnRiesgo());
        Reproducir(clipConfiscacion);

        string extra = perdidas > 0
            ? $"Te confiscaron {perdidas} arma(s)."
            : "No encontraron nada, pero te llevaron igual.";

        TerminarLaNoche(extra);
    }

    // ── Resoluciones ──────────────────────────────────────────────────────────
    private void Liberar()
    {
        activo = false;

        ui?.OcultarTodo();
        BloquearJugador(false);

        if (policiaActual != null) policiaActual.FinalizarDetencion();
        policiaActual = null;

        GuardarProgreso();
    }

    /// <summary>Se acabó el día: pantalla de derrota y vuelta a la escena elegida.</summary>
    public void TerminarLaNoche(string detalle = "")
    {
        if (terminandoNoche) return;

        activo = false;
        terminandoNoche = true;

        BloquearJugador(true);
        GuardarProgreso();

        string cuerpo = cuerpoFinDeNoche;
        if (!string.IsNullOrWhiteSpace(detalle)) cuerpo = detalle + "\n\n" + cuerpo;

        ui?.MostrarFinDeNoche(tituloFinDeNoche, cuerpo);

        StartCoroutine(RutinaFinDeNoche());
    }

    private IEnumerator RutinaFinDeNoche()
    {
        yield return new WaitForSecondsRealtime(segundosAntesDeCambiarEscena);

        // Deja el mundo en un estado limpio antes de cambiar de escena
        Time.timeScale = 1f;
        AudioListener.pause = false;

        if (EfectosPersecucion.Instance != null) EfectosPersecucion.Instance.Restaurar();

        if (string.IsNullOrWhiteSpace(escenaFinDeNoche))
        {
            Debug.LogWarning("SistemaArresto: no configuraste 'escenaFinDeNoche'.", this);
            terminandoNoche = false;
            BloquearJugador(false);
            ui?.OcultarTodo();
            yield break;
        }

        if (TransicionEscena.Instance != null)
            TransicionEscena.Instance.CargarEscena(escenaFinDeNoche);
        else
            SceneManager.LoadScene(escenaFinDeNoche);
    }

    private void GuardarProgreso()
    {
        if (PlayerEstadisticas.Instance != null)
            PlayerEstadisticas.Instance.Guardar();
    }

    // ── Consultas ─────────────────────────────────────────────────────────────
    private int CostoSoborno()
    {
        return PlayerEstadisticas.Instance != null
            ? PlayerEstadisticas.Instance.GetCostoSoborno()
            : 300;
    }

    private float ProbabilidadSoborno()
    {
        return PlayerEstadisticas.Instance != null
            ? PlayerEstadisticas.Instance.GetProbabilidadSoborno()
            : 0.5f;
    }

    private int ArmasEnRiesgo()
    {
        return PlayerEstadisticas.Instance != null
            ? PlayerEstadisticas.Instance.GetArmasAPerder()
            : 2;
    }

    private bool JugadorTieneArmas() => inventario != null && inventario.ContarArmas() > 0;

    // ── Confiscación ──────────────────────────────────────────────────────────
    private int ConfiscarArmas(int cantidad)
    {
        if (inventario == null || cantidad <= 0) return 0;

        List<Item> armas = new List<Item>();
        var items = inventario.GetItemsInInventory();

        for (int i = 0; i < items.Count; i++)
            if (items[i] != null && items[i].esArma) armas.Add(items[i]);

        if (armas.Count == 0) return 0;

        for (int i = armas.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (armas[i], armas[j]) = (armas[j], armas[i]);
        }

        int aQuitar = Mathf.Min(cantidad, armas.Count);
        int quitadas = 0;

        for (int i = 0; i < aQuitar; i++)
        {
            int indice = BuscarIndice(armas[i]);
            if (indice < 0) continue;

            if (inventario.EliminarItemDelInventario(indice)) quitadas++;
        }

        return quitadas;
    }

    private int BuscarIndice(Item item)
    {
        var items = inventario.GetItemsInInventory();
        for (int i = 0; i < items.Count; i++)
            if (items[i] == item) return i;
        return -1;
    }

    // ── Utilidades ────────────────────────────────────────────────────────────
    private void BloquearJugador(bool bloquear)
    {
        if (thirdPersonController != null)
            thirdPersonController.enabled = !bloquear;

        if (starterAssetsInputs != null)
        {
            starterAssetsInputs.move = Vector2.zero;
            starterAssetsInputs.look = Vector2.zero;
            starterAssetsInputs.jump = false;
            starterAssetsInputs.sprint = false;
            starterAssetsInputs.cursorLocked = !bloquear;
            starterAssetsInputs.cursorInputForLook = !bloquear;
        }

        Cursor.lockState = bloquear ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = bloquear;
    }

    private void Reproducir(AudioClip clip)
    {
        if (clip != null) AudioSource.PlayClipAtPoint(clip, transform.position);
    }
}
