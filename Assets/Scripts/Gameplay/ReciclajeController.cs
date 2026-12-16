using System;
using System.Reflection;
using UnityEngine;
using UnityEngine.EventSystems;
using ProyectoHeatseek.Core;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class ReciclajeController : MonoBehaviour
{
    [Header("Referencias del sistema")]
    [SerializeField] private GridManager gridManager;
    [SerializeField] private MonoBehaviour gestorRecursos;
    [SerializeField] private bool permitirClicEnEscena = true;
    [SerializeField] private float radioDeteccionClic = 0.45f;

    private GameObject _casillaSeleccionada;
    private GameObject _estacionSeleccionada;
    private EstacionBase _estacionBaseSeleccionada;
    private float _costoInicialActual;
    private readonly ReciclajeManager _manager = new ReciclajeManager();

    public bool TieneEstacionSeleccionada => _estacionSeleccionada != null && _estacionSeleccionada.activeInHierarchy;
    public GameObject CasillaSeleccionada => _casillaSeleccionada;
    public GameObject EstacionSeleccionada => _estacionSeleccionada;
    public float CostoInicialSeleccionado => TieneEstacionSeleccionada ? _costoInicialActual : 0f;
    public float MontoReembolsoSeleccionado => TieneEstacionSeleccionada ? _manager.CalcularReembolso(_costoInicialActual) : 0f;

    public event Action<bool, float> OnSeleccionReciclajeCambiada;
    public event Action<float, GameObject> OnReciclajeEjecutado;

    private void Awake()
    {
        if (gridManager == null)
        {
            gridManager = GridManager.Instance != null ? GridManager.Instance : FindFirstObjectByType<GridManager>();
        }

        if (gestorRecursos == null)
        {
            gestorRecursos = FindFirstObjectByType<AccionesRecursoJugador>();
        }
    }

    private void Update()
    {
        if (!permitirClicEnEscena) return;

        bool clicPresionado = false;
        Vector2 posicionPantalla = Vector2.zero;

#if ENABLE_INPUT_SYSTEM
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            clicPresionado = true;
            posicionPantalla = Mouse.current.position.ReadValue();
        }
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
        if (!clicPresionado && Input.GetMouseButtonDown(0))
        {
            clicPresionado = true;
            posicionPantalla = Input.mousePosition;
        }
#endif

        if (!clicPresionado) return;

        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
        {
            return;
        }

        Camera cam = Camera.main;
        if (cam == null) return;

        Vector2 worldPos = cam.ScreenToWorldPoint(posicionPantalla);
        SeleccionarEnPosicion(worldPos);
    }

    public void SeleccionarEnPosicion(Vector2 posicionMundo)
    {
        GameObject casillaDetectada = gridManager != null ? gridManager.ObtenerCasillaEnPosicion(posicionMundo) : null;
        GameObject estacionDetectada = null;
        float costoDesdeEstructura = 0f;

        Collider2D[] hits = Physics2D.OverlapCircleAll(posicionMundo, radioDeteccionClic);
        foreach (Collider2D hit in hits)
        {
            if (hit == null) continue;

            if (casillaDetectada == null)
            {
                Casilla casillaHit = hit.GetComponent<Casilla>() ?? hit.GetComponentInParent<Casilla>();
                if (casillaHit != null)
                {
                    casillaDetectada = casillaHit.gameObject;
                }
            }

            if (estacionDetectada == null)
            {
                GameObject candidato = ResolverObjetoEstacion(hit.gameObject);
                if (candidato != null)
                {
                    estacionDetectada = candidato;
                }
            }
        }

        if (casillaDetectada != null)
        {
            Casilla casillaComp = casillaDetectada.GetComponent<Casilla>();
            if (casillaComp != null && casillaComp.Estado == EstadoOcupacion.Ocupada)
            {
                costoDesdeEstructura = ObtenerCostoDesdeEstructuraData(casillaComp.EstructuraInstalada);

                if (estacionDetectada == null)
                {
                    GameObject instanciaCasilla = ObtenerInstanciaDeCasilla(casillaComp);
                    estacionDetectada = instanciaCasilla != null ? instanciaCasilla : casillaComp.gameObject;
                }
            }
            else if (estacionDetectada == null && gridManager != null)
            {
                EstacionBase eb = gridManager.ObtenerEstacionEnCasilla(casillaDetectada);
                if (eb != null)
                {
                    estacionDetectada = eb.gameObject;
                }
            }
        }

        SeleccionarCasilla(casillaDetectada, estacionDetectada, costoDesdeEstructura);
    }

    public void SeleccionarCasilla(GameObject casilla, GameObject estacionEnCasilla = null, float costoRespaldo = 0f)
    {
        _casillaSeleccionada = casilla;
        _estacionSeleccionada = null;
        _estacionBaseSeleccionada = null;
        _costoInicialActual = 0f;

        Casilla casillaComp = casilla != null ? casilla.GetComponent<Casilla>() : null;
        bool casillaOcupada = casillaComp != null && casillaComp.Estado == EstadoOcupacion.Ocupada;

        if (estacionEnCasilla != null && (EsObjetoEstacion(estacionEnCasilla) || casillaOcupada))
        {
            _estacionSeleccionada = estacionEnCasilla;
            _estacionBaseSeleccionada = estacionEnCasilla.GetComponent<EstacionBase>();

            float costoDetectado = ObtenerCostoInicialDeEstacion(_estacionSeleccionada, _estacionBaseSeleccionada);
            if (costoDetectado <= 0f && casillaComp != null)
            {
                costoDetectado = ObtenerCostoDesdeEstructuraData(casillaComp.EstructuraInstalada);
            }
            if (costoDetectado <= 0f)
            {
                costoDetectado = costoRespaldo;
            }

            _costoInicialActual = Mathf.Max(0f, costoDetectado);

            if (_casillaSeleccionada == null && _estacionBaseSeleccionada != null)
            {
                _casillaSeleccionada = _estacionBaseSeleccionada.CasillaAsociada;
            }
        }

        OnSeleccionReciclajeCambiada?.Invoke(TieneEstacionSeleccionada, MontoReembolsoSeleccionado);
    }

    public void SeleccionarCasillaConEstacion(GameObject casilla, GameObject estacion, float costoInicial)
    {
        SeleccionarCasilla(casilla, estacion != null ? estacion : casilla, costoInicial);
    }

    public void LimpiarSeleccion()
    {
        SeleccionarCasilla(null, null, 0f);
    }

    public void AgregarCreditos(float cantidad)
    {
        if (cantidad <= 0f || gestorRecursos == null) return;

        if (gestorRecursos is AccionesRecursoJugador acciones)
        {
            acciones.AgregarCreditosAgua(cantidad);
            return;
        }

        var tipo = gestorRecursos.GetType();
        string[] nombresMetodos =
        {
            "AgregarCreditos",
            "AgregarCreditosHidricos",
            "SumarAgua",
            "AgregarAgua",
            "AgregarRecursos"
        };

        foreach (string nombre in nombresMetodos)
        {
            MethodInfo metodo = tipo.GetMethod(nombre);
            if (metodo == null) continue;

            ParameterInfo[] pars = metodo.GetParameters();
            if (pars.Length == 1 && (pars[0].ParameterType == typeof(float) || pars[0].ParameterType == typeof(int)))
            {
                object arg = pars[0].ParameterType == typeof(int) ? Mathf.RoundToInt(cantidad) : cantidad;
                metodo.Invoke(gestorRecursos, new[] { arg });
                return;
            }

            if (pars.Length == 2 && pars[0].ParameterType == typeof(float) && pars[1].ParameterType == typeof(float))
            {
                metodo.Invoke(gestorRecursos, new object[] { cantidad, 0f });
                return;
            }
        }
    }

    public bool EjecutarReciclaje()
    {
        if (!TieneEstacionSeleccionada)
        {
            return false;
        }

        float reembolso = _estacionBaseSeleccionada != null
            ? _estacionBaseSeleccionada.CalcularReembolso()
            : _manager.CalcularReembolso(_costoInicialActual);
        float reembolsoEnergia = 0f;
        if (_estacionBaseSeleccionada != null)
        {
            var reembolsoCompleto = _estacionBaseSeleccionada.CalcularReembolsoCompleto();
            reembolso = reembolsoCompleto.agua;
            reembolsoEnergia = reembolsoCompleto.energia;
        }
        else if (_casillaSeleccionada != null)
        {
            Casilla casillaSeleccionada = _casillaSeleccionada.GetComponent<Casilla>();
            if (casillaSeleccionada != null && casillaSeleccionada.EstructuraInstalada != null)
            {
                reembolso = casillaSeleccionada.EstructuraInstalada.ReembolsoAgua;
                reembolsoEnergia = casillaSeleccionada.EstructuraInstalada.ReembolsoEnergia;
            }
        }

        GameObject estacionObjetivo = _estacionSeleccionada;
        GameObject casillaObjetivo = _casillaSeleccionada;

        if (casillaObjetivo == null && gridManager != null)
        {
            casillaObjetivo = gridManager.ObtenerCasillaEnPosicion(estacionObjetivo.transform.position);
        }

        // 1. Reintegrar los créditos a la economía central.
        if (gestorRecursos is AccionesRecursoJugador accionesRecurso)
            accionesRecurso.ReembolsarCreditos(reembolso, reembolsoEnergia);
        else
            AgregarCreditos(reembolso);

        // 2. Liberar la casilla en Casilla.cs y GridManager
        Casilla casillaComp = casillaObjetivo != null ? casillaObjetivo.GetComponent<Casilla>() : null;
        if (casillaComp != null)
        {
            GameObject instanciaCasilla = ObtenerInstanciaDeCasilla(casillaComp);
            if (instanciaCasilla == estacionObjetivo || casillaObjetivo == estacionObjetivo)
            {
                estacionObjetivo = null; // Lo gestiona casillaComp.Liberar() sin destruir la casilla
            }

            casillaComp.Liberar();
        }

        if (gridManager != null)
        {
            if (casillaObjetivo != null)
            {
                gridManager.LiberarCasilla(casillaObjetivo);
            }
            else if (estacionObjetivo != null)
            {
                gridManager.LiberarCasilla(estacionObjetivo.transform.position);
            }
        }

        // 3. Detener funcionamiento y eliminar la estación del mapa si sigue existiendo
        if (estacionObjetivo != null)
        {
            DetenerYRemoverEstacion(estacionObjetivo);
        }

        LimpiarSeleccion();
        OnReciclajeEjecutado?.Invoke(reembolso, casillaObjetivo);
        return true;
    }

    private GameObject ResolverObjetoEstacion(GameObject obj)
    {
        if (obj == null) return null;
        if (EsObjetoEstacion(obj)) return obj;
        if (obj.transform.parent != null && EsObjetoEstacion(obj.transform.parent.gameObject))
        {
            return obj.transform.parent.gameObject;
        }
        return null;
    }

    private bool EsObjetoEstacion(GameObject obj)
    {
        if (obj == null) return false;
        return obj.GetComponent<EstacionBase>() != null ||
               obj.GetComponent<CentroProcesamientoController>() != null ||
               obj.GetComponent<EstacionMovilizadaController>() != null;
    }

    private GameObject ObtenerInstanciaDeCasilla(Casilla casillaComp)
    {
        if (casillaComp == null) return null;
        FieldInfo campoInstancia = typeof(Casilla).GetField("_instanciaActual", BindingFlags.Instance | BindingFlags.NonPublic);
        GameObject inst = campoInstancia?.GetValue(casillaComp) as GameObject;
        return inst != null && inst.activeInHierarchy ? inst : null;
    }

    private float ObtenerCostoInicialDeEstacion(GameObject estacionObj, EstacionBase baseComp)
    {
        if (baseComp != null)
        {
            return baseComp.CostoInicial;
        }

        if (estacionObj == null) return 0f;

        MonoBehaviour[] comps = estacionObj.GetComponents<MonoBehaviour>();
        foreach (MonoBehaviour comp in comps)
        {
            if (comp == null || comp is Casilla) continue;
            var tipo = comp.GetType();

            PropertyInfo propCosto = tipo.GetProperty("CostoInicial") ?? tipo.GetProperty("CostoAgua");
            if (propCosto != null && (propCosto.PropertyType == typeof(float) || propCosto.PropertyType == typeof(int)))
            {
                return Convert.ToSingle(propCosto.GetValue(comp));
            }

            FieldInfo campoCosto = tipo.GetField("costoAgua", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)
                               ?? tipo.GetField("costoInicial", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (campoCosto != null && (campoCosto.FieldType == typeof(float) || campoCosto.FieldType == typeof(int)))
            {
                return Convert.ToSingle(campoCosto.GetValue(comp));
            }
        }

        return 0f;
    }

    private float ObtenerCostoDesdeEstructuraData(object estructuraData)
    {
        if (estructuraData == null) return 0f;
        var tipo = estructuraData.GetType();
        string[] nombres = { "costoInicial", "CostoInicial", "costoAgua", "CostoAgua", "costo", "Costo", "precio", "Precio" };

        foreach (string nombre in nombres)
        {
            FieldInfo f = tipo.GetField(nombre, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (f != null && (f.FieldType == typeof(float) || f.FieldType == typeof(int)))
            {
                return Convert.ToSingle(f.GetValue(estructuraData));
            }

            PropertyInfo p = tipo.GetProperty(nombre, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (p != null && p.CanRead && (p.PropertyType == typeof(float) || p.PropertyType == typeof(int)))
            {
                return Convert.ToSingle(p.GetValue(estructuraData));
            }
        }

        return 0f;
    }

    private void DetenerYRemoverEstacion(GameObject estacionObj)
    {
        if (estacionObj == null) return;

        EstacionBase baseComp = estacionObj.GetComponent<EstacionBase>();
        if (baseComp != null)
        {
            baseComp.DetenerFuncionamiento();
        }

        CentroProcesamientoController centro = estacionObj.GetComponent<CentroProcesamientoController>();
        if (centro != null)
        {
            centro.enabled = false;
        }

        EstacionMovilizadaController movil = estacionObj.GetComponent<EstacionMovilizadaController>();
        if (movil != null)
        {
            movil.enabled = false;
        }

        Destroy(estacionObj);
    }
}
