#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

// Herramienta de Editor: Tools > Sistema de Mejoras > Generar UI de Catálogo
// Crea el Canvas, el panel, la fila plantilla y el CatalogoMejorasUI ya conectado.
// Si ya existe una UI generada, la selecciona en vez de duplicarla.
public static class CatalogoMejorasUIGenerator
{
    private const string NOMBRE_PANEL = "CatalogoMejorasPanel";

    [MenuItem("Tools/Sistema de Mejoras/Generar UI de Catálogo")]
    public static void GenerarUI()
    {
        GameObject panelExistente = GameObject.Find(NOMBRE_PANEL);
        if (panelExistente != null)
        {
            Selection.activeGameObject = panelExistente;
            EditorGUIUtility.PingObject(panelExistente);
            Debug.LogWarning("Ya existe un '" + NOMBRE_PANEL + "' en la escena. Se seleccionó el existente.");
            return;
        }

        Canvas canvas = ObtenerOCrearCanvas();

        // ── Panel raíz ───────────────────────────────────────────────────────
        GameObject panel = CrearUI(NOMBRE_PANEL, canvas.transform);
        RectTransform panelRect = SetStretch(panel, Vector2.zero, Vector2.one);
        Image panelBg = panel.AddComponent<Image>();
        panelBg.color = new Color(0f, 0f, 0f, 0.75f);

        // Ventana centrada
        GameObject ventana = CrearUI("Ventana", panel.transform);
        RectTransform ventanaRect = ventana.GetComponent<RectTransform>();
        ventanaRect.anchorMin = new Vector2(0.5f, 0.5f);
        ventanaRect.anchorMax = new Vector2(0.5f, 0.5f);
        ventanaRect.sizeDelta = new Vector2(600f, 500f);
        ventanaRect.anchoredPosition = Vector2.zero;
        Image ventanaBg = ventana.AddComponent<Image>();
        ventanaBg.color = new Color(0.12f, 0.12f, 0.14f, 0.97f);

        // Header: nombre NPC + dinero
        GameObject header = CrearUI("Header", ventana.transform);
        RectTransform headerRect = header.GetComponent<RectTransform>();
        headerRect.anchorMin = new Vector2(0f, 1f);
        headerRect.anchorMax = new Vector2(1f, 1f);
        headerRect.pivot = new Vector2(0.5f, 1f);
        headerRect.sizeDelta = new Vector2(0f, 60f);
        headerRect.anchoredPosition = Vector2.zero;

        Text npcNombreText = CrearTexto("NPCNombreText", header.transform, "Nombre del NPC", 24, TextAnchor.MiddleLeft);
        SetAnchoredRect(npcNombreText.rectTransform, new Vector2(0f, 0f), new Vector2(0.6f, 1f), new Vector2(20f, 0f), Vector2.zero);

        Text dineroText = CrearTexto("DineroText", header.transform, "💰 0", 22, TextAnchor.MiddleRight);
        SetAnchoredRect(dineroText.rectTransform, new Vector2(0.6f, 0f), new Vector2(1f, 1f), Vector2.zero, new Vector2(-20f, 0f));

        // Botón cerrar
        GameObject cerrarBtnGO = CrearUI("CerrarBtn", ventana.transform);
        RectTransform cerrarRect = cerrarBtnGO.GetComponent<RectTransform>();
        cerrarRect.anchorMin = new Vector2(1f, 1f);
        cerrarRect.anchorMax = new Vector2(1f, 1f);
        cerrarRect.pivot = new Vector2(1f, 1f);
        cerrarRect.sizeDelta = new Vector2(36f, 36f);
        cerrarRect.anchoredPosition = new Vector2(-8f, -8f);
        Image cerrarImg = cerrarBtnGO.AddComponent<Image>();
        cerrarImg.color = new Color(0.6f, 0.15f, 0.15f, 1f);
        Button cerrarBtn = cerrarBtnGO.AddComponent<Button>();
        Text cerrarTxt = CrearTexto("Text", cerrarBtnGO.transform, "X", 18, TextAnchor.MiddleCenter);
        SetStretch(cerrarTxt.gameObject, Vector2.zero, Vector2.one);

        // ScrollView
        GameObject scrollGO = CrearUI("ScrollView", ventana.transform);
        RectTransform scrollRect = scrollGO.GetComponent<RectTransform>();
        scrollRect.anchorMin = new Vector2(0f, 0f);
        scrollRect.anchorMax = new Vector2(1f, 1f);
        scrollRect.offsetMin = new Vector2(15f, 15f);
        scrollRect.offsetMax = new Vector2(-15f, -70f);
        ScrollRect scroll = scrollGO.AddComponent<ScrollRect>();
        scrollGO.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.03f);
        scrollGO.AddComponent<Mask>().showMaskGraphic = true;
        scroll.horizontal = false;
        scroll.vertical = true;

        GameObject content = CrearUI("Content", scrollGO.transform);
        RectTransform contentRect = content.GetComponent<RectTransform>();
        contentRect.anchorMin = new Vector2(0f, 1f);
        contentRect.anchorMax = new Vector2(1f, 1f);
        contentRect.pivot = new Vector2(0.5f, 1f);
        contentRect.sizeDelta = new Vector2(0f, 0f);

        VerticalLayoutGroup vlg = content.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = 8f;
        vlg.padding = new RectOffset(5, 5, 5, 5);
        vlg.childControlHeight = false;
        vlg.childControlWidth = true;
        vlg.childForceExpandHeight = false;
        vlg.childForceExpandWidth = true;

        ContentSizeFitter fitter = content.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        scroll.content = contentRect;

        // Fila plantilla (queda desactivada, se instancia en runtime)
        GameObject fila = CrearFilaMejora(content.transform);
        fila.SetActive(false);

        // ── Componente controlador ───────────────────────────────────────────
        CatalogoMejorasUI controller = panel.AddComponent<CatalogoMejorasUI>();
        SerializedObject so = new SerializedObject(controller);
        so.FindProperty("panelCatalogo").objectReferenceValue = panel;
        so.FindProperty("catalogoContainer").objectReferenceValue = content.transform;
        so.FindProperty("filaMejoraPrefab").objectReferenceValue = fila;
        so.FindProperty("textoDinero").objectReferenceValue = dineroText;
        PlayerDinero dineroEnEscena = Object.FindObjectOfType<PlayerDinero>();
        if (dineroEnEscena != null)
            so.FindProperty("playerDinero").objectReferenceValue = dineroEnEscena;
        so.ApplyModifiedPropertiesWithoutUndo();

        // Cerrar botón -> CerrarCatalogo()
        UnityEditor.Events.UnityEventTools.AddPersistentListener(cerrarBtn.onClick, controller.CerrarCatalogo);

        panel.SetActive(false);

        Selection.activeGameObject = panel;
        EditorGUIUtility.PingObject(panel);
        Undo.RegisterCreatedObjectUndo(panel, "Generar UI Catálogo de Mejoras");

        Debug.Log("UI de catálogo de mejoras generada correctamente.");
    }

    // ── Fila plantilla ───────────────────────────────────────────────────────
    private static GameObject CrearFilaMejora(Transform padre)
    {
        GameObject fila = CrearUI("FilaMejoraTemplate", padre);
        LayoutElement le = fila.AddComponent<LayoutElement>();
        le.minHeight = 80f;
        le.preferredHeight = 80f;
        Image filaBg = fila.AddComponent<Image>();
        filaBg.color = new Color(1f, 1f, 1f, 0.06f);

        HorizontalLayoutGroup hlg = fila.AddComponent<HorizontalLayoutGroup>();
        hlg.padding = new RectOffset(10, 10, 8, 8);
        hlg.spacing = 12f;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = true;

        // Icono
        GameObject icono = CrearUI("IconImage", fila.transform);
        icono.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.15f);
        icono.AddComponent<LayoutElement>().preferredWidth = 64f;

        // Textos (nombre + descripción apilados)
        GameObject textos = CrearUI("Textos", fila.transform);
        textos.AddComponent<LayoutElement>().flexibleWidth = 1f;
        VerticalLayoutGroup textosVlg = textos.AddComponent<VerticalLayoutGroup>();
        textosVlg.spacing = 2f;
        textosVlg.childControlWidth = true;
        textosVlg.childControlHeight = true;
        textosVlg.childForceExpandWidth = true;
        textosVlg.childForceExpandHeight = false;

        Text nombreText = CrearTexto("NombreText", textos.transform, "Nombre Mejora", 18, TextAnchor.MiddleLeft);
        nombreText.fontStyle = FontStyle.Bold;
        nombreText.gameObject.AddComponent<LayoutElement>().preferredHeight = 24f;

        Text descText = CrearTexto("DescripcionText", textos.transform, "Descripción de la mejora.", 14, TextAnchor.UpperLeft);
        descText.gameObject.AddComponent<LayoutElement>().preferredHeight = 36f;

        // Precio
        Text precioText = CrearTexto("PrecioText", fila.transform, "$0", 18, TextAnchor.MiddleCenter);
        precioText.gameObject.AddComponent<LayoutElement>().preferredWidth = 80f;

        // Botón comprar
        GameObject comprarBtnGO = CrearUI("ComprarBtn", fila.transform);
        comprarBtnGO.AddComponent<LayoutElement>().preferredWidth = 110f;
        Image comprarImg = comprarBtnGO.AddComponent<Image>();
        comprarImg.color = new Color(0.2f, 0.55f, 0.25f, 1f);
        comprarBtnGO.AddComponent<Button>();
        Text comprarTxt = CrearTexto("Text", comprarBtnGO.transform, "Comprar", 16, TextAnchor.MiddleCenter);
        SetStretch(comprarTxt.gameObject, Vector2.zero, Vector2.one);

        return fila;
    }

    // ── Utilidades ───────────────────────────────────────────────────────────
    private static Canvas ObtenerOCrearCanvas()
    {
        Canvas canvas = Object.FindObjectOfType<Canvas>();
        if (canvas != null) return canvas;

        GameObject canvasGO = new GameObject("Canvas", typeof(RectTransform));
        canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvasGO.AddComponent<CanvasScaler>();
        canvasGO.AddComponent<GraphicRaycaster>();

        if (Object.FindObjectOfType<EventSystem>() == null)
        {
            GameObject es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();
        }

        Undo.RegisterCreatedObjectUndo(canvasGO, "Crear Canvas");
        return canvas;
    }

    private static GameObject CrearUI(string nombre, Transform padre)
    {
        GameObject go = new GameObject(nombre, typeof(RectTransform));
        go.transform.SetParent(padre, false);
        return go;
    }

    private static RectTransform SetStretch(GameObject go, Vector2 min, Vector2 max)
    {
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        return rect;
    }

    private static void SetAnchoredRect(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
    }

    private static Text CrearTexto(string nombre, Transform padre, string contenido, int tamano, TextAnchor alineacion)
    {
        GameObject go = CrearUI(nombre, padre);
        Text text = go.AddComponent<Text>();
        text.text = contenido;
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = tamano;
        text.alignment = alineacion;
        text.color = Color.white;
        return text;
    }
}
#endif
