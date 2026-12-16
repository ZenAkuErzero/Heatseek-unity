using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Panel de lectura térmica, severidad y tendencia de 24 horas.</summary>
public sealed class InterfazTermicaUI : MonoBehaviour
{
    [Header("Fuentes")]
    [SerializeField] private CamaraSBC camara;
    [SerializeField] private Casilla casillaSeleccionada;
    [SerializeField] private Planta plantaSeleccionada;
    [SerializeField] private AtmosphericManager clima;
    [SerializeField] private RegistroBD registro;

    [Header("Presentación")]
    [SerializeField] private GameObject panel;
    [SerializeField] private TMP_Text textoCasilla;
    [SerializeField] private TMP_Text textoEHC;
    [SerializeField] private TMP_Text textoSeveridad;
    [SerializeField] private TMP_Text textoAmbiente;
    [SerializeField] private Image indicadorSeveridad;
    [SerializeField] private GraficaTendenciaUI grafica;
    [SerializeField] private bool abrirAlIniciar = true;
    [SerializeField, Min(1f)] private float intervaloRegistroSegundos = 60f;
    [SerializeField, Range(0f, 1f)] private float umbralAlerta = 0.45f;
    [SerializeField, Range(0f, 1f)] private float umbralCritico = 0.7f;

    [Header("Colores")]
    [SerializeField] private Color colorSaludable = new Color(0.2f, 0.75f, 0.3f);
    [SerializeField] private Color colorAlerta = new Color(1f, 0.72f, 0.1f);
    [SerializeField] private Color colorCritico = new Color(0.9f, 0.2f, 0.2f);

    private CamaraSBC _camaraSuscrita;
    private float _ultimoRegistro;
    private float _ultimoEHC;
    private bool _hayLectura;
    private bool _alertaCriticaRegistrada;
    private readonly List<float> _historialTemporal = new List<float>();

    private void Awake()
    {
        if (clima == null) clima = FindAnyObjectByType<AtmosphericManager>();
        if (registro == null) registro = FindFirstObjectByType<RegistroBD>();
    }

    private void OnEnable()
    {
        CamaraSBC.OnCamaraInstaladaGlobal += ManejarCamaraInstalada;
        VincularCamara();
    }

    private void OnDisable()
    {
        CamaraSBC.OnCamaraInstaladaGlobal -= ManejarCamaraInstalada;
        if (_camaraSuscrita != null)
        {
            _camaraSuscrita.OnLecturaPlanta -= ManejarLectura;
            _camaraSuscrita.OnCamaraInstalada -= ManejarCamaraInstalada;
        }
        _camaraSuscrita = null;
    }

    private void Start()
    {
        if (panel == null) CrearPanelAutomatico();
        if (panel != null) panel.SetActive(abrirAlIniciar);
        if (plantaSeleccionada == null && casillaSeleccionada != null)
            plantaSeleccionada = casillaSeleccionada.GetComponentInChildren<Planta>();
        VincularCamara();
        ActualizarVista();
        RegistrarSiCorresponde(force: true);
    }

    private void Update()
    {
        if (_camaraSuscrita == null || camara != _camaraSuscrita) VincularCamara();
        if (plantaSeleccionada != null && camara != null && camara.TryGetUltimaLecturaIEC(plantaSeleccionada, out float lectura))
            EstablecerLectura(lectura);
        RegistrarSiCorresponde(force: false);
    }

    public void Mostrar() { if (panel != null) panel.SetActive(true); }
    public void Ocultar() { if (panel != null) panel.SetActive(false); }

    // Permite usar la UT en la escena de muestra sin asignar a mano todos los widgets.
    private void CrearPanelAutomatico()
    {
        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null)
        {
            var canvasObjeto = new GameObject("Canvas Interfaz Térmica", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas = canvasObjeto.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObjeto.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
        }

        var panelObjeto = new GameObject("Panel Interfaz Térmica", typeof(RectTransform), typeof(Image));
        panelObjeto.transform.SetParent(canvas.transform, false);
        panel = panelObjeto;
        RectTransform panelRect = panelObjeto.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.02f, 0.05f);
        panelRect.anchorMax = new Vector2(0.36f, 0.55f);
        panelRect.offsetMin = panelRect.offsetMax = Vector2.zero;
        panelObjeto.GetComponent<Image>().color = new Color(0.035f, 0.09f, 0.15f, 0.94f);
        PanelCamaraSBCController.CrearPanelAutomatico(canvas);

        textoCasilla = CrearTexto(panelObjeto.transform, "Casilla seleccionada", 22, new Vector2(0.05f, 0.82f), new Vector2(0.95f, 0.98f));
        textoEHC = CrearTexto(panelObjeto.transform, "0.00", 42, new Vector2(0.05f, 0.55f), new Vector2(0.50f, 0.82f));
        textoSeveridad = CrearTexto(panelObjeto.transform, "Saludable", 20, new Vector2(0.52f, 0.62f), new Vector2(0.95f, 0.80f));
        textoAmbiente = CrearTexto(panelObjeto.transform, "Ambiente", 16, new Vector2(0.05f, 0.43f), new Vector2(0.95f, 0.56f));
        indicadorSeveridad = CrearImagen(panelObjeto.transform, new Vector2(0.52f, 0.55f), new Vector2(0.58f, 0.62f));
        var areaObjeto = new GameObject("Tendencia EHC 24h", typeof(RectTransform), typeof(Image));
        areaObjeto.transform.SetParent(panelObjeto.transform, false);
        RectTransform area = areaObjeto.GetComponent<RectTransform>();
        area.anchorMin = new Vector2(0.05f, 0.18f); area.anchorMax = new Vector2(0.95f, 0.42f); area.offsetMin = area.offsetMax = Vector2.zero;
        areaObjeto.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.05f);
        grafica = areaObjeto.AddComponent<GraficaTendenciaUI>();
        grafica.Configurar(area);
        TMP_Text causas = CrearTexto(panelObjeto.transform, "Causas del estrés", 12, new Vector2(0.05f, 0.08f), new Vector2(0.95f, 0.17f));
        var causaUI = panelObjeto.AddComponent<CausasEstresUI>();
        causaUI.Configurar(clima, causas);
        if (registro == null) registro = GetComponent<RegistroBD>() ?? gameObject.AddComponent<RegistroBD>();
        TMP_Text estadoConexion = CrearTexto(panelObjeto.transform, "Conexión local disponible", 10, new Vector2(0.04f, 0.01f), new Vector2(0.60f, 0.07f));
        Button guardarLocal = CrearBoton(panelObjeto.transform, "Guardar local", new Vector2(0.62f, 0.01f), new Vector2(0.78f, 0.07f));
        Button sincronizar = CrearBoton(panelObjeto.transform, "Sincronizar", new Vector2(0.80f, 0.01f), new Vector2(0.96f, 0.07f));
        guardarLocal.GetComponentInChildren<TMP_Text>().text = "Guardar local";
        sincronizar.GetComponentInChildren<TMP_Text>().text = "Sincronizar";
        var conexion = panelObjeto.AddComponent<ManejoConexion>();
        conexion.Configurar(registro, string.Empty, estadoConexion, guardarLocal, sincronizar);

        Button botonEscaneo = CrearBoton(panelObjeto.transform, "Escaneo móvil", new Vector2(0.05f, 0.43f), new Vector2(0.43f, 0.56f));
        botonEscaneo.GetComponentInChildren<TMP_Text>().text = "Modo Teléfono Móvil";
        var alternarEscaneo = botonEscaneo.gameObject.AddComponent<BotonModoMovil>();
        EstacionMovilizadaController unidadMovil = FindFirstObjectByType<EstacionMovilizadaController>();
        alternarEscaneo.Configurar(botonEscaneo, unidadMovil);
        var visorObjeto = new GameObject("Visor móvil arrastrable", typeof(RectTransform), typeof(Image), typeof(Outline));
        visorObjeto.transform.SetParent(canvas.transform, false);
        RectTransform marco = visorObjeto.GetComponent<RectTransform>();
        marco.anchorMin = marco.anchorMax = new Vector2(0.5f, 0.5f); marco.sizeDelta = new Vector2(220f, 150f); marco.anchoredPosition = Vector2.zero;
        var imagenVisor = visorObjeto.GetComponent<Image>(); imagenVisor.color = new Color(0.1f, 0.85f, 1f, 0.12f);
        visorObjeto.GetComponent<Outline>().effectColor = new Color(0.15f, 0.9f, 1f, 0.95f);
        var controlVisor = visorObjeto.AddComponent<VisorMovilUI>();
        controlVisor.Configurar(canvas.transform as RectTransform, marco, unidadMovil != null ? unidadMovil.VisorMundo : null, unidadMovil, Camera.main);
        visorObjeto.SetActive(false);
        alternarEscaneo.ConfigurarVisor(visorObjeto);

        Button desmantelarMovil = CrearBoton(canvas.transform, "Desmantelar unidad móvil", new Vector2(0.38f, 0.84f), new Vector2(0.60f, 0.91f));
        desmantelarMovil.GetComponentInChildren<TMP_Text>().text = "Desmantelar móvil";
        var controlesMoviles = panelObjeto.AddComponent<ControlesEstacionMovilUI>();
        controlesMoviles.Configurar(unidadMovil, null, null, desmantelarMovil);

        Button botonMovil = CrearBoton(panelObjeto.transform, "Modo Teléfono Móvil", new Vector2(0.62f, 0.44f), new Vector2(0.95f, 0.56f));
        TMP_Text codigo = CrearTexto(panelObjeto.transform, "", 12, new Vector2(0.45f, 0.43f), new Vector2(0.62f, 0.55f));
        var vinculo = botonMovil.gameObject.AddComponent<ModoMovilBoton>();
        vinculo.Configurar(botonMovil, codigo);
        vinculo.OnCodigoVinculacionGenerado += codigoGenerado => registro?.RegistrarVinculacionMovil(codigoGenerado);
        botonMovil.onClick.AddListener(() => { if (textoSeveridad != null && _ultimoEHC >= umbralCritico) textoSeveridad.text = "Crítico · escanea con el móvil"; });
    }

    private TMP_Text CrearTexto(Transform padre, string inicial, int tamano, Vector2 anclaMin, Vector2 anclaMax)
    {
        var objeto = new GameObject(inicial, typeof(RectTransform), typeof(TextMeshProUGUI));
        objeto.transform.SetParent(padre, false);
        var rect = objeto.GetComponent<RectTransform>(); rect.anchorMin = anclaMin; rect.anchorMax = anclaMax; rect.offsetMin = rect.offsetMax = Vector2.zero;
        var texto = objeto.GetComponent<TextMeshProUGUI>(); texto.text = inicial; texto.fontSize = tamano; texto.color = Color.white; texto.alignment = TextAlignmentOptions.MidlineLeft; texto.enableWordWrapping = true;
        return texto;
    }

    private Image CrearImagen(Transform padre, Vector2 anclaMin, Vector2 anclaMax)
    {
        var objeto = new GameObject("Indicador severidad", typeof(RectTransform), typeof(Image)); objeto.transform.SetParent(padre, false);
        var rect = objeto.GetComponent<RectTransform>(); rect.anchorMin = anclaMin; rect.anchorMax = anclaMax; rect.offsetMin = rect.offsetMax = Vector2.zero;
        return objeto.GetComponent<Image>();
    }

    private Button CrearBoton(Transform padre, string etiqueta, Vector2 anclaMin, Vector2 anclaMax)
    {
        var objeto = new GameObject(etiqueta, typeof(RectTransform), typeof(Image), typeof(Button)); objeto.transform.SetParent(padre, false);
        var rect = objeto.GetComponent<RectTransform>(); rect.anchorMin = anclaMin; rect.anchorMax = anclaMax; rect.offsetMin = rect.offsetMax = Vector2.zero;
        objeto.GetComponent<Image>().color = new Color(0.05f, 0.36f, 0.52f, 1f);
        TMP_Text texto = CrearTexto(objeto.transform, etiqueta, 14, Vector2.zero, Vector2.one); texto.alignment = TextAlignmentOptions.Center;
        return objeto.GetComponent<Button>();
    }

    public void SeleccionarCasilla(Casilla casilla)
    {
        casillaSeleccionada = casilla;
        plantaSeleccionada = casilla != null ? casilla.GetComponentInChildren<Planta>() : null;
        _alertaCriticaRegistrada = false;
        ActualizarVista();
        RegistrarSiCorresponde(force: true);
    }

    public void SeleccionarPlanta(Planta planta)
    {
        plantaSeleccionada = planta;
        ActualizarVista();
        RegistrarSiCorresponde(force: true);
    }

    private void VincularCamara()
    {
        if (camara == null) camara = FindFirstObjectByType<CamaraSBC>();
        if (camara == _camaraSuscrita) return;
        if (_camaraSuscrita != null)
        {
            _camaraSuscrita.OnLecturaPlanta -= ManejarLectura;
            _camaraSuscrita.OnCamaraInstalada -= ManejarCamaraInstalada;
        }
        _camaraSuscrita = camara;
        if (_camaraSuscrita != null)
        {
            _camaraSuscrita.OnLecturaPlanta += ManejarLectura;
            _camaraSuscrita.OnCamaraInstalada += ManejarCamaraInstalada;
        }
    }

    private void ManejarCamaraInstalada(CamaraSBC instalada)
    {
        camara = instalada;
        VincularCamara();
        Mostrar();
    }

    private void ManejarLectura(Planta planta, float iec, bool critico)
    {
        if (plantaSeleccionada == null) plantaSeleccionada = planta;
        if (planta != plantaSeleccionada) return;
        EstablecerLectura(iec);
    }

    private void EstablecerLectura(float valor)
    {
        _ultimoEHC = Mathf.Clamp01(valor);
        _hayLectura = true;
        if (_ultimoEHC >= umbralCritico && !_alertaCriticaRegistrada)
        {
            _alertaCriticaRegistrada = true;
            string idCasilla = casillaSeleccionada != null ? casillaSeleccionada.name : "sin-casilla";
            registro?.RegistrarAlerta(idCasilla, _ultimoEHC);
        }
        else if (_ultimoEHC < umbralCritico) _alertaCriticaRegistrada = false;
        ActualizarVista();
    }

    private void ActualizarVista()
    {
        if (textoCasilla != null)
            textoCasilla.text = casillaSeleccionada != null ? $"Casilla {casillaSeleccionada.name}" : "Casilla seleccionada";

        float valor = _hayLectura ? _ultimoEHC : plantaSeleccionada != null ? plantaSeleccionada.nivelDeEstres : 0f;
        SeveridadEHC severidad = SensorEHC.Clasificar(valor, umbralAlerta, umbralCritico);
        if (textoEHC != null) textoEHC.text = valor.ToString("0.00");
        if (textoSeveridad != null) textoSeveridad.text = severidad == SeveridadEHC.Critico ? "Crítico" : severidad == SeveridadEHC.Alerta ? "Alerta" : "Saludable";
        if (indicadorSeveridad != null)
            indicadorSeveridad.color = severidad == SeveridadEHC.Critico ? colorCritico : severidad == SeveridadEHC.Alerta ? colorAlerta : colorSaludable;
        if (textoAmbiente != null && clima != null)
            textoAmbiente.text = $"{clima.Temperatura:0}°C · {clima.HumedadRelativa:0}% humedad";
        ActualizarGrafica();
    }

    private void RegistrarSiCorresponde(bool force)
    {
        if (!_hayLectura && plantaSeleccionada == null) return;
        if (!force && Time.unscaledTime - _ultimoRegistro < intervaloRegistroSegundos) return;
        _ultimoRegistro = Time.unscaledTime;
        string idCasilla = casillaSeleccionada != null ? casillaSeleccionada.name : "sin-casilla";
        string idPlanta = plantaSeleccionada != null ? plantaSeleccionada.name : "sin-planta";
        _historialTemporal.Add(_hayLectura ? _ultimoEHC : plantaSeleccionada.nivelDeEstres);
        if (registro != null) registro.RegistrarLectura(idCasilla, idPlanta, _historialTemporal[_historialTemporal.Count - 1]);
        ActualizarGrafica();
    }

    private void ActualizarGrafica()
    {
        if (grafica == null) return;
        if (registro != null)
        {
            string idCasilla = casillaSeleccionada != null ? casillaSeleccionada.name : "sin-casilla";
            List<float> valores = registro.ObtenerUltimas24Horas(idCasilla).Select(x => x.ehc).ToList();
            grafica.Dibujar(valores);
        }
        else grafica.Dibujar(_historialTemporal);
    }
}
