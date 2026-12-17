using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using ProyectoHeatseek.Core;

public class EstacionMovilizadaController : EstacionMovilizada
{
    [Header("Referencias del sistema")]
    [SerializeField] private AccionesRecursoJugador accionesRecurso;
    [SerializeField] private Transform visorTransform;
    [SerializeField] private Transform soporteMovilTransform;
    [SerializeField] private Camera camaraEscena;

    [Header("Configuración de escaneo y ráfaga")]
    [SerializeField] private float radioEscaneo = 2.5f;
    [SerializeField] private float umbralEstresDeteccion = 0.5f;
    [SerializeField] private bool microaspersionAutomaticaAlDetectar = true;
    [SerializeField] private float cooldownRafagaSegundos = 1.5f;
    [SerializeField] private float velocidadTecladoVisor = 6f;
    [SerializeField] private bool moverConArrastrePuntero = true;
    [SerializeField] private ConfiguracionMovil configuracionMovil;
    [Header("Generación hídrica al colocar")]
    [SerializeField, Min(0.1f)] private float intervaloProduccionAgua = 10f;
    [SerializeField, Min(0f)] private float aguaProducidaPorCiclo = 5f;

    [Header("Costes iniciales para reciclaje (50%)")]
    [SerializeField] private float costoAguaInicial = 25f;
    [SerializeField] private float costoEnergiaMovil = 20f;

    [Header("Indicadores visuales y efectos")]
    [SerializeField] private GameObject marcadorEstresPrefab;
    [SerializeField] private Transform contenedorMarcadores;
    [SerializeField] private ParticleSystem efectoMicroaspersion;
    [SerializeField] private PoolParticulasAgua poolMicrogotas;
    [SerializeField] private float alivioEstresPorRafaga = 0.4f;
    [SerializeField] private LayerMask capaPlantas = ~0;

    private EstacionMovilizadaManager _manager;
    private EscanerMovil _escaner;
    private readonly List<GameObject> _marcadoresInstanciados = new List<GameObject>();
    private readonly List<Planta> _plantasConIdentificador = new List<Planta>();
    private readonly HashSet<int> _idsConMarcador = new HashSet<int>();
    private bool _arrastrandoVisor;
    private bool _colocada;
    private float _temporizadorProduccionAgua;

    public bool EstaDesmantelada => _manager != null && _manager.EstaDesmantelada;
    public float Costo => costoAguaInicial;
    public Transform VisorMundo => visorTransform;

    private void Awake()
    {
        if (configuracionMovil == null) configuracionMovil = Configuracion;
        if (configuracionMovil != null)
        {
            radioEscaneo = configuracionMovil.radioVisor;
            velocidadTecladoVisor = configuracionMovil.velocidadMovimiento;
            umbralEstresDeteccion = configuracionMovil.umbralEstres;
            alivioEstresPorRafaga = configuracionMovil.intensidadMicroaspersion;
            cooldownRafagaSegundos = configuracionMovil.intervaloRafaga;
            costoAguaInicial = configuracionMovil.costoAgua;
            costoEnergiaMovil = configuracionMovil.costoEnergia;
        }
        InicializarEstacion(costoAguaInicial, null, costoEnergiaMovil);

        if (camaraEscena == null)
        {
            camaraEscena = Camera.main;
        }

        if (accionesRecurso == null)
        {
            accionesRecurso = FindAnyObjectByType<AccionesRecursoJugador>();
        }

        if (visorTransform == null)
        {
            var visor = new GameObject("Visor térmico móvil");
            visor.transform.SetParent(transform, false);
            visor.transform.localPosition = Vector3.zero;
            visorTransform = visor.transform;
        }

        var config = new EstacionMovilizadaConfig
        {
            radioEscaneo = radioEscaneo,
            umbralEstresDeteccion = umbralEstresDeteccion,
            microaspersionAutomaticaAlDetectar = microaspersionAutomaticaAlDetectar,
            cooldownRafagaSegundos = cooldownRafagaSegundos,
            costoAguaInicial = costoAguaInicial,
            costoEnergiaInicial = costoEnergiaMovil
        };

        _manager = new EstacionMovilizadaManager(config);
        _escaner = new EscanerMovil(radioEscaneo, umbralEstresDeteccion);
        if (poolMicrogotas == null) poolMicrogotas = PoolParticulasAgua.ObtenerInstancia();
        _manager.MoverVisorA(visorTransform.position);
    }

    protected override void Start()
    {
        base.Start();
        DesactivarEscaneo();
    }

    private void OnEnable()
    {
        if (_manager == null) return;
        _manager.OnModoEscaneoCambiado += HandleModoEscaneoCambiado;
        _manager.OnVisorMovido += HandleVisorMovido;
        _manager.OnFocoEstresDetectado += HandleFocoEstresDetectado;
        _manager.OnRafagaMicroaspersionDisparada += HandleRafagaDisparada;
        _manager.OnEstacionDesmantelada += HandleEstacionDesmantelada;
    }

    private void OnDisable()
    {
        if (_manager == null) return;
        _manager.OnModoEscaneoCambiado -= HandleModoEscaneoCambiado;
        _manager.OnVisorMovido -= HandleVisorMovido;
        _manager.OnFocoEstresDetectado -= HandleFocoEstresDetectado;
        _manager.OnRafagaMicroaspersionDisparada -= HandleRafagaDisparada;
        _manager.OnEstacionDesmantelada -= HandleEstacionDesmantelada;
    }

    private void Update()
    {
        if (_manager == null || _manager.EstaDesmantelada) return;

        _manager.ActualizarTiempo(Time.deltaTime);
        ActualizarProduccionAgua();

        if (!_manager.ModoEscaneoActivo) return;

        ProcesarMovimientoManualVisor();
        EscanearAreaActual();
    }

    private void ActualizarProduccionAgua()
    {
        if (!_colocada || aguaProducidaPorCiclo <= 0f || intervaloProduccionAgua <= 0f) return;
        _temporizadorProduccionAgua += Time.deltaTime;
        while (_temporizadorProduccionAgua >= intervaloProduccionAgua)
        {
            _temporizadorProduccionAgua -= intervaloProduccionAgua;
            if (accionesRecurso == null) accionesRecurso = FindAnyObjectByType<AccionesRecursoJugador>();
            accionesRecurso?.AgregarCreditosAgua(aguaProducidaPorCiclo);
        }
    }

    // --- Métodos públicos para botones de UI ---

    public void ActivarEscaneo()
    {
        ActivarModoEscaneo();
        _manager?.EstablecerModoEscaneo(true);
    }

    public void DesactivarEscaneo()
    {
        DesactivarModoEscaneo();
        _manager?.EstablecerModoEscaneo(false);
    }

    public void AlternarEscaneo()
    {
        _manager?.AlternarModoEscaneo();
    }

    public void DesmantelarUnidad()
    {
        if (_manager == null || _manager.EstaDesmantelada) return;

        var reembolso = CalcularReembolsoCompleto();
        if (accionesRecurso != null) accionesRecurso.ReembolsarCreditos(reembolso.agua, reembolso.energia);
        if (CasillaAsociada != null && GridManager.Instance != null) GridManager.Instance.LiberarCasilla(CasillaAsociada);
        DetenerFuncionamiento();

        _manager.Desmantelar();
    }

    /// <summary>Valida, cobra y registra la unidad móvil en una casilla edificable.</summary>
    public bool ColocarUnidad(Casilla casilla)
    {
        GridManager grid = GridManager.Instance != null ? GridManager.Instance : FindAnyObjectByType<GridManager>();
        string motivo = casilla == null ? "No se seleccionó una casilla." : grid == null ? "No hay una cuadrícula disponible." : string.Empty;
        if (casilla == null || grid == null || !grid.ValidarColocacion(casilla, out motivo))
        {
            Debug.LogWarning($"[EstacionMovilizada] {motivo ?? "No hay una cuadrícula disponible."}", this);
            return false;
        }
        if (_colocada) return false;
        if (accionesRecurso == null || !accionesRecurso.IntentarGastarCreditos(costoAguaInicial, costoEnergiaMovil,
                "Créditos insuficientes para instalar la estación móvil")) return false;

        transform.position = new Vector3(casilla.transform.position.x, casilla.transform.position.y, transform.position.z);
        InicializarEstacion(costoAguaInicial, casilla.gameObject, costoEnergiaMovil);
        casilla.Ocupar(this, gameObject);
        grid.OcuparCasilla(casilla.gameObject, this);
        _colocada = true;
        return true;
    }

    // --- Movimiento y escaneo ---

    private void ProcesarMovimientoManualVisor()
    {
        Vector2 posicionActual = visorTransform.position;

        // 1. Movimiento por teclado usando el nuevo Input System (WASD / Flechas)
        Keyboard teclado = Keyboard.current;
        if (teclado != null)
        {
            float h = 0f;
            float v = 0f;

            if (teclado.aKey.isPressed || teclado.leftArrowKey.isPressed) h -= 1f;
            if (teclado.dKey.isPressed || teclado.rightArrowKey.isPressed) h += 1f;
            if (teclado.sKey.isPressed || teclado.downArrowKey.isPressed) v -= 1f;
            if (teclado.wKey.isPressed || teclado.upArrowKey.isPressed) v += 1f;

            if (Mathf.Abs(h) > 0.01f || Mathf.Abs(v) > 0.01f)
            {
                Vector2 dir = new Vector2(h, v).normalized;
                posicionActual += dir * velocidadTecladoVisor * Time.deltaTime;
                _manager.MoverVisorA(posicionActual);
            }
        }

        // 2. Arrastre con puntero/mouse usando el nuevo Input System
        Pointer puntero = Pointer.current;
        if (moverConArrastrePuntero && camaraEscena != null && puntero != null)
        {
            Vector2 posPantalla = puntero.position.ReadValue();
            float zCamara = Mathf.Abs(camaraEscena.transform.position.z - visorTransform.position.z);
            Vector3 mundo3D = camaraEscena.ScreenToWorldPoint(new Vector3(posPantalla.x, posPantalla.y, zCamara));
            Vector2 mundoActual = new Vector2(mundo3D.x, mundo3D.y);

            if (puntero.press.wasPressedThisFrame)
            {
                if (Vector2.Distance(mundoActual, posicionActual) <= Mathf.Max(0.8f, radioEscaneo * 0.5f))
                {
                    _arrastrandoVisor = true;
                }
            }
            else if (puntero.press.wasReleasedThisFrame)
            {
                _arrastrandoVisor = false;
            }

            if (_arrastrandoVisor && puntero.press.isPressed)
            {
                _manager.MoverVisorA(mundoActual);
            }
        }
    }

    private void EscanearAreaActual()
    {
        Vector2 centro = _manager.PosicionVisor;
        Collider2D[] hits = Physics2D.OverlapCircleAll(centro, radioEscaneo, capaPlantas);
        var plantas = new List<Planta>();
        var lecturas = new List<LecturaPlantaMovil>();

        foreach (Collider2D hit in hits)
        {
            if (hit == null) continue;
            Planta planta = hit.GetComponent<Planta>() ?? hit.GetComponentInParent<Planta>();
            if (planta == null) continue;
            int id = ObtenerIdentificadorPlanta(planta);
            plantas.Add(planta);
            lecturas.Add(new LecturaPlantaMovil(id.ToString(), new Punto2D(planta.transform.position.x, planta.transform.position.y), planta.nivelDeEstres));
        }

        List<FocoEstresMovil> focos = _escaner.RevelarFocos(new Punto2D(centro.x, centro.y), lecturas);
        if (focos.Count == 0 || !microaspersionAutomaticaAlDetectar || !_manager.PuedeDispararRafaga()) return;

        var ids = new List<int>(focos.Count);
        var plantasCriticas = new List<Planta>(focos.Count);
        foreach (FocoEstresMovil foco in focos)
        {
            int id = int.Parse(foco.Id);
            Planta planta = id >= 0 && id < _plantasConIdentificador.Count ? _plantasConIdentificador[id] : null;
            if (planta == null) continue;
            _manager.EvaluarCandidatoEscaneo(id, planta.transform.position, planta.nivelDeEstres);
            ids.Add(id);
            plantasCriticas.Add(planta);
        }
        if (ids.Count == 0 || accionesRecurso == null || !accionesRecurso.IntentarActivarMicroaspersion()) return;
        if (!_manager.IntentarDispararRafaga(centro, ids)) return;

        foreach (Planta planta in plantasCriticas)
        {
            planta.ReducirEstres(alivioEstresPorRafaga);
            if (poolMicrogotas != null) poolMicrogotas.ReproducirEn(planta.transform.position);
        }
    }

    private int ObtenerIdentificadorPlanta(Planta planta)
    {
        for (int i = 0; i < _plantasConIdentificador.Count; i++)
            if (ReferenceEquals(_plantasConIdentificador[i], planta)) return i;
        _plantasConIdentificador.Add(planta);
        return _plantasConIdentificador.Count - 1;
    }

    // --- Reacciones a eventos del manager ---

    private void HandleModoEscaneoCambiado(bool activo)
    {
        EstablecerEscaneoActivo(activo);
        if (!activo)
        {
            LimpiarMarcadores();
        }
    }

    private void HandleVisorMovido(Vector2 nuevaPos)
    {
        if (visorTransform != null)
        {
            visorTransform.position = new Vector3(nuevaPos.x, nuevaPos.y, visorTransform.position.z);
        }

        if (soporteMovilTransform != null)
        {
            soporteMovilTransform.position = new Vector3(nuevaPos.x, soporteMovilTransform.position.y, soporteMovilTransform.position.z);
        }
    }

    private void HandleFocoEstresDetectado(int idObjetivo, Vector2 posicion, float estres)
    {
        if (_idsConMarcador.Contains(idObjetivo)) return;
        _idsConMarcador.Add(idObjetivo);

        if (marcadorEstresPrefab != null)
        {
            Transform padre = contenedorMarcadores != null ? contenedorMarcadores : transform;
            GameObject marcador = Instantiate(marcadorEstresPrefab, posicion, Quaternion.identity, padre);
            _marcadoresInstanciados.Add(marcador);
        }
    }

    private void HandleRafagaDisparada(Vector2 posicion, List<int> objetivos)
    {
        if (efectoMicroaspersion != null)
        {
            efectoMicroaspersion.transform.position = new Vector3(posicion.x, posicion.y, efectoMicroaspersion.transform.position.z);
            efectoMicroaspersion.Play();
        }
    }

    private void HandleEstacionDesmantelada()
    {
        LimpiarMarcadores();
        gameObject.SetActive(false);
        Destroy(gameObject);
    }

    public void MoverVisorA(Vector2 posicionMundo) => _manager?.MoverVisorA(posicionMundo);

    private void LimpiarMarcadores()
    {
        foreach (GameObject marcador in _marcadoresInstanciados)
        {
            if (marcador != null)
            {
                Destroy(marcador);
            }
        }
        _marcadoresInstanciados.Clear();
        _plantasConIdentificador.Clear();
        _idsConMarcador.Clear();
    }

    private void OnDrawGizmosSelected()
    {
        Vector2 centro = visorTransform != null ? (Vector2)visorTransform.position : (Vector2)transform.position;
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(centro, radioEscaneo);
    }
}


