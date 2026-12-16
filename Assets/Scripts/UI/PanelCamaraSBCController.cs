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
        if (camara == null) camara = FindFirstObjectByType<CamaraSBC>();
    }

    public void Configurar(CamaraSBC fuente, Button limpiar, Button reciclar, TMP_Text opacidad, TMP_Text cobertura)
    {
        camara = fuente; botonLimpiar = limpiar; botonReciclar = reciclar; textoOpacidad = opacidad; textoCobertura = cobertura;
        Conectar();
        ActualizarEstado(camara != null ? camara.opacidad : 0f, camara != null ? camara.RadioCobertura : 0f);
    }

    public static void CrearPanelAutomatico(Canvas canvas)
    {
        if (FindFirstObjectByType<PanelCamaraSBCController>() != null || canvas == null) return;
        var panel = new GameObject("Panel Cámara SBC", typeof(RectTransform), typeof(Image)); panel.transform.SetParent(canvas.transform, false);
        var rect = panel.GetComponent<RectTransform>(); rect.anchorMin = new Vector2(0.70f, 0.55f); rect.anchorMax = new Vector2(0.98f, 0.88f); rect.offsetMin = rect.offsetMax = Vector2.zero;
        panel.GetComponent<Image>().color = new Color(0.035f, 0.09f, 0.15f, 0.93f);
        TMP_Text titulo = CrearTexto(panel.transform, "Cámara térmica SBC", 16, new Vector2(0.04f, 0.75f), new Vector2(0.96f, 0.98f));
        TMP_Text opacidad = CrearTexto(panel.transform, "Opacidad: 0%", 14, new Vector2(0.05f, 0.56f), new Vector2(0.95f, 0.76f));
        TMP_Text cobertura = CrearTexto(panel.transform, "Cobertura: 0 m", 14, new Vector2(0.05f, 0.40f), new Vector2(0.95f, 0.58f));
        Button limpiar = CrearBoton(panel.transform, "Limpiar lente", new Vector2(0.06f, 0.20f), new Vector2(0.94f, 0.38f));
        Button reciclar = CrearBoton(panel.transform, "Reciclar", new Vector2(0.06f, 0.03f), new Vector2(0.94f, 0.19f));
        var controlador = panel.AddComponent<PanelCamaraSBCController>();
        controlador.Configurar(FindFirstObjectByType<CamaraSBC>(), limpiar, reciclar, opacidad, cobertura);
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
        var texto = objeto.GetComponent<TextMeshProUGUI>(); texto.text = inicial; texto.fontSize = tamano; texto.color = Color.white; texto.alignment = TextAlignmentOptions.Center;
        return texto;
    }

    private static Button CrearBoton(Transform padre, string etiqueta, Vector2 min, Vector2 max)
    {
        var objeto = new GameObject(etiqueta, typeof(RectTransform), typeof(Image), typeof(Button)); objeto.transform.SetParent(padre, false);
        var rect = objeto.GetComponent<RectTransform>(); rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = rect.offsetMax = Vector2.zero;
        objeto.GetComponent<Image>().color = new Color(0.05f, 0.36f, 0.52f, 1f);
        CrearTexto(objeto.transform, etiqueta, 13, Vector2.zero, Vector2.one); return objeto.GetComponent<Button>();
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
