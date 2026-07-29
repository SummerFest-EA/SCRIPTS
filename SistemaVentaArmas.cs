using System;
using UnityEngine;

/// <summary>
/// Orquesta cada intento de venta de un arma a un pandillero:
///
///   1. Calcula la probabilidad según el precio del arma y las mejoras del jugador.
///   2. Lanza un minijuego (QTE). Si lo supera, suma el bonus.
///   3. Alerta a los policías cercanos: INTENTAR vender ya es lo que te delata.
///   4. Tira el dado y, si sale bien, hace la transacción con CompradorArmasNPC.
///
/// Pon este script en el mismo GameObject vacío que QTEManager ("SistemasJuego").
/// </summary>
public class SistemaVentaArmas : MonoBehaviour
{
    public static SistemaVentaArmas Instance { get; private set; }

    public enum Resultado
    {
        Exito,      // el pandillero compró
        Rechazada,  // falló la probabilidad
        Cancelada   // datos inválidos, sin stock, etc.
    }

    [Header("Detección policial")]
    [Tooltip("Radio en el que un policía puede darse cuenta del trapicheo.")]
    public float radioDeteccionPolicia = 16f;

    [Tooltip("Si está activo, el policía además necesita tenerte a la vista (sin paredes en medio).")]
    public bool requiereLineaDeVision = true;

    [Header("Minijuego")]
    public bool usarQTE = true;

    [Tooltip("Tipo de minijuego cuando el NPC no es un PandilleroNPC. " +
             "Normalmente cada pandillero decide el suyo (y en Aleatorio se sortea en cada intento).")]
    public QTEManager.TipoQTE tipoQTEPorDefecto = QTEManager.TipoQTE.Aleatorio;

    [Header("Feedback")]
    public AudioClip clipVentaExitosa;
    public AudioClip clipVentaFallida;

    private bool ventaEnCurso = false;
    public bool VentaEnCurso => ventaEnCurso;

    // Último desglose, útil para mostrarlo en la UI
    public float UltimaProbabilidad { get; private set; }
    public bool UltimoQTESuperado { get; private set; }

    private void Awake()
    {
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    /// <summary>
    /// Probabilidad final estimada (sin contar el QTE) para mostrarla en la tienda.
    /// </summary>
    public float CalcularProbabilidad(Item arma, PandilleroNPC pandillero)
    {
        PlayerEstadisticas stats = PlayerEstadisticas.Instance;

        float prob = stats != null ? stats.GetProbabilidadVenta(arma) : 0.5f;

        if (pandillero != null)
            prob += pandillero.modificadorProbabilidad;

        float min = stats != null ? stats.probabilidadMinima : 0.05f;
        float max = stats != null ? stats.probabilidadMaxima : 0.95f;

        return Mathf.Clamp(prob, min, max);
    }

    public float GetBonusQTE()
    {
        return PlayerEstadisticas.Instance != null ? PlayerEstadisticas.Instance.bonusQTE : 0.2f;
    }

    /// <summary>
    /// Intenta vender el arma que está en 'indiceInventario' al pandillero indicado.
    /// El callback recibe el resultado (llega después del minijuego, no es inmediato).
    /// </summary>
    public void IntentarVenta(int indiceInventario,
                              PandilleroNPC pandillero,
                              CompradorArmasNPC comprador,
                              Inventario inventario,
                              PlayerDinero dinero,
                              Action<Resultado> alTerminar)
    {
        if (ventaEnCurso)
        {
            alTerminar?.Invoke(Resultado.Cancelada);
            return;
        }

        if (inventario == null || dinero == null || comprador == null)
        {
            Debug.LogWarning("SistemaVentaArmas: faltan referencias.", this);
            alTerminar?.Invoke(Resultado.Cancelada);
            return;
        }

        Item arma = inventario.GetItemAt(indiceInventario);

        if (arma == null || !arma.esArma)
        {
            alTerminar?.Invoke(Resultado.Cancelada);
            return;
        }

        if (pandillero != null && !pandillero.PuedeNegociar())
        {
            alTerminar?.Invoke(Resultado.Cancelada);
            return;
        }

        float probabilidad = CalcularProbabilidad(arma, pandillero);
        UltimaProbabilidad = probabilidad;
        UltimoQTESuperado = false;

        // El intento en sí es lo que te delata, tenga éxito o no.
        AlertarPoliciasCercanos(inventario.transform);

        float dificultad = PlayerEstadisticas.Instance != null
            ? PlayerEstadisticas.Instance.GetDificultadQTE(arma)
            : 0.5f;

        if (usarQTE && QTEManager.Instance != null)
        {
            ventaEnCurso = true;

            // Cada pandillero decide su tipo de minijuego; en Aleatorio se sortea
            // dentro de QTEManager en ESTE intento (antes se quedaba fijo para todos).
            QTEManager.TipoQTE tipoElegido = pandillero != null
                ? pandillero.tipoQTE
                : tipoQTEPorDefecto;

            QTEManager.Instance.Iniciar(dificultad, exitoQTE =>
            {
                ventaEnCurso = false;
                UltimoQTESuperado = exitoQTE;

                float probFinal = probabilidad + (exitoQTE ? GetBonusQTE() : 0f);
                Resolver(probFinal, arma, indiceInventario, pandillero, comprador,
                         inventario, dinero, alTerminar);
            }, tipoElegido);
        }
        else
        {
            Resolver(probabilidad, arma, indiceInventario, pandillero, comprador,
                     inventario, dinero, alTerminar);
        }
    }

    private void Resolver(float probabilidad,
                          Item arma,
                          int indiceOriginal,
                          PandilleroNPC pandillero,
                          CompradorArmasNPC comprador,
                          Inventario inventario,
                          PlayerDinero dinero,
                          Action<Resultado> alTerminar)
    {
        probabilidad = Mathf.Clamp01(probabilidad);

        // El inventario pudo cambiar durante el minijuego: buscamos el arma por referencia
        int indice = BuscarIndice(inventario, arma, indiceOriginal);

        if (indice < 0)
        {
            alTerminar?.Invoke(Resultado.Cancelada);
            return;
        }

        bool exito = UnityEngine.Random.value <= probabilidad;

        Debug.Log($"[Venta] {arma.name} | prob final {probabilidad:P0} | " +
                  (exito ? "ACEPTADA" : "RECHAZADA"));

        if (!exito)
        {
            pandillero?.RegistrarFallo();
            Reproducir(clipVentaFallida, inventario.transform.position);
            alTerminar?.Invoke(Resultado.Rechazada);
            return;
        }

        bool vendida = comprador.ComprarArma(indice, inventario, dinero);

        if (vendida)
        {
            pandillero?.RegistrarCompra();
            Reproducir(clipVentaExitosa, inventario.transform.position);
            alTerminar?.Invoke(Resultado.Exito);
        }
        else
        {
            alTerminar?.Invoke(Resultado.Cancelada);
        }
    }

    private static int BuscarIndice(Inventario inventario, Item arma, int indiceEsperado)
    {
        if (inventario.GetItemAt(indiceEsperado) == arma) return indiceEsperado;

        var items = inventario.GetItemsInInventory();
        for (int i = 0; i < items.Count; i++)
            if (items[i] == arma) return i;

        return -1;
    }

    // ── Policía ───────────────────────────────────────────────────────────────
    private void AlertarPoliciasCercanos(Transform jugador)
    {
        if (jugador == null) return;

        PoliciaNPC[] policias = FindObjectsOfType<PoliciaNPC>();

        foreach (PoliciaNPC policia in policias)
        {
            if (policia == null || !policia.enabled) continue;

            float dist = Vector3.Distance(policia.transform.position, jugador.position);
            if (dist > radioDeteccionPolicia) continue;

            policia.PresenciarVenta(jugador, requiereLineaDeVision);
        }
    }

    private static void Reproducir(AudioClip clip, Vector3 pos)
    {
        if (clip != null) AudioSource.PlayClipAtPoint(clip, pos);
    }
}
