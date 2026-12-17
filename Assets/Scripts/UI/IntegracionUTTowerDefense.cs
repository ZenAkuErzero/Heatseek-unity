using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Conecta el HUD tower defense con economía, cuadrícula, estaciones y clima del proyecto.</summary>
public sealed class ControladorPartidaHeatseek : MonoBehaviour
{
    private PresentacionTowerDefense hud;
    private GridManager cuadricula;
    private ResourceSystemController economia;
    private AccionesRecursoJugador acciones;
    private AtmosphericManager clima;
    private InterfazTermicaUI interfazTermica;
    private readonly Dictionary<Vector2Int, Casilla> casillas = new Dictionary<Vector2Int, Casilla>();
    private readonly Dictionary<Vector2Int, Planta> plantas = new Dictionary<Vector2Int, Planta>();
    private Casilla seleccionada;
    private Vector2Int coordenadaSeleccionada;
    private int estructuraElegida = -1;
    private int numeroOleada;
    private EstacionMovilizadaController movil;
    private float relojHUD;
    private bool alertaCriticaVisible;

    public void Inicializar(PresentacionTowerDefense presentacion)
    {
        hud = presentacion;
        ResolverServicios();
        CrearCuadriculaVirtual();
        interfazTermica = FindAnyObjectByType<InterfazTermicaUI>();
        ActualizarHUD();
    }

    private void ResolverServicios()
    {
        cuadricula = GridManager.Instance != null ? GridManager.Instance : FindAnyObjectByType<GridManager>();
        if (cuadricula == null) cuadricula = new GameObject("GridManager Heatseek").AddComponent<GridManager>();
        economia = FindAnyObjectByType<ResourceSystemController>();
        if (economia == null) economia = new GameObject("Economía Heatseek").AddComponent<ResourceSystemController>();
        acciones = FindAnyObjectByType<AccionesRecursoJugador>();
        if (acciones == null) acciones = new GameObject("Acciones de recursos Heatseek").AddComponent<AccionesRecursoJugador>();
        clima = FindAnyObjectByType<AtmosphericManager>();
        if (clima == null) clima = new GameObject("Clima Heatseek").AddComponent<AtmosphericManager>();
        clima.ConfigurarCondiciones(29f, 42f, 650f, 12f);
        if (FindAnyObjectByType<AudioManager>() == null) new GameObject("Audio de alertas Heatseek").AddComponent<AudioManager>();
    }

    private void CrearCuadriculaVirtual()
    {
        for (int y = 0; y < 7; y++)
        for (int x = 0; x < 12; x++)
        {
            var coord = new Vector2Int(x, y);
            Vector3 mundo = hud.ObtenerPosicionMundoParcela(coord);
            var objeto = new GameObject($"Casilla Heatseek {x + 1}-{y + 1}");
            objeto.transform.position = mundo;
            objeto.AddComponent<BoxCollider2D>().size = new Vector2(0.8f, 0.65f);
            Casilla casilla = objeto.AddComponent<Casilla>();
            bool rutaEstres = hud.EsRutaEstres(coord);
            casilla.ConfigurarTipo(rutaEstres ? TipoCasilla.ViaDeEstres : TipoCasilla.SueloEdificable);
            cuadricula.RegistrarCasilla(objeto);
            casillas.Add(coord, casilla);

            if (!rutaEstres)
            {
                var plantaObjeto = new GameObject($"Plántula {x + 1}-{y + 1}");
                plantaObjeto.transform.position = mundo + new Vector3(0f, 0f, -0.1f);
                var renderizador = plantaObjeto.AddComponent<SpriteRenderer>();
                renderizador.enabled = false; // La representación de las hojas vive en el HUD.
                plantaObjeto.AddComponent<CircleCollider2D>().radius = 0.22f;
                Planta planta = plantaObjeto.AddComponent<Planta>();
                planta.nivelDeEstres = ((x * 17 + y * 13) % 10 == 0) ? 0.72f : 0.08f + ((x + y) % 4) * 0.07f;
                plantas.Add(coord, planta);
            }
        }
    }

    public void ElegirEstructura(int indice)
    {
        estructuraElegida = indice;
        hud.MostrarEstado("ELIGE UNA PARCELA", "Confirma sobre suelo edificable; la ruta no se puede ocupar.");
    }

    public void SeleccionarParcela(Vector2Int coord)
    {
        if (!casillas.TryGetValue(coord, out Casilla casilla)) return;
        seleccionada = casilla;
        coordenadaSeleccionada = coord;
        EstacionBase estacion = casilla.EstacionInstalada;
        if (estructuraElegida >= 0)
        {
            hud.MostrarAccionCamara(false);
            ConstruirEn(casilla, coord);
            return;
        }
        if (estacion != null)
        {
            hud.MostrarAccionReciclaje(true);
            hud.MostrarAccionCamara(estacion is CamaraSBC);
            hud.MostrarEstado($"{estacion.NombreEstacion.ToUpperInvariant()} · {coord.x + 1},{coord.y + 1}",
                $"Reembolso exacto al reciclar: agua {estacion.CalcularReembolso():0.#} · energía {estacion.CalcularReembolsoCompleto().energia:0.#}");
            ActualizarThermal(casilla);
            return;
        }
        hud.MostrarAccionReciclaje(false);
        hud.MostrarAccionCamara(false);
        hud.MostrarEstado($"PARCELA {coord.x + 1} · {coord.y + 1}", casilla.Tipo == TipoCasilla.ViaDeEstres
            ? "Ruta de estrés: el corredor debe permanecer despejado."
            : plantas.TryGetValue(coord, out Planta planta) ? $"EHC actual: {planta.nivelDeEstres:0.00}. Suelo edificable." : "Suelo edificable.");
    }

    private void ConstruirEn(Casilla casilla, Vector2Int coord)
    {
        int tipo = estructuraElegida;
        estructuraElegida = -1;
        if (casilla.Tipo == TipoCasilla.ViaDeEstres || casilla.EstadoActual == EstadoCasilla.Ocupada)
        {
            hud.MostrarEstado("NO SE PUEDE CONSTRUIR", casilla.Tipo == TipoCasilla.ViaDeEstres ? "La ruta de estrés está protegida." : "La parcela ya tiene una estación.");
            return;
        }
        if (tipo == 0)
        {
            ActivarMicroaspersion(coord);
            return;
        }

        GameObject objeto = new GameObject();
        objeto.transform.position = casilla.transform.position;
        objeto.AddComponent<SpriteRenderer>();
        bool colocado = false;
        EstacionBase estacion = null;
        switch (tipo)
        {
            case 1:
                objeto.name = "Cámara SBC";
                var camara = objeto.AddComponent<CamaraSBC>();
                estacion = camara;
                colocado = camara.ColocarEnCasilla(casilla);
                break;
            case 2:
                objeto.name = "Centro de Procesamiento";
                var centro = objeto.AddComponent<CentroProcesamiento>();
                estacion = centro;
                colocado = centro.ColocarUnidad(casilla);
                break;
            case 3:
                objeto.name = "Estación Movilizada";
                var unidad = objeto.AddComponent<EstacionMovilizadaController>();
                estacion = unidad;
                colocado = unidad.ColocarUnidad(casilla);
                if (colocado) movil = unidad;
                break;
        }
        if (!colocado)
        {
            Destroy(objeto);
            hud.MostrarEstado("INSTALACIÓN RECHAZADA", "Revisa los créditos disponibles y el tipo de parcela.");
            return;
        }
        hud.MostrarMarcaParcela(coord, tipo == 1 ? "SBC" : tipo == 2 ? "AGUA" : "MÓVIL");
        hud.MostrarAccionReciclaje(true);
        hud.MostrarAccionCamara(tipo == 1);
        hud.MostrarEstado("ESTACIÓN INSTALADA", $"{estacion.NombreEstacion} está activa en parcela {coord.x + 1}-{coord.y + 1}.");
        if (tipo == 1) ActualizarThermal(casilla);
        ActualizarHUD();
    }

    public void AlternarModoMovil()
    {
        if (movil == null)
        {
            movil = FindAnyObjectByType<EstacionMovilizadaController>();
        }
        if (movil == null || !movil.EstaActiva)
        {
            hud.MostrarEstado("MODO MÓVIL NO DISPONIBLE", "Instala primero una Estación Móvil en una parcela edificable.");
            return;
        }
        if (movil.ModoEscaneoActivo) movil.DesactivarEscaneo(); else movil.ActivarEscaneo();
        hud.MostrarVisorMovil(movil.ModoEscaneoActivo, movil);
            hud.MostrarEstado(movil.ModoEscaneoActivo ? "ESCANEO MÓVIL ACTIVO" : "ESCANEO MÓVIL PAUSADO",
            "Arrastra el visor o usa WASD y las flechas para mover la cámara. El riego se activa al detectar estrés.");
    }

    public void ActivarMicroaspersion(Vector2Int coord)
    {
        if (!plantas.TryGetValue(coord, out Planta planta))
        {
            hud.MostrarEstado("SIN CULTIVO", "Selecciona una parcela con plántulas.");
            return;
        }
        if (!acciones.IntentarActivarMicroaspersion())
        {
            hud.MostrarEstado("RECURSOS INSUFICIENTES", "La ráfaga requiere agua y energía.");
            return;
        }
        planta.ReducirEstres(0.4f);
        PoolParticulasAgua.ObtenerInstancia().ReproducirEn(planta.transform.position);
        hud.MostrarEstado("MICROASPERSIÓN ACTIVADA", $"Plántula {coord.x + 1}-{coord.y + 1}: EHC {planta.nivelDeEstres:0.00}.");
        ActualizarThermal(seleccionada);
    }

    public void ReciclarSeleccion()
    {
        if (seleccionada == null || seleccionada.EstacionInstalada == null)
        {
            hud.MostrarEstado("SELECCIONA UNA ESTACIÓN", "El reciclaje solo aparece para una casilla ocupada.");
            return;
        }
        EstacionBase estacion = seleccionada.EstacionInstalada;
        if (estacion is CamaraSBC camara) camara.Desmantelar();
        else if (estacion is CentroProcesamiento centro) centro.Desmantelar();
        else if (estacion is EstacionMovilizadaController unidad) unidad.DesmantelarUnidad();
        else
        {
            var reembolso = estacion.CalcularReembolsoCompleto();
            estacion.DetenerFuncionamiento();
            acciones.ReembolsarCreditos(reembolso.agua, reembolso.energia);
            cuadricula.LiberarCasilla(seleccionada.gameObject);
            Destroy(estacion.gameObject);
        }
        hud.QuitarMarcaParcela(coordenadaSeleccionada);
        hud.MostrarAccionReciclaje(false);
        hud.MostrarAccionCamara(false);
        hud.MostrarEstado("ESTACIÓN RECICLADA", "Se devolvió exactamente el 50% del coste inicial y se liberó la parcela.");
        seleccionada = null;
        ActualizarHUD();
    }

    public void LimpiarCamaraSeleccionada()
    {
        CamaraSBC camara = seleccionada != null ? seleccionada.EstacionInstalada as CamaraSBC : null;
        if (camara == null) { hud.MostrarEstado("SIN CÁMARA SELECCIONADA", "Selecciona una parcela con Cámara SBC."); return; }
        float opacidadAnterior = camara.OpacidadLentePorcentaje;
        camara.LimpiarLente();
        if (camara.OpacidadLentePorcentaje < opacidadAnterior) hud.MostrarEstado("LENTE LIMPIO", "La cobertura volvió a su radio inicial.");
        else hud.MostrarEstado("NO SE PUDO LIMPIAR", "Faltan créditos hídricos para el mantenimiento.");
    }

    public void MostrarInterfazTermica()
    {
        if (interfazTermica == null)
        {
            var panel = new GameObject("Interfaz térmica del vivero");
            interfazTermica = panel.AddComponent<InterfazTermicaUI>();
        }
        if (seleccionada != null) ActualizarThermal(seleccionada);
        interfazTermica.AnclarAlCanvasActivo();
        interfazTermica.Mostrar();
    }

    private void ActualizarThermal(Casilla casilla)
    {
        if (casilla == null) return;
        if (interfazTermica == null) interfazTermica = FindAnyObjectByType<InterfazTermicaUI>();
        if (interfazTermica == null) return;
        CamaraSBC camara = casilla.EstacionInstalada as CamaraSBC;
        if (camara == null) camara = FindAnyObjectByType<CamaraSBC>();
        plantas.TryGetValue(coordenadaSeleccionada, out Planta planta);
        interfazTermica.SeleccionarEstacion(camara, casilla, planta);
        interfazTermica.AnclarAlCanvasActivo();
        interfazTermica.AnclarAlCanvasActivo();
        interfazTermica.Mostrar();
    }

    public void IniciarOleada()
    {
        numeroOleada++;
        int modo = PlayerPrefs.GetInt("Heatseek_Modo", 0);
        float intensidad = modo == 2 ? 0.2f : modo == 1 ? 0.65f : 1f;
        float calor = 29f + Mathf.Min(8f, numeroOleada * 0.7f * intensidad);
        float humedad = Mathf.Max(modo == 2 ? 35f : 12f, 44f - numeroOleada * 2.5f * intensidad);
        clima.ConfigurarCondiciones(calor, humedad, 650f + numeroOleada * 30f * intensidad, 12f + numeroOleada * intensidad);
        hud.ActualizarOleada(numeroOleada);
        string nombreModo = modo == 2 ? "ENTRENAMIENTO" : modo == 1 ? "GESTIÓN" : "SUPERVIVENCIA";
        hud.MostrarEstado($"OLEADA {numeroOleada:00} · {nombreModo}", modo == 2
            ? "Clima suave para practicar instalación, diagnóstico y riego."
            : "Las plantas acumulan estrés; las cámaras vigilan y el modo móvil cubre puntos ciegos.");
        hud.AvisarInicioOleada(numeroOleada);
        ActualizarHUD();
    }

    public void CalorAlcanzaSilo(int numeroOleadaImpacto)
    {
        if (economia == null || economia.Manager == null) return;
        float aguaPerdida = 2f + numeroOleadaImpacto;
        float aguaDisponible = Mathf.Min(aguaPerdida, economia.Manager.Agua);
        if (aguaDisponible > 0f)
            economia.IntentarGastar(aguaDisponible, 0f, 0f, "El calor agotó parte del agua del vivero");

        float danoSilo = 6f + numeroOleadaImpacto * 2f;
        economia.AplicarDanoCalor(danoSilo);
        hud.MostrarEstado("IMPACTO DE CALOR EN EL SILO", $"Silo −{danoSilo:0} · agua −{aguaDisponible:0}. Refuerza el corredor.");
        ActualizarHUD();
    }

    private void Update()
    {
        relojHUD += Time.deltaTime;
        if (relojHUD < 0.25f) return;
        relojHUD = 0f;
        ActualizarHUD();
        float estresMaximo = 0f;
        foreach (Planta cultivo in plantas.Values) estresMaximo = Mathf.Max(estresMaximo, cultivo.nivelDeEstres);
        hud.ActualizarCultivos(plantas);
        if (seleccionada != null && plantas.TryGetValue(coordenadaSeleccionada, out Planta planta))
            hud.ActualizarEstres(planta.nivelDeEstres);
        if (estresMaximo >= 0.7f && !alertaCriticaVisible)
        {
            alertaCriticaVisible = true;
            hud.MostrarEstado("ALERTA: EHC CRITICO", "Abre Modo Telefono Movil y riega los focos antes de perder el cultivo.");
            FindAnyObjectByType<AudioManager>()?.ReproducirAlertaEstres();
        }
        else if (estresMaximo < 0.65f) alertaCriticaVisible = false;
    }

    private void ActualizarHUD()
    {
        if (hud == null || economia == null || economia.Manager == null) return;
        var m = economia.Manager;
        hud.MostrarRecursos(m.Agua, m.Energia, m.Silo);
    }
}

/// <summary>Parte de la presentación que expone acciones del juego y conecta la cuadrícula a las UT.</summary>
public sealed partial class PresentacionTowerDefense
{
    private ControladorPartidaHeatseek controladorUT;
    private TMP_Text textoEstres;
    private TMP_Text textoSilo;
    private Button botonReciclarUI;
    private Button botonLimpiarUI;
    private Button botonModoMovilUI;
    private Button botonPanelTermicoUI;
    private Button botonPausaUI;
    private GameObject visorMovilHUD;
    private readonly Dictionary<Vector2Int, GameObject> marcasEstacion = new Dictionary<Vector2Int, GameObject>();

    private void InicializarIntegracionUT()
    {
        controladorUT = gameObject.AddComponent<ControladorPartidaHeatseek>();
        controladorUT.Inicializar(this);
        Transform accionesPanel = panelTactico != null ? panelTactico.transform : raiz;
        botonModoMovilUI = CrearBoton(accionesPanel, "Botón modo móvil", new Color32(144, 104, 57, 255), new Vector2(-82, -160), new Vector2(154, 42), controladorUT.AlternarModoMovil, "MODO MÓVIL", 13, Texto).GetComponent<Button>();
        botonPanelTermicoUI = CrearBoton(accionesPanel, "Botón interfaz térmica", new Color32(42, 93, 113, 255), new Vector2(82, -160), new Vector2(154, 42), controladorUT.MostrarInterfazTermica, "PANEL TÉRMICO", 13, Texto).GetComponent<Button>();
        botonLimpiarUI = CrearBoton(accionesPanel, "Botón limpiar lente", new Color32(52, 83, 91, 255), new Vector2(-82, -210), new Vector2(154, 42), controladorUT.LimpiarCamaraSeleccionada, "LIMPIAR LENTE", 13, Texto).GetComponent<Button>();
        botonReciclarUI = CrearBoton(accionesPanel, "Botón reciclar estación", new Color32(121, 66, 53, 255), new Vector2(82, -210), new Vector2(154, 42), controladorUT.ReciclarSeleccion, "RECICLAR · 50%", 13, Texto).GetComponent<Button>();
        botonLimpiarUI.gameObject.SetActive(false);
        botonReciclarUI.gameObject.SetActive(false);
        botonPausaUI = CrearBoton(accionesPanel, "Botón configuración durante partida", PanelClaro, new Vector2(0, -335), new Vector2(320, 34), AbrirAjustesDurantePartida, "PAUSA · CONFIGURACIÓN", 12, Texto).GetComponent<Button>();
    }

    public void ActualizarOleada(int numero) { oleada = numero; if (textoOleada != null) textoOleada.text = $"OLEADA {numero:00}"; }
    public void AvisarInicioOleada(int numero) => IniciarOleadaCalor(numero, controladorUT != null ? controladorUT.CalorAlcanzaSilo : null);
    public void MostrarAccionReciclaje(bool visible) { if (botonReciclarUI != null) botonReciclarUI.gameObject.SetActive(visible); }
    public void MostrarAccionCamara(bool visible) { if (botonLimpiarUI != null) botonLimpiarUI.gameObject.SetActive(visible); }
    public void NotificarEleccionEstacion(int indice) => controladorUT?.ElegirEstructura(indice);
    public void NotificarSeleccionParcela(Vector2Int coordenada) => controladorUT?.SeleccionarParcela(coordenada);
    public void NotificarInicioOleada() => controladorUT?.IniciarOleada();
    public void MostrarEstado(string seleccion, string aviso)
    {
        if (textoSeleccion != null) textoSeleccion.text = seleccion;
        if (textoAviso != null) textoAviso.text = aviso;
    }
    public void MostrarRecursos(float agua, float energia, float silo)
    {
        if (textoAgua != null) textoAgua.text = $"{agua:0}";
        if (textoEnergia != null) textoEnergia.text = $"{energia:0}";
        if (textoSilo != null) textoSilo.text = $"{silo:0}";
    }
    public void ActualizarEstres(float valor)
    {
        // El indicador principal refleja el último EHC seleccionado y cambia con el clima.
        if (textoEstres != null)
        {
            textoEstres.text = valor.ToString("0.00");
            textoEstres.color = valor >= 0.7f ? new Color32(235, 92, 74, 255) : valor >= 0.45f ? new Color32(241, 190, 91, 255) : new Color32(188, 225, 119, 255);
        }
    }
    public void ActualizarCultivos(IReadOnlyDictionary<Vector2Int, Planta> cultivos)
    {
        if (cultivos == null) return;
        Button[] botones = GetComponentsInChildren<Button>(true);
        foreach (var entrada in cultivos)
        {
            foreach (Button boton in botones)
            {
                if (boton.name != $"Celda_{entrada.Key.x}_{entrada.Key.y}") continue;
                float estres = entrada.Value != null ? entrada.Value.nivelDeEstres : 0f;
                Color follaje = Color.Lerp(new Color32(145, 208, 112, 255), new Color32(219, 73, 62, 255), Mathf.Clamp01(estres));
                Transform izquierda = boton.transform.Find("Hoja izquierda");
                Transform derecha = boton.transform.Find("Hoja derecha");
                if (izquierda != null) izquierda.GetComponent<Image>().color = follaje;
                if (derecha != null) derecha.GetComponent<Image>().color = follaje;
                break;
            }
        }
    }
    public bool EsRutaEstres(Vector2Int coord) => ruta.Contains(coord);
    public Vector3 ObtenerPosicionMundoParcela(Vector2Int coord)
    {
        float ancho = 90f, alto = 76f;
        float x = -Columnas * ancho / 2f + ancho / 2f + coord.x * ancho;
        float y = Filas * alto / 2f - alto / 2f - 4f - coord.y * alto;
        Vector2 pantalla = RectTransformUtility.WorldToScreenPoint(null, tablero.TransformPoint(new Vector2(x, y)));
        Camera cam = Camera.main;
        if (cam == null) return new Vector3(coord.x, coord.y, 0f);
        float profundidad = Mathf.Abs(cam.transform.position.z);
        Vector3 mundo = cam.ScreenToWorldPoint(new Vector3(pantalla.x, pantalla.y, profundidad));
        mundo.z = 0f;
        return mundo;
    }
    public void MostrarVisorMovil(bool visible, EstacionMovilizadaController unidad)
    {
        if (tablero == null || unidad == null) return;
        if (visorMovilHUD == null)
        {
            visorMovilHUD = new GameObject("Visor móvil arrastrable", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline));
            visorMovilHUD.transform.SetParent(tablero, false);
            RectTransform rect = visorMovilHUD.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(176f, 126f);
            Image imagen = visorMovilHUD.GetComponent<Image>();
            imagen.color = new Color(0.2f, 0.85f, 1f, 0.12f);
            imagen.raycastTarget = true;
            visorMovilHUD.GetComponent<Outline>().effectColor = new Color(0.25f, 0.9f, 1f, 0.95f);
            visorMovilHUD.AddComponent<VisorMovilUI>().Configurar(tablero, rect, unidad.VisorMundo, unidad, Camera.main);
            CrearTexto(visorMovilHUD.transform, "Etiqueta visor", "VISOR MÓVIL · ARRASTRA", Vector2.zero, new Vector2(168, 24), 9, Texto, FontStyles.Bold);
        }
        visorMovilHUD.SetActive(visible);
    }
    public void MostrarMarcaParcela(Vector2Int coord, string nombre)
    {
        QuitarMarcaParcela(coord);
        Button[] botones = GetComponentsInChildren<Button>(true);
        foreach (Button boton in botones)
        {
            if (boton.name != $"Celda_{coord.x}_{coord.y}") continue;
            var marca = CrearImagen(boton.transform, "Marca " + nombre, new Color32(19, 42, 45, 235), new Vector2(0, -21), new Vector2(58, 23), true);
            CrearTexto(marca.transform, "Tipo de estación", nombre, Vector2.zero, new Vector2(55, 20), 8, Texto, FontStyles.Bold);
            marcasEstacion[coord] = marca;
            return;
        }
    }
    public void QuitarMarcaParcela(Vector2Int coord)
    {
        if (marcasEstacion.TryGetValue(coord, out GameObject marca) && marca != null) Destroy(marca);
        marcasEstacion.Remove(coord);
    }
}
















