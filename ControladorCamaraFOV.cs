using System.Collections.Generic;
using UnityEngine;
using Unity.Cinemachine;   // mismo 'using' que tu DialogueSystem

/// <summary>
/// Punto único para tocar el FOV de la cámara. Varios sistemas quieren modificarlo
/// (tensión policial, persecución, diálogos), así que en vez de que cada uno escriba
/// directamente, cada uno registra un "offset" con una clave y este script suma todos
/// y lo aplica suavemente.
///
/// Ponlo en el GameObject "SistemasJuego".
///
/// ⚠️ Si te da error de compilación en el 'using':
///     · Cinemachine 3.x  -> using Unity.Cinemachine;   (lo que hay ahora)
///     · Cinemachine 2.x  -> using Cinemachine;
///   Es el único archivo que depende de Cinemachine, solo hay que arreglarlo aquí.
/// </summary>
public class ControladorCamaraFOV : MonoBehaviour
{
    public static ControladorCamaraFOV Instance { get; private set; }

    [Header("Referencias (se autodetectan)")]
    public CinemachineVirtualCamera vcam;
    public Camera camaraNormal;

    [Header("Suavizado")]
    [Min(0.1f)] public float velocidadSuavizado = 4f;

    private float fovBase = 40f;
    private float fovActual = 40f;
    private readonly Dictionary<string, float> offsets = new Dictionary<string, float>();

    public float FOVBase => fovBase;

    private void Awake()
    {
        Instance = this;

        if (vcam == null) vcam = FindObjectOfType<CinemachineVirtualCamera>();
        if (camaraNormal == null) camaraNormal = Camera.main;

        fovBase = LeerFOV();
        fovActual = fovBase;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    /// <summary>Registra un cambio de FOV. Positivo = más ángulo (cámara "más lejos").</summary>
    public void SetOffset(string clave, float delta)
    {
        if (string.IsNullOrEmpty(clave)) return;
        offsets[clave] = delta;
    }

    public void QuitarOffset(string clave)
    {
        if (string.IsNullOrEmpty(clave)) return;
        offsets.Remove(clave);
    }

    /// <summary>Vuelve a tomar como base el FOV actual (útil si cambias de cámara).</summary>
    public void RecalibrarBase()
    {
        offsets.Clear();
        fovBase = LeerFOV();
        fovActual = fovBase;
    }

    private void Update()
    {
        float suma = 0f;
        foreach (var kv in offsets) suma += kv.Value;

        float objetivo = Mathf.Clamp(fovBase + suma, 5f, 120f);

        fovActual = Mathf.Lerp(fovActual, objetivo,
            1f - Mathf.Exp(-velocidadSuavizado * Time.unscaledDeltaTime));

        EscribirFOV(fovActual);
    }

    // ── Acceso a la cámara ────────────────────────────────────────────────────
    private float LeerFOV()
    {
        if (vcam != null) return vcam.m_Lens.FieldOfView;
        if (camaraNormal != null) return camaraNormal.fieldOfView;
        return 40f;
    }

    private void EscribirFOV(float valor)
    {
        if (vcam != null)
        {
            // Igual que en DialogueSystem: m_Lens es un campo, se puede modificar directo
            vcam.m_Lens.FieldOfView = valor;
            return;
        }

        if (camaraNormal != null) camaraNormal.fieldOfView = valor;
    }
}
