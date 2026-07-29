using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Interfaz del arresto (sobornar / dejar que te registren) y de la pantalla
/// de "perdiste la noche". Canvas real, ya no OnGUI.
///
/// La conduce SistemaArresto. Si dejas las referencias vacías se construye sola.
/// </summary>
public class ArrestoUI : MonoBehaviour
{
    public static ArrestoUI Instance { get; private set; }

    [Header("Construcción")]
    public bool construirAutomaticamente = true;
    public int sortingOrder = 950;

    [Header("Panel de detención")]
    public GameObject panelDetencion;
    public Text tituloText;
    public Text descripcionText;
    public Button botonSobornar;
    public Button botonRegistro;
    public Text mensajeText;

    [Header("Panel de fin de noche")]
    public GameObject panelFinDeNoche;
    public Text finTituloText;
    public Text finCuerpoText;

    [Header("Estilo")]
    public Color colorFondo = new Color(0f, 0f, 0f, 0.75f);
    public Color colorPanel = new Color(0.07f, 0.07f, 0.09f, 0.97f);
    public Color colorTitulo = new Color(1f, 0.85f, 0.3f);
    public Color colorBotonSoborno = new Color(0.2f, 0.5f, 0.75f);
    public Color colorBotonRegistro = new Color(0.6f, 0.2f, 0.2f);

    [Header("Textos")]
    public string titulo = "🚨 ¡ALTO AHÍ!";
    public string descripcion = "Te pillaron traficando. Elige rápido:";

    private Canvas canvasCreado;
    private Text textoBotonSobornar;
    private Text textoBotonRegistro;
    private float ocultarMensajeEn = 0f;

    private void Awake()
    {
        Instance = this;

        if (construirAutomaticamente && panelDetencion == null) Construir();

        OcultarTodo();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Update()
    {
        if (ocultarMensajeEn > 0f && Time.unscaledTime >= ocultarMensajeEn)
        {
            ocultarMensajeEn = 0f;
            if (mensajeText != null) mensajeText.text = "";
        }
    }

    // ── API ───────────────────────────────────────────────────────────────────
    public void MostrarDetencion(int costoSoborno, float probabilidadSoborno,
                                 int armasEnRiesgo, int dineroActual, bool llevaArmas)
    {
        if (panelDetencion == null) return;

        panelDetencion.SetActive(true);
        if (panelFinDeNoche != null) panelFinDeNoche.SetActive(false);

        if (tituloText != null) tituloText.text = titulo;
        if (descripcionText != null) descripcionText.text = descripcion;
        if (mensajeText != null) mensajeText.text = "";

        bool puedePagar = dineroActual >= costoSoborno;

        if (textoBotonSobornar != null)
            textoBotonSobornar.text = puedePagar
                ? $"Sobornar  ${costoSoborno}\n{Mathf.RoundToInt(probabilidadSoborno * 100f)}% de que funcione"
                : $"Sobornar  ${costoSoborno}\nNo te alcanza (tienes ${dineroActual})";

        if (botonSobornar != null) botonSobornar.interactable = puedePagar;

        if (textoBotonRegistro != null)
            textoBotonRegistro.text = llevaArmas
                ? $"Dejar que te registren\nPierdes hasta {armasEnRiesgo} arma(s)"
                : "Dejar que te registren\nNo llevas armas encima";
    }

    public void MostrarMensaje(string texto, float segundos = 2.5f)
    {
        if (mensajeText == null) return;

        mensajeText.text = texto;
        ocultarMensajeEn = Time.unscaledTime + segundos;
    }

    public void MostrarFinDeNoche(string tituloFin, string cuerpoFin)
    {
        if (panelDetencion != null) panelDetencion.SetActive(false);

        if (panelFinDeNoche == null) return;

        panelFinDeNoche.SetActive(true);
        if (finTituloText != null) finTituloText.text = tituloFin;
        if (finCuerpoText != null) finCuerpoText.text = cuerpoFin;
    }

    public void OcultarTodo()
    {
        if (panelDetencion != null) panelDetencion.SetActive(false);
        if (panelFinDeNoche != null) panelFinDeNoche.SetActive(false);
    }

    // ── Construcción ──────────────────────────────────────────────────────────
    [ContextMenu("Reconstruir UI")]
    public void Construir()
    {
        if (canvasCreado != null) Destroy(canvasCreado.gameObject);

        canvasCreado = UIFactory.CrearCanvas("Arresto_Canvas", sortingOrder);
        canvasCreado.transform.SetParent(transform, false);

        // ── Detención ─────────────────────────────────────────────────────────
        Image fondo = UIFactory.ImagenEstirada("FondoDetencion", canvasCreado.transform, colorFondo);
        fondo.raycastTarget = true;
        panelDetencion = fondo.gameObject;

        Image ventana = UIFactory.PanelCentrado("Ventana", panelDetencion.transform, colorPanel,
                                               760f, 420f, Vector2.zero);

        tituloText = UIFactory.TextoEn("TituloText", ventana.transform, titulo, 40,
            TextAnchor.MiddleCenter, colorTitulo,
            new Vector2(0f, 1f), new Vector2(1f, 1f),
            new Vector2(20f, -80f), new Vector2(-20f, -20f), FontStyle.Bold);

        descripcionText = UIFactory.TextoEn("DescripcionText", ventana.transform, descripcion, 24,
            TextAnchor.MiddleCenter, Color.white,
            new Vector2(0f, 1f), new Vector2(1f, 1f),
            new Vector2(30f, -130f), new Vector2(-30f, -85f));

        botonSobornar = UIFactory.Boton("BotonSobornar", ventana.transform, "", colorBotonSoborno, 22);
        UIFactory.SetRect(botonSobornar.GetComponent<RectTransform>(),
            new Vector2(0f, 0.5f), new Vector2(1f, 0.5f),
            new Vector2(50f, -10f), new Vector2(-50f, 80f));
        textoBotonSobornar = botonSobornar.GetComponentInChildren<Text>();

        botonRegistro = UIFactory.Boton("BotonRegistro", ventana.transform, "", colorBotonRegistro, 22);
        UIFactory.SetRect(botonRegistro.GetComponent<RectTransform>(),
            new Vector2(0f, 0.5f), new Vector2(1f, 0.5f),
            new Vector2(50f, -100f), new Vector2(-50f, -20f));
        textoBotonRegistro = botonRegistro.GetComponentInChildren<Text>();

        mensajeText = UIFactory.TextoEn("MensajeText", ventana.transform, "", 22,
            TextAnchor.MiddleCenter, new Color(1f, 0.9f, 0.6f),
            new Vector2(0f, 0f), new Vector2(1f, 0f),
            new Vector2(30f, 20f), new Vector2(-30f, 90f));

        botonSobornar.onClick.AddListener(() => SistemaArresto.Instance?.Sobornar());
        botonRegistro.onClick.AddListener(() => SistemaArresto.Instance?.DejarQueTeRegistren());

        // ── Fin de noche ──────────────────────────────────────────────────────
        Image fondoFin = UIFactory.ImagenEstirada("FondoFinDeNoche", canvasCreado.transform,
            new Color(0f, 0f, 0f, 0.92f));
        fondoFin.raycastTarget = true;
        panelFinDeNoche = fondoFin.gameObject;

        finTituloText = UIFactory.TextoEn("FinTituloText", panelFinDeNoche.transform,
            "Se acabó la noche", 56, TextAnchor.MiddleCenter, new Color(1f, 0.4f, 0.35f),
            new Vector2(0f, 0.5f), new Vector2(1f, 0.5f),
            new Vector2(0f, 10f), new Vector2(0f, 110f), FontStyle.Bold);

        finCuerpoText = UIFactory.TextoEn("FinCuerpoText", panelFinDeNoche.transform, "", 26,
            TextAnchor.UpperCenter, Color.white,
            new Vector2(0.15f, 0.5f), new Vector2(0.85f, 0.5f),
            new Vector2(0f, -120f), new Vector2(0f, 0f));

        OcultarTodo();
    }
}
