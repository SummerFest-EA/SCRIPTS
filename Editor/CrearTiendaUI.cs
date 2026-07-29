// INSTRUCCIONES:
// 1. Pon este archivo en una carpeta llamada "Editor" dentro de Assets
//    (Assets/Editor/CrearTiendaUI.cs)
// 2. En Unity aparecerá un menú nuevo: Herramientas → Crear UI Tienda
// 3. Haz click en ese menú UNA sola vez — crea todo en la jerarquía
// 4. Después puedes borrar este archivo si quieres

using UnityEngine;
using UnityEditor;
using UnityEngine.UI;

public class CrearTiendaUI : EditorWindow
{
    [MenuItem("Herramientas/Crear UI Tienda")]
    public static void Crear()
    {
        // Busca el Canvas raíz
        Canvas canvas = null;
        foreach (Canvas c in Object.FindObjectsOfType<Canvas>())
        {
            if (c.gameObject.name == "Canva_inventario")
            {
                canvas = c;
                break;
            }
        }

        if (canvas == null)
        {
            Debug.LogError("No se encontró 'Canva_inventario' en la escena. Ábrela primero.");
            return;
        }

        // ── Tienda Panel ──────────────────────────────────────────────────────
        GameObject tiendaPanel = CrearPanel("Tienda Panel", canvas.transform,
            new Vector2(0f, 0f), new Vector2(1f, 1f));
        tiendaPanel.GetComponent<Image>().color = new Color(0.1f, 0.1f, 0.1f, 0.92f);

        // ── Mitad izquierda: inventario del jugador (solo label por ahora) ───
        GameObject ladoIzq = CrearPanel("InventarioJugador", tiendaPanel.transform,
            new Vector2(0f, 0f), new Vector2(0.5f, 1f));
        ladoIzq.GetComponent<Image>().color = new Color(0.15f, 0.15f, 0.2f, 0.8f);

        GameObject labelInv = CrearTexto("LabelInventario", ladoIzq.transform, "Inventario",
            new Vector2(0f, 0.9f), new Vector2(1f, 1f), 18, TextAnchor.MiddleCenter);

        // ── Mitad derecha: catálogo del NPC ───────────────────────────────────
        GameObject ladoDer = CrearPanel("CatalogoNPC", tiendaPanel.transform,
            new Vector2(0.5f, 0f), new Vector2(1f, 1f));
        ladoDer.GetComponent<Image>().color = new Color(0.1f, 0.2f, 0.15f, 0.8f);

        GameObject labelCat = CrearTexto("LabelCatalogo", ladoDer.transform, "Tienda",
            new Vector2(0f, 0.9f), new Vector2(1f, 1f), 18, TextAnchor.MiddleCenter);

        // ── Dinero (esquina superior derecha del panel) ───────────────────────
        GameObject dineroObj = CrearTexto("DineroText", tiendaPanel.transform, "💰 0",
            new Vector2(0.75f, 0.92f), new Vector2(1f, 1f), 16, TextAnchor.MiddleCenter);

        // ── Scroll View dentro de CatalogoNPC ────────────────────────────────
        GameObject scrollObj = new GameObject("ScrollView", typeof(RectTransform), typeof(ScrollRect), typeof(Image));
        scrollObj.transform.SetParent(ladoDer.transform, false);
        RectTransform scrollRect = scrollObj.GetComponent<RectTransform>();
        scrollRect.anchorMin = new Vector2(0f, 0f);
        scrollRect.anchorMax = new Vector2(1f, 0.88f);
        scrollRect.offsetMin = new Vector2(4f, 4f);
        scrollRect.offsetMax = new Vector2(-4f, -4f);
        scrollObj.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.3f);

        // Viewport
        GameObject viewport = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(Mask));
        viewport.transform.SetParent(scrollObj.transform, false);
        RectTransform vpRect = viewport.GetComponent<RectTransform>();
        vpRect.anchorMin = Vector2.zero;
        vpRect.anchorMax = Vector2.one;
        vpRect.offsetMin = Vector2.zero;
        vpRect.offsetMax = Vector2.zero;
        viewport.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.01f);
        viewport.GetComponent<Mask>().showMaskGraphic = false;

        // Content
        GameObject content = new GameObject("Content", typeof(RectTransform));
        content.transform.SetParent(viewport.transform, false);
        RectTransform contentRect = content.GetComponent<RectTransform>();
        contentRect.anchorMin = new Vector2(0f, 1f);
        contentRect.anchorMax = new Vector2(1f, 1f);
        contentRect.pivot     = new Vector2(0.5f, 1f);
        contentRect.sizeDelta = new Vector2(0f, 0f);
        VerticalLayoutGroup vlg = content.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = 4f;
        vlg.padding = new RectOffset(4, 4, 4, 4);
        vlg.childControlHeight = false;
        vlg.childControlWidth  = true;
        vlg.childForceExpandHeight = false;
        vlg.childForceExpandWidth  = true;
        ContentSizeFitter csf = content.AddComponent<ContentSizeFitter>();
        csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        ScrollRect sr = scrollObj.GetComponent<ScrollRect>();
        sr.content    = contentRect;
        sr.viewport   = vpRect;
        sr.horizontal = false;
        sr.vertical   = true;
        sr.scrollSensitivity = 20f;

        // ── Prefab de fila (FilaItem) — se guarda como prefab en Assets ───────
        GameObject fila = CrearFilaItem(tiendaPanel.transform); // padre temporal
        fila.SetActive(false); // oculta en escena mientras no es prefab

        // Guarda como prefab
        string prefabPath = "Assets/FilaItemTienda.prefab";
        bool success;
        GameObject prefabAsset = PrefabUtility.SaveAsPrefabAsset(fila, prefabPath, out success);
        Object.DestroyImmediate(fila); // borra de la escena

        if (!success)
        {
            Debug.LogError("No se pudo guardar el prefab en " + prefabPath);
            return;
        }

        // ── Asigna TiendaUI al panel ──────────────────────────────────────────
        TiendaUI tiendaUI = tiendaPanel.AddComponent<TiendaUI>();
        tiendaUI.tiendaPanel       = tiendaPanel;
        tiendaUI.catalogoContainer = content.transform;
        tiendaUI.filaItemPrefab    = prefabAsset;
        tiendaUI.textoDinero       = dineroObj.GetComponent<Text>();

        // Marca la escena como modificada
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
            UnityEngine.SceneManagement.SceneManager.GetActiveScene());

        Debug.Log("✅ UI de tienda creada. Recuerda asignar 'inventario' y 'playerDinero' en TiendaUI si no se autodetectan.");
        Selection.activeGameObject = tiendaPanel;
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    static GameObject CrearPanel(string nombre, Transform padre, Vector2 anchorMin, Vector2 anchorMax)
    {
        GameObject go = new GameObject(nombre, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(padre, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin  = anchorMin;
        rt.anchorMax  = anchorMax;
        rt.offsetMin  = Vector2.zero;
        rt.offsetMax  = Vector2.zero;
        go.GetComponent<Image>().color = new Color(0.2f, 0.2f, 0.2f, 0.8f);
        return go;
    }

    static GameObject CrearTexto(string nombre, Transform padre,
        string texto, Vector2 anchorMin, Vector2 anchorMax,
        int fontSize, TextAnchor alignment)
    {
        GameObject go = new GameObject(nombre, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(padre, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        Text t = go.GetComponent<Text>();
        t.text      = texto;
        t.fontSize  = fontSize;
        t.alignment = alignment;
        t.color     = Color.white;
        t.font      = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        return go;
    }

    static GameObject CrearFilaItem(Transform padre)
    {
        // Contenedor de la fila
        GameObject fila = new GameObject("FilaItemTienda", typeof(RectTransform), typeof(Image));
        fila.transform.SetParent(padre, false);
        fila.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 60f);
        fila.GetComponent<Image>().color = new Color(0.25f, 0.25f, 0.3f, 0.9f);

        // Ícono
        GameObject iconObj = new GameObject("IconImage", typeof(RectTransform), typeof(Image));
        iconObj.transform.SetParent(fila.transform, false);
        RectTransform iconRect = iconObj.GetComponent<RectTransform>();
        iconRect.anchorMin  = new Vector2(0f, 0f);
        iconRect.anchorMax  = new Vector2(0f, 1f);
        iconRect.offsetMin  = new Vector2(4f, 4f);
        iconRect.offsetMax  = new Vector2(60f, -4f);
        iconObj.GetComponent<Image>().color = Color.white;

        // Nombre
        CrearTextoEnFila("NombreText", fila.transform,
            new Vector2(0.22f, 0.5f), new Vector2(0.6f, 1f), "Ítem", 14, TextAnchor.MiddleLeft);

        // Precio
        CrearTextoEnFila("PrecioText", fila.transform,
            new Vector2(0.22f, 0f), new Vector2(0.6f, 0.5f), "$0", 13, TextAnchor.MiddleLeft);

        // Stock
        CrearTextoEnFila("StockText", fila.transform,
            new Vector2(0.6f, 0f), new Vector2(0.75f, 1f), "∞", 13, TextAnchor.MiddleCenter);

        // Botón Comprar
        GameObject btnObj = new GameObject("ComprarBtn", typeof(RectTransform), typeof(Image), typeof(Button));
        btnObj.transform.SetParent(fila.transform, false);
        RectTransform btnRect = btnObj.GetComponent<RectTransform>();
        btnRect.anchorMin = new Vector2(0.76f, 0.15f);
        btnRect.anchorMax = new Vector2(0.98f, 0.85f);
        btnRect.offsetMin = Vector2.zero;
        btnRect.offsetMax = Vector2.zero;
        btnObj.GetComponent<Image>().color = new Color(0.2f, 0.6f, 0.3f, 1f);

        // Texto del botón
        GameObject btnText = new GameObject("Text", typeof(RectTransform), typeof(Text));
        btnText.transform.SetParent(btnObj.transform, false);
        RectTransform btnTextRect = btnText.GetComponent<RectTransform>();
        btnTextRect.anchorMin = Vector2.zero;
        btnTextRect.anchorMax = Vector2.one;
        btnTextRect.offsetMin = Vector2.zero;
        btnTextRect.offsetMax = Vector2.zero;
        Text bt = btnText.GetComponent<Text>();
        bt.text      = "Comprar";
        bt.fontSize  = 13;
        bt.alignment = TextAnchor.MiddleCenter;
        bt.color     = Color.white;
        bt.font      = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        return fila;
    }

    static void CrearTextoEnFila(string nombre, Transform padre,
        Vector2 anchorMin, Vector2 anchorMax, string texto, int fontSize, TextAnchor alignment)
    {
        GameObject go = new GameObject(nombre, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(padre, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        Text t = go.GetComponent<Text>();
        t.text      = texto;
        t.fontSize  = fontSize;
        t.alignment = alignment;
        t.color     = Color.white;
        t.font      = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
    }
}
