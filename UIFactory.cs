using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

/// <summary>
/// Utilidades para construir UI (Canvas de verdad, no OnGUI) desde código.
/// La usan QTEUI, MensajeNPCUI, ArrestoUI y los efectos de viñeta.
///
/// Todo lo que crea es UI normal de Unity, así que después puedes entrar a la
/// jerarquía en Play Mode, ver cómo quedó y sustituirlo por tu propio arte
/// asignando las referencias en el Inspector.
/// </summary>
public static class UIFactory
{
    public static Font FuenteBase => Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

    // ── Canvas ────────────────────────────────────────────────────────────────
    public static Canvas CrearCanvas(string nombre, int sortingOrder, bool conRaycaster = true)
    {
        GameObject go = new GameObject(nombre, typeof(RectTransform));

        Canvas canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortingOrder;

        CanvasScaler scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        if (conRaycaster)
        {
            go.AddComponent<GraphicRaycaster>();
            AvisarSiFaltaEventSystem();
        }

        return canvas;
    }

    /// <summary>
    /// No crea el EventSystem a propósito: dependiendo de si usas el Input System
    /// nuevo o el viejo hace falta un módulo distinto. Solo avisa si falta.
    /// </summary>
    public static void AvisarSiFaltaEventSystem()
    {
        if (Object.FindObjectOfType<EventSystem>() == null)
            Debug.LogWarning("UIFactory: no hay EventSystem en la escena. " +
                             "Los botones no responderán. Crea uno con " +
                             "GameObject > UI > Event System.");
    }

    // ── Contenedores ──────────────────────────────────────────────────────────
    public static GameObject Vacio(string nombre, Transform padre)
    {
        GameObject go = new GameObject(nombre, typeof(RectTransform));
        go.transform.SetParent(padre, false);
        return go;
    }

    /// <summary>Imagen que ocupa todo el padre.</summary>
    public static Image ImagenEstirada(string nombre, Transform padre, Color color)
    {
        GameObject go = Vacio(nombre, padre);
        Estirar(go.GetComponent<RectTransform>());

        Image img = go.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    /// <summary>Imagen con tamaño y ancla propios.</summary>
    public static Image Imagen(string nombre, Transform padre, Color color,
                               Vector2 anchorMin, Vector2 anchorMax,
                               Vector2 offsetMin, Vector2 offsetMax)
    {
        GameObject go = Vacio(nombre, padre);
        SetRect(go.GetComponent<RectTransform>(), anchorMin, anchorMax, offsetMin, offsetMax);

        Image img = go.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    /// <summary>Panel centrado de tamaño fijo (en píxeles de la resolución de referencia).</summary>
    public static Image PanelCentrado(string nombre, Transform padre, Color color,
                                      float ancho, float alto, Vector2 posicion)
    {
        GameObject go = Vacio(nombre, padre);

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(ancho, alto);
        rt.anchoredPosition = posicion;

        Image img = go.AddComponent<Image>();
        img.color = color;
        return img;
    }

    // ── Texto ─────────────────────────────────────────────────────────────────
    public static Text Texto(string nombre, Transform padre, string contenido,
                             int tamano, TextAnchor alineacion, Color color,
                             FontStyle estilo = FontStyle.Normal)
    {
        GameObject go = Vacio(nombre, padre);
        Estirar(go.GetComponent<RectTransform>());

        Text t = go.AddComponent<Text>();
        t.text = contenido;
        t.font = FuenteBase;
        t.fontSize = tamano;
        t.alignment = alineacion;
        t.color = color;
        t.fontStyle = estilo;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        return t;
    }

    public static Text TextoEn(string nombre, Transform padre, string contenido,
                               int tamano, TextAnchor alineacion, Color color,
                               Vector2 anchorMin, Vector2 anchorMax,
                               Vector2 offsetMin, Vector2 offsetMax,
                               FontStyle estilo = FontStyle.Normal)
    {
        Text t = Texto(nombre, padre, contenido, tamano, alineacion, color, estilo);
        SetRect(t.rectTransform, anchorMin, anchorMax, offsetMin, offsetMax);
        return t;
    }

    // ── Botón ─────────────────────────────────────────────────────────────────
    public static Button Boton(string nombre, Transform padre, string texto,
                               Color fondo, int tamanoTexto = 22)
    {
        GameObject go = Vacio(nombre, padre);

        Image img = go.AddComponent<Image>();
        img.color = fondo;

        Button btn = go.AddComponent<Button>();
        btn.targetGraphic = img;

        ColorBlock colores = btn.colors;
        colores.normalColor = Color.white;
        colores.highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1f);
        colores.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
        colores.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.6f);
        btn.colors = colores;

        Texto("Text", go.transform, texto, tamanoTexto, TextAnchor.MiddleCenter, Color.white,
              FontStyle.Bold);

        return btn;
    }

    // ── Rects ─────────────────────────────────────────────────────────────────
    public static RectTransform Estirar(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        return rt;
    }

    public static void SetRect(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax,
                               Vector2 offsetMin, Vector2 offsetMax)
    {
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = offsetMin;
        rt.offsetMax = offsetMax;
    }

    /// <summary>Coloca un rect horizontalmente entre dos fracciones (0..1) del padre.</summary>
    public static void SetTramoHorizontal(RectTransform rt, float desde, float hasta)
    {
        rt.anchorMin = new Vector2(Mathf.Clamp01(desde), 0f);
        rt.anchorMax = new Vector2(Mathf.Clamp01(hasta), 1f);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    /// <summary>Coloca un rect fino centrado en una fracción horizontal (0..1) del padre.</summary>
    public static void SetPosicionHorizontal(RectTransform rt, float fraccion, float ancho)
    {
        rt.anchorMin = new Vector2(Mathf.Clamp01(fraccion), 0f);
        rt.anchorMax = new Vector2(Mathf.Clamp01(fraccion), 1f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(ancho, rt.sizeDelta.y);
        rt.anchoredPosition = Vector2.zero;
    }

    // ── Sprites generados ─────────────────────────────────────────────────────
    /// <summary>
    /// Sprite radial para la viñeta: transparente en el centro, opaco en los bordes.
    /// Se tiñe con Image.color, así que puedes usarlo en negro, rojo, azul...
    /// </summary>
    public static Sprite SpriteVineta(int resolucion = 256, float radioInterior = 0.30f,
                                      float dureza = 1.4f)
    {
        Texture2D tex = new Texture2D(resolucion, resolucion, TextureFormat.ARGB32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };

        Vector2 centro = new Vector2(0.5f, 0.5f);
        float maxDist = 0.7071f; // distancia del centro a la esquina

        for (int y = 0; y < resolucion; y++)
        {
            for (int x = 0; x < resolucion; x++)
            {
                Vector2 uv = new Vector2(x / (float)(resolucion - 1), y / (float)(resolucion - 1));
                float d = Vector2.Distance(uv, centro) / maxDist;

                float a = Mathf.InverseLerp(radioInterior, 1f, d);
                a = Mathf.Pow(Mathf.Clamp01(a), dureza);

                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }

        tex.Apply();

        return Sprite.Create(tex, new Rect(0f, 0f, resolucion, resolucion),
                             new Vector2(0.5f, 0.5f), 100f, 0u, SpriteMeshType.FullRect);
    }
}
