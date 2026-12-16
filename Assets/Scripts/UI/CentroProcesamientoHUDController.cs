using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using ProyectoHeatseek.Core;

public class CentroProcesamientoHUDController : MonoBehaviour
{
    [Header("Prefab y colocación de prueba")]
    [SerializeField] private CentroProcesamientoController centroPrefab;
    [SerializeField] private Transform casillaObjetivoPrueba;
    [SerializeField] private Transform contenedorCentros;
    [SerializeField] private SelectorCasilla selectorCasilla;
    [SerializeField] private TextoFlotanteUI prefabTextoFlotante;
    [SerializeField] private RectTransform contenedorTextosFlotantes;

    [Header("Botón en barra de construcción")]
    [SerializeField] private Button botonConstruirCentro;
    [SerializeField] private TMP_Text textoBotonConstruir;
    [SerializeField] private string formatoBoton = "Centro de Procesamiento\n({0:0} Agua / {1:0} Energía)";

    [Header("Indicador junto al contador de agua")]
    [SerializeField] private TMP_Text textoGeneracionPorCiclo;
    [SerializeField] private string formatoGeneracion = "+{0:0}/10s";
    [SerializeField] private TMP_Text textoCantidadCentros;
    [SerializeField] private string formatoCantidadCentros = "Centros: {0}";

    [Header("Costos mostrados (sincronizados con prefab)")]
    [SerializeField] private float costoAguaVisible = 30f;
    [SerializeField] private float costoEnergiaVisible = 15f;

    private float _temporizadorRefresco;
    private readonly HashSet<CentroProcesamientoController> _centrosSuscritos = new HashSet<CentroProcesamientoController>();

    private void Awake()
    {
        if (botonConstruirCentro != null)
        {
            botonConstruirCentro.onClick.AddListener(OnClickConstruirCentro);
        }
    }

    private void Start()
    {
        if (selectorCasilla == null) selectorCasilla = FindFirstObjectByType<SelectorCasilla>();
        ActualizarTextoBoton();
        RefrescarIndicadoresHUD();
    }

    private void OnDestroy()
    {
        if (botonConstruirCentro != null)
        {
            botonConstruirCentro.onClick.RemoveListener(OnClickConstruirCentro);
        }
    }

    private void Update()
    {
        _temporizadorRefresco += Time.deltaTime;
        if (_temporizadorRefresco >= 0.25f)
        {
            _temporizadorRefresco = 0f;
            RefrescarIndicadoresHUD();
        }
    }

    public void OnClickConstruirCentro()
    {
        if (centroPrefab == null)
        {
            Debug.LogWarning("[CentroProcesamientoHUD] Falta asignar el prefab de CentroProcesamientoController.");
            return;
        }

        Casilla casilla = selectorCasilla != null ? selectorCasilla.CasillaActual : null;
        if (casilla == null && casillaObjetivoPrueba != null) casilla = casillaObjetivoPrueba.GetComponent<Casilla>();
        if (casilla == null)
        {
            Debug.LogWarning("[CentroProcesamientoHUD] Selecciona primero una casilla edificable.");
            return;
        }
        Vector3 posDestino = casilla.transform.position;

        CentroProcesamientoController instancia = Instantiate(
            centroPrefab,
            posDestino,
            Quaternion.identity,
            contenedorCentros
        );

        bool colocado = instancia.IntentarColocarEnCasilla(posDestino, casilla.gameObject);
        if (!colocado)
        {
            Destroy(instancia.gameObject);
            return;
        }

        EnlazarCentro(instancia);
        RefrescarIndicadoresHUD();
    }

    public void ActualizarTextoBoton()
    {
        if (textoBotonConstruir == null) return;
        textoBotonConstruir.text = string.Format(formatoBoton, costoAguaVisible, costoEnergiaVisible);
    }

    public void RefrescarIndicadoresHUD()
    {
        CentroProcesamientoController[] centros = FindObjectsByType<CentroProcesamientoController>(FindObjectsSortMode.None);

        int centrosOperativos = 0;
        float totalCreditosPorCiclo = 0f;

        foreach (CentroProcesamientoController centro in centros)
        {
            EnlazarCentro(centro);
            if (centro == null || !centro.isActiveAndEnabled || !centro.EstaColocado) continue;
            if (centro.EstadoActual == EstadoCentroProcesamiento.Desmantelando) continue;

            centrosOperativos++;
            if (centro.EstadoActual == EstadoCentroProcesamiento.Operativo)
            {
                totalCreditosPorCiclo += centro.CreditosHidricosPorCiclo;
            }
        }

        if (textoGeneracionPorCiclo != null)
        {
            textoGeneracionPorCiclo.text = string.Format(formatoGeneracion, totalCreditosPorCiclo);
        }

        if (textoCantidadCentros != null)
        {
            textoCantidadCentros.text = string.Format(formatoCantidadCentros, centrosOperativos);
        }
    }

    private void EnlazarCentro(CentroProcesamientoController centro)
    {
        if (centro == null || !_centrosSuscritos.Add(centro)) return;
        centro.OnCreditosGenerados += MostrarCreditosFlotantes;
        centro.OnCentroDesmantelado += (agua, energia) => _centrosSuscritos.Remove(centro);
    }

    private void MostrarCreditosFlotantes(float cantidad)
    {
        if (prefabTextoFlotante == null || contenedorTextosFlotantes == null) return;
        TextoFlotanteUI texto = Instantiate(prefabTextoFlotante, contenedorTextosFlotantes);
        texto.Inicializar($"+{Mathf.RoundToInt(cantidad)} agua", new Color(0.25f, 0.85f, 1f, 1f));
    }
}
