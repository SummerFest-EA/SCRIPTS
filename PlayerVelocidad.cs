using StarterAssets;
using UnityEngine;

/// <summary>
/// Conecta una mejora MejoraData con la velocidad del ThirdPersonController.
/// Adjuntar al mismo GameObject del jugador que contiene ThirdPersonController.
/// </summary>
public class PlayerVelocidad : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private ThirdPersonController controlador;

    [Tooltip("Asset MejoraData que representa la compra de velocidad.")]
    [SerializeField] private MejoraData mejoraVelocidad;

    [Header("Aumento por cada compra")]
    [Min(0f)]
    [SerializeField] private float aumentoVelocidadCaminar = 0.5f;

    [Min(0f)]
    [SerializeField] private float aumentoVelocidadCorrer = 0.75f;

    private void Awake()
    {
        if (controlador == null)
            controlador = GetComponent<ThirdPersonController>();

        if (controlador == null)
            Debug.LogError("PlayerVelocidad: no se encontró ThirdPersonController en el jugador.", this);
    }

    private void OnEnable()
    {
        if (mejoraVelocidad != null && mejoraVelocidad.OnMejoraActivada != null)
            mejoraVelocidad.OnMejoraActivada.AddListener(AumentarVelocidad);
    }

    private void OnDisable()
    {
        if (mejoraVelocidad != null && mejoraVelocidad.OnMejoraActivada != null)
            mejoraVelocidad.OnMejoraActivada.RemoveListener(AumentarVelocidad);
    }

    /// <summary>
    /// Se ejecuta automáticamente al comprar el asset asignado en mejoraVelocidad.
    /// También puede seleccionarse manualmente desde un UnityEvent.
    /// </summary>
    public void AumentarVelocidad()
    {
        if (controlador == null)
        {
            Debug.LogError("PlayerVelocidad: no hay un ThirdPersonController asignado.", this);
            return;
        }

        controlador.MoveSpeed += aumentoVelocidadCaminar;
        controlador.SprintSpeed += aumentoVelocidadCorrer;

        Debug.Log(
            $"Mejora de velocidad aplicada. Caminar: {controlador.MoveSpeed} | Correr: {controlador.SprintSpeed}",
            this
        );
    }
}
