using UnityEngine;

/// <summary>
/// Componente que se agrega al GameObject del NPC que tiene diálogo.
/// Referencia el DialogueData con las líneas y expone el punto de zoom (cara).
/// </summary>
public class DialogueTriggerNPC : MonoBehaviour
{
    [Header("Diálogo")]
    public DialogueData dialogueData;

    [Header("Punto de zoom (cara del NPC)")]
    [Tooltip("Arrastra aquí el Transform de la cabeza/cara del NPC. " +
             "Si queda vacío se usa el centro del NPC.")]
    public Transform faceTarget;

    /// <summary>Devuelve el punto en el mundo donde debe apuntar la cámara.</summary>
    public Vector3 GetFacePosition()
    {
        if (faceTarget != null)
            return faceTarget.position;

        // Fallback: centro del collider o posición + offset altura
        Collider col = GetComponent<Collider>();
        if (col != null)
            return col.bounds.center + Vector3.up * 0.2f;

        return transform.position + Vector3.up * 1.6f; // altura de cabeza por defecto
    }

    /// <summary>Dirección desde la cara hacia el jugador (para el zoom).</summary>
    public Vector3 GetFaceDirection(Vector3 playerPosition)
    {
        Vector3 facePos = GetFacePosition();
        Vector3 dir = (playerPosition - facePos).normalized;
        dir.y = 0f; // mantener el zoom horizontal para no ver el suelo
        return dir;
    }
}
