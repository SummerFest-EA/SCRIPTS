using UnityEngine;

/// <summary>
/// Tipos de NPC que existen en la ciudad.
/// </summary>
public enum TipoNPC
{
    Peaton,
    Pandillero,
    Policia
}

/// <summary>
/// Marca a qué tipo pertenece un NPC y aplica su diferenciación visual / sonora.
/// El NPCSpawner lo agrega y configura automáticamente al instanciar cada NPC.
///
/// La forma IDEAL de diferenciarlos es usar prefabs distintos (con skins distintas)
/// en el NPCSpawner. El tintado y el marcador son un plan B rápido para cuando
/// todavía usas el mismo modelo para todos.
/// </summary>
public class IdentidadNPC : MonoBehaviour
{
    [Header("Tipo")]
    public TipoNPC tipo = TipoNPC.Peaton;

    [Header("Diferenciación visual (plan B si usas la misma skin)")]
    [Tooltip("Tiñe todos los materiales del NPC con el color identificativo.")]
    public bool tintarMateriales = false;
    public Color colorIdentificativo = Color.white;

    [Tooltip("Prefab opcional que se instancia sobre la cabeza (icono flotante, luz, aura...).")]
    public GameObject marcadorPrefab;
    public float alturaMarcador = 2.1f;

    [Header("Audio")]
    [Tooltip("Sonido que suena una vez al aparecer el NPC (opcional).")]
    public AudioClip clipAlAparecer;
    [Range(0f, 1f)] public float volumen = 0.6f;

    private GameObject marcadorInstancia;
    private bool aplicado = false;

    /// <summary>Llamado por el NPCSpawner justo después de instanciar.</summary>
    public void Configurar(TipoNPC nuevoTipo, Color color, bool tintar,
                           GameObject marcador, float altura, AudioClip clip)
    {
        tipo = nuevoTipo;
        colorIdentificativo = color;
        tintarMateriales = tintar;
        marcadorPrefab = marcador;
        alturaMarcador = altura;
        clipAlAparecer = clip;

        Aplicar();
    }

    private void Start()
    {
        if (!aplicado) Aplicar();
    }

    public void Aplicar()
    {
        aplicado = true;

        if (tintarMateriales)
            TintarRenderers();

        if (marcadorPrefab != null && marcadorInstancia == null)
        {
            marcadorInstancia = Instantiate(
                marcadorPrefab,
                transform.position + Vector3.up * alturaMarcador,
                Quaternion.identity,
                transform);
        }

        if (clipAlAparecer != null)
            AudioSource.PlayClipAtPoint(clipAlAparecer, transform.position, volumen);
    }

    private void TintarRenderers()
    {
        foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
        {
            // r.materials devuelve instancias, así que no ensucia el material original del prefab
            Material[] mats = r.materials;

            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] == null) continue;

                if (mats[i].HasProperty("_BaseColor"))       // URP / HDRP
                    mats[i].SetColor("_BaseColor", colorIdentificativo);
                else if (mats[i].HasProperty("_Color"))      // Built-in
                    mats[i].color = colorIdentificativo;
            }

            r.materials = mats;
        }
    }

    public bool EsPandillero => tipo == TipoNPC.Pandillero;
    public bool EsPolicia => tipo == TipoNPC.Policia;
}
