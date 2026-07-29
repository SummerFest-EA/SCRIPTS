using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Controla el movimiento y animación de un NPC peatón.
/// Usa el mismo Animator Controller del PlayerArmature (StarterAssetsThirdPerson),
/// por eso alimenta los parámetros Speed y MotionSpeed en lugar de llamar Play() por nombre.
///
/// SETUP del prefab NPC:
///   - Animator con Controller: StarterAssetsThirdPerson (el mismo del jugador)
///   - NavMeshAgent
///   - Este script
///   - SIN: ThirdPersonController, PlayerInput, StarterAssetsInputs, CharacterController
///
/// SETUP en escena:
///   - No necesita waypoints asignados manualmente.
///   - El NPCSpawner los asigna automáticamente al hacer spawn.
/// </summary>
[RequireComponent(typeof(NavMeshAgent))]
[RequireComponent(typeof(Animator))]
public class PeatonNPC : MonoBehaviour
{

    private void OnFootstep(AnimationEvent animationEvent) { }
    private void OnLand(AnimationEvent animationEvent) { }


    [Header("Movimiento")]
    public float speed = 1.5f;

    [Tooltip("Distancia mínima al waypoint para considerarlo alcanzado.")]
    public float waypointReachedDistance = 1f;

    [Tooltip("Segundos que el NPC espera en cada waypoint antes de moverse al siguiente.")]
    public float waitTimeAtWaypoint = 0f;

    [Header("Vendedor (opcional)")]
    [Tooltip("Si está activado, este NPC puede comprarle ítems al jugador. " +
             "El NPCSpawner controla cuántos NPCs son vendedores.")]
    public bool esVendedor = false;

    // Referencias internas
    private NavMeshAgent agent;
    private Animator     animator;
    private Transform[]  waypoints;

    // Estado
    private int   currentWaypointIndex = 0;
    private float waitTimer            = 0f;
    private bool  isWaiting            = false;

    // Parámetros del Animator Controller de StarterAssets
    // (son los mismos que usa ThirdPersonController internamente)
    private static readonly int AnimSpeed       = Animator.StringToHash("Speed");
    private static readonly int AnimMotionSpeed = Animator.StringToHash("MotionSpeed");

    // ── Unity ──────────────────────────────────────────────────────────────────
    private void Awake()
    {
        agent    = GetComponent<NavMeshAgent>();
        animator = GetComponent<Animator>();

        agent.speed = speed;
        // Evitar que el NavMeshAgent rote el objeto directamente
        // (el Animator lo maneja con Root Motion apagado)
        agent.updateRotation = true;
        agent.updateUpAxis   = true;
    }

    private void Update()
    {
        if (waypoints == null || waypoints.Length == 0) return;

        HandleWaypointMovement();
        UpdateAnimator();
    }

    // ── API pública llamada por NPCSpawner ─────────────────────────────────────
    /// <summary>Asigna los waypoints al NPC e inicia su recorrido.</summary>
    public void Initialize(Transform[] waypointList)
    {
        waypoints = waypointList;

        if (waypoints.Length == 0) return;

        // Empezar en un waypoint aleatorio para que no todos salgan juntos
        currentWaypointIndex = Random.Range(0, waypoints.Length);
        GoToCurrentWaypoint();
    }

    // ── Movimiento ─────────────────────────────────────────────────────────────
    private void HandleWaypointMovement()
    {
        if (isWaiting)
        {
            waitTimer -= Time.deltaTime;
            if (waitTimer <= 0f)
            {
                isWaiting = false;
                GoToCurrentWaypoint();
            }
            return;
        }

        // Comprobar si llegó al waypoint actual
        if (!agent.pathPending && agent.remainingDistance <= waypointReachedDistance)
        {
            if (waitTimeAtWaypoint > 0f)
            {
                isWaiting = true;
                waitTimer = waitTimeAtWaypoint;
            }
            else
            {
                NextWaypoint();
            }
        }
    }

    private void GoToCurrentWaypoint()
    {
        if (waypoints == null || waypoints.Length == 0) return;
        agent.SetDestination(waypoints[currentWaypointIndex].position);
    }

    private void NextWaypoint()
    {
        // Elegir un waypoint aleatorio distinto al actual
        if (waypoints.Length > 1)
        {
            int next = currentWaypointIndex;
            while (next == currentWaypointIndex)
                next = Random.Range(0, waypoints.Length);
            currentWaypointIndex = next;
        }
        GoToCurrentWaypoint();
    }

    // ── Animación ──────────────────────────────────────────────────────────────
private void UpdateAnimator()
{
    float currentSpeed = agent.velocity.magnitude;
    animator.SetFloat(AnimSpeed, currentSpeed, 0.1f, Time.deltaTime);
    animator.SetFloat(AnimMotionSpeed, 1f);
}
}
