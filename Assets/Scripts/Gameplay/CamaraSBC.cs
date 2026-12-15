using System;
using System.Collections.Generic;
using UnityEngine;

public class CamaraSBC : MonoBehaviour
{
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
    [Range(0f, 1f)]
    [SerializeField] private float reduccionEstresPorRafaga = 0.25f;
    [SerializeField] private ParticleSystem particulasMicrogotas;

    [Header("Costos y Reciclaje (50%)")]
    [SerializeField] private float costoAguaConstruccion = 10f;
    [SerializeField] private float costoEnergiaConstruccion = 10f;
    [SerializeField] private float costoAguaLimpieza = 3f;
    [Range(0f, 1f)]
    [SerializeField] private float porcentajeReembolso = 0.5f;

    private float _radioInicial;
    private float _temporizadorEscaneo;
    private readonly List<Planta> _plantasDetectadas = new List<Planta>();
    private readonly Dictionary<Planta, float> _ultimaLecturaIEC = new Dictionary<Planta, float>();

    public IReadOnlyList<Planta> PlantasDetectadas => _plantasDetectadas;
    public float ReembolsoAgua => costoAguaConstruccion * porcentajeReembolso;
    public float ReembolsoEnergia => costoEnergiaConstruccion * porcentajeReembolso;
    public float CostoAguaLimpieza => costoAguaLimpieza;

    public event Action<Planta, float, bool> OnLecturaPlanta; // (planta, iecPercibido, esCritico)
    public event Action<Vector3, Planta> OnMicrogotaDisparada;
    public event Action<float, float> OnEstadoActualizado; // (opacidad, radioDeCobertura)
    public event Action<CamaraSBC> OnCamaraReciclada;

    private void Awake()
    {
        if (atmosphericManager == null)
            atmosphericManager = FindAnyObjectByType<AtmosphericManager>();

        if (origenDeteccion == null)
            origenDeteccion = conoVision != null ? conoVision : transform;

        _radioInicial = Mathf.Max(radioDeCobertura, radioMinimo);
        ActualizarVisualCono();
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

        Planta[] todasLasPlantas = FindObjectsByType<Planta>(FindObjectsSortMode.None);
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
            OnLecturaPlanta?.Invoke(planta, iecPercibido, esCritico);

            if (esCritico)
            {
                DispararMicrogotas(planta);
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

    private void DispararMicrogotas(Planta planta)
    {
        if (planta == null) return;

        planta.nivelDeEstres = Mathf.Clamp01(planta.nivelDeEstres - reduccionEstresPorRafaga);

        if (particulasMicrogotas != null)
        {
            particulasMicrogotas.transform.position = planta.transform.position;
            particulasMicrogotas.Play();
        }

        OnMicrogotaDisparada?.Invoke(planta.transform.position, planta);
    }

    public void LimpiarLente()
    {
        opacidad = 0f;
        radioDeCobertura = _radioInicial;
        ActualizarVisualCono();
        OnEstadoActualizado?.Invoke(opacidad, radioDeCobertura);
    }

    public void ReciclarCamara()
    {
        OnCamaraReciclada?.Invoke(this);
        Destroy(gameObject);
    }

    private void ActualizarVisualCono()
    {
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