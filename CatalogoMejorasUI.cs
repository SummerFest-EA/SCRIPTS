using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using StarterAssets;
using UnityEngine.InputSystem;

/// <summary>
/// Muestra el catálogo de mejoras de un NPCMejorasCatalogo.
///
/// CAMBIOS respecto a la versión anterior:
///   · Ya NO usa Time.timeScale = 0 ni AudioListener.pause. El mundo sigue corriendo;
///     solo se bloquean los controles del personaje (que es lo que hace falta para
///     poder usar el ratón en la interfaz).
/// </summary>
public class CatalogoMejorasUI : MonoBehaviour
{
    [Header("Panel raíz (se activa/desactiva)")]
    public GameObject panelCatalogo;

    [Header("Contenedor de filas")]
    public Transform catalogoContainer;

    [Header("Prefab/plantilla de fila")]
    public GameObject filaMejoraPrefab;

    [Header("Texto de dinero del jugador")]
    public Text textoDinero;

    [Header("Referencia al dinero del jugador")]
    public PlayerDinero playerDinero;

    private StarterAssetsInputs starterInputs;
    private PlayerInput playerInput;
    private ThirdPersonController thirdPersonController;
    private NPCMejorasCatalogo npcActual;
    private bool catalogoAbierto = false;
    private readonly List<GameObject> filasInstanciadas = new List<GameObject>();

    private void Awake()
    {
        if (playerDinero == null)
            playerDinero = FindObjectOfType<PlayerDinero>();

        starterInputs = FindObjectOfType<StarterAssetsInputs>();
        playerInput = FindObjectOfType<PlayerInput>();
        thirdPersonController = FindObjectOfType<ThirdPersonController>();
    }

    private void Start()
    {
        if (panelCatalogo != null) panelCatalogo.SetActive(false);
    }

    public bool EstaAbierto() => catalogoAbierto;

    public void AbrirCatalogo(NPCMejorasCatalogo npc)
    {
        if (catalogoAbierto || npc == null) return;

        npcActual = npc;
        catalogoAbierto = true;

        if (panelCatalogo != null)
            panelCatalogo.SetActive(true);

        // Liberar el mouse para usar la interfaz
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        // Bloquear SOLO los controles del personaje (el mundo sigue vivo)
        BloquearControles(true);

        RefrescarCatalogo();
        ActualizarDineroUI();
    }

    public void CerrarCatalogo()
    {
        catalogoAbierto = false;
        npcActual = null;

        if (panelCatalogo != null)
            panelCatalogo.SetActive(false);

        LimpiarFilas();

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        BloquearControles(false);
    }

    private void BloquearControles(bool bloquear)
    {
        if (playerInput != null) playerInput.enabled = !bloquear;

        if (thirdPersonController != null) thirdPersonController.enabled = !bloquear;

        if (starterInputs != null)
        {
            starterInputs.move = Vector2.zero;
            starterInputs.look = Vector2.zero;
            starterInputs.jump = false;
            starterInputs.sprint = false;
            starterInputs.cursorInputForLook = !bloquear;
            starterInputs.cursorLocked = !bloquear;
        }
    }

    private void RefrescarCatalogo()
    {
        LimpiarFilas();

        if (npcActual == null || catalogoContainer == null || filaMejoraPrefab == null) return;

        for (int i = 0; i < npcActual.catalogo.Count; i++)
        {
            MejoraData mejora = npcActual.catalogo[i];
            if (mejora == null) continue;

            GameObject fila = Instantiate(filaMejoraPrefab, catalogoContainer);
            fila.SetActive(true);
            filasInstanciadas.Add(fila);

            Text nombreText = BuscarTexto(fila, "NombreText");
            Text descripcionText = BuscarTexto(fila, "DescripcionText");
            Text precioText = BuscarTexto(fila, "PrecioText");
            Button comprarBtn = BuscarBoton(fila, "ComprarBtn");
            Image iconImage = BuscarImagen(fila, "IconImage");

            if (nombreText != null) nombreText.text = mejora.nombreMejora;
            if (descripcionText != null) descripcionText.text = mejora.descripcion;
            if (precioText != null) precioText.text = "$" + mejora.precio;
            if (iconImage != null && mejora.icono != null) iconImage.sprite = mejora.icono;

            int indiceCapturado = i;
            if (comprarBtn != null)
            {
                comprarBtn.onClick.RemoveAllListeners();
                comprarBtn.onClick.AddListener(() => OnClickComprar(indiceCapturado));
            }
        }
    }

    private void OnClickComprar(int indice)
    {
        if (npcActual == null) return;

        bool exito = npcActual.ComprarMejora(indice, playerDinero);

        if (exito)
        {
            // Guarda el progreso: la mejora se compra en el bar pero se usa en la ciudad
            if (PlayerEstadisticas.Instance != null)
                PlayerEstadisticas.Instance.Guardar();

            ActualizarDineroUI();
            RefrescarCatalogo();
        }
        else
        {
            Debug.Log("CatalogoMejorasUI: compra fallida (dinero insuficiente).");
        }
    }

    private void ActualizarDineroUI()
    {
        if (textoDinero != null && playerDinero != null)
            textoDinero.text = "💰 " + playerDinero.GetDinero();
    }

    private void LimpiarFilas()
    {
        foreach (var fila in filasInstanciadas)
            if (fila != null) Destroy(fila);
        filasInstanciadas.Clear();
    }

    // ── Helpers de búsqueda ─────────────────────
    private Text BuscarTexto(GameObject raiz, string nombreHijo)
    {
        Transform t = raiz.transform.Find(nombreHijo);
        if (t != null) return t.GetComponent<Text>();

        foreach (Text tx in raiz.GetComponentsInChildren<Text>(true))
            if (tx.gameObject.name == nombreHijo) return tx;

        return null;
    }

    private Button BuscarBoton(GameObject raiz, string nombreHijo)
    {
        Transform t = raiz.transform.Find(nombreHijo);
        if (t != null) return t.GetComponent<Button>();

        foreach (Button b in raiz.GetComponentsInChildren<Button>(true))
            if (b.gameObject.name == nombreHijo) return b;

        return null;
    }

    private Image BuscarImagen(GameObject raiz, string nombreHijo)
    {
        Transform t = raiz.transform.Find(nombreHijo);
        if (t != null) return t.GetComponent<Image>();

        foreach (Image img in raiz.GetComponentsInChildren<Image>(true))
            if (img.gameObject.name == nombreHijo) return img;

        return null;
    }
}
