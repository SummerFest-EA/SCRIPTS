using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Policía que patrulla la ciudad. Si presencia una venta de armas cerca,
/// persigue al jugador; si lo alcanza, dispara la detención (SistemaArresto).
///
/// SETUP del prefab de policía:
///   - Animator con el Controller StarterAssetsThirdPerson (igual que PeatonNPC)
///   - NavMeshAgent
///   - Este script
///   - SIN ThirdPersonController / PlayerInput / StarterAssetsInputs / CharacterController
///   - (Opcional) AudioSource + clip de sirena, y un GameObject hijo tipo luz azul
///
/// El NPCSpawner le asigna los waypoints automáticamente.
/// </summary>
[RequireComponent(typeof(NavMeshAgent))]
public class PoliciaNPC : MonoBehaviour
{
    public enum Estado { Patrullando, Persiguiendo, Deteniendo, Regresando }

    /// <summary>Cuántos policías están persiguiendo al jugador ahora mismo (para el HUD).</summary>
    public static int PoliciasPersiguiendo { get; private set; }

    // Eventos de animación de StarterAssets (evita warnings en consola)
    private void OnFootstep(AnimationEvent e) { }
    private void OnLand(AnimationEvent e) { }

    [Header("Velocidades")]
    public float velocidadPatrulla = 1.6f;
    public float velocidadPersecucion = 4.5f;

    [Header("Visión")]
    [Tooltip("Distancia máxima a la que puede darse cuenta de una venta.")]
    public float radioVision = 16f;

    [Tooltip("Ángulo del cono de visión frontal. 360 = te ve incluso de espaldas.")]
    [Range(20f, 360f)] public float anguloVision = 140f;

    [Tooltip("Capas que bloquean la visión (paredes, edificios). Deja en Default si no sabes.")]
    public LayerMask capasQueBloqueanVision = 1; // Default

    [Header("Persecución")]
    [Tooltip("Distancia a la que consigue detenerte.")]
    public float distanciaDetencion = 2.2f;

    [Tooltip("Si te alejas más de esto durante 'tiempoParaEscapar' segundos, te pierde.")]
    public float distanciaParaEscapar = 24f;
    public float tiempoParaEscapar = 4f;

    [Tooltip("Segundos que te ignora después de una detención resuelta.")]
    public float tiempoInmunidadTrasDetencion = 10f;

    [Header("Waypoints")]
    public float waypointReachedDistance = 1f;
    public float tiempoEsperaEnWaypoint = 0f;

    [Header("Animator (StarterAssets)")]
    public bool usarAnimatorStarterAssets = true;

    [Header("Alerta visual / sonora")]
    public AudioSource audioSource;
    public AudioClip clipAlerta;
    [Tooltip("GameObject hijo que se enciende al perseguir (luz azul, icono, etc.)")]
    public GameObject avisoPersecucion;

    // ── Interno ───────────────────────────────────────────────────────────────
    private NavMeshAgent agent;
    private Animator animator;
    private Transform[] waypoints;
    private Transform objetivo;

    private Estado estado = Estado.Patrullando;
    private int indiceWaypoint = 0;
    private float temporizadorEspera = 0f;
    private float temporizadorLejos = 0f;
    private float ignorarHasta = 0f;
    private float siguienteRecalculo = 0f;
    private bool contabilizado = false;

    private static readonly int AnimSpeed = Animator.StringToHash("Speed");
    private static readonly int AnimMotionSpeed = Animator.StringToHash("MotionSpeed");

    // ── Unity ─────────────────────────────────────────────────────────────────
    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponent<Animator>();

        agent.speed = velocidadPatrulla;
        agent.updateRotation = true;

        if (audioSource == null) audioSource = GetComponent<AudioSource>();
        if (avisoPersecucion != null) avisoPersecucion.SetActive(false);
    }

    private void OnDisable() => DejarDeContar();
    private void OnDestroy() => DejarDeContar();

    private void Update()
    {
        switch (estado)
        {
            case Estado.Patrullando:
            case Estado.Regresando:
                Patrullar();
                break;

            case Estado.Persiguiendo:
                Perseguir();
                break;

            case Estado.Deteniendo:
                if (agent.isOnNavMesh) agent.isStopped = true;
                MirarA(objetivo);
                break;
        }

        ActualizarAnimator();
    }

    // ── API pública ───────────────────────────────────────────────────────────
    /// <summary>Llamado por el NPCSpawner.</summary>
    public void Initialize(Transform[] listaWaypoints)
    {
        waypoints = listaWaypoints;

        if (waypoints == null || waypoints.Length == 0) return;

        indiceWaypoint = Random.Range(0, waypoints.Length);
        IrAlWaypointActual();
    }

    /// <summary>
    /// Llamado por SistemaVentaArmas cuando el jugador intenta vender un arma cerca.
    /// </summary>
    public void PresenciarVenta(Transform jugador, bool comprobarLineaDeVision = true)
    {
        if (jugador == null) return;
        if (Time.time < ignorarHasta) return;
        if (estado == Estado.Persiguiendo || estado == Estado.Deteniendo) return;

        if (!PuedeVer(jugador, comprobarLineaDeVision)) return;

        Alertar(jugador);
    }

    /// <summary>Empieza la persecución sin comprobar nada (útil para pruebas o eventos).</summary>
    public void Alertar(Transform jugador)
    {
        objetivo = jugador;
        estado = Estado.Persiguiendo;
        temporizadorLejos = 0f;

        agent.speed = velocidadPersecucion;
        if (agent.isOnNavMesh) agent.isStopped = false;

        if (avisoPersecucion != null) avisoPersecucion.SetActive(true);

        if (clipAlerta != null)
        {
            if (audioSource != null) audioSource.PlayOneShot(clipAlerta);
            else AudioSource.PlayClipAtPoint(clipAlerta, transform.position);
        }

        Contar();

        Debug.Log($"[Policía] {name} vio la venta y empieza la persecución.", this);
    }

    /// <summary>Llamado por SistemaArresto cuando termina la detención (soborno o confiscación).</summary>
    public void FinalizarDetencion()
    {
        ignorarHasta = Time.time + tiempoInmunidadTrasDetencion;
        VolverAPatrullar();
    }

    /// <summary>El jugador consiguió escapar.</summary>
    public void PerderJugador()
    {
        Debug.Log($"[Policía] {name} perdió al jugador.", this);
        ignorarHasta = Time.time + 3f;
        VolverAPatrullar();
    }

    public bool EstaPersiguiendo() => estado == Estado.Persiguiendo;
    public bool EstaDeteniendo() => estado == Estado.Deteniendo;

    // ── Estados ───────────────────────────────────────────────────────────────
    private void VolverAPatrullar()
    {
        estado = Estado.Regresando;
        objetivo = null;
        agent.speed = velocidadPatrulla;

        if (agent.isOnNavMesh) agent.isStopped = false;
        if (avisoPersecucion != null) avisoPersecucion.SetActive(false);

        DejarDeContar();
        IrAlWaypointActual();
    }

    private void Patrullar()
    {
        if (waypoints == null || waypoints.Length == 0) return;

        if (temporizadorEspera > 0f)
        {
            temporizadorEspera -= Time.deltaTime;
            if (temporizadorEspera <= 0f) IrAlWaypointActual();
            return;
        }

        if (!agent.pathPending && agent.remainingDistance <= waypointReachedDistance)
        {
            if (tiempoEsperaEnWaypoint > 0f)
            {
                temporizadorEspera = tiempoEsperaEnWaypoint;
                return;
            }

            SiguienteWaypoint();
        }
    }

    private void Perseguir()
    {
        if (objetivo == null) { VolverAPatrullar(); return; }

        // Si otro policía ya te tiene detenido, este espera
        if (SistemaArresto.Instance != null && SistemaArresto.Instance.EstaActivo())
            return;

        float dist = Vector3.Distance(transform.position, objetivo.position);

        if (Time.time >= siguienteRecalculo && agent.isOnNavMesh)
        {
            siguienteRecalculo = Time.time + 0.2f;
            agent.SetDestination(objetivo.position);
        }

        if (dist <= distanciaDetencion)
        {
            Detener();
            return;
        }

        if (dist >= distanciaParaEscapar)
        {
            temporizadorLejos += Time.deltaTime;
            if (temporizadorLejos >= tiempoParaEscapar) PerderJugador();
        }
        else
        {
            temporizadorLejos = 0f;
        }
    }

    private void Detener()
    {
        estado = Estado.Deteniendo;
        if (agent.isOnNavMesh) agent.isStopped = true;
        DejarDeContar();

        if (SistemaArresto.Instance != null)
        {
            SistemaArresto.Instance.IniciarDetencion(this);
        }
        else
        {
            Debug.LogWarning("PoliciaNPC: no hay SistemaArresto en la escena.", this);
            FinalizarDetencion();
        }
    }

    // ── Visión ────────────────────────────────────────────────────────────────
    public bool PuedeVer(Transform objetivoPosible, bool comprobarLineaDeVision)
    {
        if (objetivoPosible == null) return false;

        Vector3 origen = transform.position + Vector3.up * 1.5f;
        Vector3 destino = objetivoPosible.position + Vector3.up * 1.2f;
        Vector3 dir = destino - origen;

        if (dir.magnitude > radioVision) return false;

        if (anguloVision < 360f)
        {
            Vector3 plano = new Vector3(dir.x, 0f, dir.z);
            if (Vector3.Angle(transform.forward, plano) > anguloVision * 0.5f)
                return false;
        }

        if (comprobarLineaDeVision)
        {
            if (Physics.Raycast(origen, dir.normalized, out RaycastHit hit, dir.magnitude,
                                capasQueBloqueanVision, QueryTriggerInteraction.Ignore))
            {
                // Si lo primero que golpea NO es el jugador, hay algo tapando
                if (!hit.transform.IsChildOf(objetivoPosible) && hit.transform != objetivoPosible)
                    return false;
            }
        }

        return true;
    }

    // ── Waypoints ─────────────────────────────────────────────────────────────
    private void IrAlWaypointActual()
    {
        if (waypoints == null || waypoints.Length == 0) return;
        if (waypoints[indiceWaypoint] == null) return;
        if (!agent.isOnNavMesh) return;

        agent.SetDestination(waypoints[indiceWaypoint].position);
        estado = (estado == Estado.Regresando) ? Estado.Patrullando : estado;
    }

    private void SiguienteWaypoint()
    {
        if (waypoints.Length > 1)
        {
            int siguiente = indiceWaypoint;
            while (siguiente == indiceWaypoint)
                siguiente = Random.Range(0, waypoints.Length);
            indiceWaypoint = siguiente;
        }

        IrAlWaypointActual();
    }

    // ── Utilidades ────────────────────────────────────────────────────────────
    private void MirarA(Transform t)
    {
        if (t == null) return;

        Vector3 dir = t.position - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.01f) return;

        transform.rotation = Quaternion.Slerp(
            transform.rotation, Quaternion.LookRotation(dir), Time.deltaTime * 6f);
    }

    private void ActualizarAnimator()
    {
        if (!usarAnimatorStarterAssets || animator == null) return;

        animator.SetFloat(AnimSpeed, agent.velocity.magnitude, 0.1f, Time.deltaTime);
        animator.SetFloat(AnimMotionSpeed, 1f);
    }

    private void Contar()
    {
        if (contabilizado) return;
        contabilizado = true;
        PoliciasPersiguiendo++;
    }

    private void DejarDeContar()
    {
        if (!contabilizado) return;
        contabilizado = false;
        PoliciasPersiguiendo = Mathf.Max(0, PoliciasPersiguiendo - 1);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.2f, 0.5f, 1f, 0.8f);
        Gizmos.DrawWireSphere(transform.position, radioVision);

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, distanciaDetencion);

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, distanciaParaEscapar);
    }
}
