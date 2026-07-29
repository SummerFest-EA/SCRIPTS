using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Interfaz de los minijuegos en Canvas de verdad (ya no OnGUI).
/// La conduce QTEManager; este script solo dibuja.
///
/// Si dejas las referencias vacías y 'construirAutomaticamente' está activo,
/// se construye sola al arrancar. Cuando tengas tu propio arte, crea el panel a mano
/// en tu Canvas y arrastra cada referencia aquí: la lógica no cambia.
/// </summary>
public class QTEUI : MonoBehaviour
{
    public static QTEUI Instance { get; private set; }

    [Header("Construcción")]
    public bool construirAutomaticamente = true;
    public int sortingOrder = 900;

    [Header("Raíz (se activa/desactiva)")]
    public GameObject panelRaiz;

    [Header("Común")]
    public Text tituloText;
    public Text resultadoText;
    public Text tiempoText;
    public Image tiempoRelleno;

    [Header("Minijuego BARRA")]
    public GameObject grupoBarra;
    public RectTransform pistaBarra;
    public RectTransform zonaAcierto;
    public RectTransform marcador;

    [Header("Minijuego MACHAQUEO")]
    public GameObject grupoMachaqueo;
    public RectTransform rellenoMachaqueo;
    public Text contadorMachaqueo;

    [Header("Colores")]
    public Color colorPanel = new Color(0.05f, 0.05f, 0.07f, 0.9f);
    public Color colorPista = new Color(0.16f, 0.16f, 0.2f, 1f);
    public Color colorZona = new Color(0.25f, 0.85f, 0.4f, 0.95f);
    public Color colorMarcador = Color.white;
    public Color colorRelleno = new Color(0.95f, 0.75f, 0.2f, 1f);
    public Color colorAcierto = new Color(0.4f, 1f, 0.55f);
    public Color colorFallo = new Color(1f, 0.42f, 0.38f);

    [Header("Textos")]
    public string textoBarra = "Pulsa ESPACIO en la zona verde";
    public string textoMachaqueo = "¡Machaca ESPACIO!";
    public string textoAcierto = "¡ACIERTO!";
    public string textoFallo = "FALLASTE";

    private Canvas canvasCreado;

    private void Awake()
    {
        Instance = this;

        if (construirAutomaticamente && panelRaiz == null)
            Construir();

        Ocultar();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // ── API que usa QTEManager ────────────────────────────────────────────────
    public void MostrarBarra()
    {
        if (panelRaiz == null) return;

        panelRaiz.SetActive(true);
        if (grupoBarra != null) grupoBarra.SetActive(true);
        if (grupoMachaqueo != null) grupoMachaqueo.SetActive(false);
        if (tituloText != null) tituloText.text = textoBarra;
        if (resultadoText != null) resultadoText.gameObject.SetActive(false);
    }

    public void MostrarMachaqueo(int requeridas)
    {
        if (panelRaiz == null) return;

        panelRaiz.SetActive(true);
        if (grupoBarra != null) grupoBarra.SetActive(false);
        if (grupoMachaqueo != null) grupoMachaqueo.SetActive(true);
        if (tituloText != null) tituloText.text = textoMachaqueo;
        if (resultadoText != null) resultadoText.gameObject.SetActive(false);

        ActualizarMachaqueo(0, requeridas, 1f, 0f);
    }

    public void Ocultar()
    {
        if (panelRaiz != null) panelRaiz.SetActive(false);
    }

    /// <param name="posicion">0..1 posición del marcador</param>
    /// <param name="centroZona">0..1 centro de la zona de acierto</param>
    /// <param name="anchoZona">0..1 ancho de la zona de acierto</param>
    public void ActualizarBarra(float posicion, float centroZona, float anchoZona,
                                float tiempoNormalizado, float tiempoSegundos)
    {
        if (zonaAcierto != null)
            UIFactory.SetTramoHorizontal(zonaAcierto,
                centroZona - anchoZona * 0.5f, centroZona + anchoZona * 0.5f);

        if (marcador != null)
            UIFactory.SetPosicionHorizontal(marcador, posicion, 8f);

        ActualizarTiempo(tiempoNormalizado, tiempoSegundos);
    }

    public void ActualizarMachaqueo(int pulsaciones, int requeridas,
                                    float tiempoNormalizado, float tiempoSegundos)
    {
        if (rellenoMachaqueo != null)
        {
            float progreso = requeridas > 0 ? Mathf.Clamp01(pulsaciones / (float)requeridas) : 0f;
            UIFactory.SetTramoHorizontal(rellenoMachaqueo, 0f, progreso);
        }

        if (contadorMachaqueo != null)
            contadorMachaqueo.text = $"{pulsaciones} / {requeridas}";

        ActualizarTiempo(tiempoNormalizado, tiempoSegundos);
    }

    private void ActualizarTiempo(float normalizado, float segundos)
    {
        if (tiempoRelleno != null)
        {
            RectTransform rt = tiempoRelleno.rectTransform;
            UIFactory.SetTramoHorizontal(rt, 0f, Mathf.Clamp01(normalizado));
        }

        if (tiempoText != null)
            tiempoText.text = $"{Mathf.Max(0f, segundos):0.0}s";
    }

    public void MostrarResultado(bool exito)
    {
        if (resultadoText == null) return;

        resultadoText.gameObject.SetActive(true);
        resultadoText.text = exito ? textoAcierto : textoFallo;
        resultadoText.color = exito ? colorAcierto : colorFallo;

        if (grupoBarra != null) grupoBarra.SetActive(false);
        if (grupoMachaqueo != null) grupoMachaqueo.SetActive(false);
        if (tituloText != null) tituloText.text = "";
    }

    // ── Construcción automática ───────────────────────────────────────────────
    [ContextMenu("Reconstruir UI")]
    public void Construir()
    {
        if (canvasCreado != null) Destroy(canvasCreado.gameObject);

        canvasCreado = UIFactory.CrearCanvas("QTE_Canvas", sortingOrder, false);
        canvasCreado.transform.SetParent(transform, false);

        // Panel principal, abajo-centro
        Image panel = UIFactory.PanelCentrado("QTE_Panel", canvasCreado.transform, colorPanel,
                                              900f, 240f, new Vector2(0f, -220f));
        panelRaiz = panel.gameObject;

        tituloText = UIFactory.TextoEn("TituloText", panelRaiz.transform, textoBarra, 30,
            TextAnchor.MiddleCenter, Color.white,
            new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(20f, -60f), new Vector2(-20f, -10f),
            FontStyle.Bold);

        // ── Grupo BARRA ───────────────────────────────────────────────────────
        grupoBarra = UIFactory.Vacio("GrupoBarra", panelRaiz.transform);
        UIFactory.Estirar(grupoBarra.GetComponent<RectTransform>());

        Image pista = UIFactory.Imagen("Pista", grupoBarra.transform, colorPista,
            new Vector2(0f, 0.5f), new Vector2(1f, 0.5f),
            new Vector2(40f, -28f), new Vector2(-40f, 28f));
        pistaBarra = pista.rectTransform;

        Image zona = UIFactory.Imagen("ZonaAcierto", pistaBarra, colorZona,
            new Vector2(0.4f, 0f), new Vector2(0.6f, 1f), Vector2.zero, Vector2.zero);
        zonaAcierto = zona.rectTransform;

        Image marc = UIFactory.Imagen("Marcador", pistaBarra, colorMarcador,
            new Vector2(0.5f, 0f), new Vector2(0.5f, 1f),
            new Vector2(0f, -8f), new Vector2(0f, 8f));
        marcador = marc.rectTransform;
        marcador.sizeDelta = new Vector2(8f, 16f);

        // ── Grupo MACHAQUEO ───────────────────────────────────────────────────
        grupoMachaqueo = UIFactory.Vacio("GrupoMachaqueo", panelRaiz.transform);
        UIFactory.Estirar(grupoMachaqueo.GetComponent<RectTransform>());

        Image pistaM = UIFactory.Imagen("PistaMachaqueo", grupoMachaqueo.transform, colorPista,
            new Vector2(0f, 0.5f), new Vector2(1f, 0.5f),
            new Vector2(40f, -22f), new Vector2(-40f, 22f));

        Image relleno = UIFactory.Imagen("Relleno", pistaM.rectTransform, colorZona,
            new Vector2(0f, 0f), new Vector2(0f, 1f), Vector2.zero, Vector2.zero);
        rellenoMachaqueo = relleno.rectTransform;

        contadorMachaqueo = UIFactory.TextoEn("ContadorText", grupoMachaqueo.transform, "0 / 0", 26,
            TextAnchor.MiddleCenter, Color.white,
            new Vector2(0f, 0.5f), new Vector2(1f, 0.5f),
            new Vector2(40f, -22f), new Vector2(-40f, 22f), FontStyle.Bold);

        // ── Tiempo ────────────────────────────────────────────────────────────
        Image pistaTiempo = UIFactory.Imagen("PistaTiempo", panelRaiz.transform,
            new Color(0f, 0f, 0f, 0.5f),
            new Vector2(0f, 0f), new Vector2(1f, 0f),
            new Vector2(40f, 44f), new Vector2(-40f, 56f));

        tiempoRelleno = UIFactory.Imagen("RellenoTiempo", pistaTiempo.rectTransform, colorRelleno,
            new Vector2(0f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);

        tiempoText = UIFactory.TextoEn("TiempoText", panelRaiz.transform, "0.0s", 20,
            TextAnchor.MiddleCenter, new Color(0.85f, 0.85f, 0.85f),
            new Vector2(0f, 0f), new Vector2(1f, 0f),
            new Vector2(20f, 10f), new Vector2(-20f, 40f));

        // ── Resultado ─────────────────────────────────────────────────────────
        resultadoText = UIFactory.TextoEn("ResultadoText", panelRaiz.transform, "", 46,
            TextAnchor.MiddleCenter, colorAcierto,
            new Vector2(0f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero,
            FontStyle.Bold);

        resultadoText.gameObject.SetActive(false);
        panelRaiz.SetActive(false);
    }
}
