using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using ProyectoHeatseek.Core;

public class CentroProcesamientoController : MonoBehaviour
{
    [Header("Configuración del Centro de Procesamiento")]
    [SerializeField] private float costoAgua = 30f;
    [SerializeField] private float costoEnergia = 15f;
    [SerializeField] private float creditosHidricosPorCiclo = 5f;
    [SerializeField] private float intervaloSegundos = 10f;
    [SerializeField] private Sprite spriteCentro;
    [SerializeField] private bool iniciarOperativoEnEscena = true;

    [Header("Referencias del sistema y visuales")]
    [SerializeField] private AccionesRecursoJugador accionesRecurso;
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private GameObject indicadorDestello;
    [SerializeField] private float duracionDestello = 0.6f;

    [Header("Validación de casilla / entorno")]
    [SerializeField] private LayerMask capaObstaculos = ~0;
    [SerializeField] private float radioChequeoCasilla = 0.4f;
    [SerializeField] private string tagRutaEstres = "RutaEstres";
    [SerializeField] private string tagSueloEdificable = "SueloEdificable";

    private CentroProcesamientoManager _manager;
    private float _temporizadorDestello;
    private bool _estaColocado;

    public CentroProcesamientoManager Manager => _manager;
    public EstadoCentroProcesamiento EstadoActual => _manager != null ? _manager.EstadoActual : EstadoCentroProcesamiento.Operativo;
    public float ProgresoCiclo => _manager != null ? _manager.ProgresoNormalizado : 0f;
    public float CreditosHidricosPorCiclo => creditosHidricosPorCiclo;
    public float IntervaloSegundos => intervaloSegundos;
    public Sprite SpriteCentro => spriteCentro;
    public bool EstaColocado => _estaColocado;

    public event Action<float, float> OnProgresoCiclo;
    public event Action<float> OnCreditosHidricosGenerados;
    public event Action<EstadoCentroProcesamiento> OnEstadoCambiado;
    public event Action<float, float> OnCentroDesmantelado;

    private void Awake()
    {
        if (accionesRecurso == null)
        {
            accionesRecurso = FindFirstObjectByType<AccionesRecursoJugador>();
        }

        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        }

        if (spriteRenderer != null && spriteCentro != null)
        {
            spriteRenderer.sprite = spriteCentro;
        }

        if (indicadorDestello != null)
        {
            indicadorDestello.SetActive(false);
        }

        var config = new CentroProcesamientoConfig
        {
            costoAgua = costoAgua,
            costoEnergia = costoEnergia,
            creditosHidricosPorCiclo = creditosHidricosPorCiclo,
            intervaloSegundos = intervaloSegundos
        };

        _manager = new CentroProcesamientoManager(config);
        _estaColocado = iniciarOperativoEnEscena;
    }

    private void OnEnable()
    {
        if (_manager == null) return;
        _manager.OnProgresoCicloActualizado += HandleProgresoCiclo;
        _manager.OnCreditosGenerados += HandleCreditosGenerados;
        _manager.OnEstadoCambiado += HandleEstadoCambiado;
        _manager.OnCentroDesmantelado += HandleCentroDesmantelado;
    }

    private void OnDisable()
    {
        if (_manager == null) return;
        _manager.OnProgresoCicloActualizado -= HandleProgresoCiclo;
        _manager.OnCreditosGenerados -= HandleCreditosGenerados;
        _manager.OnEstadoCambiado -= HandleEstadoCambiado;
        _manager.OnCentroDesmantelado -= HandleCentroDesmantelado;
    }

    private void Update()
    {
        if (_manager == null || !_estaColocado || _manager.EstaDesmantelando) return;

        if (_temporizadorDestello > 0f)
        {
            _temporizadorDestello -= Time.deltaTime;
            if (_temporizadorDestello <= 0f && indicadorDestello != null)
            {
                indicadorDestello.SetActive(false);
            }
        }

        bool siloLleno = ObtenerEstadoSiloLleno();
        bool tieneEnergia = ObtenerEstadoEnergiaDisponible();

        _manager.ActualizarCiclo(Time.deltaTime, siloLleno, tieneEnergia);
    }

    // --- Validación y colocación en casilla ---

    public bool PuedeConstruirEnPosicion(Vector2 posicionMundo, out string motivoRechazo, GameObject casillaObjetivo = null)
    {
        motivoRechazo = string.Empty;

        if (casillaObjetivo != null)
        {
            if (TieneTagSeguro(casillaObjetivo, tagRutaEstres) || EsRutaDeEstresPorComponente(casillaObjetivo))
            {
                motivoRechazo = "No se puede construir sobre una ruta de estrés.";
                return false;
            }

            if (EstaCasillaOcupada(casillaObjetivo))
            {
                motivoRechazo = "La casilla ya está ocupada.";
                return false;
            }

            if (!EsSueloEdificable(casillaObjetivo))
            {
                motivoRechazo = "Solo se puede construir sobre suelo edificable.";
                return false;
            }
        }

        Collider2D[] hits = Physics2D.OverlapCircleAll(posicionMundo, radioChequeoCasilla, capaObstaculos);
        foreach (Collider2D hit in hits)
        {
            if (hit == null || hit.gameObject == gameObject) continue;
            if (casillaObjetivo != null && hit.gameObject == casillaObjetivo) continue;

            if (TieneTagSeguro(hit.gameObject, tagRutaEstres) || EsRutaDeEstresPorComponente(hit.gameObject))
            {
                motivoRechazo = "No se puede construir sobre una ruta de estrés.";
                return false;
            }

            if (hit.GetComponent<CentroProcesamientoController>() != null || EstaMarcadoComoOcupado(hit.gameObject))
            {
                motivoRechazo = "La casilla ya está ocupada.";
                return false;
            }
        }

        return true;
    }

    public bool IntentarColocarEnCasilla(Vector2 posicionMundo, GameObject casillaObjetivo = null)
    {
        if (!PuedeConstruirEnPosicion(posicionMundo, out string motivo, casillaObjetivo))
        {
            Debug.LogWarning($"[CentroProcesamiento] Colocación rechazada: {motivo}");
            return false;
        }

        if (!IntentarDescontarCostoConstruccion())
        {
            Debug.LogWarning("[CentroProcesamiento] Recursos insuficientes para construir el Centro de Procesamiento.");
            return false;
        }

        transform.position = new Vector3(posicionMundo.x, posicionMundo.y, transform.position.z);
        _estaColocado = true;
        gameObject.SetActive(true);
        _manager?.EstablecerEstado(EstadoCentroProcesamiento.Operativo);

        MarcarCasillaOcupadaSiPosible(casillaObjetivo, true);
        return true;
    }

    public void DesmantelarCentro()
    {
        if (_manager == null || _manager.EstaDesmantelando) return;
        _manager.Desmantelar();
    }

    // --- Integración con recursos y casillas ---

    private bool IntentarDescontarCostoConstruccion()
    {
        if (accionesRecurso == null) return true;

        var tipo = accionesRecurso.GetType();
        var metodo = tipo.GetMethod("IntentarGastarRecursos") ?? tipo.GetMethod("ConsumirRecursos") ?? tipo.GetMethod("GastarRecursos");

        if (metodo != null)
        {
            var parametros = metodo.GetParameters();
            if (parametros.Length == 2 && parametros[0].ParameterType == typeof(float) && parametros[1].ParameterType == typeof(float))
            {
                object resultado = metodo.Invoke(accionesRecurso, new object[] { costoAgua, costoEnergia });
                if (resultado is bool ok) return ok;
            }
        }

        return true;
    }

    private void AplicarReembolsoMitad(float reembolsoAgua, float reembolsoEnergia)
    {
        if (accionesRecurso == null) return;

        var tipo = accionesRecurso.GetType();
        var metodo = tipo.GetMethod("ReciclarCentroConReembolso")
                  ?? tipo.GetMethod("ReciclarEstacionConReembolso")
                  ?? tipo.GetMethod("AgregarRecursos")
                  ?? tipo.GetMethod("ReembolsarRecursos");

        if (metodo != null)
        {
            var parametros = metodo.GetParameters();
            if (parametros.Length == 2 && parametros[0].ParameterType == typeof(float) && parametros[1].ParameterType == typeof(float))
            {
                metodo.Invoke(accionesRecurso, new object[] { reembolsoAgua, reembolsoEnergia });
            }
        }
    }

    private void SumarCreditosHidricos(float cantidad)
    {
        if (accionesRecurso == null) return;

        var tipo = accionesRecurso.GetType();
        var metodo = tipo.GetMethod("AgregarCreditosHidricos")
                  ?? tipo.GetMethod("SumarAgua")
                  ?? tipo.GetMethod("AgregarAgua");

        if (metodo != null)
        {
            var parametros = metodo.GetParameters();
            if (parametros.Length == 1 && parametros[0].ParameterType == typeof(float))
            {
                metodo.Invoke(accionesRecurso, new object[] { cantidad });
            }
        }
    }

    private bool ObtenerEstadoSiloLleno()
    {
        if (accionesRecurso == null) return false;
        var tipo = accionesRecurso.GetType();
        var prop = tipo.GetProperty("SiloLleno") ?? tipo.GetProperty("EstaSiloLleno");
        if (prop != null && prop.PropertyType == typeof(bool))
        {
            return (bool)prop.GetValue(accionesRecurso);
        }
        return false;
    }

    private bool ObtenerEstadoEnergiaDisponible()
    {
        if (accionesRecurso == null) return true;
        var tipo = accionesRecurso.GetType();
        var prop = tipo.GetProperty("TieneEnergia") ?? tipo.GetProperty("EnergiaDisponible");
        if (prop != null && prop.PropertyType == typeof(bool))
        {
            return (bool)prop.GetValue(accionesRecurso);
        }
        return true;
    }

    private bool EsSueloEdificable(GameObject casilla)
    {
        if (TieneTagSeguro(casilla, tagSueloEdificable)) return true;

        MonoBehaviour[] comps = casilla.GetComponents<MonoBehaviour>();
        foreach (MonoBehaviour comp in comps)
        {
            if (comp == null) continue;
            var tipo = comp.GetType();
            var prop = tipo.GetProperty("EsEdificable") ?? tipo.GetProperty("SueloEdificable") ?? tipo.GetProperty("PuedeConstruir");
            if (prop != null && prop.PropertyType == typeof(bool))
            {
                return (bool)prop.GetValue(comp);
            }

            var campo = tipo.GetField("esEdificable") ?? tipo.GetField("sueloEdificable");
            if (campo != null && campo.FieldType == typeof(bool))
            {
                return (bool)campo.GetValue(comp);
            }
        }

        // Si la casilla no define flag explicito pero tampoco es ruta ni ocupada, se permite en pruebas
        return !TieneTagSeguro(casilla, tagRutaEstres) && !EstaCasillaOcupada(casilla);
    }

    private bool EsRutaDeEstresPorComponente(GameObject obj)
    {
        MonoBehaviour[] comps = obj.GetComponents<MonoBehaviour>();
        foreach (MonoBehaviour comp in comps)
        {
            if (comp == null) continue;
            var tipo = comp.GetType();
            var prop = tipo.GetProperty("EsRutaEstres") ?? tipo.GetProperty("RutaEstres");
            if (prop != null && prop.PropertyType == typeof(bool) && (bool)prop.GetValue(comp))
            {
                return true;
            }
        }
        return false;
    }

    private bool EstaCasillaOcupada(GameObject casilla)
    {
        return EstaMarcadoComoOcupado(casilla);
    }

    private bool EstaMarcadoComoOcupado(GameObject obj)
    {
        MonoBehaviour[] comps = obj.GetComponents<MonoBehaviour>();
        foreach (MonoBehaviour comp in comps)
        {
            if (comp == null) continue;
            var tipo = comp.GetType();
            var prop = tipo.GetProperty("EstaOcupada") ?? tipo.GetProperty("Ocupada");
            if (prop != null && prop.PropertyType == typeof(bool) && (bool)prop.GetValue(comp))
            {
                return true;
            }

            var campo = tipo.GetField("estaOcupada") ?? tipo.GetField("ocupada");
            if (campo != null && campo.FieldType == typeof(bool) && (bool)campo.GetValue(comp))
            {
                return true;
            }
        }
        return false;
    }

    private void MarcarCasillaOcupadaSiPosible(GameObject casilla, bool ocupada)
    {
        if (casilla == null) return;
        MonoBehaviour[] comps = casilla.GetComponents<MonoBehaviour>();
        foreach (MonoBehaviour comp in comps)
        {
            if (comp == null) continue;
            var tipo = comp.GetType();
            var prop = tipo.GetProperty("EstaOcupada") ?? tipo.GetProperty("Ocupada");
            if (prop != null && prop.PropertyType == typeof(bool) && prop.CanWrite)
            {
                prop.SetValue(comp, ocupada);
            }

            var campo = tipo.GetField("estaOcupada") ?? tipo.GetField("ocupada");
            if (campo != null && campo.FieldType == typeof(bool))
            {
                campo.SetValue(comp, ocupada);
            }
        }
    }

    private bool TieneTagSeguro(GameObject obj, string tag)
    {
        if (obj == null || string.IsNullOrEmpty(tag)) return false;
        try
        {
            return obj.CompareTag(tag);
        }
        catch (UnityException)
        {
            return false;
        }
    }

    // --- Handlers de eventos ---

    private void HandleProgresoCiclo(float tiempoActual, float progresoNormalizado)
    {
        OnProgresoCiclo?.Invoke(tiempoActual, progresoNormalizado);
    }

    private void HandleCreditosGenerados(float cantidad)
    {
        SumarCreditosHidricos(cantidad);

        if (indicadorDestello != null)
        {
            indicadorDestello.SetActive(true);
            _temporizadorDestello = duracionDestello;
        }

        OnCreditosHidricosGenerados?.Invoke(cantidad);
    }

    private void HandleEstadoCambiado(EstadoCentroProcesamiento nuevoEstado)
    {
        OnEstadoCambiado?.Invoke(nuevoEstado);
    }

    private void HandleCentroDesmantelado(float reembolsoAgua, float reembolsoEnergia)
    {
        AplicarReembolsoMitad(reembolsoAgua, reembolsoEnergia);
        OnCentroDesmantelado?.Invoke(reembolsoAgua, reembolsoEnergia);
        gameObject.SetActive(false);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, radioChequeoCasilla);
    }
}