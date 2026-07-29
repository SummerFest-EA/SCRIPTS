using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;
// Si no tienes TMPro, cambia TextMeshProUGUI → Text y añade using UnityEngine.UI;

/// <summary>
/// Gestiona el panel de diálogo del Canvas.
///
/// AHORA ES EL DUEÑO DEL TIPEO: la escritura letra a letra, el sonido por letra y el
/// avance rápido viven aquí. Así los DOS sistemas que muestran texto
/// (DialogueSystem para conversaciones largas y MensajeNPCUI para las frases de
/// entrada/salida de los NPCs) se ven y se oyen exactamente igual.
///
/// SETUP del Canvas (el que ya tienes):
///   Canvas
///   └── DialoguePanel
///       ├── DialogueText    (TextMeshProUGUI)
///       ├── NPCNameText     (TextMeshProUGUI)
///       └── ContinuePrompt  (TextMeshProUGUI)
///
/// Este script va en el Canvas o en DialoguePanel, con las referencias arrastradas.
/// Debe existir en TODAS las escenas donde quieras texto (ciudad y bar).
/// </summary>
public class DialogueUI : MonoBehaviour
{
    [Header("Panel principal")]
    public GameObject dialoguePanel;

    [Header("Textos")]
    public TextMeshProUGUI npcNameText;
    public TextMeshProUGUI dialogueText;
    public TextMeshProUGUI continuePromptText;

    [Header("Textos de prompt")]
    public string continueMessage = "[ F ] Continuar";
    public string endMessage = "[ F ] Cerrar";

    // ── Tipeo ─────────────────────────────────────────────────────────────────
    [Header("Tipeo (letra a letra)")]
    [Tooltip("Segundos entre letra y letra si quien llama no especifica otra velocidad.")]
    [Min(0f)] public float velocidadTipeoPorDefecto = 0.04f;

    [Tooltip("Los espacios no suenan ni gastan tiempo extra.")]
    public bool saltarEsperaEnEspacios = true;

    [Header("Sonido de tipeo")]
    public AudioSource fuenteTipeo;
    public AudioClip clipTipeo;

    [Tooltip("Una de cada N letras suena. 1 = todas, 2 = la mitad (suele sonar mejor).")]
    [Min(1)] public int sonarCadaNLetras = 2;

    [Range(0f, 0.3f)] public float variacionDePitch = 0.06f;
    [Range(0f, 1f)] public float volumenTipeo = 0.6f;

    // ── Avance rápido ─────────────────────────────────────────────────────────
    [Header("Avance rápido (mantener pulsado)")]
    [Tooltip("Tecla que, mantenida, acelera el texto.")]
    public string bindingAvanceRapido = "<Keyboard>/leftShift";

    [Tooltip("Cuántas veces más rápido va el texto mientras mantienes la tecla.")]
    [Min(1f)] public float multiplicadorAvanceRapido = 8f;

    [Header("Botones en pantalla (opcionales)")]
    [Tooltip("Botón que hace lo mismo que pulsar F: completa la línea o pasa a la siguiente.")]
    public Button botonAvanzar;

    [Tooltip("Botón que activa/desactiva el modo rápido sin mantener nada pulsado.")]
    public Button botonModoRapido;
    public string textoModoRapidoOff = "▶▶";
    public string textoModoRapidoOn = "▶▶ ON";

    // ── Estado ────────────────────────────────────────────────────────────────
    public bool EstaEscribiendo { get; private set; }

    private bool saltarLinea = false;
    private bool modoRapidoManual = false;
    private int contadorLetras = 0;
    private InputAction accionAvanceRapido;

    private bool AvanceRapidoActivo
    {
        get
        {
            if (modoRapidoManual) return true;
            if (accionAvanceRapido == null) return false;
            return accionAvanceRapido.ReadValue<float>() > 0.5f;
        }
    }

    // ── Unity ─────────────────────────────────────────────────────────────────
    private void Awake()
    {
        if (dialoguePanel != null)
            dialoguePanel.SetActive(false);

        if (!string.IsNullOrEmpty(bindingAvanceRapido))
        {
            accionAvanceRapido = new InputAction(binding: bindingAvanceRapido);
            accionAvanceRapido.Enable();
        }

        if (botonAvanzar != null)
            botonAvanzar.onClick.AddListener(SolicitarAvance);

        if (botonModoRapido != null)
        {
            botonModoRapido.onClick.AddListener(AlternarModoRapido);
            ActualizarTextoBotonRapido();
        }
    }

    private void OnDestroy()
    {
        accionAvanceRapido?.Dispose();
    }

    // ── API de tipeo (la usan DialogueSystem y MensajeNPCUI) ──────────────────
    /// <summary>
    /// Escribe una línea letra a letra con sonido. Úsalo con
    /// 'yield return dialogueUI.EscribirLinea(texto, velocidad);'
    /// </summary>
    public IEnumerator EscribirLinea(string linea, float velocidad = -1f)
    {
        if (linea == null) linea = "";
        if (velocidad < 0f) velocidad = velocidadTipeoPorDefecto;

        EstaEscribiendo = true;
        saltarLinea = false;

        ClearText();
        ShowContinuePrompt(false);

        foreach (char letra in linea)
        {
            if (saltarLinea)
            {
                SetText(linea);
                break;
            }

            AppendChar(letra);

            bool esEspacio = char.IsWhiteSpace(letra);

            if (!esEspacio) SonarTipeo();

            if (velocidad > 0f && !(saltarEsperaEnEspacios && esEspacio))
            {
                float espera = velocidad / (AvanceRapidoActivo ? multiplicadorAvanceRapido : 1f);

                // Realtime: así el texto también corre si algo pausó el juego (inventario)
                yield return new WaitForSecondsRealtime(espera);
            }
        }

        EstaEscribiendo = false;
    }

    /// <summary>Completa la línea actual de golpe.</summary>
    public void SaltarLinea() => saltarLinea = true;

    /// <summary>
    /// Equivale a pulsar F: si está escribiendo completa la línea, si no avanza.
    /// Lo llama el botón en pantalla y se lo puedes asignar a cualquier otro botón.
    /// </summary>
    public void SolicitarAvance()
    {
        if (MensajeNPCUI.Instance != null && MensajeNPCUI.Instance.EstaActivo())
        {
            MensajeNPCUI.Instance.Avanzar();
            return;
        }

        if (DialogueSystem.Instance != null && DialogueSystem.Instance.IsActive())
            DialogueSystem.Instance.PressF();
    }

    public void AlternarModoRapido()
    {
        modoRapidoManual = !modoRapidoManual;
        ActualizarTextoBotonRapido();
    }

    private void ActualizarTextoBotonRapido()
    {
        if (botonModoRapido == null) return;

        TextMeshProUGUI tmp = botonModoRapido.GetComponentInChildren<TextMeshProUGUI>();
        if (tmp != null)
        {
            tmp.text = modoRapidoManual ? textoModoRapidoOn : textoModoRapidoOff;
            return;
        }

        Text txt = botonModoRapido.GetComponentInChildren<Text>();
        if (txt != null) txt.text = modoRapidoManual ? textoModoRapidoOn : textoModoRapidoOff;
    }

    private void SonarTipeo()
    {
        if (fuenteTipeo == null || clipTipeo == null) return;

        contadorLetras++;
        if (contadorLetras % sonarCadaNLetras != 0) return;

        fuenteTipeo.pitch = 1f + Random.Range(-variacionDePitch, variacionDePitch);
        fuenteTipeo.PlayOneShot(clipTipeo, volumenTipeo);
    }

    // ── Métodos que ya tenías (misma firma, no rompe nada) ────────────────────
    public void ShowDialogue(string npcName)
    {
        if (dialoguePanel != null)
            dialoguePanel.SetActive(true);

        if (npcNameText != null)
            npcNameText.text = npcName;

        ClearText();
        ShowContinuePrompt(false);
    }

    public void HideDialogue()
    {
        if (dialoguePanel != null)
            dialoguePanel.SetActive(false);

        EstaEscribiendo = false;
    }

    public void ClearText()
    {
        if (dialogueText != null)
            dialogueText.text = "";
    }

    public void SetText(string text)
    {
        if (dialogueText != null)
            dialogueText.text = text;
    }

    public void AppendChar(char c)
    {
        if (dialogueText != null)
            dialogueText.text += c;
    }

    /// <param name="isLastLine">Si es la última línea muestra "Cerrar", si no "Continuar".</param>
    public void ShowContinuePrompt(bool visible, bool isLastLine = false)
    {
        if (continuePromptText == null) return;

        continuePromptText.gameObject.SetActive(visible);

        if (visible)
            continuePromptText.text = isLastLine ? endMessage : continueMessage;
    }

    public bool EstaVisible() => dialoguePanel != null && dialoguePanel.activeSelf;
}
