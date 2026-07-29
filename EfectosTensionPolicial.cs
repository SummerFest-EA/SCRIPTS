using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Tensión por proximidad: cuanto más cerca está el policía más fuerte se nota.
///   · Latido de corazón (volumen y ritmo suben al acercarse)
///   · Zoom muy leve de cámara (configurable y desactivable)
///   · La música de fondo baja de volumen
///   · Los bordes de la pantalla se oscurecen (viñeta)
///
/// Ponlo en "SistemasJuego". La viñeta se crea sola con un Canvas propio.
/// </summary>
public class EfectosTensionPolicial : MonoBehaviour
{
    public static EfectosTensionPolicial Instance { get; private set; }

    [Header("Interruptor general")]
    public bool efectosActivos = true;

    [Header("Distancias")]
    [Tooltip("A partir de esta distancia empieza a notarse algo.")]
    public float distanciaMaxima = 28f;

    [Tooltip("A esta distancia el efecto está al 100%.")]
    public float distanciaMinima = 7f;

    [Tooltip("Solo aplica la tensión si llevas al menos un arma encima.")]
    public bool soloSiLlevasArmas = false;

    [Tooltip("Velocidad a la que sube/baja la intensidad (más alto = más brusco).")]
    [Min(0.1f)] public float velocidadTransicion = 2.5f;

    // ── Latido ────────────────────────────────────────────────────────────────
    [Header("Latido de corazón")]
    public bool usarLatido = true;
    public AudioClip clipLatido;
    [Tooltip("Si lo dejas vacío se crea un AudioSource en este GameObject.")]
    public AudioSource fuenteLatido;
    [Range(0f, 1f)] public float volumenLatidoMaximo = 0.85f;
    [Tooltip("Ritmo del latido cuando el policía está lejos / cerca.")]
    public float pitchLejos = 0.85f;
    public float pitchCerca = 1.5f;

    // ── Música ────────────────────────────────────────────────────────────────
    [Header("Música de fondo")]
    public bool bajarMusica = true;
    [Tooltip("Arrastra el AudioSource de tu música de fondo.")]
    public AudioSource musicaFondo;
    [Range(0f, 1f)] public float volumenMusicaMinimo = 0.15f;

    // ── Zoom ──────────────────────────────────────────────────────────────────
    [Header("Zoom de cámara")]
    public bool usarZoom = true;
    [Tooltip("Cuánto se reduce el FOV al 100% de tensión. Negativo = acercar. " +
             "-3 es muy sutil, -8 ya se nota bastante.")]
    public float cambioFOV = -3.5f;

    // ── Viñeta ────────────────────────────────────────────────────────────────
    [Header("Viñeta (bordes oscuros)")]
    public bool usarVineta = true;
    public Color colorVineta = new Color(0f, 0f, 0f, 1f);
    [Range(0f, 1f)] public float opacidadMaxima = 0.8f;
    [Tooltip("Qué tan grande es el 'agujero' central limpio. Más bajo = más oscuro.")]
    [Range(0.05f, 0.9f)] public float radioCentro = 0.32f;
    [Tooltip("La viñeta late al ritmo del corazón.")]
    public bool vinetaLatente = true;
    [Range(0f, 0.5f)] public float amplitudLatidoVineta = 0.12f;
    public int sortingOrderVineta = 700;

    // ── Interno ───────────────────────────────────────────────────────────────
    private Transform jugador;
    private Inventario inventario;
    private PoliciaNPC[] policias = new PoliciaNPC[0];
    private float siguienteBusqueda = 0f;

    private float intensidad = 0f;       // 0..1 suavizada
    private float volumenMusicaBase = 1f;
    private Image imagenVineta;
    private Canvas canvasVineta;
    private float fasePulso = 0f;

    /// <summary>Intensidad actual 0..1, por si quieres engancharle más efectos.</summary>
    public float Intensidad => intensidad;

    private void Awake()
    {
        Instance = this;

        GameObject obj = GameObject.FindGameObjectWithTag("Player");
        if (obj != null) { jugador = obj.transform; inventario = obj.GetComponent<Inventario>(); }
        if (inventario == null) inventario = FindObjectOfType<Inventario>();
        if (jugador == null && inventario != null) jugador = inventario.transform;

        if (usarLatido && fuenteLatido == null)
        {
            fuenteLatido = gameObject.AddComponent<AudioSource>();
            fuenteLatido.loop = true;
            fuenteLatido.playOnAwake = false;
            fuenteLatido.spatialBlend = 0f;   // 2D
            fuenteLatido.volume = 0f;
            fuenteLatido.clip = clipLatido;
        }

        if (musicaFondo != null) volumenMusicaBase = musicaFondo.volume;

        if (usarVineta) CrearVineta();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (ControladorCamaraFOV.Instance != null)
            ControladorCamaraFOV.Instance.QuitarOffset("tension");
    }

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;

        float objetivo = efectosActivos ? CalcularObjetivo() : 0f;

        intensidad = Mathf.Lerp(intensidad, objetivo,
            1f - Mathf.Exp(-velocidadTransicion * dt));

        if (intensidad < 0.001f) intensidad = 0f;

        AplicarLatido(dt);
        AplicarMusica();
        AplicarZoom();
        AplicarVineta();
    }

    // ── Cálculo ───────────────────────────────────────────────────────────────
    private float CalcularObjetivo()
    {
        if (jugador == null) return 0f;

        if (soloSiLlevasArmas && inventario != null && inventario.ContarArmas() <= 0)
            return 0f;

        // Si ya te están persiguiendo, tensión al máximo sin importar la distancia
        if (PoliciaNPC.PoliciasPersiguiendo > 0) return 1f;

        if (Time.unscaledTime >= siguienteBusqueda)
        {
            siguienteBusqueda = Time.unscaledTime + 0.5f;
            policias = FindObjectsOfType<PoliciaNPC>();
        }

        float mejor = 0f;

        foreach (PoliciaNPC p in policias)
        {
            if (p == null || !p.enabled) continue;

            float dist = Vector3.Distance(p.transform.position, jugador.position);
            float t = Mathf.InverseLerp(distanciaMaxima, distanciaMinima, dist);

            if (t > mejor) mejor = t;
        }

        return Mathf.Clamp01(mejor);
    }

    // ── Aplicación ────────────────────────────────────────────────────────────
    private void AplicarLatido(float dt)
    {
        if (!usarLatido || fuenteLatido == null) return;

        if (fuenteLatido.clip == null) fuenteLatido.clip = clipLatido;
        if (fuenteLatido.clip == null) return;

        fuenteLatido.volume = intensidad * volumenLatidoMaximo;
        fuenteLatido.pitch = Mathf.Lerp(pitchLejos, pitchCerca, intensidad);

        if (intensidad > 0.02f && !fuenteLatido.isPlaying) fuenteLatido.Play();
        else if (intensidad <= 0.02f && fuenteLatido.isPlaying) fuenteLatido.Stop();

        // Fase para el pulso visual, al mismo ritmo aproximado que el audio
        fasePulso += dt * Mathf.Lerp(1.1f, 2.2f, intensidad);
        if (fasePulso > 100f) fasePulso -= 100f;
    }

    private void AplicarMusica()
    {
        if (!bajarMusica || musicaFondo == null) return;

        // Si la persecución tomó el control de la música, no la toques
        if (EfectosPersecucion.Instance != null && EfectosPersecucion.Instance.EstaActivo())
            return;

        musicaFondo.volume = volumenMusicaBase * Mathf.Lerp(1f, volumenMusicaMinimo, intensidad);
    }

    private void AplicarZoom()
    {
        if (ControladorCamaraFOV.Instance == null) return;

        if (!usarZoom)
        {
            ControladorCamaraFOV.Instance.QuitarOffset("tension");
            return;
        }

        ControladorCamaraFOV.Instance.SetOffset("tension", cambioFOV * intensidad);
    }

    private void AplicarVineta()
    {
        if (imagenVineta == null) return;

        if (!usarVineta)
        {
            if (imagenVineta.enabled) imagenVineta.enabled = false;
            return;
        }

        if (!imagenVineta.enabled) imagenVineta.enabled = true;

        float alpha = intensidad * opacidadMaxima;

        if (vinetaLatente && intensidad > 0.02f)
            alpha += Mathf.Sin(fasePulso * Mathf.PI * 2f) * amplitudLatidoVineta * intensidad;

        Color c = colorVineta;
        c.a = Mathf.Clamp01(alpha);
        imagenVineta.color = c;
    }

    /// <summary>Baja el volumen base de la música (lo usa la persecución al recuperarlo).</summary>
    public float VolumenMusicaBase => volumenMusicaBase;

    public void RestaurarVolumenMusica()
    {
        if (musicaFondo != null) musicaFondo.volume = volumenMusicaBase;
    }

    // ── Construcción de la viñeta ─────────────────────────────────────────────
    private void CrearVineta()
    {
        canvasVineta = UIFactory.CrearCanvas("Vineta_Canvas", sortingOrderVineta, false);
        canvasVineta.transform.SetParent(transform, false);

        imagenVineta = UIFactory.ImagenEstirada("Vineta", canvasVineta.transform,
            new Color(colorVineta.r, colorVineta.g, colorVineta.b, 0f));

        imagenVineta.sprite = UIFactory.SpriteVineta(256, radioCentro, 1.4f);
        imagenVineta.type = Image.Type.Simple;
        imagenVineta.raycastTarget = false;
        imagenVineta.preserveAspect = false;
    }

    [ContextMenu("Reconstruir viñeta")]
    public void ReconstruirVineta()
    {
        if (canvasVineta != null) Destroy(canvasVineta.gameObject);
        CrearVineta();
    }
}
