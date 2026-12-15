using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class RecursosHUD : MonoBehaviour
{
    [Header("Referencias del sistema")]
    [SerializeField] private ResourceSystemController resourceController;
    [SerializeField] private AudioSource audioSourceAlertas;
    [SerializeField] private AudioClip clipSiloCritico;
    [SerializeField] private AudioClip clipSaldoInsuficiente;

    [Header("Barra superior: Agua y Energía")]
    [SerializeField] private TMP_Text textoAgua;
    [SerializeField] private Image rellenoBarraAgua;
    [SerializeField] private TMP_Text textoEnergia;
    [SerializeField] private Image rellenoBarraEnergia;

    [Header("Medidor central del Silo")]
    [SerializeField] private TMP_Text textoPorcentajeSilo;
    [SerializeField] private Image rellenoBarraSilo;
    [SerializeField] private Color colorSiloAlto = new Color(0.2f, 0.8f, 0.3f, 1f);
    [SerializeField] private Color colorSiloMedio = new Color(0.95f, 0.8f, 0.2f, 1f);
    [SerializeField] private Color colorSiloCritico = new Color(0.9f, 0.2f, 0.2f, 1f);

    [Header("Alertas visuales")]
    [SerializeField] private GameObject panelAlertaSiloCritico;
    [SerializeField] private TMP_Text textoAlertaSiloCritico;
    [SerializeField] private GameObject panelAlertaSaldo;
    [SerializeField] private TMP_Text textoAlertaSaldo;
    [SerializeField] private float duracionAlertaSaldo = 2.5f;

    [Header("Textos flotantes")]
    [SerializeField] private TextoFlotanteUI prefabTextoFlotante;
    [SerializeField] private RectTransform contenedorTextosFlotantes;
    [SerializeField] private Color colorGananciaAgua = new Color(0.25f, 0.85f, 1f, 1f);
    [SerializeField] private Color colorReembolso = new Color(0.35f, 0.95f, 0.45f, 1f);

    private ResourceManager _manager;
    private float _temporizadorAlertaSaldo;

    private void Start()
    {
        if (resourceController == null)
        {
            resourceController = FindFirstObjectByType<ResourceSystemController>();
        }

        if (resourceController == null || resourceController.Manager == null)
        {
            Debug.LogWarning("[RecursosHUD] No se encontró ResourceSystemController o su Manager.");
            return;
        }

        _manager = resourceController.Manager;
        SuscribirEventos();
        ActualizarUI(_manager.ObtenerSnapshot());
    }

    private void OnDestroy()
    {
        DesuscribirEventos();
    }

    private void Update()
    {
        if (panelAlertaSaldo != null && panelAlertaSaldo.activeSelf && _temporizadorAlertaSaldo > 0f)
        {
            _temporizadorAlertaSaldo -= Time.deltaTime;
            if (_temporizadorAlertaSaldo <= 0f)
            {
                panelAlertaSaldo.SetActive(false);
            }
        }
    }

    private void SuscribirEventos()
    {
        if (_manager == null) return;
        _manager.OnResourcesUpdated += ActualizarUI;
        _manager.OnSiloCritico += ManejarSiloCritico;
        _manager.OnSaldoInsuficiente += ManejarSaldoInsuficiente;
        _manager.OnAguaGenerada += ManejarAguaGenerada;
        _manager.OnReembolsoAplicado += ManejarReembolso;
    }

    private void DesuscribirEventos()
    {
        if (_manager == null) return;
        _manager.OnResourcesUpdated -= ActualizarUI;
        _manager.OnSiloCritico -= ManejarSiloCritico;
        _manager.OnSaldoInsuficiente -= ManejarSaldoInsuficiente;
        _manager.OnAguaGenerada -= ManejarAguaGenerada;
        _manager.OnReembolsoAplicado -= ManejarReembolso;
    }

    private void ActualizarUI(ResourceSnapshot datos)
    {
        if (textoAgua != null)
        {
            textoAgua.text = $"{Mathf.RoundToInt(datos.agua)}/{Mathf.RoundToInt(datos.aguaMaxima)}";
        }
        if (rellenoBarraAgua != null && datos.aguaMaxima > 0f)
        {
            rellenoBarraAgua.fillAmount = Mathf.Clamp01(datos.agua / datos.aguaMaxima);
        }

        if (textoEnergia != null)
        {
            textoEnergia.text = $"{Mathf.RoundToInt(datos.energia)}/{Mathf.RoundToInt(datos.energiaMaxima)}";
        }
        if (rellenoBarraEnergia != null && datos.energiaMaxima > 0f)
        {
            rellenoBarraEnergia.fillAmount = Mathf.Clamp01(datos.energia / datos.energiaMaxima);
        }

        float porcentaje = datos.PorcentajeSilo;
        int porcentajeEntero = Mathf.RoundToInt(porcentaje * 100f);

        if (textoPorcentajeSilo != null)
        {
            textoPorcentajeSilo.text = $"{porcentajeEntero}%";
        }

        if (rellenoBarraSilo != null)
        {
            rellenoBarraSilo.fillAmount = porcentaje;
            rellenoBarraSilo.color = ObtenerColorSilo(porcentaje);
        }

        if (panelAlertaSiloCritico != null)
        {
            bool esCritico = porcentaje < 0.3f;
            panelAlertaSiloCritico.SetActive(esCritico);
            if (esCritico && textoAlertaSiloCritico != null)
            {
                textoAlertaSiloCritico.text = "¡Nivel Crítico!";
            }
        }
    }

    private Color ObtenerColorSilo(float porcentaje)
    {
        if (porcentaje > 0.6f) return colorSiloAlto;
        if (porcentaje >= 0.3f) return colorSiloMedio;
        return colorSiloCritico;
    }

    private void ManejarSiloCritico()
    {
        ReproducirAudio(clipSiloCritico);
    }

    private void ManejarSaldoInsuficiente(string motivo)
    {
        ReproducirAudio(clipSaldoInsuficiente);

        if (panelAlertaSaldo != null)
        {
            panelAlertaSaldo.SetActive(true);
            _temporizadorAlertaSaldo = duracionAlertaSaldo;
            if (textoAlertaSaldo != null)
            {
                textoAlertaSaldo.text = motivo;
            }
        }
    }

    private void ManejarAguaGenerada(float cantidad)
    {
        CrearTextoFlotante($"+{Mathf.RoundToInt(cantidad)} agua", colorGananciaAgua);
    }

    private void ManejarReembolso(float cantidad)
    {
        CrearTextoFlotante($"+50% (+{Mathf.RoundToInt(cantidad)} agua)", colorReembolso);
    }

    private void CrearTextoFlotante(string mensaje, Color color)
    {
        if (prefabTextoFlotante == null || contenedorTextosFlotantes == null) return;

        TextoFlotanteUI instancia = Instantiate(prefabTextoFlotante, contenedorTextosFlotantes);
        RectTransform rt = instancia.GetComponent<RectTransform>();
        if (rt != null)
        {
            rt.anchoredPosition = Vector2.zero;
        }
        instancia.Inicializar(mensaje, color);
    }

    private void ReproducirAudio(AudioClip clip)
    {
        if (audioSourceAlertas != null && clip != null)
        {
            audioSourceAlertas.PlayOneShot(clip);
        }
    }
}