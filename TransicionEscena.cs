using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Ponlo en un GameObject vacío llamado "TransicionEscena" en tu escena principal.
// Se marca como DontDestroyOnLoad para persistir entre escenas.
// Crea su propio Canvas de fade automáticamente — no necesitas hacer nada en el Inspector.
public class TransicionEscena : MonoBehaviour
{
    public static TransicionEscena Instance { get; private set; }

    [Header("Velocidad del fade (segundos)")]
    public float duracionFade = 0.6f;

    private CanvasGroup fadeCanvasGroup;
    private bool cargando = false;

    private void Awake()
    {
        // Singleton — solo existe una instancia
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        CrearCanvasFade();
    }

    private void CrearCanvasFade()
    {
        // Canvas que cubre toda la pantalla
        GameObject canvasObj = new GameObject("FadeCanvas");
        canvasObj.transform.SetParent(transform);

        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode  = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 999; // encima de todo

        canvasObj.AddComponent<CanvasScaler>();
        canvasObj.AddComponent<GraphicRaycaster>();

        // Panel negro que cubre la pantalla
        GameObject panel = new GameObject("FadePanel");
        panel.transform.SetParent(canvasObj.transform, false);

        RectTransform rect = panel.AddComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        Image img = panel.AddComponent<Image>();
        img.color = Color.black;

        fadeCanvasGroup = panel.AddComponent<CanvasGroup>();
        fadeCanvasGroup.alpha          = 0f;
        fadeCanvasGroup.blocksRaycasts = false;
        fadeCanvasGroup.interactable   = false;
    }

    // Llamado desde EntradaEdificio o SalidaEdificio
    public void CargarEscena(string nombreEscena)
    {
        if (cargando) return;
        StartCoroutine(RutinaTransicion(nombreEscena));
    }

    private IEnumerator RutinaTransicion(string nombreEscena)
    {
        cargando = true;
        fadeCanvasGroup.blocksRaycasts = true;

        // Fade a negro
        yield return StartCoroutine(Fade(0f, 1f));

        // Carga la escena
        AsyncOperation op = SceneManager.LoadSceneAsync(nombreEscena);
        while (!op.isDone)
            yield return null;

        // Pequeña pausa para que la escena termine de inicializarse
        yield return new WaitForSeconds(0.1f);

        // Fade de vuelta a transparente
        yield return StartCoroutine(Fade(1f, 0f));

        fadeCanvasGroup.blocksRaycasts = false;
        cargando = false;
    }

    private IEnumerator Fade(float desde, float hasta)
    {
        float tiempo = 0f;
        while (tiempo < duracionFade)
        {
            tiempo += Time.deltaTime;
            fadeCanvasGroup.alpha = Mathf.Lerp(desde, hasta, tiempo / duracionFade);
            yield return null;
        }
        fadeCanvasGroup.alpha = hasta;
    }
}
