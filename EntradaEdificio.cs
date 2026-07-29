using UnityEngine;
using UnityEngine.InputSystem;

// Ponlo en el GameObject de la casa/edificio.
// Asigna el nombre exacto de la escena interior en el Inspector.
// La escena interior debe estar añadida en File → Build Settings.
public class EntradaEdificio : MonoBehaviour
{
    [Header("Escena a cargar al entrar")]
    public string nombreEscenaInterior = "Interior_Tienda";

    [Header("Prompt")]
    public string textoPrompt = "Presiona F para entrar";

    [Header("Distancia de interacción")]
    public float distancia = 3f;

    private Transform jugador;
    private bool jugadorCerca = false;
    private InputAction entrarAction;
    private bool entrarRequested = false;

    private void Awake()
    {
        entrarAction = new InputAction(binding: "<Keyboard>/f");
        entrarAction.performed += ctx => entrarRequested = true;
        entrarAction.Enable();
    }

    private void OnDisable()
    {
        entrarAction?.Disable();
    }

    private void Start()
    {
        // Busca al jugador por tag
        GameObject jugadorObj = GameObject.FindGameObjectWithTag("Player");
        if (jugadorObj != null)
            jugador = jugadorObj.transform;
        else
            Debug.LogWarning("EntradaEdificio: no se encontró un GameObject con tag 'Player'.");
    }

    private void Update()
    {
        if (jugador == null) return;

        float dist = Vector3.Distance(transform.position, jugador.position);
        jugadorCerca = dist <= distancia;

        if (jugadorCerca && entrarRequested)
        {
            entrarRequested = false;
            EntrarEdificio();
        }

        if (!jugadorCerca) entrarRequested = false;
    }

    private void EntrarEdificio()
    {
        if (string.IsNullOrEmpty(nombreEscenaInterior))
        {
            Debug.LogWarning("EntradaEdificio: nombreEscenaInterior está vacío.");
            return;
        }

        // Guarda la escena actual para poder volver
        PlayerPrefs.SetString("EscenaAnterior", UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
        PlayerPrefs.Save();

        if (TransicionEscena.Instance != null)
            TransicionEscena.Instance.CargarEscena(nombreEscenaInterior);
        else
            UnityEngine.SceneManagement.SceneManager.LoadScene(nombreEscenaInterior);
    }

    private void OnGUI()
    {
        if (!jugadorCerca) return;

        GUI.Box(new Rect(Screen.width * 0.5f - 160f, Screen.height - 90f, 320f, 50f), textoPrompt);
    }

    // Dibuja el rango de interacción en el editor
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, distancia);
    }
}
