using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using ProyectoHeatseek.Core;

public class EstacionMovilizadaController : MonoBehaviour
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

    [Header("Costes iniciales para reciclaje (50%)")]
    [SerializeField] private float costoAguaInicial = 25f;
    [SerializeField] private float costoEnergiaInicial = 20f;

    [Header("Indicadores visuales y efectos")]
    [SerializeField] private GameObject marcadorEstresPrefab;
    [SerializeField] private Transform contenedorMarcadores;
    [SerializeField] private ParticleSystem efectoMicroaspersion;
    [SerializeField] private float alivioEstresPorRafaga = 0.4f;
    [SerializeField] private LayerMask capaPlantas = ~0;

    private EstacionMovilizadaManager _manager;
    private readonly List<GameObject> _marcadoresInstanciados = new List<GameObject>();
    private readonly HashSet<int> _idsConMarcador = new HashSet<int>();
    private bool _arrastrandoVisor;

    public bool ModoEscaneoActivo => _manager != null && _manager.ModoEscaneoActivo;
    public bool EstaDesmantelada => _manager != null && _manager.EstaDesmantelada;

    private void Awake()
    {
        if (camaraEscena == null)
        {
            camaraEscena = Camera.main;
        }

        if (accionesRecurso == null)
        {
            accionesRecurso = FindFirstObjectByType<AccionesRecursoJugador>();
        }

        if (visorTransform == null)
        {
            visorTransform = transform;
        }

        var config = new EstacionMovilizadaConfig
        {
            radioEscaneo = radioEscaneo,
            umbralEstresDeteccion = umbralEstresDeteccion,
            microaspersionAutomaticaAlDetectar = microaspersionAutomaticaAlDetectar,
            cooldownRafagaSegundos = cooldownRafagaSegundos,
            costoAguaInicial = costoAguaInicial,
            costoEnergiaInicial = costoEnergiaInicial
        };

        _manager = new EstacionMovilizadaManager(config);
        _manager.MoverVisorA(visorTransform.position);
    }

    private void Start()
    {
        ActivarEscaneo();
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

        if (!_manager.ModoEscaneoActivo) return;

        ProcesarMovimientoManualVisor();
        EscanearAreaActual();
    }

    // --- Métodos públicos para botones de UI ---

    public void ActivarEscaneo()
    {
        _manager?.EstablecerModoEscaneo(true);
    }

    public void DesactivarEscaneo()
    {
        _manager?.EstablecerModoEscaneo(false);
    }

    public void AlternarEscaneo()
    {
        _manager?.AlternarModoEscaneo();
    }

    public void DesmantelarUnidad()
    {
        if (_manager == null || _manager.EstaDesmantelada) return;

        if (accionesRecurso != null)
        {
            accionesRecurso.ReciclarEstacionConReembolso(costoAguaInicial, costoEnergiaInicial);
        }

        _manager.Desmantelar();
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
        Mouse mouse = Mouse.current;
        if (moverConArrastrePuntero && camaraEscena != null && mouse != null)
        {
            Vector2 posPantalla = mouse.position.ReadValue();
            float zCamara = Mathf.Abs(camaraEscena.transform.position.z - visorTransform.position.z);
            Vector3 mundo3D = camaraEscena.ScreenToWorldPoint(new Vector3(posPantalla.x, posPantalla.y, zCamara));
            Vector2 mundoActual = new Vector2(mundo3D.x, mundo3D.y);

            if (mouse.leftButton.wasPressedThisFrame)
            {
                if (Vector2.Distance(mundoActual, posicionActual) <= Mathf.Max(0.8f, radioEscaneo * 0.5f))
                {
                    _arrastrandoVisor = true;
                }
            }
            else if (mouse.leftButton.wasReleasedThisFrame)
            {
                _arrastrandoVisor = false;
            }

            if (_arrastrandoVisor && mouse.leftButton.isPressed)
            {
                _manager.MoverVisorA(mundoActual);
            }
        }
    }

    private void EscanearAreaActual()
    {
        Vector2 centro = _manager.PosicionVisor;
        Collider2D[] hits = Physics2D.OverlapCircleAll(centro, radioEscaneo, capaPlantas);
        List<int> detectadosEnRafaga = new List<int>();

        foreach (Collider2D hit in hits)
        {
            if (hit == null) continue;

            EntityId entityId = hit.gameObject.GetEntityId();
            int idHash = entityId.GetHashCode();
            float nivelEstres = ObtenerNivelEstres(hit.gameObject);

            bool esEstres = _manager.EvaluarCandidatoEscaneo(idHash, hit.transform.position, nivelEstres);
            if (esEstres)
            {
                detectadosEnRafaga.Add(idHash);
                AplicarAlivioEstresSiExiste(hit.gameObject);
            }
        }

        if (detectadosEnRafaga.Count > 0 && microaspersionAutomaticaAlDetectar && _manager.PuedeDispararRafaga())
        {
            bool gastoOk = true;
            if (accionesRecurso != null)
            {
                gastoOk = accionesRecurso.IntentarActivarMicroaspersion();
            }

            if (gastoOk)
            {
                _manager.IntentarDispararRafaga(centro, detectadosEnRafaga);
            }
        }
    }

    private float ObtenerNivelEstres(GameObject objetivo)
    {
        MonoBehaviour[] componentes = objetivo.GetComponents<MonoBehaviour>();
        foreach (MonoBehaviour comp in componentes)
        {
            if (comp == null) continue;
            var tipo = comp.GetType();

            var propEstres = tipo.GetProperty("NivelEstres") ?? tipo.GetProperty("Estres");
            if (propEstres != null && propEstres.PropertyType == typeof(float))
            {
                return (float)propEstres.GetValue(comp);
            }

            var campoEstres = tipo.GetField("nivelEstres") ?? tipo.GetField("estres");
            if (campoEstres != null && campoEstres.FieldType == typeof(float))
            {
                return (float)campoEstres.GetValue(comp);
            }
        }

        if (objetivo.CompareTag("Respawn"))
        {
            return 1f;
        }

        return 0f;
    }

    private void AplicarAlivioEstresSiExiste(GameObject objetivo)
    {
        MonoBehaviour[] componentes = objetivo.GetComponents<MonoBehaviour>();
        foreach (MonoBehaviour comp in componentes)
        {
            if (comp == null) continue;
            var metodo = comp.GetType().GetMethod("ReducirEstres") ?? comp.GetType().GetMethod("AplicarMicroaspersion");
            if (metodo != null)
            {
                var parametros = metodo.GetParameters();
                if (parametros.Length == 1 && parametros[0].ParameterType == typeof(float))
                {
                    metodo.Invoke(comp, new object[] { alivioEstresPorRafaga });
                }
                else if (parametros.Length == 0)
                {
                    metodo.Invoke(comp, null);
                }
            }
        }
    }

    // --- Reacciones a eventos del manager ---

    private void HandleModoEscaneoCambiado(bool activo)
    {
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
    }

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
        _idsConMarcador.Clear();
    }

    private void OnDrawGizmosSelected()
    {
        Vector2 centro = visorTransform != null ? (Vector2)visorTransform.position : (Vector2)transform.position;
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(centro, radioEscaneo);
    }
}