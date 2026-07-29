using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Conecta assets MejoraData con las estadísticas del jugador desde el Inspector,
/// sin escribir un script por mejora.
///
/// Debe existir en las dos escenas (ciudad y bar) con la misma lista.
/// Lo más cómodo: tenerlo en el prefab del jugador.
/// </summary>
public class AplicadorMejoras : MonoBehaviour
{
    public enum TipoEfecto
    {
        ProbabilidadVentaBase,        // + probabilidad para todas las armas
        ProbabilidadDeUnArma,         // + probabilidad solo para 'tipoArma'
        ReducirPenalizacionPorPrecio, // las armas caras penalizan menos
        BonusDelMinijuego,            // el QTE otorga más probabilidad
        ReducirPulsacionesQTE,        // el machaqueo pide menos pulsaciones
        ReducirArmasPerdidas,         // pierdes menos armas al ser detenido
        DescuentoSoborno,             // sobornar cuesta menos
        ProbabilidadSoborno,          // el soborno funciona más veces
        DineroInstantaneo             // simplemente te da dinero
    }

    [Serializable]
    public class Entrada
    {
        [Tooltip("Asset MejoraData que dispara este efecto al comprarse.")]
        public MejoraData mejora;

        public TipoEfecto efecto = TipoEfecto.ProbabilidadVentaBase;

        [Tooltip("Cuánto suma cada compra. Probabilidades en 0..1 (0.05 = +5%). " +
                 "Pulsaciones / armas / dinero: números enteros.")]
        public float cantidad = 0.05f;

        [Tooltip("Solo para 'ProbabilidadDeUnArma': debe coincidir con el 'itemType' del arma.")]
        public string tipoArma = "";
    }

    [Header("Mejoras conectadas")]
    public List<Entrada> mejoras = new List<Entrada>();

    private readonly List<MejoraData> suscritas = new List<MejoraData>();
    private readonly List<UnityAction> acciones = new List<UnityAction>();

    private void OnEnable()
    {
        Desuscribir();

        foreach (Entrada entrada in mejoras)
        {
            if (entrada == null || entrada.mejora == null) continue;
            if (entrada.mejora.OnMejoraActivada == null) continue;

            Entrada capturada = entrada;
            UnityAction accion = () => Aplicar(capturada);

            entrada.mejora.OnMejoraActivada.AddListener(accion);

            suscritas.Add(entrada.mejora);
            acciones.Add(accion);
        }
    }

    private void OnDisable() => Desuscribir();

    private void Desuscribir()
    {
        for (int i = 0; i < suscritas.Count; i++)
            if (suscritas[i] != null && suscritas[i].OnMejoraActivada != null)
                suscritas[i].OnMejoraActivada.RemoveListener(acciones[i]);

        suscritas.Clear();
        acciones.Clear();
    }

    private void Aplicar(Entrada entrada)
    {
        PlayerEstadisticas stats = PlayerEstadisticas.Instance;

        if (stats == null && entrada.efecto != TipoEfecto.DineroInstantaneo)
        {
            Debug.LogWarning("AplicadorMejoras: no hay PlayerEstadisticas en la escena.", this);
            return;
        }

        switch (entrada.efecto)
        {
            case TipoEfecto.ProbabilidadVentaBase:
                stats.AumentarProbabilidadBase(entrada.cantidad);
                break;

            case TipoEfecto.ProbabilidadDeUnArma:
                stats.AgregarBonusArma(entrada.tipoArma, entrada.cantidad);
                break;

            case TipoEfecto.ReducirPenalizacionPorPrecio:
                stats.ReducirPenalizacionPorPrecio(entrada.cantidad);
                break;

            case TipoEfecto.BonusDelMinijuego:
                stats.AumentarBonusQTE(entrada.cantidad);
                break;

            case TipoEfecto.ReducirPulsacionesQTE:
                stats.ReducirPulsacionesQTE(Mathf.RoundToInt(entrada.cantidad));
                break;

            case TipoEfecto.ReducirArmasPerdidas:
                stats.ReducirArmasPerdidas(Mathf.RoundToInt(entrada.cantidad));
                break;

            case TipoEfecto.DescuentoSoborno:
                stats.AumentarDescuentoSoborno(entrada.cantidad);
                break;

            case TipoEfecto.ProbabilidadSoborno:
                stats.AumentarProbabilidadSoborno(entrada.cantidad);
                break;

            case TipoEfecto.DineroInstantaneo:
                PlayerDinero dinero = GetComponent<PlayerDinero>() ?? FindObjectOfType<PlayerDinero>();
                dinero?.AgregarDinero(Mathf.RoundToInt(entrada.cantidad));
                break;
        }

        if (stats != null) stats.Guardar();
    }
}
