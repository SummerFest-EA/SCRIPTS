using UnityEngine;

/// <summary>
/// ScriptableObject que contiene las líneas de diálogo de un NPC.
/// Crear desde: Assets > Create > Dialogue > DialogueData
/// </summary>
[CreateAssetMenu(fileName = "NewDialogue", menuName = "Dialogue/DialogueData")]
public class DialogueData : ScriptableObject
{
    [Header("Identificación")]
    public string npcName = "NPC";

    [Header("Zoom de cámara")]
    [Tooltip("Transform del punto donde la cámara debe hacer zoom (ej: cabeza del NPC). Si es null, no hay zoom.")]
    public string zoomTargetName = ""; // nombre del GameObject hijo que es la cara

    [Tooltip("Distancia de zoom hacia la cara del NPC")]
    public float zoomDistance = 1.2f;

    [Tooltip("Velocidad de transición de la cámara al hacer zoom")]
    public float zoomSpeed = 3f;

    [Header("Texto")]
    [TextArea(2, 5)]
    public string[] lines;

    [Header("Velocidad de tipeo")]
    [Tooltip("Segundos entre cada letra")]
    public float typingSpeed = 0.04f;
}
