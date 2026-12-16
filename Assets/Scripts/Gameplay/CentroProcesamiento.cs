using System;
using UnityEngine;
using ProyectoHeatseek.Core;

/// <summary>Estación que produce créditos hídricos a intervalos configurables.</summary>
[RequireComponent(typeof(SpriteRenderer))]
public class CentroProcesamiento : EstacionBase
{
    [Header("Configuración")]
    [SerializeField] private CentroProcesamientoConfig configuracion;
    [SerializeField] private float costoAgua = 30f;
    [SerializeField] private float costoEnergia = 15f;
    [SerializeField] private float creditosHidricosPorCiclo = 5f;
    [SerializeField] private float intervaloSegundos = 10f;
    [SerializeField] private Sprite spriteCentro;
    [SerializeField] private bool iniciarOperativoEnEscena = true;

    [Header("Referencias")]
    [SerializeField] private AccionesRecursoJugador accionesRecurso;
    [SerializeField] private ResourceSystemController recursos;
    [SerializeField] private GridManager gridManager;
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private GameObject indicadorDestello;
    [SerializeField] private float duracionDestello = 0.6f;

    private CentroProcesamientoManager _manager;
    private float _temporizadorDestello;
    private bool _estaColocado;

    public CentroProcesamientoManager Manager => _manager;
    public float Costo => CostoInicial;
    public float CreditosPorCiclo => _manager != null ? _manager.CreditosHidricosPorCiclo : creditosHidricosPorCiclo;
    public float CreditosHidricosPorCiclo => CreditosPorCiclo;
    public float Intervalo => _manager != null ? _manager.IntervaloSegundos : intervaloSegundos;
    public Sprite Sprite => spriteCentro;
    public bool EstaColocado => _estaColocado;
    public EstadoCentroProcesamiento EstadoActual => _manager != null ? _manager.EstadoActual : EstadoCentroProcesamiento.Operativo;

    public event Action<float, float> OnProgresoCiclo;
    public event Action<float> OnCreditosGenerados;
    public event Action<EstadoCentroProcesamiento> OnEstadoCambiado;
    public event Action<float, float> OnCentroDesmantelado;

    protected virtual void Awake()
    {
        if (accionesRecurso == null) accionesRecurso = FindFirstObjectByType<AccionesRecursoJugador>();
        if (recursos == null) recursos = FindFirstObjectByType<ResourceSystemController>();
        if (gridManager == null) gridManager = GridManager.Instance != null ? GridManager.Instance : FindFirstObjectByType<GridManager>();
        if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();

        CentroProcesamientoParametros parametros = configuracion != null
            ? configuracion.ObtenerParametros()
            : new CentroProcesamientoParametros
            {
                costoAgua = costoAgua,
                costoEnergia = costoEnergia,
                creditosHidricosPorCiclo = creditosHidricosPorCiclo,
                intervaloSegundos = intervaloSegundos
            };

        costoAgua = parametros.costoAgua;
        costoEnergia = parametros.costoEnergia;
        creditosHidricosPorCiclo = parametros.creditosHidricosPorCiclo;
        intervaloSegundos = parametros.intervaloSegundos;
        if (configuracion != null && configuracion.sprite != null) spriteCentro = configuracion.sprite;
        if (spriteRenderer != null && spriteCentro != null) spriteRenderer.sprite = spriteCentro;

        InicializarEstacion(costoAgua, CasillaAsociada, costoEnergia);
        _manager = new CentroProcesamientoManager(parametros);
        _estaColocado = iniciarOperativoEnEscena && CasillaAsociada != null;
        if (indicadorDestello != null) indicadorDestello.SetActive(false);
    }

    protected virtual void OnEnable()
    {
        if (_manager == null) return;
        _manager.OnProgresoCicloActualizado += ReenviarProgreso;
        _manager.OnCreditosGenerados += GenerarCreditos;
        _manager.OnEstadoCambiado += ReenviarEstado;
        _manager.OnCentroDesmantelado += ReembolsarYRetirar;
    }

    protected virtual void OnDisable()
    {
        if (_manager == null) return;
        _manager.OnProgresoCicloActualizado -= ReenviarProgreso;
        _manager.OnCreditosGenerados -= GenerarCreditos;
        _manager.OnEstadoCambiado -= ReenviarEstado;
        _manager.OnCentroDesmantelado -= ReembolsarYRetirar;
    }

    protected virtual void Update()
    {
        if (!_estaColocado || _manager == null || _manager.EstaDesmantelando) return;
        if (_temporizadorDestello > 0f)
        {
            _temporizadorDestello -= Time.deltaTime;
            if (_temporizadorDestello <= 0f && indicadorDestello != null) indicadorDestello.SetActive(false);
        }

        ResourceManager managerRecursos = recursos != null ? recursos.Manager : null;
        bool aguaAlMaximo = managerRecursos != null && managerRecursos.Agua >= managerRecursos.AguaMaxima;
        bool energiaDisponible = managerRecursos != null && managerRecursos.Energia > 0f;
        _manager.ActualizarCiclo(Time.deltaTime, aguaAlMaximo, energiaDisponible);
    }

    public bool PuedeConstruirEn(Casilla casilla, out string motivo)
    {
        if (gridManager != null) return gridManager.ValidarColocacion(casilla, out motivo);
        if (casilla == null) { motivo = "No se encontró una casilla."; return false; }
        if (casilla.Tipo != TipoCasilla.SueloEdificable) { motivo = "Solo se construye en suelo edificable."; return false; }
        if (casilla.Estado == EstadoOcupacion.Ocupada) { motivo = "La casilla está ocupada."; return false; }
        motivo = string.Empty;
        return true;
    }

    /// <summary>Coloca esta instancia, cobra sus costes y registra la ocupación de la casilla.</summary>
    public bool ColocarUnidad(Casilla casilla)
    {
        if (!PuedeConstruirEn(casilla, out string motivo))
        {
            Debug.LogWarning($"[CentroProcesamiento] {motivo}", this);
            return false;
        }
        if (accionesRecurso == null || !accionesRecurso.IntentarGastarCreditos(costoAgua, costoEnergia,
                "Créditos insuficientes para el Centro de Procesamiento")) return false;

        transform.position = new Vector3(casilla.transform.position.x, casilla.transform.position.y, transform.position.z);
        InicializarEstacion(costoAgua, casilla.gameObject, costoEnergia);
        AlColocarEnCasilla(casilla);
        _estaColocado = true;
        casilla.Ocupar(this, gameObject);
        if (gridManager != null) gridManager.OcuparCasilla(casilla.gameObject, this);
        gameObject.SetActive(true);
        _manager.EstablecerEstado(EstadoCentroProcesamiento.Operativo);
        return true;
    }

    public override void InicializarEstacion(float costoConstruccion, GameObject casilla, float costoConstruccionEnergia = 0f)
    {
        base.InicializarEstacion(costoConstruccion, casilla, costoConstruccionEnergia);
        costoAgua = Mathf.Max(0f, costoConstruccion);
        costoEnergia = Mathf.Max(0f, costoConstruccionEnergia);
        if (_manager != null)
        {
            CentroProcesamientoParametros parametros = _manager.Config;
            parametros.costoAgua = costoAgua;
            parametros.costoEnergia = costoEnergia;
            _manager.Configurar(parametros);
        }
    }

    public override void AlColocarEnCasilla(Casilla casilla)
    {
        base.AlColocarEnCasilla(casilla);
        _estaColocado = true;
    }

    /// <summary>Compatibilidad con el botón de construcción actual.</summary>
    public bool IntentarColocarEnCasilla(Vector2 posicionMundo, GameObject casillaObjetivo = null)
    {
        Casilla casilla = casillaObjetivo != null ? casillaObjetivo.GetComponent<Casilla>() : null;
        if (casilla == null && gridManager != null)
            casilla = gridManager.ObtenerCasillaEnPosicion(posicionMundo)?.GetComponent<Casilla>();
        return ColocarUnidad(casilla);
    }

    public void Desmantelar()
    {
        if (_manager == null || _manager.EstaDesmantelando) return;
        if (CasillaAsociada != null && gridManager != null) gridManager.LiberarCasilla(CasillaAsociada);
        _manager.Desmantelar();
    }

    private void GenerarCreditos(float solicitados)
    {
        float generados = recursos != null ? recursos.AgregarCreditosAgua(solicitados) : 0f;
        if (generados < solicitados && recursos != null && recursos.Manager != null && recursos.Manager.Agua >= recursos.Manager.AguaMaxima)
            _manager.EstablecerEstado(EstadoCentroProcesamiento.SiloLleno);
        if (generados <= 0f) return;

        if (indicadorDestello != null)
        {
            indicadorDestello.SetActive(true);
            _temporizadorDestello = duracionDestello;
        }
        OnCreditosGenerados?.Invoke(generados);
    }

    private void ReembolsarYRetirar(float agua, float energia)
    {
        accionesRecurso?.ReembolsarCreditos(agua, energia);
        OnCentroDesmantelado?.Invoke(agua, energia);
        _estaColocado = false;
        gameObject.SetActive(false);
        Destroy(gameObject);
    }

    private void ReenviarProgreso(float tiempo, float progreso) => OnProgresoCiclo?.Invoke(tiempo, progreso);
    private void ReenviarEstado(EstadoCentroProcesamiento estado) => OnEstadoCambiado?.Invoke(estado);
}
