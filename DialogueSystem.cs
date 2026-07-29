using System.Collections;
using UnityEngine;
using StarterAssets;
using Unity.Cinemachine;

/// <summary>
/// Controlador central del sistema de diálogo (conversaciones largas).
/// NO maneja input propio — PlayerInteraction llama a PressF() directamente.
///
/// CAMBIOS de esta versión:
///   · El tipeo letra a letra y el sonido ya NO están aquí: los hace DialogueUI,
///     así este sistema y MensajeNPCUI escriben exactamente igual.
///   · El avance rápido (mantener Shift) funciona también aquí, porque vive en DialogueUI.
///   · Si había una frase corta de un NPC en pantalla, se cierra antes de empezar.
/// </summary>
public class DialogueSystem : MonoBehaviour
{
    public static DialogueSystem Instance { get; private set; }

    [Header("UI")]
    public DialogueUI dialogueUI;

    [Header("Jugador — arrastra PlayerArmature")]
    public GameObject player;

    [Header("Cámara — se detecta automáticamente")]
    public Camera mainCamera;

    [Header("Audio (opcional — se copian a DialogueUI si allí están vacíos)")]
    public AudioSource typingAudioSource;
    public AudioClip typingClip;

    // Componentes del Starter Assets
    private ThirdPersonController thirdPersonController;
    private StarterAssetsInputs starterAssetsInputs;
    private CinemachineVirtualCamera cinemachineVCam;

    // Estado
    private bool isDialogueActive = false;
    private string[] currentLines;
    private int currentLineIndex = 0;
    private float typingSpeed = 0.04f;

    // Zoom
    private float originalFOV;
    private float zoomSpeed = 3f;
    private Coroutine zoomCoroutine;

    // ── Unity ─────────────────────────────────────────────────────────────────
    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        if (mainCamera == null) mainCamera = Camera.main;
        if (dialogueUI == null) dialogueUI = FindObjectOfType<DialogueUI>();
        if (player == null) player = GameObject.FindGameObjectWithTag("Player");

        if (player != null)
        {
            thirdPersonController = player.GetComponent<ThirdPersonController>();
            starterAssetsInputs = player.GetComponent<StarterAssetsInputs>();
        }

        cinemachineVCam = FindObjectOfType<CinemachineVirtualCamera>();

        // Si el sonido de tipeo estaba configurado aquí, se lo pasamos a DialogueUI
        // para no tener que volver a asignarlo en el Inspector.
        if (dialogueUI != null)
        {
            if (dialogueUI.fuenteTipeo == null && typingAudioSource != null)
                dialogueUI.fuenteTipeo = typingAudioSource;

            if (dialogueUI.clipTipeo == null && typingClip != null)
                dialogueUI.clipTipeo = typingClip;
        }
    }

    // ── API pública ───────────────────────────────────────────────────────────
    public bool IsActive() => isDialogueActive;

    public void StartDialogue(DialogueTriggerNPC npc)
    {
        if (isDialogueActive || npc == null || npc.dialogueData == null) return;

        DialogueData data = npc.dialogueData;
        if (data.lines == null || data.lines.Length == 0) return;

        // Si había una frase corta de un NPC en pantalla, la quitamos (comparten panel)
        if (MensajeNPCUI.Instance != null && MensajeNPCUI.Instance.EstaActivo())
            MensajeNPCUI.Instance.Cerrar(false);

        currentLines = data.lines;
        currentLineIndex = 0;
        typingSpeed = data.typingSpeed;
        isDialogueActive = true;
        zoomSpeed = data.zoomSpeed;

        LockPlayer(true);
        dialogueUI?.ShowDialogue(data.npcName);
        DoZoomIn();
        StartCoroutine(TypeLine(currentLines[0]));
    }

    /// <summary>Llamado por PlayerInteraction cada vez que el jugador pulsa F.</summary>
    public void PressF()
    {
        if (!isDialogueActive) return;

        if (dialogueUI != null && dialogueUI.EstaEscribiendo)
            dialogueUI.SaltarLinea();   // muestra la línea completa de golpe
        else
            AdvanceDialogue();          // siguiente línea o cierra
    }

    // ── Tipeo (ahora lo hace DialogueUI) ──────────────────────────────────────
    private IEnumerator TypeLine(string line)
    {
        if (dialogueUI == null) yield break;

        yield return dialogueUI.EscribirLinea(line, typingSpeed);

        bool isLastLine = currentLineIndex >= currentLines.Length - 1;
        dialogueUI.ShowContinuePrompt(true, isLastLine);
    }

    private void AdvanceDialogue()
    {
        currentLineIndex++;

        if (currentLineIndex < currentLines.Length)
        {
            dialogueUI?.ShowContinuePrompt(false);
            StartCoroutine(TypeLine(currentLines[currentLineIndex]));
        }
        else
        {
            EndDialogue();
        }
    }

    private void EndDialogue()
    {
        isDialogueActive = false;
        dialogueUI?.HideDialogue();
        LockPlayer(false);
        DoZoomOut();
    }

    // ── Bloqueo del jugador ───────────────────────────────────────────────────
    private void LockPlayer(bool locked)
    {
        if (thirdPersonController != null)
            thirdPersonController.enabled = !locked;

        if (starterAssetsInputs != null && locked)
        {
            starterAssetsInputs.move = Vector2.zero;
            starterAssetsInputs.look = Vector2.zero;
            starterAssetsInputs.jump = false;
            starterAssetsInputs.sprint = false;
        }

        Cursor.lockState = locked ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = locked;
    }

    // ── Zoom ──────────────────────────────────────────────────────────────────
    private void DoZoomIn()
    {
        if (cinemachineVCam == null) return;
        if (zoomCoroutine != null) StopCoroutine(zoomCoroutine);

        originalFOV = cinemachineVCam.m_Lens.FieldOfView;
        zoomCoroutine = StartCoroutine(ZoomFOV(originalFOV, originalFOV * 0.5f));
    }

    private void DoZoomOut()
    {
        if (cinemachineVCam == null) return;
        if (zoomCoroutine != null) StopCoroutine(zoomCoroutine);

        zoomCoroutine = StartCoroutine(ZoomFOV(cinemachineVCam.m_Lens.FieldOfView, originalFOV));
    }

    private IEnumerator ZoomFOV(float from, float to)
    {
        float elapsed = 0f;
        float duration = 1f / zoomSpeed;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            cinemachineVCam.m_Lens.FieldOfView = Mathf.Lerp(from, to,
                Mathf.SmoothStep(0f, 1f, elapsed / duration));
            yield return null;
        }

        cinemachineVCam.m_Lens.FieldOfView = to;
    }
}
