using System;
using UnityEngine;

/// <summary>
/// Frases de entrada y salida de un NPC, editables en el Inspector.
/// Se muestran ANTES de abrir su interfaz (tienda, catálogo de mejoras...)
/// y AL CERRARLA.
///
/// Ponlo en cualquier NPC junto a PandilleroNPC, NPCMejorasCatalogo, VendedorNPC, etc.
/// Si lo dejas sin líneas, la interfaz se abre directamente como antes.
/// </summary>
public class PresentacionNPC : MonoBehaviour
{
    [Header("Nombre que se muestra (vacío = usa el del NPC)")]
    public string nombreMostrado = "";

    [Header("Al interactuar (antes de abrir la interfaz)")]
    [TextArea(2, 4)] public string[] lineasIntro;

    [Header("Al cerrar la interfaz")]
    [TextArea(2, 4)] public string[] lineasSalida;

    [Header("Comportamiento")]
    [Tooltip("Activado: cada línea espera a que pulses F. Desactivado: avanza sola.")]
    public bool avanzarConF = true;

    [Tooltip("Solo si 'avanzarConF' está desactivado: segundos que dura cada línea.")]
    [Min(0.2f)] public float segundosPorLinea = 2.5f;

    [Tooltip("Segundos entre letra y letra. 0 = aparece de golpe.")]
    [Min(0f)] public float velocidadTipeo = 0.03f;

    [Header("Repetición")]
    [Tooltip("Activado: la intro solo se muestra la primera vez que hablas con este NPC.")]
    public bool soloLaPrimeraVez = false;

    private bool yaSaludo = false;

    public bool TieneIntro => lineasIntro != null && lineasIntro.Length > 0;
    public bool TieneSalida => lineasSalida != null && lineasSalida.Length > 0;

    public string NombreParaMostrar(string alternativo = "")
    {
        if (!string.IsNullOrWhiteSpace(nombreMostrado)) return nombreMostrado;
        if (!string.IsNullOrWhiteSpace(alternativo)) return alternativo;
        return name;
    }

    /// <summary>
    /// Muestra la intro y llama a 'despues' cuando termina.
    /// Devuelve true si tomó el control (hay líneas y hay UI de mensajes disponible);
    /// si devuelve false, quien llama debe continuar como si no existiera.
    /// </summary>
    public bool MostrarIntro(Action despues, string nombreAlternativo = "")
    {
        if (!TieneIntro || MensajeNPCUI.Instance == null) return false;
        if (soloLaPrimeraVez && yaSaludo) return false;

        yaSaludo = true;

        MensajeNPCUI.Instance.Mostrar(
            NombreParaMostrar(nombreAlternativo),
            lineasIntro,
            avanzarConF,
            velocidadTipeo,
            segundosPorLinea,
            despues);

        return true;
    }

    public void MostrarSalida(string nombreAlternativo = "")
    {
        if (!TieneSalida || MensajeNPCUI.Instance == null) return;

        MensajeNPCUI.Instance.Mostrar(
            NombreParaMostrar(nombreAlternativo),
            lineasSalida,
            avanzarConF,
            velocidadTipeo,
            segundosPorLinea,
            null);
    }

    [ContextMenu("Olvidar que ya saludó")]
    public void ReiniciarSaludo() => yaSaludo = false;
}
