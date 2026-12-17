using System;
using System.Collections.Generic;
using UnityEngine;
using Unity.Scripting.LifecycleManagement;

[AutoStaticsCleanup]
public partial class CamaraSBC : EstacionBase
{
    [Header("Configuración opcional")]
    [SerializeField] private CamaraSBCConfig configuracion;
    [SerializeField] private AccionesRecursoJugador accionesRecurso;
    [SerializeField] private GridManager gridManager;
    [SerializeField] private bool iniciarColocadaEnEscena = true;
    [Header("Referencias y Cono Visual")]
    [SerializeField] private AtmosphericManager atmosphericManager;
    [SerializeField] private Transform conoVision;
    [SerializeField] private SpriteRenderer renderizadorCono;
    [SerializeField] private Transform origenDeteccion;

    [Header("Cobertura y Detección")]
    [Range(10f, 180f)]
    [SerializeField] private float anguloVision = 75f;
    public float radioDeCobertura = 5f;
    [SerializeField] private float radioMinimo = 1f;
    [SerializeField] private float intervaloEscaneo = 1f;

    [Header("Opacidad y Error de Lectura")]
    [Range(0f, 1f)]
    public float opacidad = 0f;
    [Range(0f, 0.6f)]
    [SerializeField] private float errorMaximoPorOpacidad = 0.35f;

    [Header("Estrés Hídrico y Microgotas")]
    [Range(0f, 1f)]
    [SerializeField] private float umbralEstresCritico = 0.7f;
    [SerializeField] private bool activarMicroaspersionAutomatica = true;
    [Range(0f, 1f)]
    [SerializeField] private float reduccionEstresPorRafaga = 0.25f;
    [SerializeField] private ParticleSystem particulasMicrogotas;
    [SerializeField] private PoolParticulasAgua poolMicrogotas;
    [SerializeField] private MapaCalorTermico mapaCalorTermico;
    [SerializeField] private float intervaloRafagaPorPlanta = 2f;

    [Header("Costos y Reciclaje (50%)")]
    [SerializeField] private float costoAguaConstruccion = 10f;
    [SerializeField] private float costoEnergiaConstruccion = 10f;
    [SerializeField] private float costoAguaLimpieza = 3f;
    [Range(0f, 1f)]
    [SerializeField] private float porcentajeReembolso = 0.5f;

    private float _radioInicial;
    private float _temporizadorEscaneo;
    private readonly List<Planta> _plantasDetectadas = new List<Planta>();
    private readonly HashSet<Planta> _focosConRiegoAplicado = new HashSet<Planta>();
    private readonly Dictionary<Planta, float> _ultimaLecturaIEC = new Dictionary<Planta, float>();
    private readonly Dictionary<Planta, float> _proximaRafagaPorPlanta = new Dictionary<Planta, float>();
    private ConoVision _visualCono;
    private bool _colocada;

    public IReadOnlyList<Planta> PlantasDetectadas => _plantasDetectadas;
    public float ReembolsoAgua => costoAguaConstruccion * porcentajeReembolso;
    public float ReembolsoEnergia => costoEnergiaConstruccion * porcentajeReembolso;
    public float CostoAguaLimpieza => costoAguaLimpieza;
    public float OpacidadLentePorcentaje => opacidad * 100f;
    public float AnguloCobertura => anguloVision;
    public float RadioCobertura => radioDeCobertura;

    public event Action<Planta, float, bool> OnLecturaPlanta; // (planta, iecPercibido, esCritico)
    public event Action<Vector3, Planta> OnMicrogotaDisparada;
    public event Action<float, float> OnEstadoActualizado; // (opacidad, radioDeCobertura)
    public event Action<CamaraSBC> OnCamaraReciclada;

    private void Awake()
    {
        if (configuracion != null)
        {
            anguloVision = configuracion.anguloCobertura;
            radioDeCobertura = configuracion.radioCobertura;
            radioMinimo = configuracion.radioMinimo;
            intervaloEscaneo = configuracion.intervaloEscaneo;
            costoAguaConstruccion = configuracion.costoAgua;
            costoEnergiaConstruccion = configuracion.costoEnergia;
            costoAguaLimpieza = configuracion.costoLimpieza;
            umbralEstresCritico = configuracion.umbralEstresCritico;
            errorMaximoPorOpacidad = configuracion.errorMaximoPorOpacidad;
        }
        if (atmosphericManager == null)
            atmosphericManager = FindAnyObjectByType<AtmosphericManager>();
        if (accionesRecurso == null) accionesRecurso = FindAnyObjectByType<AccionesRecursoJugador>();
        if (gridManager == null) gridManager = GridManager.Instance != null ? GridManager.Instance : FindAnyObjectByType<GridManager>();
        if (poolMicrogotas == null) poolMicrogotas = PoolParticulasAgua.ObtenerInstancia();
        if (mapaCalorTermico == null) mapaCalorTermico = MapaCalorTermico.ObtenerInstancia();

        if (origenDeteccion == null)
            origenDeteccion = conoVision != null ? conoVision : transform;

        _radioInicial = Mathf.Max(radioDeCobertura, radioMinimo);
        InicializarEstacion(costoAguaConstruccion, CasillaAsociada, costoEnergiaConstruccion);
        _colocada = iniciarColocadaEnEscena;
        if (conoVision != null)
        {
            _visualCono = conoVision.GetComponent<ConoVision>();
            if (_visualCono == null) _visualCono = conoVision.gameObject.AddComponent<ConoVision>();
        }
        ActualizarVisualCono();
        AsegurarInterfazTermica();
    }

    private void Update()
    {
        if (atmosphericManager != null)
        {
            AplicarDegradacionAmbiental();
        }

        ActualizarVisualCono();

        _temporizadorEscaneo += Time.deltaTime;
        if (_temporizadorEscaneo >= intervaloEscaneo)
        {
            _temporizadorEscaneo = 0f;
            EscanearPlantasEnCono();
            OnEstadoActualizado?.Invoke(opacidad, radioDeCobertura);
        }
    }

    public void AplicarDegradacionAmbiental()
    {
        if (atmosphericManager == null) return;
        float factorAmbiental = Mathf.Clamp01(
            (atmosphericManager.HumedadRelativa / 100f) * 0.5f +
            (atmosphericManager.Viento / 40f) * 0.5f
        );

        opacidad = Mathf.Clamp01(
            opacidad + atmosphericManager.DegradacionOpacidadPorSegundo * (0.25f + factorAmbiental) * Time.deltaTime
        );

        float reduccion = atmosphericManager.ReduccionRadioPorSegundo * (0.25f + factorAmbiental) * Time.deltaTime;
        radioDeCobertura = Mathf.Max(radioMinimo, radioDeCobertura - reduccion);
    }

    public void EscanearPlantasEnCono()
    {
        _plantasDetectadas.Clear();
        _ultimaLecturaIEC.Clear();

        Planta[] todasLasPlantas = FindObjectsByType<Planta>();
        Vector2 origenPos = origenDeteccion.position;
        Vector2 direccionFrente = origenDeteccion.up; // Cambia a .right si tu cono apunta a la derecha
        float mitadAngulo = anguloVision * 0.5f;

        foreach (Planta planta in todasLasPlantas)
        {
            if (planta == null || !planta.gameObject.activeInHierarchy) continue;

            Vector2 haciaPlanta = (Vector2)planta.transform.position - origenPos;
            float distancia = haciaPlanta.magnitude;
            if (distancia > radioDeCobertura || distancia <= 0.0001f) continue;

            float angulo = Vector2.Angle(direccionFrente, haciaPlanta.normalized);
            if (angulo > mitadAngulo) continue;

            _plantasDetectadas.Add(planta);

            float iecPercibido = CalcularIECConError(planta.nivelDeEstres);
            _ultimaLecturaIEC[planta] = iecPercibido;

            bool esCritico = iecPercibido >= umbralEstresCritico;
            mapaCalorTermico?.AplicarLectura(planta, iecPercibido);
            OnLecturaPlanta?.Invoke(planta, iecPercibido, esCritico);

            if (!esCritico) _focosConRiegoAplicado.Remove(planta);
            if (activarMicroaspersionAutomatica && esCritico && !_focosConRiegoAplicado.Contains(planta) &&
                Time.time >= ObtenerProximaRafaga(planta))
            {
                if (DispararMicrogotas(planta))
                {
                    _focosConRiegoAplicado.Add(planta);
                    _proximaRafagaPorPlanta[planta] = Time.time + Mathf.Max(0.1f, intervaloRafagaPorPlanta);
                }
            }
        }
    }

    public float CalcularIECConError(float estresReal)
    {
        float amplitudError = opacidad * errorMaximoPorOpacidad;
        float ruido = UnityEngine.Random.Range(-amplitudError, amplitudError);
        return Mathf.Clamp01(estresReal + ruido);
    }

    public bool TryGetUltimaLecturaIEC(Planta planta, out float iec)
    {
        return _ultimaLecturaIEC.TryGetValue(planta, out iec);
    }

    private bool DispararMicrogotas(Planta planta)
    {
        if (planta == null || accionesRecurso == null || !accionesRecurso.IntentarActivarMicroaspersion()) return false;

        planta.ReducirEstres(reduccionEstresPorRafaga);

        if (poolMicrogotas != null)
        {
            poolMicrogotas.ReproducirEn(planta.transform.position);
        }
        else if (particulasMicrogotas != null)
        {
            particulasMicrogotas.transform.position = planta.transform.position;
            particulasMicrogotas.Play();
        }

        OnMicrogotaDisparada?.Invoke(planta.transform.position, planta);
        return true;
    }

    public void LimpiarLente()
    {
        if (accionesRecurso == null || !accionesRecurso.IntentarGastarCreditos(costoAguaLimpieza, 0f,
                "Créditos insuficientes para limpiar el lente")) return;
        opacidad = 0f;
        radioDeCobertura = _radioInicial;
        ActualizarVisualCono();
        OnEstadoActualizado?.Invoke(opacidad, radioDeCobertura);
    }

    public void ReciclarCamara()
    {
        Desmantelar();
    }

    public bool ColocarEnCasilla(Casilla casilla)
    {
        string motivo = "Falta GridManager.";
        if (gridManager == null || !gridManager.ValidarColocacion(casilla, out motivo))
        {
            Debug.LogWarning($"[CamaraSBC] {motivo}", this);
            return false;
        }
        if (accionesRecurso == null || !accionesRecurso.IntentarGastarCreditos(costoAguaConstruccion, costoEnergiaConstruccion,
                "Créditos insuficientes para instalar la Cámara SBC")) return false;

        transform.position = new Vector3(casilla.transform.position.x, casilla.transform.position.y, transform.position.z);
        CasillaAsociada = casilla.gameObject;
        InicializarEstacion(costoAguaConstruccion, casilla.gameObject, costoEnergiaConstruccion);
        AlColocarEnCasilla(casilla);
        casilla.Ocupar(this, gameObject);
        gridManager.OcuparCasilla(casilla.gameObject, this);
        _colocada = true;
        return true;
    }

    public void Desmantelar()
    {
        if (!EstaActiva) return;
        var reembolso = CalcularReembolsoCompleto();
        accionesRecurso?.ReembolsarCreditos(reembolso.agua, reembolso.energia);
        if (CasillaAsociada != null && gridManager != null) gridManager.LiberarCasilla(CasillaAsociada);
        DetenerFuncionamiento();
        OnCamaraReciclada?.Invoke(this);
        Destroy(gameObject);
    }

    public override void AlColocarEnCasilla(Casilla casilla)
    {
        base.AlColocarEnCasilla(casilla);
        _colocada = true;
        AsegurarInterfazTermica();
        OnCamaraInstalada?.Invoke(this);
        OnCamaraInstaladaGlobal?.Invoke(this);
    }

    private void AsegurarInterfazTermica()
    {
        if (FindAnyObjectByType<InterfazTermicaUI>() != null) return;
        var interfaz = new GameObject("Interfaz Térmica");
        interfaz.AddComponent<InterfazTermicaUI>();
    }

    private void ActualizarVisualCono()
    {
        _visualCono?.Configurar(radioDeCobertura, anguloVision, opacidad);
        if (conoVision != null)
        {
            float escala = radioDeCobertura / Mathf.Max(0.01f, _radioInicial);
            conoVision.localScale = new Vector3(escala, escala, 1f);
        }

        if (renderizadorCono != null)
        {
            Color colorActual = renderizadorCono.color;
            colorActual.a = Mathf.Clamp01(1f - opacidad);
            renderizadorCono.color = colorActual;
        }
    }

    private float ObtenerProximaRafaga(Planta planta) =>
        _proximaRafagaPorPlanta.TryGetValue(planta, out float tiempo) ? tiempo : 0f;

    public event Action<CamaraSBC> OnCamaraInstalada;
    public static event Action<CamaraSBC> OnCamaraInstaladaGlobal;

    private void OnDrawGizmosSelected()
    {
        Transform origen = origenDeteccion != null ? origenDeteccion : transform;
        Vector3 pos = origen.position;
        float radio = radioDeCobertura;
        float mitadAngulo = anguloVision * 0.5f;

        Gizmos.color = new Color(1f, 0.65f, 0f, 0.35f);
        Gizmos.DrawWireSphere(pos, radio);

        Vector3 dirBase = origen.up; // Coincide con EscanearPlantasEnCono
        Vector3 limiteIzq = Quaternion.Euler(0f, 0f, mitadAngulo) * dirBase * radio;
        Vector3 limiteDer = Quaternion.Euler(0f, 0f, -mitadAngulo) * dirBase * radio;

        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(pos, pos + limiteIzq);
        Gizmos.DrawLine(pos, pos + limiteDer);
    }
}
