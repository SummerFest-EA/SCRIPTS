using System;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Los dos minijuegos:
///   BARRA     → un marcador rebota; hay que pulsar la tecla dentro de la zona verde.
///   MACHAQUEO → hay que pulsar la tecla X veces antes de que se acabe el tiempo.
///
/// CAMBIOS de esta versión:
///   · La interfaz ya no es OnGUI: la dibuja QTEUI (Canvas real).
///   · El tipo se sortea en CADA intento (antes se quedaba fijo). Cada PandilleroNPC
///     puede además forzar un tipo concreto.
///   · Las pulsaciones necesarias se reducen con la mejora 'ReducirPulsacionesQTE'.
/// </summary>
public class QTEManager : MonoBehaviour
{
    public static QTEManager Instance { get; private set; }

    public enum TipoQTE { Aleatorio, Barra, Machaqueo }

    [Header("Interfaz")]
    [Tooltip("Si lo dejas vacío se crea una QTEUI automáticamente.")]
    public QTEUI ui;

    [Header("Tecla")]
    public string bindingTecla = "<Keyboard>/space";

    [Header("Sorteo del tipo")]
    [Tooltip("Probabilidad de que salga el de la BARRA. El resto de las veces sale MACHAQUEO.")]
    [Range(0f, 1f)] public float probabilidadDeBarra = 0.5f;

    [Tooltip("Segundos que se muestra el resultado antes de continuar.")]
    public float duracionResultado = 0.7f;

    [Header("Minijuego BARRA")]
    public float velocidadBarraFacil = 0.9f;
    public float velocidadBarraDificil = 2.4f;
    [Range(0.02f, 0.5f)] public float anchoZonaFacil = 0.24f;
    [Range(0.02f, 0.5f)] public float anchoZonaDificil = 0.07f;
    public float tiempoLimiteBarra = 6f;

    [Header("Minijuego MACHAQUEO")]
    [Tooltip("Pulsaciones que pides con el arma más barata.")]
    [Min(1)] public int pulsacionesFacil = 12;

    [Tooltip("Pulsaciones que pides con el arma más cara.")]
    [Min(1)] public int pulsacionesDificil = 30;

    [Tooltip("Nunca se pedirán menos de esto, aunque las mejoras lo reduzcan mucho.")]
    [Min(1)] public int pulsacionesMinimas = 4;

    public float duracionMachaqueoFacil = 3.5f;
    public float duracionMachaqueoDificil = 2.5f;

    // ── Estado ────────────────────────────────────────────────────────────────
    private bool activo = false;
    private bool mostrandoResultado = false;
    private bool resultado = false;
    private TipoQTE tipoActual = TipoQTE.Barra;
    private Action<bool> callback;

    private float posicion, direccion = 1f, velocidad = 1f;
    private float centroZona = 0.5f, anchoZona = 0.2f;

    private int pulsaciones, pulsacionesRequeridas;

    private float tiempoRestante, duracionTotal = 1f, temporizadorResultado;

    private InputAction accionQTE;

    public bool EstaActivo() => activo;
    public TipoQTE TipoEnCurso => tipoActual;

    // ── Unity ─────────────────────────────────────────────────────────────────
    private void Awake()
    {
        Instance = this;

        if (ui == null) ui = FindObjectOfType<QTEUI>();
        if (ui == null)
        {
            GameObject go = new GameObject("QTE_UI");
            go.transform.SetParent(transform, false);
            ui = go.AddComponent<QTEUI>();
        }

        accionQTE = new InputAction(binding: bindingTecla);
        accionQTE.performed += OnPulsacion;
    }

    private void OnDestroy()
    {
        if (accionQTE != null)
        {
            accionQTE.performed -= OnPulsacion;
            accionQTE.Dispose();
        }

        if (Instance == this) Instance = null;
    }

    // ── API ───────────────────────────────────────────────────────────────────
    /// <param name="dificultad">0 = fácil, 1 = muy difícil (la calcula el precio del arma).</param>
    /// <param name="tipo">Aleatorio = se sortea en este mismo intento.</param>
    public void Iniciar(float dificultad, Action<bool> alTerminar, TipoQTE tipo = TipoQTE.Aleatorio)
    {
        if (activo)
        {
            Debug.LogWarning("QTEManager: ya hay un minijuego en curso.", this);
            alTerminar?.Invoke(false);
            return;
        }

        dificultad = Mathf.Clamp01(dificultad);
        callback = alTerminar;

        // Sorteo POR INTENTO (aquí estaba el fallo de que todos compartían el mismo)
        tipoActual = tipo == TipoQTE.Aleatorio
            ? (UnityEngine.Random.value < probabilidadDeBarra ? TipoQTE.Barra : TipoQTE.Machaqueo)
            : tipo;

        activo = true;
        mostrandoResultado = false;

        if (tipoActual == TipoQTE.Barra) PrepararBarra(dificultad);
        else PrepararMachaqueo(dificultad);

        accionQTE.Enable();
    }

    private void PrepararBarra(float dificultad)
    {
        anchoZona = Mathf.Lerp(anchoZonaFacil, anchoZonaDificil, dificultad);
        velocidad = Mathf.Lerp(velocidadBarraFacil, velocidadBarraDificil, dificultad);
        centroZona = UnityEngine.Random.Range(anchoZona * 0.5f + 0.04f, 1f - anchoZona * 0.5f - 0.04f);

        posicion = UnityEngine.Random.value < 0.5f ? 0f : 1f;
        direccion = posicion <= 0f ? 1f : -1f;

        tiempoRestante = tiempoLimiteBarra;
        duracionTotal = tiempoLimiteBarra;

        ui?.MostrarBarra();
        ui?.ActualizarBarra(posicion, centroZona, anchoZona, 1f, tiempoRestante);
    }

    private void PrepararMachaqueo(float dificultad)
    {
        int pedidas = Mathf.RoundToInt(Mathf.Lerp(pulsacionesFacil, pulsacionesDificil, dificultad));

        if (PlayerEstadisticas.Instance != null)
            pedidas -= PlayerEstadisticas.Instance.reduccionPulsaciones;

        pulsacionesRequeridas = Mathf.Max(pulsacionesMinimas, pedidas);
        pulsaciones = 0;

        tiempoRestante = Mathf.Lerp(duracionMachaqueoFacil, duracionMachaqueoDificil, dificultad);
        duracionTotal = tiempoRestante;

        ui?.MostrarMachaqueo(pulsacionesRequeridas);
    }

    public void Cancelar()
    {
        if (!activo) return;
        Terminar(false);
    }

    // ── Lógica ────────────────────────────────────────────────────────────────
    private void Update()
    {
        if (!activo) return;

        float dt = Time.unscaledDeltaTime;

        if (mostrandoResultado)
        {
            temporizadorResultado -= dt;
            if (temporizadorResultado <= 0f) Finalizar();
            return;
        }

        tiempoRestante -= dt;
        float normalizado = duracionTotal > 0f ? tiempoRestante / duracionTotal : 0f;

        if (tipoActual == TipoQTE.Barra)
        {
            posicion += direccion * velocidad * dt;

            if (posicion >= 1f) { posicion = 1f; direccion = -1f; }
            else if (posicion <= 0f) { posicion = 0f; direccion = 1f; }

            ui?.ActualizarBarra(posicion, centroZona, anchoZona, normalizado, tiempoRestante);

            if (tiempoRestante <= 0f) Terminar(false);
        }
        else
        {
            ui?.ActualizarMachaqueo(pulsaciones, pulsacionesRequeridas, normalizado, tiempoRestante);

            if (tiempoRestante <= 0f) Terminar(pulsaciones >= pulsacionesRequeridas);
        }
    }

    private void OnPulsacion(InputAction.CallbackContext ctx)
    {
        if (!activo || mostrandoResultado) return;

        if (tipoActual == TipoQTE.Barra)
        {
            bool acierto = Mathf.Abs(posicion - centroZona) <= anchoZona * 0.5f;
            Terminar(acierto);
        }
        else
        {
            pulsaciones++;
            if (pulsaciones >= pulsacionesRequeridas) Terminar(true);
        }
    }

    private void Terminar(bool exito)
    {
        resultado = exito;
        mostrandoResultado = true;
        temporizadorResultado = duracionResultado;

        accionQTE.Disable();
        ui?.MostrarResultado(exito);
    }

    private void Finalizar()
    {
        activo = false;
        mostrandoResultado = false;
        ui?.Ocultar();

        Action<bool> cb = callback;
        callback = null;
        cb?.Invoke(resultado);
    }
}
