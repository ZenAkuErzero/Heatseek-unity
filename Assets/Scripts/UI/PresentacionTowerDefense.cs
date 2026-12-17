using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using Unity.Scripting.LifecycleManagement;
using UnityEngine.UI;
using UnityEngine.InputSystem;

/// <summary>
/// Presentación de juego para el vivero: tablero legible, ruta de estrés y HUD de defensa.
/// Se crea al cargar SampleScene y mantiene el prototipo visual independiente de la lógica de dominio.
/// </summary>
[AutoStaticsCleanup]
public sealed partial class PresentacionTowerDefense : MonoBehaviour
{
    private static PresentacionTowerDefense instancia;
    private static readonly Color Fondo = new Color32(13, 25, 34, 255);
    private static readonly Color Panel = new Color32(22, 39, 49, 245);
    private static readonly Color PanelClaro = new Color32(31, 53, 62, 255);
    private static readonly Color Verde = new Color32(75, 176, 112, 255);
    private static readonly Color VerdeOscuro = new Color32(40, 108, 75, 255);
    private static readonly Color Lima = new Color32(188, 225, 119, 255);
    private static readonly Color Oro = new Color32(241, 190, 91, 255);
    private static readonly Color Agua = new Color32(91, 190, 224, 255);
    private static readonly Color Texto = new Color32(236, 242, 232, 255);
    private static readonly Color TextoSuave = new Color32(156, 177, 178, 255);

    private const int Columnas = 12;
    private const int Filas = 7;
    private readonly List<GameObject> torres = new List<GameObject>();
    private readonly HashSet<Vector2Int> ruta = new HashSet<Vector2Int>();
    private readonly List<Vector2Int> caminoCalor = new List<Vector2Int>();
    private readonly List<BolaCalorUI> bolasCalor = new List<BolaCalorUI>();
    private RectTransform raiz;
    private RectTransform tablero;
    private TMP_Text textoAgua;
    private TMP_Text textoEnergia;
    private TMP_Text textoOleada;
    private TMP_Text textoSeleccion;
    private TMP_Text textoAviso;
    private GameObject pantallaInicio;
    private GameObject panelPortada;
    private GameObject panelSeleccion;
    private GameObject panelAjustes;
    private TMP_Text textoModoSeleccionado;
    private Button botonComenzar;
    private int modoElegido = -1;
    private int mapaElegido = -1;
    private bool partidaIniciada;
    private int agua = 120;
    private int energia = 80;
    private int oleada;
    private int estructuraElegida = -1;
    private Vector2 celdaTamano;
    private GameObject panelTactico;
    private Button botonOleada;
    private bool oleadaCalorActiva;
    private int bolasPorLanzar;
    private int oleadaCalorActual;
    private float relojLanzamientoBola;
    private Action<int> alImpactarSilo;
    private const float IntervaloEntreBolasCalor = 0.9f;
    private const float VelocidadBolaCalor = 150f;

    private sealed class BolaCalorUI
    {
        public GameObject objeto;
        public int segmento;
        public float distanciaSegmento;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AlCargarEscena()
    {
        if (SceneManager.GetActiveScene().name != "SampleScene" || instancia != null) return;
        var anfitrion = new GameObject("Presentacion Tower Defense");
        DontDestroyOnLoad(anfitrion);
        instancia = anfitrion.AddComponent<PresentacionTowerDefense>();
    }

    private void Start()
    {
        // El Canvas antiguo tenía paneles de prueba superpuestos. Se conserva su lógica en escena,
        // pero ocultamos su presentación para mostrar una interfaz única y ordenada.
        foreach (Canvas canvasExistente in FindObjectsByType<Canvas>())
            canvasExistente.enabled = false;

        CrearInterfaz();
        InicializarIntegracionUT();
    }

    private void CrearInterfaz()
    {
        var lienzoObjeto = new GameObject("HUD Heatseek - Tower Defense", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var lienzo = lienzoObjeto.GetComponent<Canvas>();
        lienzo.renderMode = RenderMode.ScreenSpaceOverlay;
        lienzo.sortingOrder = 1000;
        var escalador = lienzoObjeto.GetComponent<CanvasScaler>();
        escalador.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escalador.referenceResolution = new Vector2(1920, 1080);
        escalador.matchWidthOrHeight = 0.5f;
        raiz = lienzoObjeto.GetComponent<RectTransform>();

        if (EventSystem.current == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

        CrearImagen(raiz, "Fondo", Fondo, Vector2.zero, new Vector2(1920, 1080));
        DibujarFondoAmbiental();
        CrearBarraSuperior();
        CrearTablero();
        CrearPanelLateral();
        CrearBarraConstruccion();
        CrearFlujoInicio();
    }

    private void CrearFlujoInicio()
    {
        pantallaInicio = CrearImagen(raiz, "Flujo de inicio", new Color32(8, 16, 22, 245), Vector2.zero, new Vector2(1920, 1080));
        pantallaInicio.GetComponent<Image>().raycastTarget = true;
        var portada = CrearPanel(pantallaInicio.transform, "Portada Heatseek", Vector2.zero, new Vector2(760, 560), new Color32(20, 39, 47, 255));
        panelPortada = portada;
        CrearTexto(portada.transform, "Título del juego", "HEAT SEEK", new Vector2(0, 120), new Vector2(660, 100), 64, Lima, FontStyles.Bold);
        CrearTexto(portada.transform, "Subtítulo de inicio", "PROTEGE EL VIVERO · GESTIONA EL AGUA · LEE EL CLIMA", new Vector2(0, 45), new Vector2(650, 36), 15, TextoSuave, FontStyles.Bold);
        CrearTexto(portada.transform, "Descripción de inicio", "Un vivero, una reserva de agua y un clima que no espera.\nPrepara tus estaciones antes de que llegue el calor.", new Vector2(0, -35), new Vector2(600, 72), 18, Texto);
        CrearBoton(portada.transform, "Empezar", VerdeOscuro, new Vector2(0, -145), new Vector2(300, 66), MostrarSeleccion, "EMPEZAR", 18, Texto);
        CrearBoton(portada.transform, "Ajustes inicio", PanelClaro, new Vector2(0, -230), new Vector2(210, 48), MostrarAjustes, "CONFIGURACIÓN", 12, Texto);
        CrearBoton(portada.transform, "Salir inicio", PanelClaro, new Vector2(0, -290), new Vector2(150, 40), SalirJuego, "SALIR", 11, TextoSuave);

        var seleccion = CrearPanel(pantallaInicio.transform, "Selección de partida", Vector2.zero, new Vector2(960, 670), new Color32(20, 39, 47, 255));
        panelSeleccion = seleccion;
        seleccion.SetActive(false);
        CrearTexto(seleccion.transform, "Título selección", "PREPARA LA PARTIDA", new Vector2(0, 276), new Vector2(760, 48), 30, Lima, FontStyles.Bold);
        CrearTexto(seleccion.transform, "Etiqueta modo", "ELIGE UN MODO DE JUEGO", new Vector2(0, 220), new Vector2(600, 24), 13, TextoSuave, FontStyles.Bold);
        string[] modos = { "SUPERVIVENCIA", "GESTIÓN", "ENTRENAMIENTO" };
        string[] descripciones = { "Clima severo y reserva limitada", "Equilibrio entre cultivo y recursos", "Aprende sin presión de oleadas" };
        for (int i = 0; i < modos.Length; i++)
        {
            int indice = i;
            var tarjeta = CrearBoton(seleccion.transform, "Modo " + modos[i], PanelClaro, new Vector2(-300 + i * 300, 130), new Vector2(270, 120), () => ElegirModo(indice));
            CrearTexto(tarjeta.transform, "Nombre modo", modos[i], new Vector2(0, 24), new Vector2(240, 30), 16, Texto, FontStyles.Bold);
            CrearTexto(tarjeta.transform, "Descripción modo", descripciones[i], new Vector2(0, -20), new Vector2(230, 38), 11, TextoSuave);
        }
        CrearTexto(seleccion.transform, "Etiqueta mapa", "SECTOR DISPONIBLE", new Vector2(0, 20), new Vector2(600, 24), 13, TextoSuave, FontStyles.Bold);
        string[] mapas = { "INVERNADERO A" };
        for (int i = 0; i < mapas.Length; i++)
        {
            int indice = i;
            CrearBoton(seleccion.transform, "Mapa " + mapas[i], PanelClaro, Vector2.zero + new Vector2(0, -45), new Vector2(300, 70), () => ElegirMapa(indice), mapas[i], 12, Texto);
        }
        textoModoSeleccionado = CrearTexto(seleccion.transform, "Estado de selección", "Selecciona un modo y un sector para continuar.", new Vector2(0, -125), new Vector2(700, 26), 12, TextoSuave);
        botonComenzar = CrearBoton(seleccion.transform, "Comenzar partida", VerdeOscuro, new Vector2(130, -230), new Vector2(300, 60), ComenzarPartida, "COMENZAR PARTIDA", 15, Texto).GetComponent<Button>();
        botonComenzar.interactable = false;
        CrearBoton(seleccion.transform, "Volver portada", PanelClaro, new Vector2(-230, -230), new Vector2(180, 52), VolverPortada, "VOLVER", 12, Texto);

        var ajustes = CrearPanel(pantallaInicio.transform, "Ajustes de inicio", Vector2.zero, new Vector2(680, 470), new Color32(20, 39, 47, 255));
        panelAjustes = ajustes;
        ajustes.SetActive(false);
        CrearTexto(ajustes.transform, "Título ajustes", "CONFIGURACIÓN", new Vector2(0, 175), new Vector2(520, 50), 28, Lima, FontStyles.Bold);
        CrearTexto(ajustes.transform, "Música", "MÚSICA", new Vector2(-210, 95), new Vector2(150, 24), 13, Texto, FontStyles.Bold, TextAlignmentOptions.Left);
        var musica = CrearControlSlider(ajustes.transform, "Volumen música", new Vector2(65, 95), PlayerPrefs.GetFloat("Config_VolumenMusica", 0.8f));
        musica.onValueChanged.AddListener(v => { PlayerPrefs.SetFloat("Config_VolumenMusica", v); AplicarVolumenAjustes(); });
        CrearTexto(ajustes.transform, "Efectos", "EFECTOS", new Vector2(-210, 25), new Vector2(150, 24), 13, Texto, FontStyles.Bold, TextAlignmentOptions.Left);
        var efectos = CrearControlSlider(ajustes.transform, "Volumen efectos", new Vector2(65, 25), PlayerPrefs.GetFloat("Config_VolumenEfectos", 0.8f));
        efectos.onValueChanged.AddListener(v => { PlayerPrefs.SetFloat("Config_VolumenEfectos", v); AplicarVolumenAjustes(); });
        var pantallaCompleta = CrearBoton(ajustes.transform, "Alternar pantalla completa", PanelClaro, new Vector2(0, -55), new Vector2(350, 52), AlternarPantallaCompleta, "PANTALLA COMPLETA", 12, Texto);
        CrearBoton(ajustes.transform, "Guardar y cerrar ajustes", VerdeOscuro, new Vector2(0, -145), new Vector2(250, 54), CerrarAjustes, "GUARDAR Y CERRAR", 13, Texto);
        PlayerPrefs.Save();
        Screen.fullScreen = PlayerPrefs.GetInt("Config_PantallaCompleta", Screen.fullScreen ? 1 : 0) == 1;
        AplicarVolumenAjustes();
    }

    private Slider CrearControlSlider(Transform padre, string nombre, Vector2 posicion, float valor)
    {
        var objeto = new GameObject(nombre, typeof(RectTransform), typeof(Slider));
        objeto.transform.SetParent(padre, false);
        var rect = objeto.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = posicion;
        rect.sizeDelta = new Vector2(350, 24);
        CrearImagen(objeto.transform, "Fondo", new Color32(52, 70, 77, 255), Vector2.zero, new Vector2(350, 12));
        var areaRelleno = new GameObject("Área de relleno", typeof(RectTransform));
        areaRelleno.transform.SetParent(objeto.transform, false);
        var areaRellenoRect = areaRelleno.GetComponent<RectTransform>();
        areaRellenoRect.anchorMin = Vector2.zero; areaRellenoRect.anchorMax = Vector2.one;
        areaRellenoRect.offsetMin = new Vector2(2, 2); areaRellenoRect.offsetMax = new Vector2(-2, -2);
        var relleno = CrearImagen(areaRelleno.transform, "Relleno", Lima, Vector2.zero, Vector2.zero);
        var rellenoRect = relleno.GetComponent<RectTransform>();
        rellenoRect.anchorMin = new Vector2(0, 0); rellenoRect.anchorMax = new Vector2(1, 1);
        rellenoRect.offsetMin = Vector2.zero; rellenoRect.offsetMax = Vector2.zero;
        var areaManejador = new GameObject("Área de manejador", typeof(RectTransform));
        areaManejador.transform.SetParent(objeto.transform, false);
        var areaManejadorRect = areaManejador.GetComponent<RectTransform>();
        areaManejadorRect.anchorMin = Vector2.zero; areaManejadorRect.anchorMax = Vector2.one;
        areaManejadorRect.offsetMin = new Vector2(10, 0); areaManejadorRect.offsetMax = new Vector2(-10, 0);
        var manejador = CrearImagen(areaManejador.transform, "Manejador", Texto, Vector2.zero, new Vector2(20, 26), true);
        Slider slider = objeto.GetComponent<Slider>();
        slider.minValue = 0; slider.maxValue = 1; slider.value = Mathf.Clamp01(valor);
        slider.fillRect = rellenoRect;
        slider.handleRect = manejador.GetComponent<RectTransform>();
        slider.targetGraphic = manejador.GetComponent<Image>();
        slider.direction = Slider.Direction.LeftToRight;
        return slider;
    }

    private void Update()
    {
        ActualizarOleadaCalor();
        bool escapePresionado = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
        if (escapePresionado)
        {
            if (partidaIniciada && pantallaInicio != null && pantallaInicio.activeSelf) CerrarAjustes();
            else if (partidaIniciada) AbrirAjustesDurantePartida();
            else if (panelAjustes != null && panelAjustes.activeSelf) CerrarAjustes();
            else if (panelSeleccion != null && panelSeleccion.activeSelf) VolverPortada();
        }
    }

    private void MostrarSeleccion() { panelPortada.SetActive(false); panelSeleccion.SetActive(true); }
    private void VolverPortada() { panelSeleccion.SetActive(false); panelPortada.SetActive(true); }
    private void ElegirModo(int modo) { modoElegido = modo; ActualizarValidacionInicio(); }
    private void ElegirMapa(int mapa) { mapaElegido = mapa; ActualizarValidacionInicio(); }
    private void ActualizarValidacionInicio()
    {
        botonComenzar.interactable = modoElegido >= 0 && mapaElegido >= 0;
        textoModoSeleccionado.text = botonComenzar.interactable ? "Selección lista · modo y sector confirmados." : "Selecciona un modo y un sector para continuar.";
        textoModoSeleccionado.color = botonComenzar.interactable ? Lima : TextoSuave;
    }
    private void ComenzarPartida()
    {
        if (modoElegido < 0 || mapaElegido < 0) return;
        PlayerPrefs.SetInt("Heatseek_Modo", modoElegido);
        PlayerPrefs.SetInt("Heatseek_Mapa", mapaElegido);
        PlayerPrefs.Save();
        partidaIniciada = true;
        pantallaInicio.SetActive(false);
        Time.timeScale = 1f;
    }
    private void MostrarAjustes() { panelPortada.SetActive(false); panelAjustes.SetActive(true); }
    private void CerrarAjustes()
    {
        panelAjustes.SetActive(false);
        PlayerPrefs.Save();
        if (partidaIniciada)
        {
            pantallaInicio.SetActive(false);
            Time.timeScale = 1f;
        }
        else panelPortada.SetActive(true);
    }
    private void AbrirAjustesDurantePartida()
    {
        pantallaInicio.SetActive(true);
        panelPortada.SetActive(false);
        panelSeleccion.SetActive(false);
        panelAjustes.SetActive(true);
        Time.timeScale = 0f;
    }
    private void AlternarPantallaCompleta()
    {
        bool completa = !Screen.fullScreen;
        Screen.fullScreen = completa;
        PlayerPrefs.SetInt("Config_PantallaCompleta", completa ? 1 : 0);
    }
    private void AplicarVolumenAjustes()
    {
        float musica = PlayerPrefs.GetFloat("Config_VolumenMusica", 0.8f);
        float efectos = PlayerPrefs.GetFloat("Config_VolumenEfectos", 0.8f);
        if (SettingsManager.Instance != null)
        {
            SettingsManager.Instance.CambiarVolumenMusica(musica);
            SettingsManager.Instance.CambiarVolumenEfectos(efectos);
        }
        else AudioListener.volume = Mathf.Max(musica, efectos);
    }
    private void SalirJuego()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void DibujarFondoAmbiental()
    {
        CrearImagen(raiz, "Brillo ambiental", new Color32(25, 61, 54, 255), new Vector2(-650, -280), new Vector2(690, 540), true, 0.45f);
        CrearImagen(raiz, "Brillo agua", new Color32(26, 70, 88, 255), new Vector2(760, 350), new Vector2(440, 300), true, 0.34f);
    }

    private void CrearBarraSuperior()
    {
        var barra = CrearPanel(raiz, "Barra superior", new Vector2(0, 468), new Vector2(1920, 100), Panel);
        CrearTexto(barra.transform, "Logo", "HEATSEEK", new Vector2(-780, 7), new Vector2(250, 42), 28, Lima, FontStyles.Bold, TextAlignmentOptions.Left);
        CrearTexto(barra.transform, "Subtítulo", "VIVERO  /  DEFENSA TÉRMICA", new Vector2(-780, -23), new Vector2(340, 22), 12, TextoSuave, FontStyles.Bold, TextAlignmentOptions.Left);
        textoOleada = CrearTexto(barra.transform, "Oleada", "OLEADA  01", new Vector2(-190, 0), new Vector2(200, 52), 18, Oro, FontStyles.Bold);
        CrearPíldora(barra.transform, "Agua", "◉  AGUA", "120", new Vector2(300, 0), Agua, out textoAgua);
        CrearPíldora(barra.transform, "Energía", "ϟ  ENERGÍA", "80", new Vector2(530, 0), Oro, out textoEnergia);
        CrearPíldora(barra.transform, "Silo", "▰  SILO", "100", new Vector2(750, 0), Lima, out textoSilo);
        CrearTexto(barra.transform, "Generación pasiva", "+5 / 10s", new Vector2(300, -22), new Vector2(96, 14), 9, Agua, FontStyles.Bold);
        CrearTexto(barra.transform, "Estado", "●  SISTEMA ESTABLE", new Vector2(945, 0), new Vector2(260, 42), 13, Lima, FontStyles.Bold);
    }

    private void CrearPíldora(Transform padre, string nombre, string etiqueta, string valor, Vector2 posicion, Color acento, out TMP_Text valorTexto)
    {
        var pildora = CrearPanel(padre, nombre, posicion, new Vector2(190, 60), PanelClaro, true);
        CrearTexto(pildora.transform, "Etiqueta", etiqueta, new Vector2(-49, 10), new Vector2(100, 20), 11, TextoSuave, FontStyles.Bold, TextAlignmentOptions.Left);
        valorTexto = CrearTexto(pildora.transform, "Valor", valor, new Vector2(26, -8), new Vector2(85, 29), 20, acento, FontStyles.Bold, TextAlignmentOptions.Right);
    }

    private void CrearTablero()
    {
        tablero = CrearPanel(raiz, "Tablero vivero", new Vector2(-250, 9), new Vector2(1280, 730), Panel).GetComponent<RectTransform>();
        CrearTexto(tablero, "Título tablero", "SECTOR DE CULTIVO  /  INVERNADERO A", new Vector2(-574, 329), new Vector2(520, 28), 15, Texto, FontStyles.Bold, TextAlignmentOptions.Left);
        CrearTexto(tablero, "Subtítulo tablero", "RUTA DE ESTRÉS  ·  12 × 7 PARCELAS", new Vector2(470, 329), new Vector2(330, 24), 11, TextoSuave, FontStyles.Bold, TextAlignmentOptions.Right);

        // Ruta serpenteante para comunicar la lectura típica de un tower defense.
        AgregarTramoRuta(0, 3, 3, 3);
        AgregarTramoRuta(3, 3, 3, 1);
        AgregarTramoRuta(3, 1, 6, 1);
        AgregarTramoRuta(6, 1, 6, 5);
        AgregarTramoRuta(6, 5, 9, 5);
        AgregarTramoRuta(9, 5, 9, 2);
        AgregarTramoRuta(9, 2, 11, 2);

        const float ancho = 90f;
        const float alto = 76f;
        celdaTamano = new Vector2(ancho, alto);
        float inicioX = -Columnas * ancho / 2f + ancho / 2f;
        float inicioY = Filas * alto / 2f - alto / 2f - 4f;

        for (int y = 0; y < Filas; y++)
        for (int x = 0; x < Columnas; x++)
        {
            Vector2Int coord = new Vector2Int(x, y);
            bool esRuta = ruta.Contains(coord);
            Color tono = esRuta
                ? new Color32(142, 112, 72, 255)
                : ((x + y) % 2 == 0 ? new Color32(47, 99, 69, 255) : new Color32(43, 91, 64, 255));
            var parcela = CrearBoton(tablero, $"Celda_{x}_{y}", tono,
                new Vector2(inicioX + x * ancho, inicioY - y * alto), new Vector2(ancho - 3, alto - 3), () => AlPulsarParcela(coord));
            if (esRuta)
            {
                CrearImagen(parcela.transform, "Borde ruta", new Color(0.93f, 0.72f, 0.42f, 0.42f), Vector2.zero, new Vector2(ancho - 7, 5));
            }
            else
            {
                DibujarCultivo(parcela.transform, (x * 3 + y * 7) % 4);
            }
        }

        DibujarPuntoEntrada(inicioX, inicioY);
        DibujarMeta(inicioX + (Columnas - 1) * ancho, inicioY - 2 * alto);
        ColocarTorreDecorativa(2, 5, "SBC", Agua);
        ColocarTorreDecorativa(5, 3, "SBC", Agua);
        ColocarTorreDecorativa(8, 6, "RIEGO", Lima);
        ColocarTorreDecorativa(10, 4, "SILO", Oro);
    }

    private void AgregarTramoRuta(int x1, int y1, int x2, int y2)
    {
        int pasoX = x1 == x2 ? 0 : (x2 > x1 ? 1 : -1);
        int pasoY = y1 == y2 ? 0 : (y2 > y1 ? 1 : -1);
        int x = x1, y = y1;
        while (true)
        {
            Vector2Int celda = new Vector2Int(x, y);
            ruta.Add(celda);
            if (caminoCalor.Count == 0 || caminoCalor[caminoCalor.Count - 1] != celda)
                caminoCalor.Add(celda);
            if (x == x2 && y == y2) break;
            x += pasoX;
            y += pasoY;
        }
    }

    private void DibujarCultivo(Transform padre, int variante)
    {
        Color colorHoja = variante == 0 ? Lima : (variante == 1 ? new Color32(126, 205, 126, 255) : new Color32(95, 177, 117, 255));
        CrearImagen(padre, "Tallo", new Color32(29, 66, 49, 255), new Vector2(0, -2), new Vector2(4, 19));
        CrearImagen(padre, "Hoja izquierda", colorHoja, new Vector2(-6, 5), new Vector2(13, 7), true, 0.88f);
        CrearImagen(padre, "Hoja derecha", colorHoja, new Vector2(7, 10), new Vector2(13, 7), true, 0.88f);
        CrearImagen(padre, "Brotes", new Color32(210, 226, 147, 255), new Vector2(0, 15), new Vector2(7, 7), true);
    }

    private void DibujarPuntoEntrada(float x, float y)
    {
        CrearTexto(tablero, "Entrada", "ENTRADA", new Vector2(x - 7, y - 42), new Vector2(100, 22), 10, Oro, FontStyles.Bold);
    }

    private void DibujarMeta(float x, float y)
    {
        CrearImagen(tablero, "Silo protegido", new Color32(241, 190, 91, 255), new Vector2(x, y), new Vector2(40, 40), true);
        CrearTexto(tablero, "Meta", "SILO", new Vector2(x, y - 29), new Vector2(70, 18), 9, Texto, FontStyles.Bold);
    }

    private void ColocarTorreDecorativa(int x, int y, string etiqueta, Color acento)
    {
        float ancho = celdaTamano.x, alto = celdaTamano.y;
        float inicioX = -Columnas * ancho / 2f + ancho / 2f;
        float inicioY = Filas * alto / 2f - alto / 2f - 4f;
        Vector2 punto = new Vector2(inicioX + x * ancho, inicioY - y * alto);
        CrearImagen(tablero, "Base " + etiqueta, new Color32(20, 42, 44, 255), punto, new Vector2(41, 41), true);
        CrearImagen(tablero, "Torre " + etiqueta, acento, punto + new Vector2(0, 3), new Vector2(24, 24), true);
        CrearTexto(tablero, "Etiqueta " + etiqueta, etiqueta, punto + new Vector2(0, -25), new Vector2(74, 16), 8, Texto, FontStyles.Bold);
    }

    private void CrearPanelLateral()
    {
        var panel = CrearPanel(raiz, "Panel táctico", new Vector2(625, 9), new Vector2(390, 730), Panel);
        panelTactico = panel;
        CrearTexto(panel.transform, "Encabezado táctico", "CENTRO DE CONTROL", new Vector2(0, 326), new Vector2(330, 28), 15, Texto, FontStyles.Bold, TextAlignmentOptions.Left);
        CrearTexto(panel.transform, "Subencabezado", "MONITOREO EN TIEMPO REAL", new Vector2(0, 298), new Vector2(330, 19), 10, TextoSuave, FontStyles.Bold, TextAlignmentOptions.Left);
        CrearPanel(panel.transform, "Tarjeta estrés", new Vector2(0, 221), new Vector2(330, 104), PanelClaro);
        CrearTexto(panel.transform, "Estrés hídrico", "ESTRÉS DEL CULTIVO", new Vector2(-94, 246), new Vector2(150, 18), 10, TextoSuave, FontStyles.Bold, TextAlignmentOptions.Left);
        textoEstres = CrearTexto(panel.transform, "Valor estrés", "0,18", new Vector2(-100, 210), new Vector2(125, 38), 28, Lima, FontStyles.Bold, TextAlignmentOptions.Left);
        CrearTexto(panel.transform, "Riesgo", "BAJO  ·  ESTABLE", new Vector2(85, 215), new Vector2(130, 22), 10, Lima, FontStyles.Bold);

        CrearTexto(panel.transform, "Actividad título", "ACTIVIDAD DEL SECTOR", new Vector2(0, 132), new Vector2(330, 22), 11, Texto, FontStyles.Bold, TextAlignmentOptions.Left);
        CrearPanel(panel.transform, "Actividad", new Vector2(0, 40), new Vector2(330, 145), new Color32(17, 32, 41, 255));
        CrearTexto(panel.transform, "Actividad línea uno", "✓  Dosel en condiciones óptimas", new Vector2(0, 82), new Vector2(295, 20), 10, TextoSuave, FontStyles.Normal, TextAlignmentOptions.Left);
        CrearTexto(panel.transform, "Actividad línea dos", "✓  Cámaras SBC transmitiendo", new Vector2(0, 45), new Vector2(295, 20), 10, TextoSuave, FontStyles.Normal, TextAlignmentOptions.Left);
        CrearTexto(panel.transform, "Actividad línea tres", "•  Próxima oleada en aproximación", new Vector2(0, 8), new Vector2(295, 20), 10, Oro, FontStyles.Normal, TextAlignmentOptions.Left);

        textoSeleccion = CrearTexto(panel.transform, "Selección", "SELECCIONA UNA PARCELA", new Vector2(0, -82), new Vector2(320, 22), 11, TextoSuave, FontStyles.Bold);
        textoAviso = CrearTexto(panel.transform, "Aviso", "Prepara tus estaciones antes de la oleada.", new Vector2(0, -113), new Vector2(320, 38), 10, TextoSuave);
        botonOleada = CrearBoton(panel.transform, "Iniciar oleada", VerdeOscuro, new Vector2(0, -285), new Vector2(320, 58), IniciarOleada, "INICIAR OLEADA  ▶", 16, Texto).GetComponent<Button>();
    }

    private void CrearBarraConstruccion()
    {
        var barra = CrearPanel(raiz, "Barra de estaciones", new Vector2(-250, -440), new Vector2(1280, 166), Panel);
        CrearTexto(barra.transform, "Título construcción", "ESTACIONES DISPONIBLES", new Vector2(-560, 57), new Vector2(340, 22), 12, TextoSuave, FontStyles.Bold, TextAlignmentOptions.Left);
        var definiciones = new (string nombre, string detalle, int costo, Color color)[]
        {
            ("Microaspersor", "Energía 4 · ráfaga", 12, Agua),
            ("Cámara SBC", "Agua 10 · energía 10", 10, new Color32(113, 196, 225, 255)),
            ("Centro de agua", "+5 / 10s · energía 15", 30, Lima),
            ("Estación móvil", "25 agua · +5 / 10 s", 25, Oro),
            ("Panel térmico", "Consulta el EHC y tendencia", 0, new Color32(61, 133, 142, 255)),
            ("Modo teléfono", "Escaneo manual de puntos ciegos", 0, new Color32(173, 129, 66, 255))
        };
        for (int i = 0; i < definiciones.Length; i++)
        {
            int indice = i;
            var item = definiciones[i];
            var tarjeta = CrearBoton(barra.transform, "Tarjeta " + item.nombre, PanelClaro,
                new Vector2(-510 + i * 204, -15), new Vector2(190, 100), () => ElegirEstructura(indice));
            CrearImagen(tarjeta.transform, "Acento", item.color, new Vector2(-80, 0), new Vector2(7, 73));
            CrearImagen(tarjeta.transform, "Icono estación", item.color, new Vector2(-50, 12), new Vector2(23, 23), true);
            CrearTexto(tarjeta.transform, "Nombre", item.nombre.ToUpperInvariant(), new Vector2(16, 19), new Vector2(130, 23), 11, Texto, FontStyles.Bold, TextAlignmentOptions.Left);
            CrearTexto(tarjeta.transform, "Detalle", item.detalle, new Vector2(16, -7), new Vector2(130, 20), 9, TextoSuave, FontStyles.Normal, TextAlignmentOptions.Left);
            CrearTexto(tarjeta.transform, "Costo", "◉ " + item.costo, new Vector2(37, -32), new Vector2(74, 20), 10, item.color, FontStyles.Bold, TextAlignmentOptions.Right);
        }
    }

    private void ElegirEstructura(int indice)
    {
        if (indice == 4) { estructuraElegida = -1; controladorUT?.MostrarInterfazTermica(); return; }
        if (indice == 5) { estructuraElegida = -1; controladorUT?.AlternarModoMovil(); return; }
        estructuraElegida = indice;
        NotificarEleccionEstacion(indice);
        string[] nombres = { "MICROASPERSOR", "CÁMARA SBC", "CENTRO DE AGUA", "ESTACIÓN MÓVIL", "PANEL TÉRMICO", "MODO TELÉFONO" };
        textoSeleccion.text = "COLOCAR: " + nombres[indice];
        textoSeleccion.color = Lima;
        textoAviso.text = "Elige una parcela libre para instalar la estación.";
    }

    private void AlPulsarParcela(Vector2Int coordenada)
    {
        if (controladorUT != null) { NotificarSeleccionParcela(coordenada); return; }
        if (estructuraElegida < 0)
        {
            textoSeleccion.text = "PARCELA " + (coordenada.x + 1) + " · " + (coordenada.y + 1);
            textoSeleccion.color = Texto;
            textoAviso.text = ruta.Contains(coordenada) ? "Ruta de estrés: no edificable." : "Suelo listo para una estación.";
            return;
        }
        if (ruta.Contains(coordenada))
        {
            textoAviso.text = "La ruta debe quedar libre para el flujo de estrés.";
            return;
        }
        int[] costos = { 25, 40, 60, 45 };
        if (agua < costos[estructuraElegida])
        {
            textoAviso.text = "Créditos hídricos insuficientes.";
            return;
        }
        agua -= costos[estructuraElegida];
        textoAgua.text = agua.ToString();
        string[] marcas = { "RIEGO", "SBC", "AGUA", "MÓVIL" };
        Color[] acentos = { Agua, new Color32(113, 196, 225, 255), Lima, Oro };
        float x = -Columnas * celdaTamano.x / 2f + celdaTamano.x / 2f + coordenada.x * celdaTamano.x;
        float y = Filas * celdaTamano.y / 2f - celdaTamano.y / 2f - 4f - coordenada.y * celdaTamano.y;
        var estacion = CrearPanel(tablero, "Estación instalada", new Vector2(x, y), new Vector2(45, 45), new Color32(20, 42, 44, 255), true);
        CrearImagen(estacion.transform, "Núcleo", acentos[estructuraElegida], Vector2.zero, new Vector2(25, 25), true);
        CrearTexto(estacion.transform, "Etiqueta estación", marcas[estructuraElegida], new Vector2(0, -26), new Vector2(80, 16), 8, Texto, FontStyles.Bold);
        torres.Add(estacion.gameObject);
        estructuraElegida = -1;
        textoSeleccion.text = "ESTACIÓN INSTALADA";
        textoSeleccion.color = Lima;
        textoAviso.text = "La parcela queda protegida.";
    }

    private void IniciarOleada()
    {
        if (controladorUT != null) { NotificarInicioOleada(); return; }
        oleada++;
        textoOleada.text = "OLEADA  " + oleada.ToString("00");
        textoAviso.text = "Oleada " + oleada.ToString("00") + " activa · monitoreo en curso.";
        energia = Mathf.Max(0, energia - 5);
        textoEnergia.text = energia.ToString();
        agua = Mathf.Min(150, agua + 8);
        textoAgua.text = agua.ToString();
        IniciarOleadaCalor(oleada, null);
    }

    public void IniciarOleadaCalor(int numero, Action<int> alLlegarAlSilo)
    {
        if (oleadaCalorActiva || caminoCalor.Count < 2) return;
        oleadaCalorActiva = true;
        oleadaCalorActual = numero;
        alImpactarSilo = alLlegarAlSilo;
        bolasPorLanzar = Mathf.Clamp(2 + numero, 3, 8);
        relojLanzamientoBola = IntervaloEntreBolasCalor;
        if (botonOleada != null) botonOleada.interactable = false;
        MostrarEstado($"OLEADA {numero:00} EN CAMINO", $"Se acercan {bolasPorLanzar} bolas de calor. Protege el silo.");
    }

    private void ActualizarOleadaCalor()
    {
        if (!oleadaCalorActiva) return;

        relojLanzamientoBola += Time.deltaTime;
        while (bolasPorLanzar > 0 && relojLanzamientoBola >= IntervaloEntreBolasCalor)
        {
            relojLanzamientoBola -= IntervaloEntreBolasCalor;
            CrearBolaCalor();
            bolasPorLanzar--;
        }

        for (int i = bolasCalor.Count - 1; i >= 0; i--)
        {
            BolaCalorUI bola = bolasCalor[i];
            bola.distanciaSegmento += VelocidadBolaCalor * Time.deltaTime;
            while (bola.segmento < caminoCalor.Count - 1)
            {
                Vector2 a = PosicionCeldaRuta(caminoCalor[bola.segmento]);
                Vector2 b = PosicionCeldaRuta(caminoCalor[bola.segmento + 1]);
                float largo = Vector2.Distance(a, b);
                if (bola.distanciaSegmento < largo) break;
                bola.distanciaSegmento -= largo;
                bola.segmento++;
            }

            if (bola.segmento >= caminoCalor.Count - 1)
            {
                if (bola.objeto != null) Destroy(bola.objeto);
                bolasCalor.RemoveAt(i);
                alImpactarSilo?.Invoke(oleadaCalorActual);
                continue;
            }

            Vector2 inicio = PosicionCeldaRuta(caminoCalor[bola.segmento]);
            Vector2 fin = PosicionCeldaRuta(caminoCalor[bola.segmento + 1]);
            float distancia = Vector2.Distance(inicio, fin);
            float t = distancia > 0.001f ? bola.distanciaSegmento / distancia : 1f;
            if (bola.objeto != null)
                bola.objeto.GetComponent<RectTransform>().anchoredPosition = Vector2.Lerp(inicio, fin, t);
        }

        if (bolasPorLanzar == 0 && bolasCalor.Count == 0)
        {
            oleadaCalorActiva = false;
            alImpactarSilo = null;
            if (botonOleada != null) botonOleada.interactable = true;
            if (controladorUT != null) MostrarEstado("OLEADA RESISTIDA", "El corredor quedó despejado. Puedes iniciar la siguiente oleada.");
        }
    }

    private void CrearBolaCalor()
    {
        Vector2 inicio = PosicionCeldaRuta(caminoCalor[0]);
        GameObject brillo = CrearImagen(tablero, "Resplandor de ola de calor", new Color32(255, 52, 37, 92), inicio, new Vector2(48, 48), true);
        brillo.GetComponent<Image>().raycastTarget = false;
        GameObject centro = CrearImagen(brillo.transform, "Núcleo de calor", new Color32(255, 43, 30, 255), Vector2.zero, new Vector2(28, 28), true);
        centro.GetComponent<Image>().raycastTarget = false;
        bolasCalor.Add(new BolaCalorUI { objeto = brillo, segmento = 0, distanciaSegmento = 0f });
    }

    private Vector2 PosicionCeldaRuta(Vector2Int coord)
    {
        float inicioX = -Columnas * celdaTamano.x / 2f + celdaTamano.x / 2f;
        float inicioY = Filas * celdaTamano.y / 2f - celdaTamano.y / 2f - 4f;
        return new Vector2(inicioX + coord.x * celdaTamano.x, inicioY - coord.y * celdaTamano.y);
    }

    private GameObject CrearPanel(Transform padre, string nombre, Vector2 posicion, Vector2 tamano, Color color, bool redondeado = false)
    {
        var objeto = CrearImagen(padre, nombre, color, posicion, tamano, redondeado);
        return objeto;
    }

    private GameObject CrearImagen(Transform padre, string nombre, Color color, Vector2 posicion, Vector2 tamano, bool circular = false, float alfa = 1f)
    {
        var objeto = new GameObject(nombre, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        objeto.transform.SetParent(padre, false);
        var rect = objeto.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = posicion;
        rect.sizeDelta = tamano;
        var image = objeto.GetComponent<Image>();
        image.color = new Color(color.r, color.g, color.b, color.a * alfa);
        if (circular) image.sprite = SpriteCircular();
        image.raycastTarget = false;
        return objeto;
    }

    private GameObject CrearBoton(Transform padre, string nombre, Color color, Vector2 posicion, Vector2 tamano, UnityEngine.Events.UnityAction accion, string etiqueta = null, int tamanoTexto = 12, Color? colorTexto = null)
    {
        var objeto = CrearImagen(padre, nombre, color, posicion, tamano);
        var image = objeto.GetComponent<Image>();
        image.raycastTarget = true;
        var boton = objeto.AddComponent<Button>();
        boton.targetGraphic = image;
        boton.onClick.AddListener(accion);
        var colores = boton.colors;
        colores.highlightedColor = Color.Lerp(color, Color.white, 0.13f);
        colores.pressedColor = Color.Lerp(color, Color.black, 0.2f);
        boton.colors = colores;
        if (!string.IsNullOrEmpty(etiqueta)) CrearTexto(objeto.transform, "Etiqueta", etiqueta, Vector2.zero, tamano - new Vector2(12, 8), tamanoTexto, colorTexto ?? Texto, FontStyles.Bold);
        return objeto;
    }

    private TMP_Text CrearTexto(Transform padre, string nombre, string contenido, Vector2 posicion, Vector2 tamano, float tamanoFuente, Color color, FontStyles estilo = FontStyles.Normal, TextAlignmentOptions alineacion = TextAlignmentOptions.Center)
    {
        var objeto = new GameObject(nombre, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        objeto.transform.SetParent(padre, false);
        var rect = objeto.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = posicion;
        rect.sizeDelta = tamano;
        var texto = objeto.GetComponent<TextMeshProUGUI>();
        texto.text = contenido;
        texto.font = TMP_Settings.defaultFontAsset;
        texto.fontSize = tamanoFuente * 1.1f;
        texto.color = color;
        texto.fontStyle = estilo;
        texto.alignment = alineacion;
        texto.fontSizeMin = Mathf.Max(8f, tamanoFuente * 0.82f);
        texto.fontSizeMax = tamanoFuente * 1.1f;
        texto.enableAutoSizing = true;
        texto.textWrappingMode = TextWrappingModes.Normal;
        texto.overflowMode = TextOverflowModes.Ellipsis;
        texto.raycastTarget = false;
        return texto;
    }

    private static Sprite SpriteCircular()
    {
        if (spriteCirculo != null) return spriteCirculo;
        const int tamano = 64;
        var textura = new Texture2D(tamano, tamano, TextureFormat.RGBA32, false);
        textura.filterMode = FilterMode.Bilinear;
        for (int y = 0; y < tamano; y++)
        for (int x = 0; x < tamano; x++)
        {
            float dx = x - (tamano - 1) * 0.5f;
            float dy = y - (tamano - 1) * 0.5f;
            textura.SetPixel(x, y, dx * dx + dy * dy <= tamano * tamano * 0.22f ? Color.white : Color.clear);
        }
        textura.Apply();
        spriteCirculo = Sprite.Create(textura, new Rect(0, 0, tamano, tamano), new Vector2(0.5f, 0.5f), tamano);
        return spriteCirculo;
    }

    private static Sprite spriteCirculo;
}

// Integración de las historias de usuario Heatseek.









