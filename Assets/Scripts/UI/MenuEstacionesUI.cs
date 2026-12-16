using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Menú de hasta seis estaciones con acciones válidas para la casilla seleccionada.</summary>
public sealed class MenuEstacionesUI : MonoBehaviour
{
    [Serializable]
    public sealed class OpcionEstacion
    {
        public string nombre = "Estación";
        public EstructuraData estructura;
        public Button boton;
        public TMP_Text etiqueta;
    }

    [SerializeField] private SelectorCasilla selector;
    [SerializeField] private GestorDeConstruccion construccion;
    [SerializeField] private GestorDeRecursos recursos;
    [SerializeField] private ReciclajeController reciclaje;
    [SerializeField] private InterfazTermicaUI interfazTermica;
    [SerializeField] private List<OpcionEstacion> estaciones = new List<OpcionEstacion>(6);
    [SerializeField] private GameObject panelInstalacion;
    [SerializeField] private GameObject panelOcupada;
    [SerializeField] private Button botonMonitorizar;
    [SerializeField] private Button botonReciclar;
    [SerializeField] private TMP_Text textoEstadoCasilla;

    private void Awake()
    {
        if (selector == null) selector = FindFirstObjectByType<SelectorCasilla>();
        if (construccion == null) construccion = FindFirstObjectByType<GestorDeConstruccion>();
        if (recursos == null) recursos = FindFirstObjectByType<GestorDeRecursos>();
        if (reciclaje == null) reciclaje = FindFirstObjectByType<ReciclajeController>();
        if (interfazTermica == null) interfazTermica = FindFirstObjectByType<InterfazTermicaUI>();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void CrearMenuEnEscenaSiFalta()
    {
        if (FindFirstObjectByType<MenuEstacionesUI>() != null) return;
        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null)
        {
            var canvasObjeto = new GameObject("Canvas Menu de Estaciones", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas = canvasObjeto.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObjeto.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
        }
        var selectorObjeto = new GameObject("Selector de Casilla");
        selectorObjeto.transform.SetParent(canvas.transform, false);
        var selectorNuevo = selectorObjeto.AddComponent<SelectorCasilla>();
        var ui = selectorObjeto.AddComponent<MenuEstacionesUI>();
        ui.ConstruirInterfazAutomatica(canvas.transform, selectorNuevo);
    }

    private void ConstruirInterfazAutomatica(Transform padre, SelectorCasilla selectorNuevo)
    {
        selector = selectorNuevo;
        var panel = CrearPanel(padre, "Menu Interactivo de Estaciones", new Vector2(0.70f, 0.12f), new Vector2(0.98f, 0.88f), new Color(0.03f, 0.15f, 0.30f, 0.95f));
        IndicadorPuntosUI puntos = CrearTexto(panel.transform, "Ptos - 0", 20, new Vector2(0.06f, 0.88f), new Vector2(0.94f, 0.99f)).gameObject.AddComponent<IndicadorPuntosUI>();
        panelInstalacion = CrearPanel(panel.transform, "Instalación", new Vector2(0.04f, 0.39f), new Vector2(0.96f, 0.86f), new Color(0.05f, 0.24f, 0.43f, 0.94f));
        panelOcupada = CrearPanel(panel.transform, "Acciones de estación", new Vector2(0.04f, 0.39f), new Vector2(0.96f, 0.86f), new Color(0.05f, 0.24f, 0.43f, 0.94f));
        textoEstadoCasilla = CrearTexto(panel.transform, "Selecciona una casilla", 14, new Vector2(0.06f, 0.02f), new Vector2(0.94f, 0.12f));
        TMP_Text textoPuntos = puntos.GetComponent<TMP_Text>();
        puntos.Configurar(FindFirstObjectByType<GestorDeRecursos>(), textoPuntos);
        estaciones.Clear();
        EstructuraData[] datosDisponibles = Resources.FindObjectsOfTypeAll<EstructuraData>();
        for (int i = 0; i < 6; i++)
        {
            int columna = i % 2; int fila = i / 2;
            Vector2 min = new Vector2(0.05f + columna * 0.48f, 0.63f - fila * 0.31f);
            Vector2 max = min + new Vector2(0.43f, 0.27f);
            Button boton = CrearBoton(panelInstalacion.transform, min, max);
            TMP_Text etiqueta = boton.GetComponentInChildren<TMP_Text>();
            var opcion = new OpcionEstacion { nombre = $"Estación {i + 1}", estructura = i < datosDisponibles.Length ? datosDisponibles[i] : null, boton = boton, etiqueta = etiqueta };
            if (opcion.estructura == null) etiqueta.text = opcion.nombre + "\nSin configurar";
            estaciones.Add(opcion);
        }
        botonMonitorizar = CrearBoton(panelOcupada.transform, new Vector2(0.08f, 0.56f), new Vector2(0.92f, 0.86f));
        botonMonitorizar.GetComponentInChildren<TMP_Text>().text = "Monitorizar";
        botonReciclar = CrearBoton(panelOcupada.transform, new Vector2(0.08f, 0.14f), new Vector2(0.92f, 0.44f));
        botonReciclar.GetComponentInChildren<TMP_Text>().text = "Reciclar (50%)";
        ConectarAcciones();
        if (isActiveAndEnabled)
        {
            ConfigurarBotones();
            Actualizar(selector.CasillaActual);
        }
    }

    private static GameObject CrearPanel(Transform padre, string nombre, Vector2 min, Vector2 max, Color color)
    {
        var objeto = new GameObject(nombre, typeof(RectTransform), typeof(Image)); objeto.transform.SetParent(padre, false);
        RectTransform rect = objeto.GetComponent<RectTransform>(); rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = rect.offsetMax = Vector2.zero;
        objeto.GetComponent<Image>().color = color; return objeto;
    }

    private static TMP_Text CrearTexto(Transform padre, string textoInicial, int tamano, Vector2 min, Vector2 max)
    {
        var objeto = new GameObject(textoInicial, typeof(RectTransform), typeof(TextMeshProUGUI)); objeto.transform.SetParent(padre, false);
        RectTransform rect = objeto.GetComponent<RectTransform>(); rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = rect.offsetMax = Vector2.zero;
        TMP_Text texto = objeto.GetComponent<TMP_Text>(); texto.text = textoInicial; texto.fontSize = tamano; texto.color = Color.white; texto.alignment = TextAlignmentOptions.Center; return texto;
    }

    private static Button CrearBoton(Transform padre, Vector2 min, Vector2 max)
    {
        var objeto = new GameObject("Botón estación", typeof(RectTransform), typeof(Image), typeof(Button)); objeto.transform.SetParent(padre, false);
        RectTransform rect = objeto.GetComponent<RectTransform>(); rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = rect.offsetMax = Vector2.zero;
        objeto.GetComponent<Image>().color = new Color(0.025f, 0.035f, 0.05f, 1f);
        CrearTexto(objeto.transform, "Estación", 14, Vector2.zero, Vector2.one); return objeto.GetComponent<Button>();
    }

    private void ConectarAcciones()
    {
        if (botonMonitorizar != null)
        {
            botonMonitorizar.onClick.RemoveListener(Monitorizar);
            botonMonitorizar.onClick.AddListener(Monitorizar);
        }
        if (botonReciclar != null)
        {
            botonReciclar.onClick.RemoveListener(Reciclar);
            botonReciclar.onClick.AddListener(Reciclar);
        }
    }

    private void OnEnable()
    {
        if (selector != null) selector.OnCasillaCambiada += Actualizar;
        if (recursos != null) recursos.OnRecursosCambiados += ActualizarRecursos;
        ConectarAcciones();
        ConfigurarBotones();
        Actualizar(selector != null ? selector.CasillaActual : null);
    }

    private void OnDisable()
    {
        if (selector != null) selector.OnCasillaCambiada -= Actualizar;
        if (recursos != null) recursos.OnRecursosCambiados -= ActualizarRecursos;
        if (botonMonitorizar != null) botonMonitorizar.onClick.RemoveListener(Monitorizar);
        if (botonReciclar != null) botonReciclar.onClick.RemoveListener(Reciclar);
    }

    private void ConfigurarBotones()
    {
        for (int i = 0; i < estaciones.Count; i++)
        {
            OpcionEstacion opcion = estaciones[i];
            if (opcion?.boton == null) continue;
            int indice = i;
            opcion.boton.onClick.RemoveAllListeners();
            opcion.boton.onClick.AddListener(() => SeleccionarEstacion(indice));
            if (opcion.etiqueta != null && opcion.estructura != null)
                opcion.etiqueta.text = $"{opcion.nombre}\n{opcion.estructura.costoAgua} Agua / {opcion.estructura.costoEnergia} Energía";
        }
    }

    private void SeleccionarEstacion(int indice)
    {
        if (indice < 0 || indice >= estaciones.Count || construccion == null || recursos == null) return;
        EstructuraData datos = estaciones[indice].estructura;
        Casilla casilla = selector != null ? selector.CasillaActual : null;
        if (datos == null || casilla == null || !casilla.EsConstruible || !recursos.TieneRecursosSuficientes(datos.costoAgua, datos.costoEnergia)) return;
        construccion.SeleccionarEstructura(datos);
        construccion.IntentarConstruirEnCasilla(casilla);
        Actualizar(casilla);
    }

    private void Actualizar(Casilla casilla)
    {
        bool ocupada = casilla != null && casilla.EstadoActual == EstadoCasilla.Ocupada;
        bool edificable = casilla != null && casilla.EstadoActual == EstadoCasilla.Edificable;
        if (panelInstalacion != null) panelInstalacion.SetActive(edificable);
        if (panelOcupada != null) panelOcupada.SetActive(ocupada);
        if (textoEstadoCasilla != null)
            textoEstadoCasilla.text = casilla == null ? "Selecciona una casilla" : $"{casilla.name}: {casilla.EstadoActual}";

        if (botonReciclar != null) botonReciclar.interactable = ocupada;
        if (botonMonitorizar != null) botonMonitorizar.interactable = ocupada;
        ActualizarRecursos(0, 0);
    }

    private void ActualizarRecursos(int agua, int energia)
    {
        if (recursos == null) return;
        foreach (OpcionEstacion opcion in estaciones)
        {
            if (opcion?.boton == null) continue;
            bool disponible = opcion.estructura != null &&
                recursos.TieneRecursosSuficientes(opcion.estructura.costoAgua, opcion.estructura.costoEnergia);
            opcion.boton.interactable = disponible && selector != null && selector.CasillaActual != null && selector.CasillaActual.EsConstruible;
        }
    }

    private void Monitorizar()
    {
        if (interfazTermica == null || selector?.CasillaActual == null) return;
        interfazTermica.SeleccionarCasilla(selector.CasillaActual);
        interfazTermica.Mostrar();
    }

    private void Reciclar()
    {
        Casilla casilla = selector != null ? selector.CasillaActual : null;
        if (reciclaje == null || casilla == null || casilla.EstacionInstalada == null) return;
        reciclaje.SeleccionarCasillaConEstacion(casilla.gameObject, casilla.EstacionInstalada.gameObject, casilla.EstacionInstalada.CostoInicial);
        reciclaje.EjecutarReciclaje();
        Actualizar(casilla);
    }
}
