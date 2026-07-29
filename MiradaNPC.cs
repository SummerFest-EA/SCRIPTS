using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Hace que el NPC se gire hacia el jugador mientras interactúas con él.
/// Es un componente aparte para que solo lo tengan los NPCs que tú elijas
/// (y puedas desactivarlo con la casilla 'girarAlInteractuar').
///
/// Lo activa y desactiva PlayerInteraction automáticamente.
/// </summary>
public class MiradaNPC : MonoBehaviour
{
    [Header("Activación")]
    [Tooltip("Desactívalo si este NPC no debe girarse hacia ti.")]
    public bool girarAlInteractuar = true;

    [Header("Ajustes")]
    [Min(0.1f)] public float velocidadGiro = 8f;

    [Tooltip("Al terminar la interacción vuelve a su orientación anterior.")]
    public bool volverAOrientacionOriginal = false;

    [Tooltip("Detiene al NavMeshAgent mientras te mira (evita que se vaya caminando).")]
    public bool detenerMovimiento = true;

    private Transform objetivo;
    private Quaternion rotacionOriginal;
    private bool mirando = false;
    private bool volviendo = false;

    private NavMeshAgent agent;
    private bool rotacionAgenteOriginal = true;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
    }

    /// <summary>Empieza a mirar al objetivo. No hace nada si la casilla está desactivada.</summary>
    public void MirarA(Transform nuevoObjetivo)
    {
        if (!girarAlInteractuar || nuevoObjetivo == null) return;
        if (mirando) { objetivo = nuevoObjetivo; return; }

        objetivo = nuevoObjetivo;
        rotacionOriginal = transform.rotation;
        mirando = true;
        volviendo = false;

        if (agent != null)
        {
            rotacionAgenteOriginal = agent.updateRotation;
            agent.updateRotation = false;

            if (detenerMovimiento && agent.isOnNavMesh)
                agent.isStopped = true;
        }
    }

    /// <summary>Termina la interacción.</summary>
    public void Liberar()
    {
        if (!mirando) return;

        mirando = false;
        objetivo = null;
        volviendo = volverAOrientacionOriginal;

        if (agent != null)
        {
            agent.updateRotation = rotacionAgenteOriginal;

            if (detenerMovimiento && agent.isOnNavMesh)
            {
                agent.isStopped = false;
                agent.ResetPath();
            }
        }
    }

    private void Update()
    {
        // unscaledDeltaTime para que también gire si algo pausó el juego
        float dt = Time.unscaledDeltaTime;

        if (mirando && objetivo != null)
        {
            Vector3 dir = objetivo.position - transform.position;
            dir.y = 0f;

            if (dir.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.Slerp(transform.rotation,
                    Quaternion.LookRotation(dir), dt * velocidadGiro);
        }
        else if (volviendo)
        {
            transform.rotation = Quaternion.Slerp(transform.rotation, rotacionOriginal,
                dt * velocidadGiro);

            if (Quaternion.Angle(transform.rotation, rotacionOriginal) < 1f)
            {
                transform.rotation = rotacionOriginal;
                volviendo = false;
            }
        }
    }
}
