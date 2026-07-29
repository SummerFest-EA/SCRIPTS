using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Frases cortas de entrada/salida de los NPCs (pandilleros, NPCs de mejoras, vendedores).
///
/// CAMBIO IMPORTANTE: ya NO crea su propia interfaz. Usa el MISMO DialogueUI que
/// DialogueSystem, así que el panel, el tipeo letra a letra, el sonido y el avance
/// rápido son idénticos en los dos sistemas.
///
/// Sigue siendo un sistema aparte de DialogueSystem porque:
///   · avisa con un callback cuando termina (para abrir la tienda justo después)
///   · no hace el zoom de cámara ni bloquea al jugador
///   · las frases se configuran por NPC en PresentacionNPC, sin ScriptableObjects
///
/// Ponlo en el GameObject "SistemasJuego".
/// </summary>
public class MensajeNPCUI : MonoBehaviour
{
    public static MensajeNPCUI Instance { get; private set; }

    [Header("Interfaz compartida")]
    [Tooltip("El mismo DialogueUI que usa DialogueSystem. Si lo dejas vacío se busca en la escena.")]
    public DialogueUI dialogueUI;

    [Header("Velocidad por defecto")]
    [Tooltip("Se usa si el PresentacionNPC del NPC no especifica otra.")]
    [Min(0f)] public float velocidadTipeoPorDefecto = 0.03f;

    // ── Estado ────────────────────────────────────────────────────────────────
    private bool activo = false;
    private Coroutine rutina;
    private string[] lineas;
    private int indice;
    private bool esperandoF;
    private bool avanzarConF;
    private float velocidadTipeo;
    private float segundosPorLinea;
    private Action alTerminar;

    public bool EstaActivo() => activo;

    // ── Unity ─────────────────────────────────────────────────────────────────
    private void Awake()
    {
        Instance = this;

        if (dialogueUI == null) dialogueUI = FindObjectOfType<DialogueUI>();

        if (dialogueUI == null)
            Debug.LogWarning("MensajeNPCUI: no hay ningún DialogueUI en la escena. " +
                             "Las frases de los NPCs no se mostrarán (la tienda se abrirá " +
                             "directamente).", this);
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // ── API ───────────────────────────────────────────────────────────────────
    public void Mostrar(string nombre, string[] lineasTexto, bool avanzarPulsandoF,
                        float tipeo, float segundos, Action callback)
    {
        // Sin líneas, sin UI, o con una conversación larga en curso -> seguimos de largo
        bool dialogoLargoActivo = DialogueSystem.Instance != null && DialogueSystem.Instance.IsActive();

        if (lineasTexto == null || lineasTexto.Length == 0 || dialogueUI == null || dialogoLargoActivo)
        {
            callback?.Invoke();
            return;
        }

        Cerrar(false);

        lineas = lineasTexto;
        indice = 0;
        avanzarConF = avanzarPulsandoF;
        velocidadTipeo = tipeo >= 0f ? tipeo : velocidadTipeoPorDefecto;
        segundosPorLinea = Mathf.Max(0.2f, segundos);
        alTerminar = callback;
        activo = true;

        dialogueUI.ShowDialogue(nombre ?? "");

        rutina = StartCoroutine(Reproducir());
    }

    /// <summary>Lo llama PlayerInteraction al pulsar F (y el botón de DialogueUI).</summary>
    public void Avanzar()
    {
        if (!activo) return;

        if (dialogueUI != null && dialogueUI.EstaEscribiendo)
            dialogueUI.SaltarLinea();     // completa la línea de golpe
        else
            esperandoF = false;           // pasa a la siguiente
    }

    public void Cerrar(bool invocarCallback = true)
    {
        if (rutina != null) { StopCoroutine(rutina); rutina = null; }

        bool estaba = activo;

        activo = false;
        esperandoF = false;

        if (estaba && dialogueUI != null) dialogueUI.HideDialogue();

        Action cb = alTerminar;
        alTerminar = null;

        if (invocarCallback) cb?.Invoke();
    }

    // ── Rutina ────────────────────────────────────────────────────────────────
    private IEnumerator Reproducir()
    {
        while (indice < lineas.Length)
        {
            yield return dialogueUI.EscribirLinea(lineas[indice], velocidadTipeo);

            bool esUltima = indice >= lineas.Length - 1;

            if (avanzarConF)
            {
                esperandoF = true;
                dialogueUI.ShowContinuePrompt(true, esUltima);

                while (esperandoF) yield return null;

                dialogueUI.ShowContinuePrompt(false);
            }
            else
            {
                dialogueUI.ShowContinuePrompt(false);
                yield return new WaitForSecondsRealtime(segundosPorLinea);
            }

            indice++;
        }

        rutina = null;
        Cerrar(true);
    }
}
