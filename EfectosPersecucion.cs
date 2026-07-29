using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Se activa solo cuando algún policía te está persiguiendo (o te tiene detenido):
///   · Te saca de la pantalla de ventas
///   · Aleja/eleva la cámara (con una cámara alternativa o subiendo el FOV)
///   · Cambia la música
///   · Baja la iluminación de la escena
///   · Te pone un foco encima, tipo reflector, y resalta a los policías
///   · Muestra un aviso en pantalla
///
/// Ponlo en "SistemasJuego". Todo lo que no tengas asignado simplemente se salta.
/// </summary>
public class EfectosPersecucion : MonoBehaviour
{
    public static EfectosPersecucion Instance { get; private set; }

    [Header("Interruptor general")]
    public bool efectosActivos = true;

    [Header("Referencias")]
    public TiendaUI tiendaUI;
    [Tooltip("Si lo dejas vacío se busca por el tag 'Player'.")]
    public Transform jugador;

    // ── Cámara ────────────────────────────────────────────────────────────────
    [Header("Cámara")]
    [Tooltip("Lo más limpio: duplica tu Virtual Camera, súbela y aléjala, y arrástrala aquí. " +
             "Se activa durante la persecución y se desactiva al terminar.")]
    public GameObject camaraPersecucion;

    [Tooltip("Alternativa sin segunda cámara: cuánto sube el FOV (positivo = se ve más lejos).")]
    public float cambioFOV = 8f;
    public bool usarCambioFOV = true;

    // ── Música ────────────────────────────────────────────────────────────────
    [Header("Música")]
    public AudioSource musicaFondo;
    [Tooltip("AudioSource aparte con la música de persecución (loop, playOnAwake off).")]
    public AudioSource musicaPersecucion;
    [Min(0.05f)] public float duracionCrossfade = 1.2f;
    [Range(0f, 1f)] public float volumenPersecucion = 0.85f;

    // ── Iluminación ───────────────────────────────────────────────────────────
    [Header("Iluminación")]
    public bool bajarIluminacion = true;
    [Tooltip("Tu luz direccional principal. Si la dejas vacía se busca la primera direccional.")]
    public Light luzPrincipal;
    [Range(0f, 1f)] public float multiplicadorLuzPrincipal = 0.3f;
    [Range(0f, 1f)] public float multiplicadorLuzAmbiental = 0.35f;
    [Min(0.1f)] public float velocidadCambioLuz = 2f;

    // ── Foco sobre el jugador ─────────────────────────────────────────────────
    [Header("Foco sobre el jugador")]
    public bool usarFocoJugador = true;
    [Tooltip("Opcional: tu propio prefab de foco/reflector. Si está vacío se crea un Spot Light.")]
    public GameObject focoJugadorPrefab;
    public Color colorFoco = new Color(0.85f, 0.9f, 1f);
    public float alturaFoco = 10f;
    [Range(5f, 120f)] public float anguloFoco = 40f;
    public float intensidadFoco = 6f;
    [Tooltip("Cuánto se balancea el foco (0 = fijo sobre ti).")]
    public float vaivenFoco = 0.8f;
    public float velocidadVaiven = 1.5f;

    // ── Policías resaltados ───────────────────────────────────────────────────
    [Header("Resaltar policías")]
    public bool resaltarPolicias = true;
    [Tooltip("Opcional: tu prefab de marcador (luz de sirena, flecha, icono...). " +
             "Si está vacío se crea una luz puntual.")]
    public GameObject marcadorPoliciaPrefab;
    public Color colorResaltado = new Color(0.3f, 0.5f, 1f);
    public float alturaMarcadorPolicia = 2.6f;
    public float intensidadLuzPolicia = 4f;

    // ── Aviso ─────────────────────────────────────────────────────────────────
    [Header("Aviso en pantalla")]
    public bool mostrarAviso = true;
    public string textoAviso = "¡TE HAN VISTO!";
    public Color colorAviso = new Color(1f, 0.35f, 0.3f);
    public int sortingOrderAviso = 880;

    // ── Interno ───────────────────────────────────────────────────────────────
    private bool activo = false;
    private float intensidadLuzOriginal = 1f;
    private float ambientalOriginal = 1f;
    private float volumenMusicaOriginal = 1f;
    private float mezcla = 0f;                  // 0 = normal, 1 = persecución
    private GameObject focoInstancia;
    private Transform focoTransform;
    private readonly Dictionary<PoliciaNPC, GameObject> marcadores =
        new Dictionary<PoliciaNPC, GameObject>();
    private float siguienteRefresco = 0f;
    private Canvas canvasAviso;
    private Text avisoText;
    private float faseVaiven = 0f;

    public bool EstaActivo() => activo;

    // ── Unity ─────────────────────────────────────────────────────────────────
    private void Awake()
    {
        Instance = this;

        if (tiendaUI == null) tiendaUI = FindObjectOfType<TiendaUI>();

        if (jugador == null)
        {
            GameObject obj = GameObject.FindGameObjectWithTag("Player");
            if (obj != null) jugador = obj.transform;
        }

        if (luzPrincipal == null)
        {
            foreach (Light l in FindObjectsOfType<Light>())
                if (l.type == LightType.Directional) { luzPrincipal = l; break; }
        }

        if (luzPrincipal != null) intensidadLuzOriginal = luzPrincipal.intensity;
        ambientalOriginal = RenderSettings.ambientIntensity;

        if (musicaFondo != null) volumenMusicaOriginal = musicaFondo.volume;

        if (camaraPersecucion != null) camaraPersecucion.SetActive(false);

        if (mostrarAviso) CrearAviso();
    }

    private void OnDestroy()
    {
        Restaurar();
        if (Instance == this) Instance = null;
    }

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;

        bool deberiaEstar = efectosActivos && HayPersecucion();

        if (deberiaEstar && !activo) Activar();
        else if (!deberiaEstar && activo) Desactivar();

        // Mezcla suave entre estado normal y estado persecución
        float objetivo = activo ? 1f : 0f;
        mezcla = Mathf.MoveTowards(mezcla, objetivo, dt * velocidadCambioLuz);

        AplicarIluminacion();
        AplicarMusica(dt);

        if (activo)
        {
            ActualizarFoco(dt);

            if (Time.unscaledTime >= siguienteRefresco)
            {
                siguienteRefresco = Time.unscaledTime + 0.5f;
                RefrescarMarcadores();
            }

            if (avisoText != null)
            {
                float pulso = 0.6f + 0.4f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 3f));
                Color c = colorAviso;
                c.a = pulso;
                avisoText.color = c;
            }
        }

        if (mezcla <= 0f && !activo && focoInstancia != null)
            LimpiarFocoYMarcadores();
    }

    private bool HayPersecucion()
    {
        if (PoliciaNPC.PoliciasPersiguiendo > 0) return true;
        if (SistemaArresto.Instance != null && SistemaArresto.Instance.EstaActivo()) return true;
        return false;
    }

    // ── Activar / desactivar ──────────────────────────────────────────────────
    public void Activar()
    {
        if (activo) return;
        activo = true;

        // Te saca de la pantalla de ventas
        if (tiendaUI != null && tiendaUI.EstaAbierta()) tiendaUI.CerrarTienda(false);

        // Cámara
        if (camaraPersecucion != null) camaraPersecucion.SetActive(true);
        else if (usarCambioFOV && ControladorCamaraFOV.Instance != null)
            ControladorCamaraFOV.Instance.SetOffset("persecucion", cambioFOV);

        // Música
        if (musicaPersecucion != null && !musicaPersecucion.isPlaying)
        {
            musicaPersecucion.loop = true;
            musicaPersecucion.volume = 0f;
            musicaPersecucion.Play();
        }

        // Foco
        if (usarFocoJugador && focoInstancia == null) CrearFoco();

        if (canvasAviso != null) canvasAviso.gameObject.SetActive(true);

        Debug.Log("[Persecución] Efectos activados.", this);
    }

    public void Desactivar()
    {
        if (!activo) return;
        activo = false;

        if (camaraPersecucion != null) camaraPersecucion.SetActive(false);

        if (ControladorCamaraFOV.Instance != null)
            ControladorCamaraFOV.Instance.QuitarOffset("persecucion");

        if (canvasAviso != null) canvasAviso.gameObject.SetActive(false);

        Debug.Log("[Persecución] Efectos desactivados.", this);
    }

    /// <summary>Devuelve todo a su estado original de golpe (al cambiar de escena, etc).</summary>
    public void Restaurar()
    {
        if (luzPrincipal != null) luzPrincipal.intensity = intensidadLuzOriginal;
        RenderSettings.ambientIntensity = ambientalOriginal;

        if (musicaFondo != null) musicaFondo.volume = volumenMusicaOriginal;
        if (musicaPersecucion != null) musicaPersecucion.Stop();

        if (ControladorCamaraFOV.Instance != null)
            ControladorCamaraFOV.Instance.QuitarOffset("persecucion");

        LimpiarFocoYMarcadores();
    }

    // ── Efectos ───────────────────────────────────────────────────────────────
    private void AplicarIluminacion()
    {
        if (!bajarIluminacion) return;

        if (luzPrincipal != null)
            luzPrincipal.intensity = Mathf.Lerp(intensidadLuzOriginal,
                intensidadLuzOriginal * multiplicadorLuzPrincipal, mezcla);

        RenderSettings.ambientIntensity = Mathf.Lerp(ambientalOriginal,
            ambientalOriginal * multiplicadorLuzAmbiental, mezcla);
    }

    private void AplicarMusica(float dt)
    {
        float paso = dt / Mathf.Max(0.05f, duracionCrossfade);

        if (musicaFondo != null)
        {
            float destino = volumenMusicaOriginal * (1f - mezcla);
            musicaFondo.volume = Mathf.MoveTowards(musicaFondo.volume, destino, paso);
        }

        if (musicaPersecucion != null)
        {
            float destino = volumenPersecucion * mezcla;
            musicaPersecucion.volume = Mathf.MoveTowards(musicaPersecucion.volume, destino, paso);

            if (destino <= 0.001f && musicaPersecucion.volume <= 0.001f && musicaPersecucion.isPlaying)
                musicaPersecucion.Stop();
        }
    }

    private void CrearFoco()
    {
        if (focoJugadorPrefab != null)
        {
            focoInstancia = Instantiate(focoJugadorPrefab);
        }
        else
        {
            focoInstancia = new GameObject("FocoPersecucion");

            Light luz = focoInstancia.AddComponent<Light>();
            luz.type = LightType.Spot;
            luz.color = colorFoco;
            luz.intensity = intensidadFoco;
            luz.spotAngle = anguloFoco;
            luz.range = alturaFoco * 2.5f;
            luz.shadows = LightShadows.Soft;
        }

        focoTransform = focoInstancia.transform;
    }

    private void ActualizarFoco(float dt)
    {
        if (focoTransform == null || jugador == null) return;

        faseVaiven += dt * velocidadVaiven;

        Vector3 vaiven = new Vector3(
            Mathf.Sin(faseVaiven) * vaivenFoco,
            0f,
            Mathf.Cos(faseVaiven * 0.7f) * vaivenFoco);

        focoTransform.position = jugador.position + Vector3.up * alturaFoco + vaiven;
        focoTransform.LookAt(jugador.position + Vector3.up * 1f);
    }

    private void RefrescarMarcadores()
    {
        if (!resaltarPolicias) return;

        PoliciaNPC[] todos = FindObjectsOfType<PoliciaNPC>();

        // Añadir marcadores a los que persiguen
        foreach (PoliciaNPC p in todos)
        {
            if (p == null) continue;

            bool debeMarcarse = p.EstaPersiguiendo() || p.EstaDeteniendo();

            if (debeMarcarse && !marcadores.ContainsKey(p))
                marcadores[p] = CrearMarcador(p);
        }

        // Quitar los que ya no persiguen
        List<PoliciaNPC> aQuitar = new List<PoliciaNPC>();

        foreach (var par in marcadores)
        {
            if (par.Key == null || (!par.Key.EstaPersiguiendo() && !par.Key.EstaDeteniendo()))
                aQuitar.Add(par.Key);
        }

        foreach (PoliciaNPC p in aQuitar)
        {
            if (marcadores.TryGetValue(p, out GameObject go) && go != null) Destroy(go);
            marcadores.Remove(p);
        }
    }

    private GameObject CrearMarcador(PoliciaNPC policia)
    {
        if (marcadorPoliciaPrefab != null)
        {
            GameObject inst = Instantiate(marcadorPoliciaPrefab, policia.transform);
            inst.transform.localPosition = Vector3.up * alturaMarcadorPolicia;
            return inst;
        }

        GameObject go = new GameObject("MarcaPolicia");
        go.transform.SetParent(policia.transform, false);
        go.transform.localPosition = Vector3.up * alturaMarcadorPolicia;

        Light luz = go.AddComponent<Light>();
        luz.type = LightType.Point;
        luz.color = colorResaltado;
        luz.intensity = intensidadLuzPolicia;
        luz.range = 8f;
        luz.shadows = LightShadows.None;

        return go;
    }

    private void LimpiarFocoYMarcadores()
    {
        if (focoInstancia != null) { Destroy(focoInstancia); focoInstancia = null; focoTransform = null; }

        foreach (var par in marcadores)
            if (par.Value != null) Destroy(par.Value);

        marcadores.Clear();
    }

    // ── Aviso ─────────────────────────────────────────────────────────────────
    private void CrearAviso()
    {
        canvasAviso = UIFactory.CrearCanvas("AvisoPersecucion_Canvas", sortingOrderAviso, false);
        canvasAviso.transform.SetParent(transform, false);

        avisoText = UIFactory.TextoEn("AvisoText", canvasAviso.transform, textoAviso, 44,
            TextAnchor.MiddleCenter, colorAviso,
            new Vector2(0f, 1f), new Vector2(1f, 1f),
            new Vector2(0f, -140f), new Vector2(0f, -50f), FontStyle.Bold);

        canvasAviso.gameObject.SetActive(false);
    }
}
