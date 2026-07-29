using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Estadísticas centrales del jugador. Todo lo que las mejoras modifican vive aquí.
/// Adjuntar al jugador, junto a PlayerDinero e Inventario.
///
/// CAMBIOS de esta versión:
///   · Nuevas stats: probabilidad de que funcione el soborno y reducción de pulsaciones del QTE.
///   · ARREGLADO el dinero inicial: antes el guardado sobrescribía siempre el valor del
///     Inspector (por eso siempre empezabas con 0). Ahora:
///       - 'modoPruebas' ignora por completo la partida guardada.
///       - el dinero solo se restaura si de verdad se guardó alguna vez.
///       - 'slotGuardado' te deja empezar de cero cambiando el nombre del slot.
/// </summary>
public class PlayerEstadisticas : MonoBehaviour
{
    public static PlayerEstadisticas Instance { get; private set; }

    // ── Venta de armas ────────────────────────────────────────────────────────
    [Header("Probabilidad de venta")]
    [Range(0f, 1f)] public float probabilidadBase = 0.55f;

    [Tooltip("Precio de un arma considerada carísima. Escala la penalización.")]
    [Min(1)] public int precioReferencia = 1000;

    [Tooltip("Probabilidad que se resta como máximo por lo cara que sea el arma.")]
    [Range(0f, 1f)] public float penalizacionPorPrecio = 0.40f;

    [Range(0f, 1f)] public float probabilidadMinima = 0.05f;
    [Range(0f, 1f)] public float probabilidadMaxima = 0.95f;

    // ── QTE ───────────────────────────────────────────────────────────────────
    [Header("Minijuego / QTE")]
    [Tooltip("Probabilidad extra que suma superar el minijuego.")]
    [Range(0f, 1f)] public float bonusQTE = 0.20f;

    [Tooltip("Pulsaciones menos que pide el minijuego de machaqueo (mejora).")]
    [Min(0)] public int reduccionPulsaciones = 0;

    // ── Policía ───────────────────────────────────────────────────────────────
    [Header("Detención policial")]
    [Min(0)] public int armasPerdidasBase = 2;
    [Min(0)] public int reduccionArmasPerdidas = 0;

    [Min(0)] public int sobornoBase = 300;
    [Range(0f, 0.9f)] public float descuentoSoborno = 0f;

    [Tooltip("Probabilidad de que el policía acepte el soborno.")]
    [Range(0f, 1f)] public float probabilidadSoborno = 0.5f;

    [Range(0f, 1f)] public float probabilidadSobornoMaxima = 0.95f;

    // ── Persistencia ──────────────────────────────────────────────────────────
    [Header("Persistencia entre escenas")]
    [Tooltip("MODO PRUEBAS: ignora la partida guardada y usa siempre los valores del " +
             "Inspector (incluido el dinero de PlayerDinero). Actívalo mientras ajustas números.")]
    public bool modoPruebas = false;

    public bool guardarEntreEscenas = true;

    [Tooltip("Guarda también el dinero para que no se reinicie al entrar/salir del bar.")]
    public bool guardarDinero = true;

    [Tooltip("Cambia este texto para empezar una partida nueva desde cero.")]
    public string slotGuardado = "slot1";

    private string Clave => "IncrementalArmas_Stats_" + slotGuardado;

    private readonly Dictionary<string, float> bonusPorArma = new Dictionary<string, float>();
    private PlayerDinero playerDinero;

    // ── Unity ─────────────────────────────────────────────────────────────────
    private void Awake()
    {
        Instance = this;

        playerDinero = GetComponent<PlayerDinero>();
        if (playerDinero == null) playerDinero = FindObjectOfType<PlayerDinero>();

        if (modoPruebas)
        {
            Debug.Log($"[Stats] MODO PRUEBAS activo: se ignora el guardado. " +
                      $"Dinero inicial = {(playerDinero != null ? playerDinero.dinero : 0)}", this);
            return;
        }

        if (guardarEntreEscenas) Cargar();
    }

    private void OnDestroy()
    {
        if (!modoPruebas && guardarEntreEscenas) Guardar();
        if (Instance == this) Instance = null;
    }

    private void OnApplicationQuit()
    {
        if (!modoPruebas && guardarEntreEscenas) Guardar();
    }

    // ── Consultas ─────────────────────────────────────────────────────────────
    public float GetProbabilidadVenta(Item arma)
    {
        if (arma == null) return 0f;

        float caro = Mathf.Clamp01(arma.precioVenta / (float)precioReferencia);
        float prob = probabilidadBase - (caro * penalizacionPorPrecio) + GetBonusArma(arma);

        return Mathf.Clamp(prob, probabilidadMinima, probabilidadMaxima);
    }

    public float GetDificultadQTE(Item arma)
    {
        if (arma == null) return 0.5f;
        return Mathf.Clamp01(arma.precioVenta / (float)precioReferencia);
    }

    public float GetBonusArma(Item arma)
    {
        if (arma == null) return 0f;
        return bonusPorArma.TryGetValue(ClaveArma(arma), out float v) ? v : 0f;
    }

    public int GetArmasAPerder() => Mathf.Max(0, armasPerdidasBase - reduccionArmasPerdidas);

    public int GetCostoSoborno() => Mathf.Max(0, Mathf.RoundToInt(sobornoBase * (1f - descuentoSoborno)));

    public float GetProbabilidadSoborno() => Mathf.Clamp(probabilidadSoborno, 0f, probabilidadSobornoMaxima);

    public static string ClaveArma(Item arma)
    {
        if (arma == null) return "";

        if (!string.IsNullOrWhiteSpace(arma.itemType)) return arma.itemType.Trim();
        return arma.name.Replace("(Clone)", "").Trim();
    }

    // ── Métodos que llaman las mejoras ────────────────────────────────────────
    public void AumentarProbabilidadBase(float cantidad)
    {
        probabilidadBase = Mathf.Clamp01(probabilidadBase + cantidad);
        Log($"Probabilidad base -> {probabilidadBase:P0}");
    }

    public void AumentarBonusQTE(float cantidad)
    {
        bonusQTE = Mathf.Clamp01(bonusQTE + cantidad);
        Log($"Bonus del minijuego -> {bonusQTE:P0}");
    }

    public void ReducirPenalizacionPorPrecio(float cantidad)
    {
        penalizacionPorPrecio = Mathf.Clamp01(penalizacionPorPrecio - cantidad);
        Log($"Penalización por precio -> {penalizacionPorPrecio:P0}");
    }

    public void AgregarBonusArma(string tipoArma, float cantidad)
    {
        if (string.IsNullOrWhiteSpace(tipoArma)) return;

        string clave = tipoArma.Trim();
        bonusPorArma[clave] = (bonusPorArma.TryGetValue(clave, out float v) ? v : 0f) + cantidad;
        Log($"Bonus de venta para '{clave}' -> {bonusPorArma[clave]:P0}");
    }

    public void ReducirArmasPerdidas(int cantidad)
    {
        reduccionArmasPerdidas = Mathf.Max(0, reduccionArmasPerdidas + cantidad);
        Log($"Armas que pierdes al ser detenido -> {GetArmasAPerder()}");
    }

    public void AumentarDescuentoSoborno(float cantidad)
    {
        descuentoSoborno = Mathf.Clamp(descuentoSoborno + cantidad, 0f, 0.9f);
        Log($"Soborno -> ${GetCostoSoborno()}");
    }

    public void AumentarProbabilidadSoborno(float cantidad)
    {
        probabilidadSoborno = Mathf.Clamp(probabilidadSoborno + cantidad, 0f, probabilidadSobornoMaxima);
        Log($"Probabilidad de soborno -> {GetProbabilidadSoborno():P0}");
    }

    public void ReducirPulsacionesQTE(int cantidad)
    {
        reduccionPulsaciones = Mathf.Max(0, reduccionPulsaciones + cantidad);
        Log($"Pulsaciones menos en el machaqueo -> {reduccionPulsaciones}");
    }

    private void Log(string msg) => Debug.Log("[Stats] " + msg, this);

    // ── Guardado ──────────────────────────────────────────────────────────────
    [Serializable]
    private class BonusArmaGuardado
    {
        public string tipoArma;
        public float bonus;
    }

    [Serializable]
    private class Guardado
    {
        public float probabilidadBase;
        public float penalizacionPorPrecio;
        public float bonusQTE;
        public float descuentoSoborno;
        public float probabilidadSoborno;
        public int reduccionPulsaciones;
        public int armasPerdidasBase;
        public int reduccionArmasPerdidas;
        public int sobornoBase;

        public bool dineroGuardado = false;   // <- clave del arreglo
        public int dinero = 0;

        public List<BonusArmaGuardado> bonusPorArma = new List<BonusArmaGuardado>();
    }

    public void Guardar()
    {
        if (modoPruebas) return;

        Guardado g = new Guardado
        {
            probabilidadBase = probabilidadBase,
            penalizacionPorPrecio = penalizacionPorPrecio,
            bonusQTE = bonusQTE,
            descuentoSoborno = descuentoSoborno,
            probabilidadSoborno = probabilidadSoborno,
            reduccionPulsaciones = reduccionPulsaciones,
            armasPerdidasBase = armasPerdidasBase,
            reduccionArmasPerdidas = reduccionArmasPerdidas,
            sobornoBase = sobornoBase,
            dineroGuardado = guardarDinero && playerDinero != null,
            dinero = playerDinero != null ? playerDinero.GetDinero() : 0
        };

        foreach (var par in bonusPorArma)
            g.bonusPorArma.Add(new BonusArmaGuardado { tipoArma = par.Key, bonus = par.Value });

        PlayerPrefs.SetString(Clave, JsonUtility.ToJson(g));
        PlayerPrefs.Save();
    }

    public void Cargar()
    {
        if (!PlayerPrefs.HasKey(Clave))
        {
            Debug.Log("[Stats] No hay partida guardada: se usan los valores del Inspector.", this);
            return;
        }

        Guardado g = JsonUtility.FromJson<Guardado>(PlayerPrefs.GetString(Clave));
        if (g == null) return;

        probabilidadBase = g.probabilidadBase;
        penalizacionPorPrecio = g.penalizacionPorPrecio;
        bonusQTE = g.bonusQTE;
        descuentoSoborno = g.descuentoSoborno;
        probabilidadSoborno = g.probabilidadSoborno;
        reduccionPulsaciones = g.reduccionPulsaciones;
        armasPerdidasBase = g.armasPerdidasBase;
        reduccionArmasPerdidas = g.reduccionArmasPerdidas;
        sobornoBase = g.sobornoBase;

        bonusPorArma.Clear();
        if (g.bonusPorArma != null)
            foreach (var b in g.bonusPorArma)
                if (!string.IsNullOrEmpty(b.tipoArma))
                    bonusPorArma[b.tipoArma] = b.bonus;

        if (guardarDinero && g.dineroGuardado && playerDinero != null)
        {
            playerDinero.dinero = g.dinero;
            Debug.Log($"[Stats] Partida cargada. Dinero restaurado: ${g.dinero}. " +
                      "Si querías empezar con el valor del Inspector, activa 'modoPruebas' " +
                      "o usa el botón 'Reiniciar progreso guardado'.", this);
        }
    }

    [ContextMenu("Reiniciar progreso guardado")]
    public void ReiniciarProgreso()
    {
        PlayerPrefs.DeleteKey(Clave);
        PlayerPrefs.Save();
        bonusPorArma.Clear();
        Debug.Log("[Stats] Progreso borrado. Vuelve a darle Play.", this);
    }
}
