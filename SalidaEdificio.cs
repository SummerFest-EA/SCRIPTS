using UnityEngine;
using UnityEngine.InputSystem;

// Ponlo en un GameObject vacío en la escena interior (cerca de la puerta).
// Al presionar F vuelve a la escena desde la que vino el jugador.
public class SalidaEdificio : MonoBehaviour
{
    [Header("Escena de salida (déjalo vacío para volver automáticamente a la anterior)")]
    public string nombreEscenaSalida = "";

    [Header("Prompt")]
    public string textoPrompt = "Presiona F para salir";

    [Header("Distancia de interacción (0 = siempre activo)")]
    public float distancia = 3f;

    private Transform jugador;
    private bool jugadorCerca = false;
    private InputAction salirAction;
    private bool salirRequested = false;

    private void Awake()
    {
        salirAction = new InputAction(binding: "<Keyboard>/f");
        salirAction.performed += ctx => salirRequested = true;
        salirAction.Enable();
    }

    private void OnDisable()
    {
        salirAction?.Disable();
    }

    private void Start()
    {
        GameObject jugadorObj = GameObject.FindGameObjectWithTag("Player");
        if (jugadorObj != null)
            jugador = jugadorObj.transform;
    }

    private void Update()
    {
        if (jugador == null) return;

        // Si distancia es 0 siempre está activo (útil para interiores pequeños)
        jugadorCerca = distancia <= 0f ||
                       Vector3.Distance(transform.position, jugador.position) <= distancia;

        if (jugadorCerca && salirRequested)
        {
            salirRequested = false;
            SalirEdificio();
        }

        if (!jugadorCerca) salirRequested = false;
    }

    private void SalirEdificio()
    {
        // Usa la escena asignada en el Inspector, o la guardada al entrar
        string escenaDestino = nombreEscenaSalida;

        if (string.IsNullOrEmpty(escenaDestino))
            escenaDestino = PlayerPrefs.GetString("EscenaAnterior", "");

        if (string.IsNullOrEmpty(escenaDestino))
        {
            Debug.LogWarning("SalidaEdificio: no se encontró escena de destino.");
            return;
        }

        if (TransicionEscena.Instance != null)
            TransicionEscena.Instance.CargarEscena(escenaDestino);
        else
            UnityEngine.SceneManagement.SceneManager.LoadScene(escenaDestino);
    }

    private void OnGUI()
    {
        if (!jugadorCerca) return;
        GUI.Box(new Rect(Screen.width * 0.5f - 160f, Screen.height - 90f, 320f, 50f), textoPrompt);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, distancia);
    }
}
