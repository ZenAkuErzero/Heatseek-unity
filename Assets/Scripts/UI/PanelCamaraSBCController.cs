using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Panel de mantenimiento y estado de la Cámara SBC.</summary>
public sealed class PanelCamaraSBCController : MonoBehaviour
{
    [SerializeField] private CamaraSBC camara;
    [SerializeField] private Button botonLimpiar;
    [SerializeField] private Button botonReciclar;
    [SerializeField] private TMP_Text textoOpacidad;
    [SerializeField] private TMP_Text textoCobertura;
    [SerializeField] private Slider indicadorOpacidad;

    private void Awake()
    {
        if (camara == null) camara = FindAnyObjectByType<CamaraSBC>();
    }

    public void Configurar(CamaraSBC fuente, Button limpiar, Button reciclar, TMP_Text opacidad, TMP_Text cobertura)
    {
        camara = fuente; botonLimpiar = limpiar; botonReciclar = reciclar; textoOpacidad = opacidad; textoCobertura = cobertura;
        Conectar();
        ActualizarEstado(camara != null ? camara.opacidad : 0f, camara != null ? camara.RadioCobertura : 0f);
    }

    public static void CrearPanelAutomatico(Canvas canvas, Transform padre = null)
    {
        if (FindAnyObjectByType<PanelCamaraSBCController>() != null || canvas == null) return;
        var panel = new GameObject("Panel Cámara SBC", typeof(RectTransform), typeof(Image)); panel.transform.SetParent(padre != null ? padre : canvas.transform, false);
        var rect = panel.GetComponent<RectTransform>();
        rect.anchorMin = padre != null ? new Vector2(0.65f, 0.70f) : new Vector2(0.70f, 0.55f);
        rect.anchorMax = padre != null ? new Vector2(0.96f, 0.88f) : new Vector2(0.98f, 0.88f);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        panel.GetComponent<Image>().color = new Color(0.035f, 0.09f, 0.15f, 0.93f);
        TMP_Text titulo = CrearTexto(panel.transform, "Cámara térmica SBC", 18, new Vector2(0.04f, 0.72f), new Vector2(0.96f, 0.98f));
        TMP_Text opacidad = CrearTexto(panel.transform, "Opacidad: 0%", 15, new Vector2(0.04f, 0.40f), new Vector2(0.49f, 0.68f));
        TMP_Text cobertura = CrearTexto(panel.transform, "Cobertura: 0 m", 15, new Vector2(0.51f, 0.40f), new Vector2(0.96f, 0.68f));
        Button limpiar = CrearBoton(panel.transform, "Limpiar lente", new Vector2(0.04f, 0.06f), new Vector2(0.48f, 0.36f));
        Button reciclar = CrearBoton(panel.transform, "Reciclar", new Vector2(0.52f, 0.06f), new Vector2(0.96f, 0.36f));
        var controlador = panel.AddComponent<PanelCamaraSBCController>();
        controlador.Configurar(FindAnyObjectByType<CamaraSBC>(), limpiar, reciclar, opacidad, cobertura);
    }

    private void Conectar()
    {
        if (botonLimpiar != null) { botonLimpiar.onClick.RemoveListener(Limpiar); botonLimpiar.onClick.AddListener(Limpiar); }
        if (botonReciclar != null) { botonReciclar.onClick.RemoveListener(Reciclar); botonReciclar.onClick.AddListener(Reciclar); }
        if (camara != null) { camara.OnEstadoActualizado -= ActualizarEstado; camara.OnEstadoActualizado += ActualizarEstado; }
    }

    private static TMP_Text CrearTexto(Transform padre, string inicial, int tamano, Vector2 min, Vector2 max)
    {
        var objeto = new GameObject(inicial, typeof(RectTransform), typeof(TextMeshProUGUI)); objeto.transform.SetParent(padre, false);
        var rect = objeto.GetComponent<RectTransform>(); rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = rect.offsetMax = Vector2.zero;
        var texto = objeto.GetComponent<TextMeshProUGUI>(); texto.text = inicial; texto.fontSize = tamano * 1.08f; texto.fontSizeMin = Mathf.Max(9, tamano * 0.8f); texto.fontSizeMax = tamano * 1.08f; texto.enableAutoSizing = true; texto.color = Color.white; texto.alignment = TextAlignmentOptions.Center; texto.textWrappingMode = TextWrappingModes.Normal; texto.overflowMode = TextOverflowModes.Ellipsis;
        return texto;
    }

    private static Button CrearBoton(Transform padre, string etiqueta, Vector2 min, Vector2 max)
    {
        var objeto = new GameObject(etiqueta, typeof(RectTransform), typeof(Image), typeof(Button)); objeto.transform.SetParent(padre, false);
        var rect = objeto.GetComponent<RectTransform>(); rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = rect.offsetMax = Vector2.zero;
        objeto.GetComponent<Image>().color = new Color(0.05f, 0.36f, 0.52f, 1f);
        TMP_Text texto = CrearTexto(objeto.transform, etiqueta, 14, new Vector2(0.04f, 0.05f), new Vector2(0.96f, 0.95f));
        texto.fontSizeMin = 10; texto.fontSizeMax = 15;
        return objeto.GetComponent<Button>();
    }

    private void OnEnable()
    {
        if (botonLimpiar != null) botonLimpiar.onClick.AddListener(Limpiar);
        if (botonReciclar != null) botonReciclar.onClick.AddListener(Reciclar);
        if (camara != null) camara.OnEstadoActualizado += ActualizarEstado;
        ActualizarEstado(camara != null ? camara.opacidad : 0f, camara != null ? camara.RadioCobertura : 0f);
    }

    private void OnDisable()
    {
        if (botonLimpiar != null) botonLimpiar.onClick.RemoveListener(Limpiar);
        if (botonReciclar != null) botonReciclar.onClick.RemoveListener(Reciclar);
        if (camara != null) camara.OnEstadoActualizado -= ActualizarEstado;
    }

    private void Limpiar() => camara?.LimpiarLente();
    private void Reciclar() => camara?.Desmantelar();

    private void ActualizarEstado(float opacidad, float radio)
    {
        float porcentaje = Mathf.Clamp01(opacidad) * 100f;
        if (textoOpacidad != null) textoOpacidad.text = $"Opacidad: {porcentaje:0}%";
        if (textoCobertura != null) textoCobertura.text = $"Cobertura: {radio:0.0} m";
        if (indicadorOpacidad != null) indicadorOpacidad.value = porcentaje / 100f;
    }
}
