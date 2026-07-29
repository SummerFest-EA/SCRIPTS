using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Genera NPCs por GRUPOS. Cada grupo tiene tipo, su propia lista de prefabs (skins),
/// cantidad y ajustes propios.
///
/// CAMBIOS de esta versión:
///   · El límite de ventas se sortea POR NPC dentro de un rango (ej: entre 0 y 2),
///     ya no es el mismo número para todos.
///   · Cada pandillero puede recibir un tipo de minijuego distinto.
///   · Puede añadir automáticamente MiradaNPC (girarse hacia ti) y PresentacionNPC
///     (frases de entrada/salida) a los NPCs del grupo.
/// </summary>
public class NPCSpawner : MonoBehaviour
{
    [Serializable]
    public class GrupoNPC
    {
        [Tooltip("Solo para identificarlo en el Inspector.")]
        public string nombre = "Grupo";

        public TipoNPC tipo = TipoNPC.Peaton;

        [Tooltip("Varias skins: se elige una al azar por cada NPC generado.")]
        public List<GameObject> prefabs = new List<GameObject>();

        [Min(0)] public int cantidad = 8;

        [Header("Diferenciación (si aún no tienes skins distintas)")]
        public bool tintarMateriales = false;
        public Color colorIdentificativo = Color.white;
        public GameObject marcadorPrefab;
        public float alturaMarcador = 2.1f;
        public AudioClip clipAlAparecer;

        [Header("Solo PANDILLEROS: cuántas armas te compra CADA UNO")]
        [Tooltip("Mínimo de armas que comprará cada pandillero de este grupo.")]
        [Min(0)] public int comprasMinimasPorNPC = 0;

        [Tooltip("Máximo de armas que comprará cada pandillero. " +
                 "Se sortea un número entre el mínimo y el máximo PARA CADA NPC.")]
        [Min(0)] public int comprasMaximasPorNPC = 2;

        [Range(0.1f, 1f)] public float porcentajePago = 1f;
        [Range(-0.5f, 0.5f)] public float modificadorProbabilidad = 0f;

        [Header("Solo PANDILLEROS: minijuego")]
        [Tooltip("Activado: a cada pandillero se le asigna un minijuego al azar al aparecer. " +
                 "Desactivado: todos usan 'tipoQTEFijo' (déjalo en Aleatorio para que se " +
                 "sortee en cada intento).")]
        public bool tipoQTEDistintoPorNPC = false;
        public QTEManager.TipoQTE tipoQTEFijo = QTEManager.TipoQTE.Aleatorio;

        [Header("Interacción")]
        [Tooltip("Añade MiradaNPC: el NPC se gira hacia ti al interactuar.")]
        public bool girarHaciaElJugador = true;

        [Tooltip("Frases que se usan solo si el prefab NO trae ya un PresentacionNPC.")]
        [TextArea(1, 3)] public string[] lineasIntro;
        [TextArea(1, 3)] public string[] lineasSalida;
    }

    [Header("Grupos de NPCs")]
    public List<GrupoNPC> grupos = new List<GrupoNPC>();

    [Header("Prefab de respaldo")]
    public GameObject prefabPorDefecto;

    [Header("Área de spawn")]
    public BoxCollider spawnArea;
    public float raycastHeight = 10f;

    [Header("Waypoints")]
    public Transform[] waypoints;

    [Header("Separación")]
    public float minDistanceBetweenNPCs = 2f;

    private readonly List<GameObject> spawnedNPCs = new List<GameObject>();

    public IReadOnlyList<GameObject> NPCsGenerados => spawnedNPCs;

    // ── Unity ─────────────────────────────────────────────────────────────────
    private void Start()
    {
        if (waypoints == null || waypoints.Length < 2)
        {
            Debug.LogError("NPCSpawner: necesitas al menos 2 waypoints asignados.", this);
            return;
        }

        if (spawnArea == null)
        {
            Debug.LogError("NPCSpawner: falta asignar el Spawn Area (BoxCollider).", this);
            return;
        }

        if (grupos == null || grupos.Count == 0)
        {
            Debug.LogError("NPCSpawner: no hay grupos configurados.", this);
            return;
        }

        foreach (GrupoNPC grupo in grupos)
            SpawnGrupo(grupo);

        Debug.Log($"NPCSpawner: {spawnedNPCs.Count} NPCs generados en total.", this);
    }

    // ── Spawn ─────────────────────────────────────────────────────────────────
    private void SpawnGrupo(GrupoNPC grupo)
    {
        if (grupo == null || grupo.cantidad <= 0) return;

        int generados = 0;
        int intentos = 0;
        int maxIntentos = grupo.cantidad * 25;

        while (generados < grupo.cantidad && intentos < maxIntentos)
        {
            intentos++;

            if (!TryGetRandomNavMeshPosition(out Vector3 pos)) continue;
            if (IsTooCloseToExisting(pos)) continue;

            GameObject prefab = ElegirPrefab(grupo);
            if (prefab == null)
            {
                Debug.LogError($"NPCSpawner: el grupo '{grupo.nombre}' no tiene prefabs " +
                               "y tampoco hay Prefab Por Defecto.", this);
                return;
            }

            GameObject npc = Instantiate(prefab, pos,
                Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f));

            npc.name = $"{grupo.tipo}_{generados}";

            Configurar(npc, grupo);

            spawnedNPCs.Add(npc);
            generados++;
        }

        if (generados < grupo.cantidad)
            Debug.LogWarning($"NPCSpawner: el grupo '{grupo.nombre}' solo generó " +
                             $"{generados}/{grupo.cantidad} NPCs (¿área pequeña o sin NavMesh?).", this);
    }

    private GameObject ElegirPrefab(GrupoNPC grupo)
    {
        List<GameObject> validos = new List<GameObject>();

        if (grupo.prefabs != null)
            foreach (GameObject p in grupo.prefabs)
                if (p != null) validos.Add(p);

        if (validos.Count == 0) return prefabPorDefecto;

        return validos[UnityEngine.Random.Range(0, validos.Count)];
    }

    private void Configurar(GameObject npc, GrupoNPC grupo)
    {
        IdentidadNPC identidad = npc.GetComponent<IdentidadNPC>();
        if (identidad == null) identidad = npc.AddComponent<IdentidadNPC>();

        identidad.Configurar(grupo.tipo, grupo.colorIdentificativo, grupo.tintarMateriales,
                             grupo.marcadorPrefab, grupo.alturaMarcador, grupo.clipAlAparecer);

        ConfigurarInteraccion(npc, grupo);

        if (grupo.tipo == TipoNPC.Policia) ConfigurarPolicia(npc);
        else ConfigurarCivil(npc, grupo);
    }

    /// <summary>Mirada y frases: valen para cualquier tipo de NPC.</summary>
    private void ConfigurarInteraccion(GameObject npc, GrupoNPC grupo)
    {
        if (grupo.girarHaciaElJugador)
        {
            MiradaNPC mirada = npc.GetComponent<MiradaNPC>();
            if (mirada == null) mirada = npc.AddComponent<MiradaNPC>();
            mirada.girarAlInteractuar = true;
        }

        bool hayFrases = (grupo.lineasIntro != null && grupo.lineasIntro.Length > 0) ||
                         (grupo.lineasSalida != null && grupo.lineasSalida.Length > 0);

        if (!hayFrases) return;

        // Si el prefab ya trae sus propias frases, se respetan
        if (npc.GetComponent<PresentacionNPC>() != null) return;

        PresentacionNPC pres = npc.AddComponent<PresentacionNPC>();
        pres.lineasIntro = grupo.lineasIntro;
        pres.lineasSalida = grupo.lineasSalida;
    }

    private void ConfigurarPolicia(GameObject npc)
    {
        DesactivarSiExiste<PeatonNPC>(npc);
        DesactivarSiExiste<PandilleroNPC>(npc);
        DesactivarSiExiste<CompradorArmasNPC>(npc);
        DesactivarSiExiste<VendedorNPC>(npc);

        PoliciaNPC policia = npc.GetComponent<PoliciaNPC>();
        if (policia == null) policia = npc.AddComponent<PoliciaNPC>();

        policia.enabled = true;
        policia.Initialize(waypoints);
    }

    private void ConfigurarCivil(GameObject npc, GrupoNPC grupo)
    {
        DesactivarSiExiste<PoliciaNPC>(npc);

        PeatonNPC peaton = npc.GetComponent<PeatonNPC>();
        if (peaton == null) peaton = npc.AddComponent<PeatonNPC>();

        peaton.enabled = true;

        bool esPandillero = grupo.tipo == TipoNPC.Pandillero;

        peaton.esVendedor = esPandillero;   // compatibilidad con el campo antiguo
        peaton.Initialize(waypoints);

        PandilleroNPC pandillero = npc.GetComponent<PandilleroNPC>();
        CompradorArmasNPC comprador = npc.GetComponent<CompradorArmasNPC>();
        VendedorNPC vendedor = npc.GetComponent<VendedorNPC>();

        if (!esPandillero)
        {
            if (pandillero != null) pandillero.enabled = false;
            if (comprador != null) comprador.enabled = false;
            if (vendedor != null) vendedor.enabled = false;
            return;
        }

        if (comprador == null) comprador = npc.AddComponent<CompradorArmasNPC>();
        comprador.enabled = true;
        comprador.porcentajePago = grupo.porcentajePago;

        if (pandillero == null) pandillero = npc.AddComponent<PandilleroNPC>();
        pandillero.enabled = true;
        pandillero.nombrePandillero = "Pandillero";
        pandillero.modificadorProbabilidad = grupo.modificadorProbabilidad;
        comprador.nombreComprador = pandillero.nombrePandillero;

        // ── Límite de ventas PROPIO de este NPC ───────────────────────────────
        int min = Mathf.Min(grupo.comprasMinimasPorNPC, grupo.comprasMaximasPorNPC);
        int max = Mathf.Max(grupo.comprasMinimasPorNPC, grupo.comprasMaximasPorNPC);
        int limite = UnityEngine.Random.Range(min, max + 1);   // max incluido

        pandillero.ConfigurarLimite(limite);

        // ── Minijuego propio ──────────────────────────────────────────────────
        pandillero.tipoQTE = grupo.tipoQTEDistintoPorNPC
            ? (UnityEngine.Random.value < 0.5f ? QTEManager.TipoQTE.Barra : QTEManager.TipoQTE.Machaqueo)
            : grupo.tipoQTEFijo;

        Debug.Log($"NPCSpawner: {npc.name} compra hasta {limite} arma(s) | " +
                  $"minijuego {pandillero.tipoQTE}", npc);
    }

    private static void DesactivarSiExiste<T>(GameObject go) where T : MonoBehaviour
    {
        T comp = go.GetComponent<T>();
        if (comp != null) comp.enabled = false;
    }

    // ── Posiciones ────────────────────────────────────────────────────────────
    private bool TryGetRandomNavMeshPosition(out Vector3 result)
    {
        result = Vector3.zero;

        Bounds bounds = spawnArea.bounds;
        Vector3 randomPoint = new Vector3(
            UnityEngine.Random.Range(bounds.min.x, bounds.max.x),
            bounds.max.y + raycastHeight,
            UnityEngine.Random.Range(bounds.min.z, bounds.max.z)
        );

        if (Physics.Raycast(randomPoint, Vector3.down, out RaycastHit hit, raycastHeight * 2f))
        {
            if (NavMesh.SamplePosition(hit.point, out NavMeshHit navHit, 2f, NavMesh.AllAreas))
            {
                result = navHit.position;
                return true;
            }
        }

        return false;
    }

    private bool IsTooCloseToExisting(Vector3 pos)
    {
        foreach (GameObject npc in spawnedNPCs)
        {
            if (npc == null) continue;
            if (Vector3.Distance(npc.transform.position, pos) < minDistanceBetweenNPCs)
                return true;
        }
        return false;
    }

    // ── Gizmos ────────────────────────────────────────────────────────────────
    private void OnDrawGizmosSelected()
    {
        if (spawnArea != null)
        {
            Gizmos.color = new Color(0f, 1f, 0.5f, 0.2f);
            Gizmos.DrawCube(spawnArea.bounds.center, spawnArea.bounds.size);
            Gizmos.color = new Color(0f, 1f, 0.5f, 0.8f);
            Gizmos.DrawWireCube(spawnArea.bounds.center, spawnArea.bounds.size);
        }

        if (waypoints != null)
        {
            Gizmos.color = Color.yellow;
            foreach (Transform wp in waypoints)
            {
                if (wp == null) continue;
                Gizmos.DrawSphere(wp.position, 0.3f);
            }
        }
    }
}
