using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Marca a un NPC como pandillero: el ÚNICO tipo de NPC al que se le pueden vender armas.
///
/// CAMBIOS de esta versión:
///   · 'tipoQTE': cada pandillero puede forzar un minijuego concreto, o dejarlo en
///     Aleatorio para que se sortee en cada intento.
///   · El límite de compras es POR NPC. El spawner le da a cada uno un número
///     aleatorio dentro del rango que configures (ej: entre 0 y 2).
///   · 'ComprasRestantes()' y el log te dejan comprobar que de verdad es individual.
/// </summary>
[DisallowMultipleComponent]
public class PandilleroNPC : MonoBehaviour
{
    [Header("Identificación")]
    public string nombrePandillero = "Pandillero";

    [Header("Negociación")]
    [Tooltip("Modificador propio sobre la probabilidad de venta.")]
    [Range(-0.5f, 0.5f)] public float modificadorProbabilidad = 0f;

    [Tooltip("Segundos que se niega a negociar tras un intento fallido.")]
    [Min(0f)] public float cooldownTrasFallo = 12f;

    [Tooltip("Cuántas armas comprará ESTE pandillero como máximo. 0 = ninguna, " +
             "-1 = sin límite. El NPCSpawner lo sortea dentro del rango del grupo.")]
    public int comprasMaximas = 2;

    [Header("Minijuego")]
    [Tooltip("Aleatorio = se sortea barra o machaqueo en cada intento.")]
    public QTEManager.TipoQTE tipoQTE = QTEManager.TipoQTE.Aleatorio;

    [Header("Audio (opcional)")]
    public AudioSource audioSource;
    public AudioClip clipAcepta;
    public AudioClip clipRechaza;

    private float disponibleEn = 0f;
    private int comprasRealizadas = 0;

    private NavMeshAgent agent;
    private PeatonNPC peaton;

    public CompradorArmasNPC Comprador { get; private set; }

    private void Awake()
    {
        Comprador = GetComponent<CompradorArmasNPC>();
        if (Comprador == null) Comprador = gameObject.AddComponent<CompradorArmasNPC>();
        Comprador.nombreComprador = nombrePandillero;

        if (audioSource == null) audioSource = GetComponent<AudioSource>();

        agent = GetComponent<NavMeshAgent>();
        peaton = GetComponent<PeatonNPC>();
    }

    // ── Consultas ─────────────────────────────────────────────────────────────
    public int ComprasRealizadas => comprasRealizadas;

    /// <summary>-1 = ilimitadas.</summary>
    public int ComprasRestantes()
    {
        if (comprasMaximas < 0) return -1;
        return Mathf.Max(0, comprasMaximas - comprasRealizadas);
    }

    public bool AlcanzoSuLimite() => comprasMaximas >= 0 && comprasRealizadas >= comprasMaximas;

    public bool PuedeNegociar()
    {
        if (AlcanzoSuLimite()) return false;
        return Time.unscaledTime >= disponibleEn;
    }

    public float SegundosDeEspera() => Mathf.Max(0f, disponibleEn - Time.unscaledTime);

    // ── Eventos ───────────────────────────────────────────────────────────────
    public void RegistrarFallo()
    {
        disponibleEn = Time.unscaledTime + cooldownTrasFallo;
        Reproducir(clipRechaza);
    }

    public void RegistrarCompra()
    {
        comprasRealizadas++;
        Reproducir(clipAcepta);

        Debug.Log($"[Pandillero] {name}: {comprasRealizadas}/{(comprasMaximas < 0 ? "∞" : comprasMaximas.ToString())} " +
                  "compras (el contador es individual de este NPC).", this);
    }

    /// <summary>Lo llama el NPCSpawner para darle su propio límite.</summary>
    public void ConfigurarLimite(int maximo)
    {
        comprasMaximas = maximo;
        comprasRealizadas = 0;
    }

    // ── Movimiento ────────────────────────────────────────────────────────────
    /// <summary>Congela al pandillero mientras negocias con él. Lo llama TiendaUI.</summary>
    public void PausarMovimiento(bool pausar)
    {
        if (peaton != null) peaton.enabled = !pausar;

        if (agent != null && agent.isOnNavMesh)
        {
            agent.isStopped = pausar;
            if (!pausar) agent.ResetPath();
        }
    }

    private void Reproducir(AudioClip clip)
    {
        if (clip == null) return;

        if (audioSource != null) audioSource.PlayOneShot(clip);
        else AudioSource.PlayClipAtPoint(clip, transform.position);
    }
}
